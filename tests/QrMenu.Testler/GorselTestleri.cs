using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

public sealed class GorselTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "qrmenu-test-" + Guid.NewGuid().ToString("N"));
    private readonly FakeTimeProvider _zaman = new(new DateTimeOffset(2026, 12, 7, 9, 0, 0, TimeSpan.Zero));
    private readonly VeriYollari _yollar;
    private readonly GorselDeposu _gorseller;
    private readonly PanelDeposu _panel;
    private readonly MenuDeposu _menu;
    private readonly DemoPanel _demo;
    private readonly long _a, _b, _urunA;

    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, (byte)'J', (byte)'F', (byte)'I', (byte)'F', 0, 1, 1, 0, 0, 1];
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52];
    private static readonly byte[] Webp = "RIFF\x10\0\0\0WEBPVP8 \0\0"u8.ToArray();

    public GorselTestleri()
    {
        _yollar = new VeriYollari(_klasor);
        var db = new Veritabani(_yollar);
        db.Hazirla();
        DemoVeri.GerekirseOlustur(db, _yollar, _zaman, NullLogger.Instance);
        var hesap = new HesapDeposu(db, _yollar, _zaman, NullLogger<HesapDeposu>.Instance);
        _a = hesap.IsletmeEkle("A Kafe", "a-kafe", out _)!.Value.Id;
        _b = hesap.IsletmeEkle("B Kafe", "b-kafe", out _)!.Value.Id;
        _gorseller = new GorselDeposu(_yollar, db, _zaman, NullLogger<GorselDeposu>.Instance);
        _panel = new PanelDeposu(db);
        _menu = new MenuDeposu(db);
        _demo = new DemoPanel(db, _zaman, NullLogger<DemoPanel>.Instance);
        _panel.KategoriEkle(_a, "Tatlı");
        var k = _panel.Menu(_a)[0].Id;
        _panel.UrunKaydet(_a, null, new UrunBilgisi("Kek", "", 10000, "", "", true, k), out _urunA);
    }

    private static IFormFile Dosya(byte[] veri, string ad = "foto.jpg") =>
        new FormFile(new MemoryStream(veri), 0, veri.Length, "gorsel", ad);

    [Fact]
    public async Task Tur_icerikten_anlasilir_uzantiya_guvenilmez()
    {
        Assert.EndsWith(".jpg", (await _gorseller.Kaydet(_a, Dosya(Jpeg, "x.png"))).Ad);
        Assert.EndsWith(".png", (await _gorseller.Kaydet(_a, Dosya(Png))).Ad);
        Assert.EndsWith(".webp", (await _gorseller.Kaydet(_a, Dosya(Webp))).Ad);

        var (ad, hata) = await _gorseller.Kaydet(_a, Dosya("<svg onload=alert(1)>....."u8.ToArray(), "x.jpg"));
        Assert.Null(ad);
        Assert.NotNull(hata);
        Assert.NotNull((await _gorseller.Kaydet(_a, Dosya(new byte[GorselDeposu.AzamiBoyut + 1]))).Hata);
    }

    [Theory]
    [InlineData("../qrmenu.db")]
    [InlineData("..%2Fqrmenu.db")]
    [InlineData("abc.jpg")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaa.svg")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAA.jpg")]
    public void Gecersiz_ad_dosya_bulmaz(string ad) => Assert.Null(_gorseller.Bul(ad));

    [Fact]
    public async Task Kaydedilen_dosya_bulunur()
    {
        var (ad, _) = await _gorseller.Kaydet(_a, Dosya(Webp));
        Assert.Equal("image/webp", _gorseller.Bul(ad!)!.Value.Tur);
    }

    [Fact]
    public async Task Urun_gorseli_yalnizca_kendi_isletmesinde_degisir()
    {
        var (ad, _) = await _gorseller.Kaydet(_a, Dosya(Jpeg));
        Assert.False(_panel.UrunGorseli(_b, _urunA, ad));
        Assert.Null(_panel.Urun(_a, _urunA)!.Gorsel);
        Assert.True(_panel.UrunGorseli(_a, _urunA, ad));
        Assert.Equal(ad, _panel.Urun(_a, _urunA)!.Gorsel);
    }

    [Fact]
    public async Task Kullanilmayan_eski_dosyalar_temizlenir()
    {
        var (kullanilan, _) = await _gorseller.Kaydet(_a, Dosya(Jpeg));
        var (logo, _) = await _gorseller.Kaydet(_a, Dosya(Png));
        var (yetim, _) = await _gorseller.Kaydet(_a, Dosya(Webp));
        _panel.UrunGorseli(_a, _urunA, kullanilan);
        _panel.LogoKaydet(_a, logo);

        // Yeni yüklenen (henüz kaydedilmemiş) dosya hemen silinmez
        foreach (var f in Directory.GetFiles(_yollar.GorselKlasoru)) File.SetLastWriteTimeUtc(f, _zaman.GetUtcNow().UtcDateTime);
        Assert.Equal(0, _gorseller.Temizle());

        _zaman.Advance(TimeSpan.FromHours(2));
        Assert.Equal(1, _gorseller.Temizle());
        Assert.NotNull(_gorseller.Bul(kullanilan!));
        Assert.NotNull(_gorseller.Bul(logo!));
        Assert.Null(_gorseller.Bul(yetim!));
    }

    [Fact]
    public async Task Saatte_en_fazla_60_yukleme()
    {
        for (var i = 0; i < GorselDeposu.SaatlikYukleme; i++) Assert.Null((await _gorseller.Kaydet(_a, Dosya(Jpeg))).Hata);
        Assert.NotNull((await _gorseller.Kaydet(_a, Dosya(Jpeg))).Hata);
        Assert.Null((await _gorseller.Kaydet(_b, Dosya(Jpeg))).Hata);
    }

    [Fact]
    public async Task Menu_ve_demo_kopyasi_fotograflari_tasir()
    {
        var sablon = _menu.IsletmeBul(DemoVeri.Slug)!;
        var (ad, _) = await _gorseller.Kaydet(sablon.Id, Dosya(Jpeg));
        var urun = _panel.Menu(sablon.Id)[0].Urunler[0];
        _panel.UrunGorseli(sablon.Id, urun.Id, ad);
        _panel.LogoKaydet(sablon.Id, ad);

        Assert.Equal(ad, _menu.Menu(sablon.Id)[0].Urunler[0].Gorsel);
        Assert.Equal(ad, _menu.IsletmeBul(DemoVeri.Slug)!.Logo);

        var (k, _) = _demo.Olustur(DemoVeri.Slug)!.Value;
        Assert.Equal(ad, _menu.Menu(k.IsletmeId)[0].Urunler[0].Gorsel);
        Assert.Equal(ad, _menu.IsletmeBul(k.IsletmeId)!.Logo);

        // Demo silinince paylaşılan dosya kalır (asıl örnek hâlâ kullanıyor)
        _demo.Sil(k.IsletmeId);
        _zaman.Advance(TimeSpan.FromHours(2));
        foreach (var f in Directory.GetFiles(_yollar.GorselKlasoru)) File.SetLastWriteTimeUtc(f, DateTime.UtcNow.AddDays(-1));
        _gorseller.Temizle();
        Assert.NotNull(_gorseller.Bul(ad!));
    }

    [Fact]
    public void Ornek_kafe_illustrasyonlari_bir_kez_eklenir()
    {
        var kaynak = Path.Combine(_klasor, "kaynak");
        Directory.CreateDirectory(kaynak);
        File.WriteAllBytes(Path.Combine(kaynak, "latte.jpg"), Jpeg);
        File.WriteAllBytes(Path.Combine(kaynak, "logo.png"), Png);
        var db = new Veritabani(_yollar);

        DemoVeri.GorselleriEkle(db, _yollar, _gorseller, kaynak, NullLogger.Instance);
        var ornek = _menu.IsletmeBul(DemoVeri.Slug)!;
        var latte = _menu.Menu(ornek.Id).SelectMany(k => k.Urunler).Single(u => u.Ad == "Latte");
        Assert.NotNull(latte.Gorsel);
        Assert.NotNull(ornek.Logo);

        // Panelden kaldırılan görsel yeniden başlatmada geri gelmez
        _panel.UrunGorseli(ornek.Id, latte.Id, null);
        DemoVeri.GorselleriEkle(db, _yollar, _gorseller, kaynak, NullLogger.Instance);
        Assert.Null(_menu.Menu(ornek.Id).SelectMany(k => k.Urunler).Single(u => u.Ad == "Latte").Gorsel);
    }

    [Fact]
    public void Illustrasyonlu_eski_kurulum_fotograflarla_guncellenir()
    {
        var kaynak = Path.Combine(_klasor, "kaynak2");
        Directory.CreateDirectory(kaynak);
        var db = new Veritabani(_yollar);
        var ornek = _menu.IsletmeBul(DemoVeri.Slug)!;
        var latte = _menu.Menu(ornek.Id).SelectMany(k => k.Urunler).Single(u => u.Ad == "Latte");
        var eskiGorsel = _gorseller.IceAktar(Png)!;
        _panel.UrunGorseli(ornek.Id, latte.Id, eskiGorsel);
        File.WriteAllText(Path.Combine(_yollar.Kok, "ornek-gorseller.v1"), "eski");
        File.WriteAllBytes(Path.Combine(kaynak, "latte.jpg"), Jpeg);

        DemoVeri.GorselleriEkle(db, _yollar, _gorseller, kaynak, NullLogger.Instance);
        var yeni = _menu.Menu(ornek.Id).SelectMany(k => k.Urunler).Single(u => u.Ad == "Latte").Gorsel;
        Assert.NotNull(yeni);
        Assert.NotEqual(eskiGorsel, yeni);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_klasor, true); } catch (IOException) { }
    }
}
