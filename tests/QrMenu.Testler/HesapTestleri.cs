using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

public sealed class HesapTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "qrmenu-test-" + Guid.NewGuid().ToString("N"));
    private readonly FakeTimeProvider _zaman = new(new DateTimeOffset(2026, 12, 7, 9, 0, 0, TimeSpan.Zero));
    private readonly VeriYollari _yollar;
    private readonly HesapDeposu _hesap;
    private readonly MenuDeposu _menu;

    public HesapTestleri()
    {
        _yollar = new VeriYollari(_klasor);
        var db = new Veritabani(_yollar);
        db.Hazirla();
        _hesap = new HesapDeposu(db, _yollar, _zaman, NullLogger<HesapDeposu>.Instance);
        _menu = new MenuDeposu(db);
    }

    private (long Id, string Anahtar) Ekle(string ad = "Liman Restoran", string slug = "liman-restoran") =>
        _hesap.IsletmeEkle(ad, slug, out var hata) ?? throw new Exception(hata);

    [Fact]
    public void Yonetici_kurulumu_dosyadaki_kodla_yapilir_ve_kod_silinir()
    {
        Assert.False(_hesap.YoneticiKurulduMu);
        var kod = File.ReadAllText(_yollar.KurulumKoduDosyasi);
        Assert.Equal("Kurulum kodu hatalı.", _hesap.YoneticiKur("YANLIS", "melik", "cok-guclu-sifre"));
        Assert.Null(_hesap.YoneticiKur(kod.ToLowerInvariant(), "melik", "cok-guclu-sifre"));
        Assert.True(_hesap.YoneticiKurulduMu);
        Assert.False(File.Exists(_yollar.KurulumKoduDosyasi));
        Assert.NotNull(_hesap.YoneticiDogrula("Melik", "cok-guclu-sifre"));
        Assert.Null(_hesap.YoneticiDogrula("melik", "yanlis-sifre-0"));
        Assert.Equal("Kurulum zaten yapılmış.", _hesap.YoneticiKur(kod, "baska", "cok-guclu-sifre"));
    }

    [Fact]
    public void Kayit_anahtari_bir_kez_kullanilir_ve_isletmeyi_aktif_eder()
    {
        var (id, anahtar) = Ekle();
        Assert.Matches("^QRM-[A-Z2-9]{4}-[A-Z2-9]{4}-[A-Z2-9]{4}$", anahtar);
        Assert.Null(_menu.AktifIsletme("liman-restoran")); // kayıt olmadan menü kapalı
        Assert.Equal("Liman Restoran", _hesap.AnahtarIsletmesi(anahtar.ToLowerInvariant().Replace("-", " ")));

        var k = Assert.IsType<KayitSonucu.Basarili>(_hesap.KayitOl(anahtar, "Ali Liman", "ali@example.com", "liman-sifresi-1")).Kullanici;
        Assert.Equal(id, k.IsletmeId);
        Assert.NotNull(_menu.AktifIsletme("liman-restoran"));

        var ikinci = Assert.IsType<KayitSonucu.Hatali>(_hesap.KayitOl(anahtar, "Biri", "biri@example.com", "baska-sifre-12"));
        Assert.True(ikinci.AnahtarHatasi);
        Assert.Null(_hesap.AnahtarYenile(id)); // kayıt olmuş işletmeye anahtar üretilmez
    }

    [Fact]
    public void Suresi_dolan_anahtar_gecersizdir_yenisi_eskisini_iptal_eder()
    {
        var (id, eski) = Ekle();
        _zaman.Advance(HesapDeposu.AnahtarSuresi + TimeSpan.FromMinutes(1));
        Assert.Null(_hesap.AnahtarIsletmesi(eski));
        Assert.IsType<KayitSonucu.Hatali>(_hesap.KayitOl(eski, "Ali Liman", "ali@example.com", "liman-sifresi-1"));

        var yeni = _hesap.AnahtarYenile(id)!;
        Assert.Null(_hesap.AnahtarIsletmesi(eski));
        Assert.IsType<KayitSonucu.Basarili>(_hesap.KayitOl(yeni, "Ali Liman", "ali@example.com", "liman-sifresi-1"));
    }

    [Fact]
    public void Kullanilan_eposta_anahtari_harcamaz()
    {
        var (_, a1) = Ekle("Bir", "bir-kafe");
        var (_, a2) = Ekle("İki", "iki-kafe");
        Assert.IsType<KayitSonucu.Basarili>(_hesap.KayitOl(a1, "Ali Veli", "ali@example.com", "liman-sifresi-1"));
        var h = Assert.IsType<KayitSonucu.Hatali>(_hesap.KayitOl(a2, "Ali Veli", "ALI@example.com", "liman-sifresi-1"));
        Assert.False(h.AnahtarHatasi);
        Assert.Equal("İki", _hesap.AnahtarIsletmesi(a2)); // anahtar hâlâ geçerli
    }

    [Fact]
    public void Askidaki_isletme_giris_yapamaz_ve_oturumu_duser()
    {
        var (id, a) = Ekle();
        var k = Assert.IsType<KayitSonucu.Basarili>(_hesap.KayitOl(a, "Ali Liman", "ali@example.com", "liman-sifresi-1")).Kullanici;
        Assert.NotNull(_hesap.KullaniciDogrula("ALI@example.com", "liman-sifresi-1", out _));
        Assert.True(_hesap.OturumGecerliMi(k.Id, k.Damga));

        Assert.True(_hesap.DurumDegistir(id, askiya: true));
        Assert.Null(_hesap.KullaniciDogrula("ali@example.com", "liman-sifresi-1", out var askida));
        Assert.True(askida);
        Assert.False(_hesap.OturumGecerliMi(k.Id, k.Damga));
        Assert.Null(_menu.AktifIsletme("liman-restoran"));

        Assert.True(_hesap.DurumDegistir(id, askiya: false));
        Assert.True(_hesap.OturumGecerliMi(k.Id, k.Damga));
    }

    [Theory]
    [InlineData("a", "Kısa ad")]
    [InlineData("bosluk var", "Kısa ad")]
    [InlineData("çay-evi", "Kısa ad")]
    [InlineData("-tire-", "Kısa ad")]
    [InlineData("garson", "sistemde")]
    [InlineData("yonetim", "sistemde")]
    public void Gecersiz_kisa_ad_reddedilir(string slug, string mesajParcasi)
    {
        Assert.Null(_hesap.IsletmeEkle("Bir Kafe", slug, out var hata));
        Assert.Contains(mesajParcasi, hata);
    }

    [Fact]
    public void Ayni_kisa_ad_ikinci_kez_eklenemez()
    {
        Ekle();
        Assert.Null(_hesap.IsletmeEkle("Başka", "liman-restoran", out var hata));
        Assert.Contains("zaten", hata);
    }

    [Theory]
    [InlineData("/panel", "/panel")]
    [InlineData("//kotu.com", "/x")]
    [InlineData("/\\kotu.com", "/x")]
    [InlineData("https://kotu.com", "/x")]
    [InlineData(null, "/x")]
    public void Donus_adresi_yalnizca_site_ici(string? adres, string beklenen) =>
        Assert.Equal(beklenen, Oturum.GuvenliDonus(adres, "/x"));

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_klasor, true); } catch (IOException) { }
    }
}
