using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

/// <summary>Karşılama ekranı: iletişim / sosyal medya bilgileri, kapak videosu, kapakta kategori düğmeleri.</summary>
public sealed class KarsilamaTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "qrmenu-test-" + Guid.NewGuid().ToString("N"));
    private readonly FakeTimeProvider _zaman = new(new DateTimeOffset(2026, 12, 19, 9, 0, 0, TimeSpan.Zero));
    private readonly Veritabani _db;
    private readonly MenuDeposu _menu;
    private readonly PanelDeposu _panel;
    private readonly Isletme _isletme;

    public KarsilamaTestleri()
    {
        var yollar = new VeriYollari(_klasor);
        _db = new Veritabani(yollar);
        _db.Hazirla();
        DemoVeri.GerekirseOlustur(_db, yollar, _zaman, NullLogger.Instance);
        _menu = new MenuDeposu(_db);
        _panel = new PanelDeposu(_db);
        _isletme = _menu.IsletmeBul(DemoVeri.Slug)!;
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_klasor, true); } catch { }
    }

    private static IletisimBilgisi Gecerli(string? ig = null, string? wa = null, string? tel = null, string? harita = null,
        string? wifi = null, string? sifre = null, bool rez = false)
    {
        var (b, hata) = IletisimBilgisi.Temizle(ig, wa, tel, harita, wifi, sifre, rez);
        Assert.Null(hata);
        return b!;
    }

    private static string? Hata(string? ig = null, string? wa = null, string? tel = null, string? harita = null,
        string? wifi = null, string? sifre = null, bool rez = false) =>
        IletisimBilgisi.Temizle(ig, wa, tel, harita, wifi, sifre, rez).Hata;

    [Theory]
    [InlineData("@Ornek.Kafe", "ornek.kafe")]
    [InlineData("ornek_kafe", "ornek_kafe")]
    [InlineData("https://www.instagram.com/ornek.kafe/?igsh=abc123", "ornek.kafe")]
    [InlineData("instagram.com/ornekkafe", "ornekkafe")]
    [InlineData("  ", "")]
    public void Instagram_kullanici_adina_indirgenir(string girdi, string beklenen) =>
        Assert.Equal(beklenen, Gecerli(ig: girdi).Instagram);

    [Theory]
    [InlineData("ornek kafe")]
    [InlineData("<script>")]
    [InlineData("https://evil.example.com/ornek")]
    [InlineData("javascript:alert(1)")]
    public void Gecersiz_instagram_reddedilir(string girdi) => Assert.NotNull(Hata(ig: girdi));

    [Theory]
    [InlineData("0532 123 45 67", "905321234567")]
    [InlineData("532 123 4567", "905321234567")]
    [InlineData("+90 (532) 123-45-67", "905321234567")]
    [InlineData("0090 532 123 45 67", "905321234567")]
    [InlineData("0212 555 44 33", "902125554433")]
    [InlineData("+49 151 2345 6789", "4915123456789")]
    public void Numaralar_uluslararasi_bicime_cevrilir(string girdi, string beklenen)
    {
        Assert.Equal(beklenen, Gecerli(wa: girdi).Whatsapp);
        Assert.Equal(beklenen, Gecerli(tel: girdi).Telefon);
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("0532 123")]
    [InlineData("abc")]
    public void Gecersiz_numara_reddedilir(string girdi)
    {
        Assert.NotNull(Hata(wa: girdi));
        Assert.NotNull(Hata(tel: girdi));
    }

    [Theory]
    [InlineData("https://maps.app.goo.gl/AbCdEf123")]
    [InlineData("https://www.google.com/maps/place/Ornek+Kafe")]
    [InlineData("https://maps.apple.com/?q=Ornek")]
    [InlineData("https://yandex.com.tr/maps/-/CDabc")]
    public void Harita_baglantilari_kabul_edilir(string adres) => Assert.Equal(adres, Gecerli(harita: adres).Harita);

    [Theory]
    [InlineData("http://maps.app.goo.gl/AbCdEf123")]
    [InlineData("https://evil.example.com/maps")]
    [InlineData("javascript:alert(1)")]
    [InlineData("https://maps.google.com.evil.example/x")]
    public void Harita_disi_ya_da_guvensiz_baglanti_reddedilir(string adres) => Assert.NotNull(Hata(harita: adres));

    [Fact]
    public void Wifi_ve_rezervasyon_kurallari()
    {
        Assert.NotNull(Hata(sifre: "gizli123"));                       // ağ adı olmadan şifre olmaz
        Assert.NotNull(Hata(wifi: new string('a', IletisimBilgisi.WifiAdSiniri + 1)));
        Assert.NotNull(Hata(wifi: "Ag", sifre: new string('a', IletisimBilgisi.WifiSifreSiniri + 1)));
        Assert.NotNull(Hata(rez: true));                               // numara olmadan rezervasyon olmaz
        Assert.Equal("", Gecerli(wifi: "Misafir").WifiSifre);          // şifresiz ağ olabilir
        Assert.True(Gecerli(tel: "0212 555 44 33", rez: true).RezervasyonVar);
    }

    [Fact]
    public void Adresler_ve_gosterim_dogru_kurulur()
    {
        var b = Gecerli(ig: "ornek.kafe", wa: "0532 123 45 67", tel: "+49 151 2345 6789", rez: true);
        Assert.Equal("https://www.instagram.com/ornek.kafe/", b.InstagramAdresi);
        Assert.Equal("https://wa.me/905321234567", b.WhatsappAdresi);
        Assert.Equal("tel:+4915123456789", b.TelefonAdresi);
        Assert.Equal("https://wa.me/905321234567?text=Merhaba%20rezervasyon", b.RezervasyonAdresi("Merhaba rezervasyon"));
        Assert.Equal("tel:+902125554433", Gecerli(tel: "0212 555 44 33", rez: true).RezervasyonAdresi("x"));
        Assert.Equal("0532 123 45 67", IletisimBilgisi.NumaraGoster("905321234567"));
        Assert.Equal("+4915123456789", IletisimBilgisi.NumaraGoster("4915123456789"));
    }

    [Fact]
    public void Json_gidip_gelir_bos_bilgi_bos_yazilir_bozuk_json_bos_okunur()
    {
        var b = Gecerli(ig: "ornek.kafe", wa: "05321234567", harita: "https://maps.app.goo.gl/x1", wifi: "Misafir", sifre: "cay-simit", rez: true);
        Assert.Equal(b, IletisimBilgisi.Coz(b.Yaz()));
        Assert.Equal("", IletisimBilgisi.Bos.Yaz());
        Assert.False(IletisimBilgisi.Coz("").Dolu);
        Assert.False(IletisimBilgisi.Coz("{bozuk").Dolu);
        Assert.False(IletisimBilgisi.Coz(null).Dolu);
    }

    [Fact]
    public void Yeni_isletmede_karsilama_alanlari_bos_gelir()
    {
        Assert.False(_isletme.Baglantilar.Dolu);
        Assert.Null(_isletme.KapakVideo);
        Assert.Null(_isletme.KapakAfis);
        Assert.False(_isletme.KapakKategori);
    }

    [Fact]
    public void Panelden_kaydedilenler_menude_okunur()
    {
        var b = Gecerli(ig: "ornek.kafe", wa: "0532 123 45 67", wifi: "Misafir", rez: true);
        _panel.IletisimKaydet(_isletme.Id, b);
        _panel.KapakKategoriKaydet(_isletme.Id, true);
        _panel.KapakVideoKaydet(_isletme.Id, "abcdefabcdefabcdefabcdef.mp4", "abcdefabcdefabcdefabcdef.jpg");

        var i = _menu.IsletmeBul(DemoVeri.Slug)!;
        Assert.Equal(b, i.Baglantilar);
        Assert.True(i.KapakKategori);
        Assert.Equal("abcdefabcdefabcdefabcdef.mp4", i.KapakVideo);
        Assert.Equal("abcdefabcdefabcdefabcdef.jpg", i.KapakAfis);
        Assert.Equal(b, _menu.IsletmeBul(_isletme.Id)!.Baglantilar);

        _panel.KapakVideoKaydet(_isletme.Id, null, null);
        _panel.IletisimKaydet(_isletme.Id, IletisimBilgisi.Bos);
        var j = _menu.IsletmeBul(DemoVeri.Slug)!;
        Assert.Null(j.KapakVideo);
        Assert.Null(j.KapakAfis);
        Assert.False(j.Baglantilar.Dolu);
    }

    [Fact]
    public void Video_turu_dosya_basligindan_anlasilir()
    {
        var mp4 = new byte[32]; "ftyp"u8.CopyTo(mp4.AsSpan(4));
        var webm = new byte[32]; new byte[] { 0x1A, 0x45, 0xDF, 0xA3 }.CopyTo(webm, 0);
        var jpg = new byte[32]; new byte[] { 0xFF, 0xD8, 0xFF }.CopyTo(jpg, 0);
        Assert.Equal(".mp4", GorselDeposu.VideoUzantisi(mp4));
        Assert.Equal(".webm", GorselDeposu.VideoUzantisi(webm));
        Assert.Null(GorselDeposu.VideoUzantisi(jpg));
        Assert.Null(GorselDeposu.VideoUzantisi(new byte[6]));
    }

    [Fact]
    public void Video_adi_gorsel_alanlarina_yazilamaz()
    {
        Assert.True(GorselDeposu.VideoMu("abcdefabcdefabcdefabcdef.mp4"));
        Assert.True(GorselDeposu.VideoMu("abcdefabcdefabcdefabcdef.webm"));
        Assert.False(GorselDeposu.GecerliAd("abcdefabcdefabcdefabcdef.mp4"));
        Assert.False(GorselDeposu.GecerliAd("../abcdef.jpg"));
    }

    [Fact]
    public void Yeni_menu_metinleri_her_dilde_var()
    {
        string[] anahtarlar = ["Ara", "Yol tarifi", "Haritada aç", "Merhaba, rezervasyon yapmak istiyorum.", "Rezervasyon", "İletişim",
            "Bize ulaşın", "Ağ adı", "Şifre", "Şifresiz", "Kopyalandı ✓", "Şifreyi kopyala"];
        foreach (var a in anahtarlar)
        {
            Assert.True(MenuSozlugu.EnEk.ContainsKey(a), $"en: {a}");
            foreach (var (dil, sozluk) in MenuSozlugu.Diller)
                Assert.True(sozluk.ContainsKey(a), $"{dil}: {a}");
        }
    }

    [Fact]
    public void Wifi_qr_metni_standart_bicimde_ve_kacirilmis()
    {
        Assert.Equal("WIFI:T:WPA;S:Kafe_Misafir;P:cay-simit;;", Gecerli(wifi: "Kafe_Misafir", sifre: "cay-simit").WifiQrMetni);
        Assert.Equal("WIFI:T:nopass;S:Kafe;;", Gecerli(wifi: "Kafe").WifiQrMetni);
        Assert.Equal(@"WIFI:T:WPA;S:A\;B\,C;P:x\:y\\z\"";;", Gecerli(wifi: "A;B,C", sifre: "x:y\\z\"").WifiQrMetni);
    }
}
