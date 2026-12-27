using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

/// <summary>Ücretsiz deneme kaydı ve kullanım süresi. Süresiz (bugünkü) işletmeler hiç etkilenmemeli.</summary>
public sealed class DenemeTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "qrmenu-test-" + Guid.NewGuid().ToString("N"));
    private readonly FakeTimeProvider _zaman = new(new DateTimeOffset(2026, 12, 8, 9, 0, 0, TimeSpan.Zero));
    private readonly Veritabani _db;
    private readonly HesapDeposu _hesap;
    private readonly MenuDeposu _menu;

    public DenemeTestleri()
    {
        var yollar = new VeriYollari(_klasor);
        _db = new Veritabani(yollar);
        _db.Hazirla();
        _hesap = new HesapDeposu(_db, yollar, _zaman, NullLogger<HesapDeposu>.Instance);
        _menu = new MenuDeposu(_db);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_klasor, true); } catch { }
    }

    private KayitSonucu Ac(string ad = "Çağlayan Döner", string eposta = "ali@example.com", string tel = "0532 123 45 67") =>
        _hesap.DenemeAc(ad, "Ali Veli", eposta, tel, "guclu-sifre-123", 14);

    [Fact]
    public void Ayar_varsayilan_kapali_ve_kaydedilir()
    {
        var a = new SistemAyarlari(_db);
        Assert.False(a.DenemeAcik);
        Assert.Equal(14, a.DenemeGunu);
        Assert.NotNull(a.DenemeKaydet(true, 0));
        Assert.Null(a.DenemeKaydet(true, 30));
        Assert.True(a.DenemeAcik);
        Assert.Equal(30, a.DenemeGunu);
    }

    [Theory]
    [InlineData("Çağlayan Döner", "caglayan-doner")]
    [InlineData("  ŞİŞ & Köfte Evi!! ", "sis-kofte-evi")]
    [InlineData("Ab", "ab-menu")]
    [InlineData("☕☕", "isletme")]
    public void Isletme_adindan_kisa_ad_uretilir(string ad, string beklenen) => Assert.Equal(beklenen, HesapDeposu.Slugla(ad));

    [Fact]
    public void Deneme_hesabi_acilir_suresi_ve_telefonu_yazilir()
    {
        var k = Assert.IsType<KayitSonucu.Basarili>(Ac()).Kullanici;
        var i = _menu.IsletmeBul(k.IsletmeId)!;
        Assert.Equal("caglayan-doner", i.Slug);
        Assert.True(i.Aktif);
        Assert.True(i.Deneme);
        Assert.Equal(14, Sure.KalanGun(i, _zaman));
        var satir = _hesap.IsletmeSatiri(i.Id)!;
        Assert.Equal("0532 123 45 67", satir.Telefon);

        // Aynı adla ikinci işletme: kısa ad çakışmaz
        var k2 = Assert.IsType<KayitSonucu.Basarili>(Ac(eposta: "veli@example.com")).Kullanici;
        Assert.Equal("caglayan-doner-2", _menu.IsletmeBul(k2.IsletmeId)!.Slug);
    }

    [Fact]
    public void Hatali_kayitta_yarim_isletme_kalmaz()
    {
        Assert.IsType<KayitSonucu.Basarili>(Ac());
        var once = _hesap.Isletmeler().Count;
        Assert.IsType<KayitSonucu.Hatali>(Ac(ad: "Başka Kafe")); // e-posta kayıtlı
        Assert.IsType<KayitSonucu.Hatali>(Ac(ad: "Başka Kafe", eposta: "yeni@example.com", tel: "123")); // telefon
        Assert.IsType<KayitSonucu.Hatali>(_hesap.DenemeAc("Başka Kafe", "A", "x@example.com", "0532 123 45 67", "guclu-sifre-123", 14)); // ad soyad kısa
        Assert.Equal(once, _hesap.Isletmeler().Count);
    }

    [Fact]
    public void Sure_dolunca_ek_sureden_sonra_menu_kapanir_uzatma_ve_suresiz_calisir()
    {
        var id = Assert.IsType<KayitSonucu.Basarili>(Ac()).Kullanici.IsletmeId;
        long? Bitis() => _menu.IsletmeBul(id)!.Bitis;

        _zaman.Advance(TimeSpan.FromDays(14));
        Assert.True(Sure.DolduMu(Bitis(), _zaman));
        Assert.False(Sure.MenuKapaliMi(Bitis(), _zaman)); // ek süre
        _zaman.Advance(Sure.EkSure);
        Assert.True(Sure.MenuKapaliMi(Bitis(), _zaman));

        // Dolmuş süre bugünden uzatılır
        Assert.True(_hesap.SureVer(id, TimeSpan.FromDays(30)));
        Assert.Equal(30, Sure.KalanGun(_menu.IsletmeBul(id)!, _zaman));
        Assert.False(_menu.IsletmeBul(id)!.Deneme);
        // Süresi varken mevcut bitişin üstüne eklenir
        Assert.True(_hesap.SureVer(id, TimeSpan.FromDays(365)));
        Assert.Equal(395, Sure.KalanGun(_menu.IsletmeBul(id)!, _zaman));

        Assert.True(_hesap.SureVer(id, null));
        Assert.Null(Bitis());
        Assert.False(Sure.MenuKapaliMi(Bitis(), _zaman));
    }

    [Fact]
    public void Yoneticinin_actigi_isletmenin_suresi_yoktur()
    {
        var (id, _) = _hesap.IsletmeEkle("Liman", "liman", out _)!.Value;
        var i = _menu.IsletmeBul(id)!;
        Assert.Null(i.Bitis);
        Assert.False(i.Deneme);
        Assert.Null(Sure.KalanGun(i, _zaman));
        _zaman.Advance(TimeSpan.FromDays(5000));
        Assert.False(Sure.MenuKapaliMi(i.Bitis, _zaman));
    }

    [Fact]
    public void Ayni_eposta_buyuk_harfle_ya_da_bosluklu_da_ikinci_kez_kullanilamaz()
    {
        Assert.IsType<KayitSonucu.Basarili>(Ac());
        var once = _hesap.Isletmeler().Count;
        foreach (var e in new[] { "ali@example.com", "ALI@Example.COM", "  ali@example.com  " })
        {
            var h = Assert.IsType<KayitSonucu.Hatali>(Ac(ad: "Başka Kafe", eposta: e));
            Assert.Contains("kayıtlı", h.Mesaj);
        }
        Assert.Equal(once, _hesap.Isletmeler().Count); // yarım işletme kalmadı

        // Yöneticinin verdiği anahtarla kayıtta da aynı kural
        var (_, anahtar) = _hesap.IsletmeEkle("Liman", "liman", out _)!.Value;
        Assert.IsType<KayitSonucu.Hatali>(_hesap.KayitOl(anahtar, "Ali Veli", "Ali@Example.com", "yanlis-sifre-123")); // doğru şifreyle şube olarak eklenirdi
    }

    [Fact]
    public void Basvuruda_isletme_acilmaz_eposta_onayi_ve_sifreyle_acilir()
    {
        var once = _hesap.Isletmeler().Count;
        var b = _hesap.DenemeBasvur("Çınar Kahve", "Ayşe Çınar", "ayse@example.com", "0532 111 22 33");
        Assert.Null(b.Hata);
        Assert.NotNull(b.Kod);
        Assert.Equal(once, _hesap.Isletmeler().Count); // onaylanmadan hiçbir şey açılmadı
        Assert.False(_hesap.IsletmeEpostasiMi("ayse@example.com"));
        Assert.Equal("Çınar Kahve", _hesap.Basvuru(b.Kod)!.IsletmeAdi);

        Assert.IsType<KayitSonucu.Hatali>(_hesap.DenemeOnayla(b.Kod, "kisa", 14)); // zayıf şifre: açılmaz, bağlantı geçerli kalır
        Assert.NotNull(_hesap.Basvuru(b.Kod));

        var k = Assert.IsType<KayitSonucu.Basarili>(_hesap.DenemeOnayla(b.Kod, "cinar-sifresi-1", 14)).Kullanici;
        var i = _menu.IsletmeBul(k.IsletmeId)!;
        Assert.Equal("cinar-kahve", i.Slug);
        Assert.True(i.Deneme);
        Assert.Equal(14, Sure.KalanGun(i, _zaman));
        Assert.NotNull(_hesap.KullaniciDogrula("ayse@example.com", "cinar-sifresi-1", out _));

        // Tek kullanımlık
        Assert.Null(_hesap.Basvuru(b.Kod));
        Assert.IsType<KayitSonucu.Hatali>(_hesap.DenemeOnayla(b.Kod, "cinar-sifresi-1", 14));
        Assert.Equal(once + 1, _hesap.Isletmeler().Count);
    }

    [Fact]
    public void Onay_baglantisi_24_saat_gecerli_yanlis_kod_ise_yaramaz()
    {
        var b = _hesap.DenemeBasvur("Çınar Kahve", "Ayşe Çınar", "ayse@example.com", "0532 111 22 33");
        Assert.Null(_hesap.Basvuru("yanlis-kod"));
        Assert.Null(_hesap.Basvuru(""));
        _zaman.Advance(TimeSpan.FromHours(24));
        Assert.Null(_hesap.Basvuru(b.Kod));
        Assert.IsType<KayitSonucu.Hatali>(_hesap.DenemeOnayla(b.Kod, "cinar-sifresi-1", 14));
        Assert.False(_hesap.IsletmeEpostasiMi("ayse@example.com"));
    }

    [Fact]
    public void Basvuru_kurallari_kayitli_eposta_ve_saatlik_sinir()
    {
        Assert.NotNull(_hesap.DenemeBasvur("Ç", "Ayşe Çınar", "ayse@example.com", "0532 111 22 33").Hata);
        Assert.NotNull(_hesap.DenemeBasvur("Çınar", "Ayşe Çınar", "gecersiz", "0532 111 22 33").Hata);
        Assert.NotNull(_hesap.DenemeBasvur("Çınar", "Ayşe Çınar", "a@example.com", "12").Hata);

        // Kayıtlı e-posta: kod üretilmez, sayfa yine aynı görünür (hesabın varlığı ele verilmez)
        Assert.IsType<KayitSonucu.Basarili>(Ac());
        var k = _hesap.DenemeBasvur("Başka", "Ali Veli", "ALI@example.com", "0532 111 22 33");
        Assert.Null(k.Hata);
        Assert.Null(k.Kod);
        Assert.True(k.KayitliHesap);

        // Aynı adrese saatte en çok 3 onay e-postası
        for (var n = 0; n < HesapDeposu.SaatlikBasvuruSiniri; n++)
            Assert.NotNull(_hesap.DenemeBasvur("Çınar", "Ayşe Çınar", "ayse@example.com", "0532 111 22 33").Kod);
        Assert.NotNull(_hesap.DenemeBasvur("Çınar", "Ayşe Çınar", "AYSE@example.com", "0532 111 22 33").Hata);
        _zaman.Advance(TimeSpan.FromHours(1) + TimeSpan.FromMinutes(1));
        Assert.NotNull(_hesap.DenemeBasvur("Çınar", "Ayşe Çınar", "ayse@example.com", "0532 111 22 33").Kod);
    }

    [Fact]
    public void Deneme_kisa_adi_ayrilmistir()
    {
        _hesap.IsletmeEkle("Deneme", "deneme", out var hata);
        Assert.NotNull(hata);
    }

    [Fact]
    public void Gecici_eposta_ve_ayni_telefonla_ikinci_deneme_acilmaz()
    {
        Assert.NotNull(_hesap.DenemeBasvur("Çınar", "Ayşe Çınar", "x@mailinator.com", "0532 111 22 33").Hata);
        Assert.NotNull(_hesap.DenemeBasvur("Çınar", "Ayşe Çınar", "x@eu.yopmail.com", "0532 111 22 33").Hata);
        Assert.False(HesapDeposu.GeciciEpostaMi("ayse@gmail.com"));
        Assert.IsType<KayitSonucu.Basarili>(Ac(tel: "0532 999 88 77"));
        // aynı numara başka yazımla: +90 ...
        var b = _hesap.DenemeBasvur("Başka Kafe", "Veli Can", "veli@example.com", "+90 (532) 999-88-77");
        Assert.Equal(HesapDeposu.TelefonKullanildiMesaji, b.Hata);
        Assert.Null(_hesap.DenemeBasvur("Başka Kafe", "Veli Can", "veli@example.com", "0533 000 00 00").Hata);
    }

    [Fact]
    public void Tanitim_izni_kayit_ret_ve_kanit()
    {
        var k = Assert.IsType<KayitSonucu.Basarili>(Ac()).Kullanici;
        var koruma = new Microsoft.AspNetCore.DataProtection.EphemeralDataProtectionProvider();
        var izin = new TanitimIzni(_db, _zaman, koruma);
        Assert.False(izin.IzinVarMi(k.Id));
        Assert.Empty(izin.Izinliler());
        izin.Ayarla(k.Id, true, "kayit", "1.2.3.4");
        var kisi = Assert.Single(izin.Izinliler());
        Assert.Equal("ali@example.com", kisi.Eposta);
        Assert.Contains("ali@example.com", System.Text.Encoding.UTF8.GetString(izin.Csv()));
        var kod = izin.RetKodu(k.Id);
        Assert.Equal(k.Id, izin.RetCoz(kod));
        Assert.Null(izin.RetCoz("uydurma"));
        izin.Ayarla(k.Id, false, "eposta", "5.6.7.8");
        Assert.Empty(izin.Izinliler());
        using var b = _db.Ac();
        using var c = b.CreateCommand();
        c.CommandText = "SELECT COUNT(*) FROM IletiIzniKaydi WHERE KullaniciId = " + k.Id;
        Assert.Equal(2L, (long)c.ExecuteScalar()!);
        // Deneme başvurusundaki onay saklanır
        var bv = _hesap.DenemeBasvur("Çınar Kahve", "Ayşe Çınar", "ayse@example.com", "0532 111 22 33", true);
        Assert.True(_hesap.Basvuru(bv.Kod)!.Ileti);
        Assert.Null(TanitimGonderimi.Denetle("Konu", "Yeterince uzun metin", "", ""));
        Assert.NotNull(TanitimGonderimi.Denetle("Konu", "Yeterince uzun metin", "Aç", "http://x"));
    }
}
