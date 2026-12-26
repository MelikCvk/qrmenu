using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

/// <summary>V21: kalori, "yanında iyi gider" önerileri, saate göre kategori, hazır menüler, fotoğraftan aktarma.</summary>
public sealed class MenuGelistirmeTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "qrmenu-test-" + Guid.NewGuid().ToString("N"));
    private readonly FakeTimeProvider _zaman = new(new DateTimeOffset(2026, 12, 19, 9, 0, 0, TimeSpan.Zero));
    private readonly Veritabani _db;
    private readonly MenuDeposu _menu;
    private readonly PanelDeposu _panel;
    private readonly Isletme _isletme;
    private readonly VeriYollari _yollar;

    public MenuGelistirmeTestleri()
    {
        _yollar = new VeriYollari(_klasor);
        _db = new Veritabani(_yollar);
        _db.Hazirla();
        DemoVeri.GerekirseOlustur(_db, _yollar, _zaman, NullLogger.Instance);
        _menu = new MenuDeposu(_db);
        _panel = new PanelDeposu(_db);
        _isletme = _menu.IsletmeBul(DemoVeri.Slug)!;
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_klasor, true); } catch { }
    }

    private long IlkUrun(int sira = 0) => _panel.Menu(_isletme.Id).SelectMany(k => k.Urunler).ElementAt(sira).Id;

    [Fact]
    public void Sema_surumu_21_ve_yeni_sutunlar_varsayilanla_gelir()
    {
        using var b = _db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = "PRAGMA user_version;";
        Assert.True(Convert.ToInt32(k.ExecuteScalar()) >= 21);
        var u = _menu.Menu(_isletme.Id).SelectMany(k => k.Urunler).First();
        Assert.Null(u.Kalori);
        Assert.Equal("", u.Oneri);
        Assert.All(_menu.Menu(_isletme.Id), k => Assert.Equal("", k.Saat));
    }

    [Fact]
    public void Kalori_ve_oneriler_kaydedilir_menude_okunur()
    {
        var a = IlkUrun(0); var b2 = IlkUrun(1); var c = IlkUrun(2);
        Assert.Null(_panel.UrunEkKaydet(_isletme.Id, a, 450, [b2, c, a, 999999]));
        var ek = _panel.UrunEk(_isletme.Id, a);
        Assert.Equal(450, ek.Kalori);
        Assert.Equal([b2, c], ek.Oneriler); // kendisi ve başka işletmenin / olmayan ürünü atlanır
        var mu = _menu.Menu(_isletme.Id).SelectMany(k => k.Urunler).Single(u => u.Id == a);
        Assert.Equal(450, mu.Kalori);
        Assert.Equal($"{b2},{c}", mu.Oneri);
    }

    [Fact]
    public void Kalori_siniri_ve_en_fazla_uc_oneri()
    {
        var a = IlkUrun(0);
        Assert.NotNull(_panel.UrunEkKaydet(_isletme.Id, a, -1, []));
        Assert.NotNull(_panel.UrunEkKaydet(_isletme.Id, a, PanelDeposu.AzamiKalori + 1, []));
        var digerleri = _panel.Menu(_isletme.Id).SelectMany(k => k.Urunler).Select(u => u.Id).Where(i => i != a).Take(5).ToList();
        Assert.Null(_panel.UrunEkKaydet(_isletme.Id, a, null, digerleri));
        Assert.Equal(3, _panel.UrunEk(_isletme.Id, a).Oneriler.Count);
        Assert.Null(_panel.UrunEk(_isletme.Id, a).Kalori);
    }

    [Fact]
    public void Baska_isletmenin_urunune_ek_bilgi_yazilamaz()
    {
        Assert.Equal("Ürün bulunamadı.", _panel.UrunEkKaydet(_isletme.Id + 999, IlkUrun(0), 100, []));
    }

    [Fact]
    public void Oneri_kaydi_bozuksa_guvenle_cozulur()
    {
        Assert.Equal([1L, 2L, 3L], PanelDeposu.OneriCoz("1, 2,x,2,-5,3,4"));
        Assert.Empty(PanelDeposu.OneriCoz(null));
    }

    [Theory]
    [InlineData("08:00-12:00", 9, 0, true)]
    [InlineData("08:00-12:00", 12, 0, false)]
    [InlineData("08:00-12:00", 7, 59, false)]
    [InlineData("22:00-03:00", 23, 30, true)]
    [InlineData("22:00-03:00", 2, 0, true)]
    [InlineData("22:00-03:00", 12, 0, false)]
    [InlineData("", 3, 0, true)]
    [InlineData("bozuk", 3, 0, true)]
    public void Kategori_servis_saati(string kayit, int saat, int dakika, bool beklenen) =>
        Assert.Equal(beklenen, KategoriSaati.Serviste(kayit, new TimeOnly(saat, dakika)));

    [Fact]
    public void Kategori_saati_kaydedilir_ve_dogrulanir()
    {
        var k = _panel.Menu(_isletme.Id)[0].Id;
        Assert.Null(_panel.KategoriSaatiKaydet(_isletme.Id, k, "08:00", "12:00"));
        Assert.Equal("08:00-12:00", _menu.Menu(_isletme.Id).Single(x => x.Id == k).Saat);
        Assert.Equal("08:00–12:00", KategoriSaati.Yazi("08:00-12:00"));
        Assert.NotNull(_panel.KategoriSaatiKaydet(_isletme.Id, k, "8", "12:00"));
        Assert.NotNull(_panel.KategoriSaatiKaydet(_isletme.Id, k, "08:00", ""));
        Assert.NotNull(_panel.KategoriSaatiKaydet(_isletme.Id, k, "10:00", "10:00"));
        Assert.Null(_panel.KategoriSaatiKaydet(_isletme.Id, k, "", ""));
        Assert.Equal("", _menu.Menu(_isletme.Id).Single(x => x.Id == k).Saat);
        Assert.Equal("Kategori bulunamadı.", _panel.KategoriSaatiKaydet(_isletme.Id + 999, k, "08:00", "12:00"));
    }

    [Fact]
    public void Demo_kopyasinda_oneriler_ve_saatler_yeni_urunlere_esler()
    {
        var a = IlkUrun(0); var b2 = IlkUrun(1);
        _panel.UrunEkKaydet(_isletme.Id, a, 300, [b2]);
        var kat = _panel.Menu(_isletme.Id)[0].Id;
        _panel.KategoriSaatiKaydet(_isletme.Id, kat, "08:00", "12:00");
        var demo = new DemoPanel(_db, _zaman, NullLogger<DemoPanel>.Instance);
        var kopya = demo.Olustur(DemoVeri.Slug);
        Assert.NotNull(kopya);
        var menu = _menu.Menu(kopya!.Value.Kullanici.IsletmeId);
        var ilk = menu.SelectMany(k => k.Urunler).First(u => u.Kalori == 300);
        var oneri = PanelDeposu.OneriCoz(ilk.Oneri).Single();
        Assert.NotEqual(b2, oneri);
        Assert.Contains(menu.SelectMany(k => k.Urunler), u => u.Id == oneri);
        Assert.Equal("08:00-12:00", menu[0].Saat);
    }

    [Fact]
    public void Hazir_menulerin_hepsi_hatasiz_cozulur()
    {
        Assert.True(HazirMenuler.Liste.Count >= 6);
        foreach (var h in HazirMenuler.Liste)
        {
            var (urunler, hatalar) = TopluMenu.Coz(h.Liste);
            Assert.True(hatalar.Count == 0, $"{h.Kod}: {string.Join(" / ", hatalar)}");
            Assert.True(urunler.Count >= 15, h.Kod);
            Assert.All(urunler, u => Assert.True(u.Fiyat > 0, $"{h.Kod}: {u.Ad}"));
        }
        Assert.Equal(HazirMenuler.Liste.Count, HazirMenuler.Liste.Select(h => h.Kod).Distinct().Count());
    }

    [Fact]
    public void Hazir_menu_bos_isletmeye_eklenebilir()
    {
        var yeni = _panel.TopluEkle(_isletme.Id, HazirMenuler.Bul("kebap")!.Liste);
        Assert.Empty(yeni.Hatalar);
        Assert.True(yeni.Eklenen > 20);
        var adana = _menu.Menu(_isletme.Id).SelectMany(k => k.Urunler).Single(u => u.Ad == "Adana Kebap");
        Assert.Equal(2, Secenekler.Coz(adana.Secenek).Count);
    }

    [Fact]
    public void Yapay_zeka_ciktisi_toplu_ekle_bicimine_cevrilir()
    {
        const string json = """
            {"kategoriler":[
              {"ad":"# Çorbalar:","urunler":[
                {"ad":"Mercimek","fiyat":120,"aciklama":"","secenekler":[]},
                {"ad":"Ezo | gelin","fiyat":125.5,"aciklama":"Acılı\nnane","secenekler":[]}]},
              {"ad":"İçecekler","urunler":[
                {"ad":"Efes 50","fiyat":null,"aciklama":"","secenekler":[{"ad":"33 cl","fiyat":160},{"ad":"50 cl","fiyat":210}]},
                {"ad":"Kola 330","fiyat":null,"aciklama":"","secenekler":[]},
                {"ad":"Su","fiyat":20,"aciklama":"Şişe 500","secenekler":[]}]},
              {"ad":"Boş","urunler":[]}
            ]}
            """;
        var metin = MenuOkuyucu.TopluMetni(json);
        Assert.DoesNotContain("# Boş", metin);
        var (urunler, hatalar) = TopluMenu.Coz(metin);
        // Fiyatsız ürün eksik kalır: kullanıcı düzeltsin diye hata verir, adındaki sayı fiyat sanılmaz
        Assert.Single(hatalar);
        Assert.Contains("Kola 330", hatalar[0]);
        Assert.Equal("Çorbalar", urunler[0].Kategori);
        Assert.Equal(12000, urunler[0].Fiyat);
        Assert.Equal("Ezo / gelin", urunler[1].Ad);
        Assert.Equal(12550, urunler[1].Fiyat);
        Assert.Equal("Acılı nane", urunler[1].Aciklama);
        var efes = urunler.Single(u => u.Ad == "Efes 50");
        Assert.Equal(["33 cl", "50 cl"], efes.Secenekler.Select(s => s.Ad));
        Assert.Equal(16000, efes.Fiyat);
        var su = urunler.Single(u => u.Ad == "Su");
        Assert.Equal(2000, su.Fiyat);
        Assert.Equal("(Şişe 500)", su.Aciklama);
    }

    [Theory]
    [InlineData(new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D }, "application/pdf")]
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }, "image/jpeg")]
    [InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, "image/png")]
    [InlineData(new byte[] { 0x52, 0x49, 0x46, 0x46, 0, 0, 0, 0, 0x57, 0x45, 0x42, 0x50 }, "image/webp")]
    [InlineData(new byte[] { 0x3C, 0x68, 0x74, 0x6D, 0x6C }, null)]
    public void Dosya_turu_icerikten_taninir(byte[] bas, string? beklenen) => Assert.Equal(beklenen, MenuOkuyucu.Tur(bas));

    [Fact]
    public void Yeni_menu_metinleri_butun_dillerde_var()
    {
        foreach (var anahtar in new[] { "Şu an servis dışı", "Yanında iyi gider" })
        {
            Assert.NotEqual(anahtar, Ceviri.M("en", anahtar));
            foreach (var dil in MenuDili.Liste.Select(d => d.Kod))
                Assert.NotEqual(anahtar, Ceviri.M(dil, anahtar));
        }
    }

    // ---------- Fotoğraftan aktarma: gerçek SDK, yerel sahte sunucu ----------

    private static (HttpListener Sunucu, string Adres) SahteSunucu(Func<string, (int, string)> yanit)
    {
        var l = new TcpListener(IPAddress.Loopback, 0); l.Start();
        var port = ((IPEndPoint)l.LocalEndpoint).Port; l.Stop();
        var adres = $"http://127.0.0.1:{port}";
        var s = new HttpListener();
        s.Prefixes.Add(adres + "/");
        s.Start();
        _ = Task.Run(async () =>
        {
            while (s.IsListening)
            {
                HttpListenerContext c;
                try { c = await s.GetContextAsync(); } catch { return; }
                string govde;
                using (var r = new StreamReader(c.Request.InputStream)) govde = await r.ReadToEndAsync();
                var (durum, metin) = yanit(govde);
                c.Response.StatusCode = durum;
                c.Response.ContentType = "application/json";
                var b = Encoding.UTF8.GetBytes(metin);
                await c.Response.OutputStream.WriteAsync(b);
                c.Response.Close();
            }
        });
        return (s, adres);
    }

    private static string Mesaj(string metin, string durdurma = "end_turn") => JsonSerializer.Serialize(new
    {
        id = "msg_test", type = "message", role = "assistant", model = "claude-opus-5-5",
        content = new object[] { new { type = "text", text = metin } },
        stop_reason = durdurma, stop_sequence = (string?)null,
        usage = new { input_tokens = 10, output_tokens = 10 },
    });

    [Fact]
    public async Task Fotograftan_aktarma_istegi_dogru_gider_ve_liste_doner()
    {
        string? gelen = null;
        var (s, adres) = SahteSunucu(g =>
        {
            gelen = g;
            return (200, Mesaj("""{"kategoriler":[{"ad":"Tatlılar","urunler":[{"ad":"Sütlaç","fiyat":140,"aciklama":"","secenekler":[]}]}]}"""));
        });
        using var _ = s;
        var ayar = new YapayZekaAyari(_yollar, new EphemeralDataProtectionProvider());
        Assert.Null(ayar.Kaydet("sk-ant-api03-test-0123456789abcdef"));
        var okuyucu = new MenuOkuyucu(ayar, NullLogger<MenuOkuyucu>.Instance) { Adres = adres };
        var liste = await okuyucu.Oku([([0xFF, 0xD8, 0xFF, 0xE0, 1, 2], "image/jpeg"), ([0x25, 0x50, 0x44, 0x46], "application/pdf")], default);
        Assert.Equal("# Tatlılar\nSütlaç | 140", liste);
        using var j = JsonDocument.Parse(gelen!);
        var icerik = j.RootElement.GetProperty("messages")[0].GetProperty("content");
        Assert.Equal("image", icerik[0].GetProperty("type").GetString());
        Assert.Equal("image/jpeg", icerik[0].GetProperty("source").GetProperty("media_type").GetString());
        Assert.Equal("document", icerik[1].GetProperty("type").GetString());
        Assert.Equal("application/pdf", icerik[1].GetProperty("source").GetProperty("media_type").GetString());
        Assert.Equal("json_schema", j.RootElement.GetProperty("output_config").GetProperty("format").GetProperty("type").GetString());
    }

    [Fact]
    public async Task Fotograftan_aktarma_hatalari_anlasilir()
    {
        var durum = 401; var metin = """{"type":"error","error":{"type":"authentication_error","message":"x"}}""";
        var (s, adres) = SahteSunucu(_ => (durum, metin));
        using var _ = s;
        var ayar = new YapayZekaAyari(_yollar, new EphemeralDataProtectionProvider());
        var okuyucu = new MenuOkuyucu(ayar, NullLogger<MenuOkuyucu>.Instance) { Adres = adres };
        byte[] jpg = [0xFF, 0xD8, 0xFF];
        Assert.Contains("açılmadı", (await Assert.ThrowsAsync<AktarmaHatasi>(() => okuyucu.Oku([(jpg, "image/jpeg")], default))).Message);
        Assert.Null(ayar.Kaydet("sk-ant-api03-test-0123456789abcdef"));
        Assert.Contains("geçersiz", (await Assert.ThrowsAsync<AktarmaHatasi>(() => okuyucu.Oku([(jpg, "image/jpeg")], default))).Message);
        (durum, metin) = (200, Mesaj("""{"kategoriler":[]}"""));
        Assert.Contains("bulunamadı", (await Assert.ThrowsAsync<AktarmaHatasi>(() => okuyucu.Oku([(jpg, "image/jpeg")], default))).Message);
        (durum, metin) = (200, Mesaj("json değil"));
        Assert.Contains("okunamadı", (await Assert.ThrowsAsync<AktarmaHatasi>(() => okuyucu.Oku([(jpg, "image/jpeg")], default))).Message);
        Assert.Contains("seçin", (await Assert.ThrowsAsync<AktarmaHatasi>(() => okuyucu.Oku([], default))).Message);
    }
}
