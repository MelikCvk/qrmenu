using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

public sealed class DemoTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "qrmenu-test-" + Guid.NewGuid().ToString("N"));
    private readonly FakeTimeProvider _zaman = new(new DateTimeOffset(2026, 12, 7, 9, 0, 0, TimeSpan.Zero));
    private readonly Veritabani _db;
    private readonly DemoPanel _demo;
    private readonly MenuDeposu _menu;
    private readonly PanelDeposu _panel;
    private readonly HesapDeposu _hesap;
    private readonly long _sablon;

    public DemoTestleri()
    {
        var yollar = new VeriYollari(_klasor);
        _db = new Veritabani(yollar);
        _db.Hazirla();
        DemoVeri.GerekirseOlustur(_db, yollar, _zaman, NullLogger.Instance);
        _demo = new DemoPanel(_db, _zaman, NullLogger<DemoPanel>.Instance);
        _menu = new MenuDeposu(_db);
        _panel = new PanelDeposu(_db);
        _hesap = new HesapDeposu(_db, yollar, _zaman, NullLogger<HesapDeposu>.Instance);
        _sablon = _menu.IsletmeBul(DemoVeri.Slug)!.Id;
    }

    [Fact]
    public void Kopya_menuyu_ve_masalari_yeni_kodlarla_kopyalar()
    {
        var (k, bitis) = _demo.Olustur(DemoVeri.Slug)!.Value;
        Assert.Equal(_zaman.GetUtcNow().AddHours(2).ToUnixTimeMilliseconds(), bitis);

        var kopya = _menu.IsletmeBul(k.IsletmeId)!;
        Assert.StartsWith("demo-", kopya.Slug);
        Assert.True(kopya.Aktif);

        var asil = _panel.Menu(_sablon);
        var yeni = _panel.Menu(k.IsletmeId);
        Assert.Equal(asil.Select(c => (c.Ad, c.Urunler.Count)), yeni.Select(c => (c.Ad, c.Urunler.Count)));
        Assert.DoesNotContain(yeni, c => asil.Any(a => a.Id == c.Id));

        var asilMasalar = _menu.Masalar(_sablon);
        var yeniMasalar = _menu.Masalar(k.IsletmeId);
        Assert.Equal(asilMasalar.Select(m => m.Ad), yeniMasalar.Select(m => m.Ad));
        Assert.Empty(asilMasalar.Select(m => m.Anahtar).Intersect(yeniMasalar.Select(m => m.Anahtar)));
        Assert.NotEqual(_menu.IsletmeBul(_sablon)!.GarsonAnahtari, kopya.GarsonAnahtari);

        Assert.True(_hesap.OturumGecerliMi(k.Id, k.IsletmeId, k.Damga));
    }

    [Fact]
    public void Kopyadaki_degisiklik_asil_orneke_dokunmaz_ve_cikista_silinir()
    {
        var (k, _) = _demo.Olustur(DemoVeri.Slug)!.Value;
        var kategori = _panel.Menu(k.IsletmeId)[0];
        Assert.True(_panel.KategoriSil(k.IsletmeId, kategori.Id));
        Assert.Equal(_panel.Menu(_sablon).Count - 1, _panel.Menu(k.IsletmeId).Count);

        Assert.True(_demo.Sil(k.IsletmeId));
        Assert.Null(_menu.IsletmeBul(k.IsletmeId));
        Assert.False(_hesap.OturumGecerliMi(k.Id, k.IsletmeId, k.Damga));
        Assert.Equal(4, _panel.Menu(_sablon).Count);
    }

    [Fact]
    public void Sil_gercek_isletmeyi_silmez()
    {
        Assert.False(_demo.Sil(_sablon));
        Assert.NotNull(_menu.IsletmeBul(_sablon));
    }

    [Fact]
    public void Suresi_dolan_demo_temizlenir()
    {
        var (eski, _) = _demo.Olustur(DemoVeri.Slug)!.Value;
        _zaman.Advance(TimeSpan.FromMinutes(90));
        var (yeni, _) = _demo.Olustur(DemoVeri.Slug)!.Value;
        _zaman.Advance(TimeSpan.FromMinutes(31));

        Assert.Equal(1, _demo.Temizle());
        Assert.Null(_menu.IsletmeBul(eski.IsletmeId));
        Assert.NotNull(_menu.IsletmeBul(yeni.IsletmeId));
        Assert.NotNull(_menu.IsletmeBul(_sablon));
    }

    [Fact]
    public void Ip_basina_saatte_bes_demo()
    {
        for (var i = 0; i < 5; i++) Assert.True(_demo.HakKullan("1.2.3.4"));
        Assert.False(_demo.HakKullan("1.2.3.4"));
        Assert.True(_demo.HakKullan("5.6.7.8"));
        _zaman.Advance(TimeSpan.FromHours(1));
        Assert.True(_demo.HakKullan("1.2.3.4"));
    }

    [Fact]
    public void Demolar_yonetici_listesinde_gorunmez_ve_demo_oneki_ayrilmis()
    {
        var (k, _) = _demo.Olustur(DemoVeri.Slug)!.Value;
        Assert.DoesNotContain(_hesap.Isletmeler(), i => i.Id == k.IsletmeId);
        Assert.Null(_hesap.IsletmeEkle("Sahte", "demo-sahte", out var hata));
        Assert.NotNull(hata);
    }

    [Fact]
    public void Demo_kullanicisi_sifreyle_giris_yapamaz()
    {
        var (k, _) = _demo.Olustur(DemoVeri.Slug)!.Value;
        Assert.Null(_hesap.KullaniciDogrula(k.Eposta, "!", out _));
        Assert.Null(_hesap.KullaniciDogrula(k.Eposta, "herhangi-bir-sifre", out _));
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_klasor, true); } catch (IOException) { }
    }
}
