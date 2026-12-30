using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

/// <summary>Pro panel: "bugün tükendi" (menü, sipariş, ertesi gün) ve toplu fiyat.</summary>
public sealed class ProPanelTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "qrmenu-test-" + Guid.NewGuid().ToString("N"));
    // 2026-12-07 12:00 Türkiye saati
    private readonly FakeTimeProvider _zaman = new(new DateTimeOffset(2026, 12, 7, 9, 0, 0, TimeSpan.Zero));
    private readonly Veritabani _db;
    private readonly MenuDeposu _menu;
    private readonly PanelDeposu _panel;
    private readonly SiparisServisi _siparis;
    private readonly Isletme _isletme;
    private readonly Masa _masa;

    public ProPanelTestleri()
    {
        var yollar = new VeriYollari(_klasor);
        _db = new Veritabani(yollar);
        _db.Hazirla();
        DemoVeri.GerekirseOlustur(_db, yollar, _zaman, NullLogger.Instance);
        _menu = new MenuDeposu(_db);
        _panel = new PanelDeposu(_db);
        _siparis = new SiparisServisi(_db, _zaman);
        var satir = File.ReadAllLines(yollar.DemoBaglantilariDosyasi).First(s => s.TrimStart().StartsWith("Masa 1 "));
        (_isletme, _masa) = _menu.MasaBul(DemoVeri.Slug, satir[(satir.LastIndexOf('/') + 1)..])!.Value;
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_klasor, true); } catch { }
    }

    private MenuUrun Urun(string ad) => _menu.Menu(_isletme.Id).SelectMany(k => k.Urunler).First(u => u.Ad == ad);

    [Fact]
    public void Bugun_tukendi_siparisi_engeller_ertesi_gun_kendiliginden_kalkar()
    {
        Assert.Equal("2026-12-07", Saat.Bugun(_zaman));
        var u = _menu.Menu(_isletme.Id).SelectMany(k => k.Urunler).First(x => Secenekler.Coz(x.Secenek).Count == 0 && KategoriSaati.Serviste(
            _menu.Menu(_isletme.Id).First(k => k.Urunler.Contains(x)).Saat, Saat.YerelSaat(_zaman)));

        Assert.True(_panel.UrunTukendi(_isletme.Id, u.Id, Saat.Bugun(_zaman)));
        Assert.Equal("2026-12-07", Urun(u.Ad).TukendiGun);
        var red = Assert.IsType<SiparisSonucu.Gecersiz>(_siparis.Olustur(_isletme, _masa, [new(u.Id, null, 1)], null));
        Assert.Contains("tükendi", red.Mesaj);

        // Ertesi gün: işaret kalır ama artık bugünü göstermez, sipariş verilebilir
        _zaman.Advance(TimeSpan.FromDays(1));
        Assert.NotEqual(Urun(u.Ad).TukendiGun, Saat.Bugun(_zaman));
        Assert.IsType<SiparisSonucu.Olusturuldu>(_siparis.Olustur(_isletme, _masa, [new(u.Id, null, 1)], null));

        // Aynı gün iki kez basmak geri alır; başka işletmenin ürününe dokunulmaz
        Assert.True(_panel.UrunTukendi(_isletme.Id, u.Id, Saat.Bugun(_zaman)));
        Assert.True(_panel.UrunTukendi(_isletme.Id, u.Id, Saat.Bugun(_zaman)));
        Assert.Equal("", Urun(u.Ad).TukendiGun);
        Assert.False(_panel.UrunTukendi(_isletme.Id + 999, u.Id, Saat.Bugun(_zaman)));
    }

    [Fact]
    public void Toplu_fiyat_yuzde_tutar_yuvarlama_ve_secenekler()
    {
        // Bir ürünü porsiyonlu yap (₺123 / ₺187)
        var ilkKat = _panel.Menu(_isletme.Id).First(k => k.Urunler.Count > 0);
        using (var b = _db.Ac())
        using (var k = b.CreateCommand())
        {
            k.CommandText = "UPDATE Urun SET Secenek = $s WHERE Id = $u";
            k.Parameters.AddWithValue("$s", Secenekler.Yaz([new("Küçük", 123_00), new("Büyük", 187_00)]));
            k.Parameters.AddWithValue("$u", ilkKat.Urunler[0].Id);
            k.ExecuteNonQuery();
        }
        var once = _panel.Menu(_isletme.Id);
        var kat = once.First(k => k.Id == ilkKat.Id);
        var digerKat = once.First(k => k.Id != kat.Id && k.Urunler.Count > 0);

        // %10 zam, ₺5'e yuvarla, yalnız bir kategori
        Assert.Null(_panel.TopluFiyat(_isletme.Id, kat.Id, 10, 0, 500, out var n));
        Assert.Equal(kat.Urunler.Count(u => u.Fiyat > 0), n);
        foreach (var u in kat.Urunler)
        {
            var yeni = _panel.Urun(_isletme.Id, u.Id)!;
            var beklenen = u.Fiyat <= 0 ? u.Fiyat : (long)Math.Round(u.Fiyat * 1.1m / 500, MidpointRounding.AwayFromZero) * 500;
            Assert.Equal(beklenen, yeni.Fiyat);
            Assert.Equal(0, yeni.Fiyat % 500);
        }
        var secenekli = _panel.Urun(_isletme.Id, kat.Urunler.First(u => Secenekler.Coz(_panel.Urun(_isletme.Id, u.Id)!.Secenek).Count > 0).Id)!;
        Assert.All(Secenekler.Coz(secenekli.Secenek), s => Assert.Equal(0, s.Fiyat % 500));
        // Diğer kategori değişmedi
        Assert.Equal(digerKat.Urunler.Select(u => u.Fiyat), _panel.Menu(_isletme.Id).First(k => k.Id == digerKat.Id).Urunler.Select(u => u.Fiyat));

        // ₺10 indirim tüm menüye, yuvarlamasız; fiyat 0'ın altına inmez
        var tum = _panel.Menu(_isletme.Id).SelectMany(k => k.Urunler).ToList();
        Assert.Null(_panel.TopluFiyat(_isletme.Id, null, 0, -10_00, 0, out _));
        var sonra = _panel.Menu(_isletme.Id).SelectMany(k => k.Urunler).ToDictionary(u => u.Id, u => u.Fiyat);
        Assert.All(tum, u => Assert.Equal(u.Fiyat <= 0 ? u.Fiyat : Math.Max(0, u.Fiyat - 10_00), sonra[u.Id]));

        // Geçersiz girişler
        Assert.NotNull(_panel.TopluFiyat(_isletme.Id, null, 0, 0, 0, out _));
        Assert.NotNull(_panel.TopluFiyat(_isletme.Id, null, 500, 0, 0, out _));
        // Başka işletmenin kategorisi: hiçbir şey değişmez
        Assert.Null(_panel.TopluFiyat(_isletme.Id + 999, kat.Id, 10, 0, 0, out var hic));
        Assert.Equal(0, hic);
    }
}
