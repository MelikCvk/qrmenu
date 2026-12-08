using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

public sealed class SiteTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "qrmenu-test-" + Guid.NewGuid().ToString("N"));
    private readonly Veritabani _db;
    private readonly SiteDeposu _site;

    public SiteTestleri()
    {
        _db = new Veritabani(new VeriYollari(_klasor));
        _db.Hazirla();
        _site = new SiteDeposu(_db);
    }

    [Fact]
    public void Kayit_yoksa_varsayilan_icerik_gelir_ve_gecerlidir()
    {
        var s = _site.Oku();
        Assert.Equal("QR Menü", s.MarkaAd);
        Assert.Equal(4, s.Bolumler.Count);
        Assert.True(s.Bolumler[0].Demo);
        Assert.Null(Site.Denetle(Site.Varsayilan()));
    }

    [Fact]
    public void Kaydedilen_icerik_okunur_kopya_bagimsizdir_sifirla_doner()
    {
        var s = _site.Kopya();
        s.MarkaAd = "Yeni Marka";
        s.Bolumler.Add(Site.YeniBolum("sss"));
        Assert.Equal("QR Menü", _site.Oku().MarkaAd); // kopya önbelleği değiştirmez
        Assert.Null(_site.Kaydet(s));
        Assert.Equal("Yeni Marka", _site.Oku().MarkaAd);
        Assert.Equal("Yeni Marka", new SiteDeposu(_db).Oku().MarkaAd); // veritabanından da okunur
        Assert.Equal("sss", _site.Oku().Bolumler[^1].Tur);
        _site.Sifirla();
        Assert.Equal("QR Menü", _site.Oku().MarkaAd);
    }

    [Theory]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("JaVaScRiPt:alert(1)", false)]
    [InlineData("data:text/html,x", false)]
    [InlineData("//kotu.com", false)]
    [InlineData("/\\kotu.com", false)]
    [InlineData("vbscript:x", false)]
    [InlineData("", false)]
    [InlineData("/demo", true)]
    [InlineData("#nasil", true)]
    [InlineData("https://cevikpos.com/#iletisim", true)]
    [InlineData("mailto:bilgi@example.com", true)]
    [InlineData("tel:+90 555 000 00 00", true)]
    public void Yalnizca_guvenli_adresler_kabul_edilir(string adres, bool beklenen) =>
        Assert.Equal(beklenen, Site.GuvenliAdres(adres));

    [Fact]
    public void Kotu_adresli_icerik_kaydedilmez()
    {
        var s = _site.Kopya();
        s.UstBaglantilar.Add(new SiteBaglanti { Metin = "Tıkla", Adres = "javascript:alert(1)" });
        Assert.Contains("geçerli bir adres değil", _site.Kaydet(s));
        Assert.DoesNotContain(_site.Oku().UstBaglantilar, b => b.Adres.StartsWith("javascript"));
    }

    [Fact]
    public void Denetim_bos_satirlari_atar_sinirlari_ve_kurallari_uygular()
    {
        var s = Site.Varsayilan();
        s.UstBaglantilar.Add(new SiteBaglanti()); // boş satır
        var hero2 = Site.YeniBolum("hero");
        hero2.Demo = true; // ikinci canlandırma olmaz
        s.Bolumler.Add(hero2);
        var metin = Site.YeniBolum("metin");
        metin.Ogeler.Add(new SiteOge { Baslik = "x" }); // düz metinde öğe olmaz
        metin.Gorsel = "aaaaaaaaaaaaaaaaaaaaaaaa.jpg"; // düz metinde görsel olmaz
        metin.Kimlik = s.Bolumler[0].Kimlik; // çakışan kimlik yenilenir
        s.Bolumler.Add(metin);
        s.Renk = "pembe";
        s.Logo = "../../web.config";
        Assert.Null(Site.Denetle(s));
        Assert.Equal(3, s.UstBaglantilar.Count);
        Assert.False(hero2.Demo);
        Assert.Empty(metin.Ogeler);
        Assert.Null(metin.Gorsel);
        Assert.NotEqual(s.Bolumler[0].Kimlik, metin.Kimlik);
        Assert.Equal("turuncu", s.Renk);
        Assert.Null(s.Logo);
    }

    [Fact]
    public void Ayni_capa_ve_gecersiz_capa_hata_verir()
    {
        var s = Site.Varsayilan();
        s.Bolumler[1].Capa = "nasil";
        s.Bolumler[2].Capa = "nasil";
        Assert.Contains("başka bir bölümde", Site.Denetle(s));
        s.Bolumler[2].Capa = "Boşluk var";
        Assert.Contains("yalnızca küçük harf", Site.Denetle(s));
    }

    [Fact]
    public void Uzun_metin_kirpilir_ve_hata_soylenir()
    {
        var s = Site.Varsayilan();
        s.MarkaAd = new string('a', 100);
        s.Bolumler.AddRange(Enumerable.Range(0, 30).Select(_ => Site.YeniBolum("metin")));
        var hata = Site.Denetle(s);
        Assert.Contains("Marka adı en fazla 40", hata);
        Assert.Contains($"En fazla {Site.AzamiBolum} bölüm", hata);
        Assert.Equal(40, s.MarkaAd.Length);
        Assert.Equal(Site.AzamiBolum, s.Bolumler.Count);
    }

    [Fact]
    public void Site_gorselleri_temizlikte_korunur()
    {
        var s = _site.Kopya();
        s.Logo = "abcdefghijklmnopqrstuvwx.png";
        Assert.Null(_site.Kaydet(s));
        Assert.Contains("abcdefghijklmnopqrstuvwx.png", SiteDeposu.Gorseller(_db));
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_klasor, true); } catch (IOException) { }
    }
}
