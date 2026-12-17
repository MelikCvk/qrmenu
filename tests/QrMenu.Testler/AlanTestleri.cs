using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

public sealed class AlanTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "qrmenu-test-" + Guid.NewGuid().ToString("N"));
    private readonly FakeTimeProvider _zaman = new(new DateTimeOffset(2026, 12, 7, 9, 0, 0, TimeSpan.Zero));
    private readonly AlanAdlari _alanlar;
    private readonly MenuDeposu _menu;
    private readonly DemoPanel _demo;
    private readonly long _a, _b;

    public AlanTestleri()
    {
        var yollar = new VeriYollari(_klasor);
        var db = new Veritabani(yollar);
        db.Hazirla();
        DemoVeri.GerekirseOlustur(db, yollar, _zaman, NullLogger.Instance);
        var hesap = new HesapDeposu(db, yollar, _zaman, NullLogger<HesapDeposu>.Instance);
        _a = hesap.IsletmeEkle("A Kafe", "a-kafe", out _)!.Value.Id;
        _b = hesap.IsletmeEkle("B Kafe", "b-kafe", out _)!.Value.Id;
        var ayar = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["QrMenu:AnaAlan"] = "qrmenu.cevikpos.com" }).Build();
        _alanlar = new AlanAdlari(db, ayar, _zaman);
        _menu = new MenuDeposu(db);
        _demo = new DemoPanel(db, _zaman, NullLogger<DemoPanel>.Instance);
    }

    [Theory]
    [InlineData("menu.ornekkafe.com", "menu.ornekkafe.com")]
    [InlineData("  HTTPS://Menu.OrnekKafe.com/ ", "menu.ornekkafe.com")]
    [InlineData("ornekkafe.com.tr", "ornekkafe.com.tr")]
    [InlineData("ornekkafe", null)]
    [InlineData("menu..com", null)]
    [InlineData("menu.ornekkafe.com/m/abc", null)]
    [InlineData("-menu.ornekkafe.com", null)]
    [InlineData("1.2.3.4", null)]
    [InlineData("www.ornekkafe.com", "ornekkafe.com")]
    [InlineData("https://WWW.ornekkafe.com.tr/", "ornekkafe.com.tr")]
    [InlineData("www.menu.ornekkafe.com", "www.menu.ornekkafe.com")]
    public void Alan_adi_normallestirilir(string girilen, string? beklenen) =>
        Assert.Equal(beklenen, AlanAdlari.Normalle(girilen));

    [Fact]
    public void Turkce_alan_adi_punycode_olur()
    {
        var s = AlanAdlari.Normalle("Menü.Örnekkafe.com");
        Assert.NotNull(s);
        Assert.Matches(@"^xn--[a-z0-9-]+\.xn--[a-z0-9-]+\.com$", s);
    }

    [Fact]
    public void Kayit_cakisma_ve_sistem_adresi_reddedilir()
    {
        Assert.Null(_alanlar.Kaydet(_a, "menu.a.com"));
        Assert.NotNull(_alanlar.Kaydet(_b, "MENU.A.COM"));
        Assert.NotNull(_alanlar.Kaydet(_b, "qrmenu.cevikpos.com"));
        Assert.NotNull(_alanlar.Kaydet(_b, "cevikpos.com"));
        Assert.Null(_alanlar.Kaydet(_b, "menu.b.com"));
    }

    [Fact]
    public void Host_isletmeye_eslenir_ana_adres_eslenmez()
    {
        _alanlar.Kaydet(_a, "menu.a.com");
        Assert.Equal("a-kafe", _alanlar.Slug("MENU.A.COM"));
        Assert.Null(_alanlar.Slug("qrmenu.cevikpos.com"));
        Assert.Null(_alanlar.Slug("localhost"));
        Assert.Null(_alanlar.Slug("104.247.162.18"));
        Assert.Null(_alanlar.Slug("tanimsiz.com"));

        // Kaldırılınca önbellek de temizlenir
        Assert.Null(_alanlar.Kaydet(_a, ""));
        Assert.Null(_alanlar.Slug("menu.a.com"));
        Assert.Null(_alanlar.Bilgi(_a));
    }

    [Fact]
    public void Qr_adresi_yalnizca_yayindaki_alanla_uretilir()
    {
        _alanlar.Kaydet(_a, "menu.a.com");
        Assert.Equal(new OzelAlanBilgisi("menu.a.com", false), _alanlar.Bilgi(_a));
        Assert.Null(_menu.IsletmeBul(_a)!.OzelAlan);

        Assert.True(_alanlar.YayinDurumu(_a, true));
        Assert.Equal("menu.a.com", _menu.IsletmeBul(_a)!.OzelAlan);
        Assert.Equal("menu.a.com", _menu.IsletmeBul("a-kafe")!.OzelAlan);

        // Alan değişirse yayından düşer
        _alanlar.Kaydet(_a, "menu2.a.com");
        Assert.Null(_menu.IsletmeBul(_a)!.OzelAlan);
        Assert.False(_alanlar.YayinDurumu(_b, true)); // alan tanımlı değil
    }

    [Fact]
    public void Demo_isletmeye_alan_adi_verilemez()
    {
        var (k, _) = _demo.Olustur(DemoVeri.Slug)!.Value;
        Assert.NotNull(_alanlar.Kaydet(k.IsletmeId, "menu.demo.com"));
    }

    [Theory]
    [InlineData("denizkafe.com", "A", "@", "104.247.162.18")]
    [InlineData("denizkafe.com.tr", "A", "@", "104.247.162.18")]
    [InlineData("menu.denizkafe.com", "CNAME", "menu", "qrmenu.cevikpos.com")]
    [InlineData("menu.denizkafe.com.tr", "CNAME", "menu", "qrmenu.cevikpos.com")]
    [InlineData("qr.menu.denizkafe.com", "CNAME", "qr.menu", "qrmenu.cevikpos.com")]
    public void Dns_kaydi_kok_alanda_A_alt_alanda_CNAME(string alan, string tur, string ad, string deger)
    {
        var k = _alanlar.KayitTarifi(alan, "104.247.162.18");
        Assert.Equal((tur, ad, deger), (k.Tur, k.Ad, k.Deger));
        Assert.Equal(tur == "A", k.Kok);
    }

    [Theory]
    [InlineData("denizkafe.com", true)]
    [InlineData("denizkafe.com.tr", true)]
    [InlineData("menu.denizkafe.com", false)]
    [InlineData("menu.denizkafe.com.tr", false)]
    public void Kok_alan_icin_www_kaydi_verilir(string alan, bool kok)
    {
        Assert.Equal(kok, AlanAdlari.KokMu(alan));
        var w = AlanAdlari.WwwKaydi(alan);
        if (kok) Assert.Equal(("CNAME", "www", alan), (w!.Tur, w.Ad, w.Deger));
        else Assert.Null(w);
    }

    [Fact]
    public void Www_ile_gelen_kok_alana_yonlenir()
    {
        Assert.Null(_alanlar.Kaydet(_a, "akafe.com"));
        Assert.Null(_alanlar.Kaydet(_b, "menu.bkafe.com"));
        Assert.Equal("akafe.com", _alanlar.WwwYonlendirmesi("WWW.akafe.com"));
        Assert.Null(_alanlar.WwwYonlendirmesi("akafe.com"));           // kendisi zaten doğru adres
        Assert.Null(_alanlar.WwwYonlendirmesi("www.bilinmeyen.com"));  // kimsenin alanı değil
        Assert.Null(_alanlar.WwwYonlendirmesi("www.menu.bkafe.com"));  // alt alanın www'si yok
        Assert.Null(_alanlar.WwwYonlendirmesi("qrmenu.cevikpos.com"));
        Assert.Equal("a-kafe", _alanlar.Slug("akafe.com"));
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_klasor, true); } catch (IOException) { }
    }
}
