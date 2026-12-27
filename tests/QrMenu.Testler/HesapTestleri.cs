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
        // kayıtlı e-posta + YANLIŞ şifre: anahtar harcanmaz
        var h = Assert.IsType<KayitSonucu.Hatali>(_hesap.KayitOl(a2, "Ali Veli", "ALI@example.com", "baska-sifre-99"));
        Assert.False(h.AnahtarHatasi);
        Assert.Equal("İki", _hesap.AnahtarIsletmesi(a2)); // anahtar hâlâ geçerli
    }

    [Fact]
    public void Askidaki_isletme_giris_yapamaz_ve_oturumu_duser()
    {
        var (id, a) = Ekle();
        var k = Assert.IsType<KayitSonucu.Basarili>(_hesap.KayitOl(a, "Ali Liman", "ali@example.com", "liman-sifresi-1")).Kullanici;
        Assert.NotNull(_hesap.KullaniciDogrula("ALI@example.com", "liman-sifresi-1", out _));
        Assert.True(_hesap.OturumGecerliMi(k.Id, k.IsletmeId, k.Damga));

        Assert.True(_hesap.DurumDegistir(id, askiya: true));
        Assert.Null(_hesap.KullaniciDogrula("ali@example.com", "liman-sifresi-1", out var askida));
        Assert.True(askida);
        Assert.False(_hesap.OturumGecerliMi(k.Id, k.IsletmeId, k.Damga));
        Assert.Null(_menu.AktifIsletme("liman-restoran"));

        Assert.True(_hesap.DurumDegistir(id, askiya: false));
        Assert.True(_hesap.OturumGecerliMi(k.Id, k.IsletmeId, k.Damga));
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

    [Fact]
    public void Yonetici_sifresi_dosyadaki_kodla_sifirlanir()
    {
        _hesap.YoneticiKur(File.ReadAllText(_yollar.KurulumKoduDosyasi), "melik", "cok-guclu-sifre");
        var eskiDamga = _hesap.YoneticiDamgasi();
        _hesap.YoneticiSifirlamaKoduHazirla();
        var kod = File.ReadAllLines(_yollar.SifirlamaKoduDosyasi)[0];
        _hesap.YoneticiSifirlamaKoduHazirla(); // geçerli kod varken yenisi üretilmez
        Assert.Equal(kod, File.ReadAllLines(_yollar.SifirlamaKoduDosyasi)[0]);

        Assert.Equal("Kod hatalı ya da süresi dolmuş.", _hesap.YoneticiSifirla("YANLIS", "", "yepyeni-sifre-1", out _));
        Assert.NotNull(_hesap.YoneticiSifirla(kod, "", "kisa", out _));
        Assert.Null(_hesap.YoneticiSifirla(kod.ToLowerInvariant(), "", "yepyeni-sifre-1", out var ad));
        Assert.Equal("melik", ad);
        Assert.NotNull(_hesap.YoneticiDogrula("melik", "yepyeni-sifre-1"));
        Assert.Null(_hesap.YoneticiDogrula("melik", "cok-guclu-sifre"));
        Assert.NotEqual(eskiDamga, _hesap.YoneticiDamgasi());
        Assert.False(File.Exists(_yollar.SifirlamaKoduDosyasi)); // tek kullanım
        Assert.NotNull(_hesap.YoneticiSifirla(kod, "", "yepyeni-sifre-2", out _));
    }

    [Fact]
    public void Yonetici_sifirlama_kodu_suresi_dolunca_gecmez_ve_kullanici_adi_degisebilir()
    {
        _hesap.YoneticiKur(File.ReadAllText(_yollar.KurulumKoduDosyasi), "melik", "cok-guclu-sifre");
        _hesap.YoneticiSifirlamaKoduHazirla();
        var kod = File.ReadAllLines(_yollar.SifirlamaKoduDosyasi)[0];
        _zaman.Advance(TimeSpan.FromMinutes(31));
        Assert.NotNull(_hesap.YoneticiSifirla(kod, "", "yepyeni-sifre-1", out _));
        _hesap.YoneticiSifirlamaKoduHazirla();
        var yeni = File.ReadAllLines(_yollar.SifirlamaKoduDosyasi)[0];
        Assert.NotEqual(kod, yeni);
        Assert.Null(_hesap.YoneticiSifirla(yeni, "admin2", "yepyeni-sifre-1", out var ad));
        Assert.Equal("admin2", ad);
        Assert.NotNull(_hesap.YoneticiDogrula("admin2", "yepyeni-sifre-1"));
    }

    [Fact]
    public void Isletme_kullanicisi_baglantiyla_sifresini_yeniler_bir_kez()
    {
        var (id, anahtar) = Ekle();
        Assert.Null(_hesap.KullaniciSifirlamaKoduUret(id)); // henüz kullanıcı yok
        var k = Assert.IsType<KayitSonucu.Basarili>(_hesap.KayitOl(anahtar, "Ali Liman", "ali@example.com", "liman-sifresi-1")).Kullanici;

        var eski = _hesap.KullaniciSifirlamaKoduUret(id)!;
        var kod = _hesap.KullaniciSifirlamaKoduUret(id)!; // yenisi eskisini geçersiz kılar
        Assert.Null(_hesap.SifirlamaEpostasi(eski));
        Assert.Equal("ali@example.com", _hesap.SifirlamaEpostasi(kod));

        Assert.NotNull(_hesap.KullaniciSifirla(kod, "kisa", out _)); // kısa şifre kodu harcamaz
        Assert.Null(_hesap.KullaniciSifirla(kod, "yeni-liman-sifresi", out var g));
        Assert.Equal(k.Id, g!.Id);
        Assert.NotEqual(k.Damga, g.Damga);
        Assert.False(_hesap.OturumGecerliMi(k.Id, k.IsletmeId, k.Damga));
        Assert.NotNull(_hesap.KullaniciDogrula("ali@example.com", "yeni-liman-sifresi", out _));
        Assert.Null(_hesap.KullaniciDogrula("ali@example.com", "liman-sifresi-1", out _));
        Assert.NotNull(_hesap.KullaniciSifirla(kod, "bir-daha-sifre", out _)); // tek kullanım
    }

    [Fact]
    public void Isletme_sifirlama_baglantisi_24_saatte_doner()
    {
        var (id, anahtar) = Ekle();
        _hesap.KayitOl(anahtar, "Ali Liman", "ali@example.com", "liman-sifresi-1");
        var kod = _hesap.KullaniciSifirlamaKoduUret(id)!;
        _zaman.Advance(TimeSpan.FromHours(25));
        Assert.Null(_hesap.SifirlamaEpostasi(kod));
        Assert.NotNull(_hesap.KullaniciSifirla(kod, "yeni-liman-sifresi", out _));
    }

    [Fact]
    public void Sifremi_unuttum_kayitli_aktif_eposta_icin_bir_saatlik_tek_kullanimlik_kod_uretir()
    {
        var (id, anahtar) = Ekle();
        Assert.IsType<KayitSonucu.Basarili>(_hesap.KayitOl(anahtar, "Ali Liman", "ali@example.com", "liman-sifresi-1"));

        Assert.Null(_hesap.EpostaIleSifirlamaKoduUret("yok@example.com"));
        Assert.Null(_hesap.EpostaIleSifirlamaKoduUret(""));
        var (kod, adSoyad, eposta) = _hesap.EpostaIleSifirlamaKoduUret("  ALI@example.com ")!.Value; // büyük/küçük harf fark etmez
        Assert.Equal(("Ali Liman", "ali@example.com"), (adSoyad, eposta));

        _zaman.Advance(TimeSpan.FromMinutes(61));
        Assert.NotNull(_hesap.KullaniciSifirla(kod, "yeni-sifre-1234", out _)); // 1 saat geçti
        (kod, _, _) = _hesap.EpostaIleSifirlamaKoduUret("ali@example.com")!.Value;
        Assert.Null(_hesap.KullaniciSifirla(kod, "yeni-sifre-1234", out var k));
        Assert.Equal(id, k!.IsletmeId);
        Assert.NotNull(_hesap.KullaniciSifirla(kod, "baska-sifre-1234", out _)); // tek kullanımlık
        Assert.NotNull(_hesap.KullaniciDogrula("ali@example.com", "yeni-sifre-1234", out _));

        Assert.True(_hesap.DurumDegistir(id, askiya: true));
        Assert.Null(_hesap.EpostaIleSifirlamaKoduUret("ali@example.com")); // askıdaki işletmeye bağlantı gitmez
    }

    [Fact]
    public void Eposta_ayari_dogrulanir_sifresi_diskte_sifreli_durur()
    {
        var ayar = new EpostaAyari(_yollar, new Microsoft.AspNetCore.DataProtection.EphemeralDataProtectionProvider());
        Assert.False(ayar.Hazir);
        Assert.NotNull(ayar.Kaydet("mail cevikpos", 587, "noreply@cevikpos.com", "posta-sifresi-1", "QR Menü"));
        Assert.NotNull(ayar.Kaydet("mail.cevikpos.com", 8080, "noreply@cevikpos.com", "posta-sifresi-1", "QR Menü"));
        Assert.NotNull(ayar.Kaydet("mail.cevikpos.com", 587, "noreply", "posta-sifresi-1", "QR Menü"));
        Assert.NotNull(ayar.Kaydet("mail.cevikpos.com", 587, "noreply@cevikpos.com", "", "QR Menü")); // ilk kayıtta şifre şart
        Assert.Null(ayar.Kaydet("Mail.CevikPos.com", 587, "noreply@cevikpos.com", "posta-sifresi-1", "QR Menü"));
        Assert.True(ayar.Hazir);
        Assert.Equal("mail.cevikpos.com", ayar.Oku().Sunucu);
        Assert.Null(ayar.Kaydet("mail.cevikpos.com", 465, "noreply@cevikpos.com", "", "QR Menü")); // boş şifre: eskisi korunur
        Assert.Equal(("posta-sifresi-1", 465), (ayar.Oku().Sifre, ayar.Oku().Port));
        Assert.DoesNotContain("posta-sifresi-1", File.ReadAllText(Path.Combine(_klasor, "eposta-ayari.dat")));
        ayar.Sil();
        Assert.False(ayar.Hazir);
    }

    [Fact]
    public void Sifre_epostasi_kullanici_adini_kacislar_baglantiyi_icerir()
    {
        var (metin, html) = SifreEpostasi.Olustur("<b>Ali</b>", "https://qrmenu.cevikpos.com/sifre-yenile?k=abc", "QR Menü");
        Assert.Contains("https://qrmenu.cevikpos.com/sifre-yenile?k=abc", metin);
        Assert.Contains("sifre-yenile?k=abc", html);
        Assert.DoesNotContain("<b>Ali</b>", html);
    }

    [Fact]
    public void Eposta_ayarli_degilken_sifre_talebi_yoneticiye_duser_baglanti_uretilince_kapanir()
    {
        var (id, anahtar) = Ekle();
        Assert.IsType<KayitSonucu.Basarili>(_hesap.KayitOl(anahtar, "Ali Liman", "ali@example.com", "liman-sifresi-1"));
        _hesap.SifreTalebiKaydet("yok@example.com");
        Assert.Empty(_hesap.SifreTalepleri());
        _hesap.SifreTalebiKaydet("Ali@Example.com");
        var t = Assert.Single(_hesap.SifreTalepleri());
        Assert.Equal((id, "ali@example.com"), (t.IsletmeId, t.Eposta));
        Assert.NotNull(_hesap.KullaniciSifirlamaKoduUret(id));
        Assert.Empty(_hesap.SifreTalepleri());
    }

    [Fact]
    public void Yonetici_kurtarma_epostasi_kaydedilir_yeni_kod_bir_kez_doner()
    {
        var kurulum = File.ReadAllText(_yollar.KurulumKoduDosyasi).Trim();
        Assert.Null(_hesap.YoneticiKur(kurulum, "melik", "cok-guclu-sifre"));
        Assert.Equal("", _hesap.YoneticiEpostasi());
        Assert.NotNull(_hesap.YoneticiEpostasiKaydet("gecersiz"));
        Assert.Null(_hesap.YoneticiEpostasiKaydet(" yonetici@example.com "));
        Assert.Equal("yonetici@example.com", _hesap.YoneticiEpostasi());
        var kod = _hesap.YoneticiSifirlamaKoduHazirla();
        Assert.NotNull(kod);
        Assert.Null(_hesap.YoneticiSifirlamaKoduHazirla()); // geçerli kod varken yenisi yok, e-posta tekrar gitmez
        Assert.Null(_hesap.YoneticiSifirla(kod, "", "yeni-guclu-sifre", out _));
    }

    [Fact]
    public void Isletme_adi_degisince_kisa_ad_ve_QR_adresi_ayni_kalir()
    {
        var (id, anahtar) = Ekle("Liman Restoran", "liman");
        Assert.IsType<KayitSonucu.Basarili>(_hesap.KayitOl(anahtar, "Ali Liman", "ali@example.com", "liman-sifresi-1"));
        var panel = new PanelDeposu(new Veritabani(_yollar));
        Assert.Null(panel.BilgileriKaydet(id, "Liman Balık Evi", null, null));
        var i = _menu.IsletmeBul(id)!;
        Assert.Equal(("Liman Balık Evi", "liman"), (i.Ad, i.Slug));
        Assert.NotNull(_menu.AktifIsletme("liman"));
    }

    [Fact]
    public void Kisa_ad_degisince_eski_ad_yeniye_yonlenir_ve_baskasina_verilmez()
    {
        var (a, anahtarA) = Ekle("Liman Restoran", "liman");
        Assert.IsType<KayitSonucu.Basarili>(_hesap.KayitOl(anahtarA, "Ali Liman", "ali@example.com", "liman-sifresi-1"));
        var (b, _) = Ekle("Deniz Kafe", "deniz");

        Assert.Null(_hesap.SlugDegistir(a, " Liman-Balik "));
        Assert.Equal("liman-balik", _menu.IsletmeBul(a)!.Slug);
        Assert.Null(_menu.AktifIsletme("liman"));
        Assert.Equal("liman-balik", _menu.GuncelSlug("liman"));          // eski adres → yeni adres
        Assert.Equal("liman-balik", _menu.GuncelSlug("LIMAN"));
        Assert.Null(_menu.GuncelSlug("deniz"));                          // güncel ad yönlendirme değildir

        // İkinci değişiklikte de en eski ad güncel adrese gider (zincir yok)
        Assert.Null(_hesap.SlugDegistir(a, "liman-balik-evi"));
        Assert.Equal("liman-balik-evi", _menu.GuncelSlug("liman"));
        Assert.Equal("liman-balik-evi", _menu.GuncelSlug("liman-balik"));

        // Eski adlar başka işletmeye verilmez: eski QR'lar yanlış menüyü açmasın
        Assert.Contains("başka bir işletmede", _hesap.SlugDegistir(b, "liman"));
        Assert.Null(_hesap.IsletmeEkle("Yeni Yer", "liman-balik", out var hata));
        Assert.Contains("başka bir işletmede", hata);
        Assert.Contains("zaten var", _hesap.SlugDegistir(b, "liman-balik-evi"));

        // Kendi eski adına dönebilir; yönlendirme kaydı kalkar
        Assert.Null(_hesap.SlugDegistir(a, "liman"));
        Assert.Null(_menu.GuncelSlug("liman"));
        Assert.Equal("liman", _menu.GuncelSlug("liman-balik-evi"));
        Assert.NotNull(_menu.AktifIsletme("liman"));
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("Çay Ocağı")]
    [InlineData("panel")]
    [InlineData("yonetim")]
    [InlineData("sifremi-unuttum")]
    public void Gecersiz_ya_da_ayrilmis_kisa_ad_reddedilir(string slug)
    {
        var (a, _) = Ekle("Liman Restoran", "liman");
        Assert.NotNull(_hesap.SlugDegistir(a, slug));
        Assert.Equal("liman", _menu.IsletmeBul(a)!.Slug);
    }

    [Fact]
    public void Ornek_kafenin_kisa_adi_degistirilemez()
    {
        var (a, _) = Ekle("Örnek Kafe", DemoVeri.Slug);
        Assert.NotNull(_hesap.SlugDegistir(a, "baska-kafe"));
        Assert.Equal(DemoVeri.Slug, _menu.IsletmeBul(a)!.Slug);
    }

    [Fact]
    public void Masa_QR_adresi_ozel_alan_adi_olsa_da_ana_adresle_uretilir()
    {
        var c = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        c.Request.Scheme = "https"; c.Request.Host = new("qrmenu.cevikpos.com");
        var i = new Isletme(7, "liman", "Liman", "g", null, null, OzelAlan: "menu.liman.com");
        Assert.Equal("https://qrmenu.cevikpos.com/liman/m/abc123", Gorunum.MasaAdresi(c.Request, i, "abc123"));
        Assert.Equal("https://menu.liman.com/", Gorunum.MenuAdresi(c.Request, i));   // paylaşım bağlantısı firmanın alanıyla
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_klasor, true); } catch (IOException) { }
    }
}
