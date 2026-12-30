using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

/// <summary>Kasa (ÇevikPos) entegrasyonu: anahtar, menü senkronu, stok, sipariş ve çağrı akışı, webhook güvenliği.</summary>
public sealed class EntegrasyonTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "qrmenu-test-" + Guid.NewGuid().ToString("N"));
    private readonly FakeTimeProvider _zaman = new(new DateTimeOffset(2026, 12, 7, 9, 0, 0, TimeSpan.Zero)); // 12:00 TR
    private readonly Veritabani _db;
    private readonly MenuDeposu _menu;
    private readonly EntegrasyonDeposu _depo;
    private readonly SiparisServisi _siparis;
    private readonly Isletme _isletme;
    private readonly Masa _masa;

    public EntegrasyonTestleri()
    {
        var yollar = new VeriYollari(_klasor);
        _db = new Veritabani(yollar);
        _db.Hazirla();
        DemoVeri.GerekirseOlustur(_db, yollar, _zaman, NullLogger.Instance);
        _menu = new MenuDeposu(_db);
        _depo = new EntegrasyonDeposu(_db, _zaman);
        _siparis = new SiparisServisi(_db, _zaman);
        var satir = File.ReadAllLines(yollar.DemoBaglantilariDosyasi).First(s => s.TrimStart().StartsWith("Masa 1 "));
        (_isletme, _masa) = _menu.MasaBul(DemoVeri.Slug, satir[(satir.LastIndexOf('/') + 1)..])!.Value;
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_klasor, true); } catch { }
    }

    private static object? Sql(Microsoft.Data.Sqlite.SqliteConnection b, string sql, params (string, object?)[] p)
    {
        using var k = b.CreateCommand();
        k.CommandText = sql;
        foreach (var (ad, d) in p) k.Parameters.AddWithValue(ad, d ?? DBNull.Value);
        return k.ExecuteScalar();
    }

    private EntegrasyonUrun? Kodlu(string kod) => _depo.UrunBul(_isletme.Id, kod);

    [Fact]
    public void Anahtar_olusturulur_dogrulanir_silinir_ve_sinirlidir()
    {
        Assert.Null(_depo.AnahtarOlustur(_isletme.Id, "", out var anahtar));
        Assert.StartsWith("qrm_", anahtar);
        Assert.Equal(_isletme.Id, _depo.Dogrula(anahtar));
        Assert.Null(_depo.Dogrula(anahtar + "x"));
        Assert.Null(_depo.Dogrula("qrm_yanlis"));
        Assert.Null(_depo.Dogrula(null));
        var kayit = Assert.Single(_depo.Anahtarlar(_isletme.Id));
        Assert.Equal("ÇevikPos", kayit.Ad);
        Assert.Equal(anahtar[..8], kayit.Onek);
        Assert.NotNull(kayit.SonKullanim);
        // Veritabanında anahtarın kendisi yok
        using (var b = _db.Ac())
            Assert.Equal(0L, (long)Sql(b, "SELECT COUNT(*) FROM ApiAnahtari WHERE Ozet = $a OR Onek = $a", ("$a", anahtar))!);

        for (var n = 1; n < EntegrasyonDeposu.AzamiAnahtar; n++) Assert.Null(_depo.AnahtarOlustur(_isletme.Id, $"Kasa {n}", out _));
        Assert.NotNull(_depo.AnahtarOlustur(_isletme.Id, "Fazla", out _));

        Assert.False(_depo.AnahtarSil(_isletme.Id + 999, kayit.Id)); // başka işletme silemez
        Assert.True(_depo.AnahtarSil(_isletme.Id, kayit.Id));
        Assert.Null(_depo.Dogrula(anahtar));
    }

    [Fact]
    public void Senkron_mevcut_menuyu_adla_baglar_ekler_gunceller_ve_bilgileri_korur()
    {
        var menu = _depo.Menu(_isletme.Id);
        var kat = menu.First(c => c.Urunler.Count >= 2);
        var eski = kat.Urunler[0];
        using (var b = _db.Ac()) Sql(b, "UPDATE Urun SET Gorsel = 'foto.jpg', Alerjen = 'gluten' WHERE Id = $u", ("$u", eski.Id));

        var hatalar = _depo.Senkron(_isletme.Id, new(
            [new("K-1", kat.Ad), new("K-YENI", "Kasadan Gelen")],
            [
                new("P-1", "K-1", eski.Ad, 199.90m),
                new("P-2", "K-YENI", "Kasa Tostu", 85m, "Kaşarlı", Secenekler: [new("Yarım", 50m), new("Tam", 85m)]),
            ]), out var s);
        Assert.Empty(hatalar);
        Assert.Equal((1, 1, 0, 1), (s.Eklenen, s.Guncellenen, s.Gizlenen, s.YeniKategori));

        var p1 = Kodlu("P-1")!;
        Assert.Equal(eski.Id, p1.Id);                      // yeni ürün açılmadı, mevcut olana bağlandı
        Assert.Equal(19990, p1.Fiyat);
        Assert.Equal(eski.Aciklama, p1.Aciklama);           // gönderilmeyen açıklama korunur
        Assert.Equal(eski.Gorunur, p1.Gorunur);
        using (var b = _db.Ac())
            Assert.Equal("foto.jpg|gluten", (string)Sql(b, "SELECT Gorsel || '|' || Alerjen FROM Urun WHERE Id = $u", ("$u", eski.Id))!);
        var p2 = Kodlu("P-2")!;
        Assert.Equal(["Yarım", "Tam"], p2.Secenekler.Select(x => x.Ad));
        Assert.Equal(5000, p2.Secenekler[0].Fiyat);
        Assert.Equal("K-1", _depo.Menu(_isletme.Id).First(c => c.Id == kat.Id).Kod);

        // Tekrar gönderim: kodla eşler, çoğaltmaz; ad değişikliği ve kategori taşıma
        Assert.Empty(_depo.Senkron(_isletme.Id, new(null, [new("P-1", "K-YENI", "Yeni Ad", 210m)]), out s));
        Assert.Equal((0, 1), (s.Eklenen, s.Guncellenen));
        Assert.Equal("Yeni Ad", Kodlu("P-1")!.Ad);
        Assert.Equal(Kodlu("P-2")!.KategoriId, Kodlu("P-1")!.KategoriId);
    }

    [Fact]
    public void Senkron_hatada_hicbir_sey_yazmaz_ve_eksikleri_gizleyebilir()
    {
        var onceki = _depo.Menu(_isletme.Id).SelectMany(c => c.Urunler).Count();
        var hatalar = _depo.Senkron(_isletme.Id, new([new("K", "Kat")],
        [
            new("A", "K", "İyi ürün", 10m),
            new("A", "K", "Aynı kod", 10m),
            new("B", "YOK", "Kategorisiz", 10m),
            new("C", "K", "", -5m),
        ]), out _);
        Assert.True(hatalar.Count >= 4, string.Join(" | ", hatalar));
        Assert.Contains(hatalar, h => h.Contains("iki kez"));
        Assert.Contains(hatalar, h => h.Contains("\"YOK\""));
        Assert.Contains(hatalar, h => h.Contains("fiyat"));
        Assert.Null(Kodlu("A"));
        Assert.Equal(onceki, _depo.Menu(_isletme.Id).SelectMany(c => c.Urunler).Count());

        Assert.Empty(_depo.Senkron(_isletme.Id, new([new("K", "Kasa")], [new("A", "K", "Tek Ürün", 10m)], EksikleriGizle: true), out var s));
        Assert.True(s.Gizlenen > 0);
        var gorunen = _depo.Menu(_isletme.Id).SelectMany(c => c.Urunler).Where(u => u.Gorunur).ToList();
        Assert.Equal("A", Assert.Single(gorunen).Kod);
        Assert.Equal(onceki + 1, _depo.Menu(_isletme.Id).SelectMany(c => c.Urunler).Count()); // hiçbir ürün silinmedi
    }

    [Fact]
    public void Stok_ve_tek_urun_guncelleme_siparisi_etkiler()
    {
        var hedef = _menu.Menu(_isletme.Id).SelectMany(k => k.Urunler).First(x => Secenekler.Coz(x.Secenek).Count == 0 && KategoriSaati.Serviste(
            _menu.Menu(_isletme.Id).First(k => k.Urunler.Contains(x)).Saat, Saat.YerelSaat(_zaman)));
        using (var b = _db.Ac()) Sql(b, "UPDATE Urun SET DisKod = 'S-1' WHERE Id = $u", ("$u", hedef.Id));

        var (n, yok) = _depo.Stok(_isletme.Id, [new("S-1", true), new("YOK-9", true)]);
        Assert.Equal(1, n);
        Assert.Equal(["YOK-9"], yok);
        Assert.True(Kodlu("S-1")!.Tukendi);
        Assert.IsType<SiparisSonucu.Gecersiz>(_siparis.Olustur(_isletme, _masa, [new(hedef.Id, null, 1)], null));

        Assert.Null(_depo.UrunGuncelle(_isletme.Id, "S-1", new(55.5m, null, false)));
        Assert.Equal((5550L, false), (Kodlu("S-1")!.Fiyat, Kodlu("S-1")!.Tukendi));
        var o = Assert.IsType<SiparisSonucu.Olusturuldu>(_siparis.Olustur(_isletme, _masa, [new(hedef.Id, null, 2)], "Acısız"));
        Assert.Equal(11100, o.Siparis.Toplam);

        Assert.NotNull(_depo.UrunGuncelle(_isletme.Id, "S-1", new(-1m, null, null)));
        Assert.NotNull(_depo.UrunGuncelle(_isletme.Id, "YOK", new(10m, null, null)));
        Assert.NotNull(_depo.UrunGuncelle(_isletme.Id + 999, "S-1", new(10m, null, null))); // başka işletme
    }

    [Fact]
    public void Kasa_siparisleri_sirayla_okur_durumu_gunceller_ve_cagrilari_kapatir()
    {
        var hedef = _menu.Menu(_isletme.Id).SelectMany(k => k.Urunler).First(x => Secenekler.Coz(x.Secenek).Count == 0 && KategoriSaati.Serviste(
            _menu.Menu(_isletme.Id).First(k => k.Urunler.Contains(x)).Saat, Saat.YerelSaat(_zaman)));
        using (var b = _db.Ac()) Sql(b, "UPDATE Urun SET DisKod = 'S-7' WHERE Id = $u", ("$u", hedef.Id));
        var o = Assert.IsType<SiparisSonucu.Olusturuldu>(_siparis.Olustur(_isletme, _masa, [new(hedef.Id, null, 3)], "Not"));

        var s = Assert.Single(_depo.Siparisler(_isletme.Id, 0, null, 50));
        Assert.Equal((o.Siparis.Id, _masa.Ad, "yeni", "Not"), (s.Id, s.Masa, s.Durum, s.Not));
        var k = Assert.Single(s.Kalemler);
        Assert.Equal(("S-7", 3, hedef.Id), (k.UrunKod, k.Adet, k.UrunId!.Value));
        Assert.Empty(_depo.Siparisler(_isletme.Id, s.Id, null, 50));            // imleçten sonrası boş
        Assert.Empty(_depo.Siparisler(_isletme.Id + 999, 0, null, 50));         // başka işletme göremez

        var once = s.Guncelleme;
        _zaman.Advance(TimeSpan.FromSeconds(5));
        var (h, g) = _depo.SiparisDurumu_(_isletme.Id, s.Id, "hazir");
        Assert.Null(h);
        Assert.Equal("hazir", g!.Durum);
        Assert.Equal("hazir", _siparis.Durum(s.Id, _masa.Id)!.Durum);          // garson ekranı ve misafir aynı kaydı görür
        Assert.Single(_depo.Siparisler(_isletme.Id, 0, once, 50));               // "değişenler" sorgusu
        Assert.Null(_depo.SiparisDurumu_(_isletme.Id, s.Id, "hazir").Hata);      // tekrar aynı durum: sorun değil
        Assert.NotNull(_depo.SiparisDurumu_(_isletme.Id, s.Id, "yeni").Hata);    // geri alınamaz
        Assert.Null(_depo.SiparisDurumu_(_isletme.Id, s.Id, "teslim").Hata);
        Assert.Equal("Bu sipariş zaten kapanmış.", _depo.SiparisDurumu_(_isletme.Id, s.Id, "iptal").Hata);
        Assert.Equal("Sipariş bulunamadı.", _depo.SiparisDurumu_(_isletme.Id + 999, s.Id, "iptal").Hata);

        var cagrilar = new CagriServisi(_db, _zaman);
        var c = Assert.IsType<CagriSonucu.Olusturuldu>(cagrilar.Olustur(_isletme, _masa, CagriTuru.Hesap)).Cagri;
        var okunan = Assert.Single(_depo.Cagrilar(_isletme.Id, 0, 50));
        Assert.Equal((c.Id, "hesap", "bekliyor"), (okunan.Id, okunan.Tur, okunan.Durum));
        Assert.Equal("tamam", _depo.CagriKapat(_isletme.Id, c.Id)!.Durum);
        Assert.Equal("tamam", _depo.CagriKapat(_isletme.Id, c.Id)!.Durum);
        Assert.Null(_depo.CagriKapat(_isletme.Id + 999, c.Id));
        Assert.Empty(_depo.Cagrilar(_isletme.Id, c.Id, 50));
    }

    [Fact]
    public void Webhook_adresi_ve_imza_guvenli()
    {
        Assert.NotNull(_depo.WebhookKaydet(_isletme.Id, "ftp://kasa.com/x"));
        Assert.NotNull(_depo.WebhookKaydet(_isletme.Id, "http://localhost:5000/x"));
        Assert.NotNull(_depo.WebhookKaydet(_isletme.Id, "http://192.168.1.20/x"));
        Assert.NotNull(_depo.WebhookKaydet(_isletme.Id, "https://kullanici:sifre@kasa.com/x"));
        Assert.Null(_depo.WebhookKaydet(_isletme.Id, "https://kasa.ornek.com/qrmenu"));
        var (adres, gizli) = _depo.Webhook(_isletme.Id);
        Assert.Equal("https://kasa.ornek.com/qrmenu", adres);
        Assert.StartsWith("whsec_", gizli);
        Assert.Null(_depo.WebhookKaydet(_isletme.Id, "https://kasa.ornek.com/yeni"));
        Assert.Equal(gizli, _depo.Webhook(_isletme.Id).Gizli);                  // adres değişince imza anahtarı korunur
        _depo.WebhookGizliYenile(_isletme.Id);
        Assert.NotEqual(gizli, _depo.Webhook(_isletme.Id).Gizli);
        Assert.Null(_depo.WebhookKaydet(_isletme.Id, " "));
        Assert.Equal(("", ""), _depo.Webhook(_isletme.Id));

        foreach (var yerel in new[] { "127.0.0.1", "10.0.0.5", "172.16.3.4", "192.168.0.1", "169.254.169.254", "100.64.0.1", "0.0.0.0", "::1", "fe80::1", "fd00::1", "::ffff:192.168.1.1" })
            Assert.False(WebhookGonderici.IzinliMi(IPAddress.Parse(yerel)), yerel);
        foreach (var dis in new[] { "8.8.8.8", "185.12.1.1", "2606:4700::1111" })
            Assert.True(WebhookGonderici.IzinliMi(IPAddress.Parse(dis)), dis);

        // Bilinen HMAC-SHA256 örneği (RFC 4231 değil; sabit girdiyle kararlı çıktı)
        Assert.Equal(WebhookGonderici.Imza("gizli", "{\"a\":1}"), WebhookGonderici.Imza("gizli", "{\"a\":1}"));
        Assert.NotEqual(WebhookGonderici.Imza("gizli", "{\"a\":1}"), WebhookGonderici.Imza("gizli2", "{\"a\":1}"));
        Assert.Matches("^sha256=[0-9a-f]{64}$", WebhookGonderici.Imza("gizli", "x"));
    }

    private sealed class SahteSunucu(Func<int> kod) : HttpMessageHandler
    {
        public readonly List<(string Adres, string Olay, string Imza, string Govde)> Gelen = [];
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken iptal)
        {
            var govde = await r.Content!.ReadAsStringAsync(iptal);
            lock (Gelen) Gelen.Add((r.RequestUri!.ToString(), r.Headers.GetValues("X-QrMenu-Olay").Single(), r.Headers.GetValues("X-QrMenu-Imza").Single(), govde));
            return new HttpResponseMessage((HttpStatusCode)kod());
        }
    }

    private static async Task Bekle(Func<bool> kosul)
    {
        for (var n = 0; n < 100 && !kosul(); n++) await Task.Delay(50);
        Assert.True(kosul());
    }

    [Fact]
    public async Task Webhook_yeni_siparisi_imzali_gonderir_basarisizsa_tekrar_dener()
    {
        var hedef = _menu.Menu(_isletme.Id).SelectMany(k => k.Urunler).First(x => Secenekler.Coz(x.Secenek).Count == 0 && KategoriSaati.Serviste(
            _menu.Menu(_isletme.Id).First(k => k.Urunler.Contains(x)).Saat, Saat.YerelSaat(_zaman)));
        using (var b = _db.Ac()) Sql(b, "UPDATE Urun SET DisKod = 'W-1' WHERE Id = $u", ("$u", hedef.Id));
        var cevap = 500;
        var sunucu = new SahteSunucu(() => cevap);
        using var g = new WebhookGonderici(_depo, NullLogger<WebhookGonderici>.Instance, sunucu) { Bekleme = [TimeSpan.Zero, TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(100)] };
        await g.StartAsync(CancellationToken.None);

        // Adres yokken hiçbir şey gönderilmez
        var o1 = Assert.IsType<SiparisSonucu.Olusturuldu>(_siparis.Olustur(_isletme, _masa, [new(hedef.Id, null, 1)], null));
        g.SiparisYeni(_isletme.Id, o1.Siparis.Id);
        await Task.Delay(200);
        Assert.Empty(sunucu.Gelen);

        Assert.Null(_depo.WebhookKaydet(_isletme.Id, "https://kasa.ornek.com/qr"));
        var gizli = _depo.Webhook(_isletme.Id).Gizli;
        _zaman.Advance(TimeSpan.FromMinutes(1)); // masa sipariş beklemesi
        var o2 = Assert.IsType<SiparisSonucu.Olusturuldu>(_siparis.Olustur(_isletme, _masa, [new(hedef.Id, null, 2)], "Not"));
        g.SiparisYeni(_isletme.Id, o2.Siparis.Id);
        await Bekle(() => sunucu.Gelen.Count == 3);                    // 500 → 3 deneme
        Assert.False(g.Son(_isletme.Id)!.Basarili);

        cevap = 200;
        var c = Assert.IsType<CagriSonucu.Olusturuldu>(new CagriServisi(_db, _zaman).Olustur(_isletme, _masa, CagriTuru.Garson)).Cagri;
        g.CagriYeni(_isletme.Id, c.Id);
        await Bekle(() => sunucu.Gelen.Count == 4);
        Assert.True(g.Son(_isletme.Id)!.Basarili);

        var (adres, olay, imza, govde) = sunucu.Gelen[0];
        Assert.Equal("https://kasa.ornek.com/qr", adres);
        Assert.Equal("siparis.yeni", olay);
        Assert.Equal(WebhookGonderici.Imza(gizli, govde), imza);       // kasa imzayı doğrulayabilir
        using var j = System.Text.Json.JsonDocument.Parse(govde);
        Assert.Equal(o2.Siparis.Id, j.RootElement.GetProperty("veri").GetProperty("id").GetInt64());
        Assert.Equal("W-1", j.RootElement.GetProperty("veri").GetProperty("kalemler")[0].GetProperty("urunKod").GetString());
        Assert.Equal("cagri.yeni", sunucu.Gelen[3].Olay);
        Assert.Contains("\"tur\":\"garson\"", sunucu.Gelen[3].Govde);

        var deneme = await g.Dene(_isletme.Id, CancellationToken.None);
        Assert.True(deneme.Basarili);
        Assert.Equal("deneme", sunucu.Gelen[^1].Olay);
        await g.StopAsync(CancellationToken.None);
    }

    [Theory]
    [InlineData("10", 1000L)]
    [InlineData("10.005", 1001L)]
    [InlineData("0", 0L)]
    [InlineData("-1", -1L)]
    [InlineData("1000000.01", -1L)]
    public void Fiyat_tl_den_kurusa_yuvarlanir(string tl, long kurus) =>
        Assert.Equal(kurus, EntegrasyonDeposu.Kurus(decimal.Parse(tl, System.Globalization.CultureInfo.InvariantCulture)));
}
