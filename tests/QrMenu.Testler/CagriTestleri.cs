using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

public sealed class CagriTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "qrmenu-test-" + Guid.NewGuid().ToString("N"));
    // 2026-12-07 12:00 Türkiye saati
    private readonly FakeTimeProvider _zaman = new(new DateTimeOffset(2026, 12, 7, 9, 0, 0, TimeSpan.Zero));
    private readonly MenuDeposu _menu;
    private readonly CagriServisi _cagrilar;
    private readonly Isletme _isletme;
    private readonly Masa _masa;

    public CagriTestleri()
    {
        var yollar = new VeriYollari(_klasor);
        var db = new Veritabani(yollar);
        db.Hazirla();
        DemoVeri.GerekirseOlustur(db, yollar, _zaman, NullLogger.Instance);
        _menu = new MenuDeposu(db);
        _cagrilar = new CagriServisi(db, _zaman);

        var satir = File.ReadAllLines(yollar.DemoBaglantilariDosyasi).First(s => s.TrimStart().StartsWith("Masa 1 "));
        var anahtar = satir[(satir.LastIndexOf('/') + 1)..];
        (_isletme, _masa) = _menu.MasaBul(DemoVeri.Slug, anahtar)!.Value;
    }

    [Fact]
    public void Ayni_masada_acik_cagri_varken_yenisi_acilmaz()
    {
        var ilk = Assert.IsType<CagriSonucu.Olusturuldu>(_cagrilar.Olustur(_isletme, _masa, CagriTuru.Garson));
        var ikinci = Assert.IsType<CagriSonucu.ZatenVar>(_cagrilar.Olustur(_isletme, _masa, CagriTuru.Garson));
        Assert.Equal(ilk.Cagri.Id, ikinci.Cagri.Id);

        // Farklı tür ayrı çağrıdır
        Assert.IsType<CagriSonucu.Olusturuldu>(_cagrilar.Olustur(_isletme, _masa, CagriTuru.Hesap));
    }

    [Fact]
    public void Tanitim_masasinda_her_cagri_yenidir_bekleme_yoktur()
    {
        var yollar = new VeriYollari(_klasor);
        var satir = File.ReadAllLines(yollar.DemoBaglantilariDosyasi).First(s => s.TrimStart().StartsWith($"Masa {DemoVeri.VitrinMasasi} "));
        var (isletme, vitrin) = _menu.MasaBul(DemoVeri.Slug, satir[(satir.LastIndexOf('/') + 1)..])!.Value;

        var ilk = Assert.IsType<CagriSonucu.Olusturuldu>(_cagrilar.Olustur(isletme, vitrin, CagriTuru.Garson)).Cagri;
        var ikinci = Assert.IsType<CagriSonucu.Olusturuldu>(_cagrilar.Olustur(isletme, vitrin, CagriTuru.Garson)).Cagri;
        Assert.NotEqual(ilk.Id, ikinci.Id);
        var (acik, biten) = _cagrilar.Liste(isletme.Id);
        Assert.Single(acik, c => c.Masa == DemoVeri.VitrinMasasi); // eskisi kapandı
        Assert.Contains(biten, c => c.Id == ilk.Id);

        _cagrilar.Ilerle(isletme.Id, ikinci.Id);
        _cagrilar.Ilerle(isletme.Id, ikinci.Id);
        Assert.IsType<CagriSonucu.Olusturuldu>(_cagrilar.Olustur(isletme, vitrin, CagriTuru.Garson)); // bekleme yok
    }

    [Fact]
    public void Kapanan_cagridan_sonra_60_sn_beklenir()
    {
        var c = Assert.IsType<CagriSonucu.Olusturuldu>(_cagrilar.Olustur(_isletme, _masa, CagriTuru.Garson)).Cagri;
        _cagrilar.Ilerle(_isletme.Id, c.Id);
        _cagrilar.Ilerle(_isletme.Id, c.Id);

        _zaman.Advance(TimeSpan.FromSeconds(20));
        var bekle = Assert.IsType<CagriSonucu.Bekle>(_cagrilar.Olustur(_isletme, _masa, CagriTuru.Garson));
        Assert.Equal(40, bekle.Saniye);

        _zaman.Advance(TimeSpan.FromSeconds(41));
        Assert.IsType<CagriSonucu.Olusturuldu>(_cagrilar.Olustur(_isletme, _masa, CagriTuru.Garson));
    }

    [Fact]
    public void Yanitsiz_cagri_10_dk_sonra_kendiliginden_kapanir()
    {
        var c = Assert.IsType<CagriSonucu.Olusturuldu>(_cagrilar.Olustur(_isletme, _masa, CagriTuru.Garson)).Cagri;

        _zaman.Advance(TimeSpan.FromMinutes(9));
        Assert.Equal(CagriDurumu.Bekliyor, _cagrilar.Durum(c.Id, _masa.Id)!.Durum);

        _zaman.Advance(TimeSpan.FromMinutes(1) + TimeSpan.FromSeconds(1));
        Assert.Equal(CagriDurumu.ZamanAsimi, _cagrilar.Durum(c.Id, _masa.Id)!.Durum);

        var (acik, biten) = _cagrilar.Liste(_isletme.Id);
        Assert.Empty(acik);
        Assert.Single(biten);
        Assert.Null(_cagrilar.Ilerle(_isletme.Id, c.Id));
    }

    [Fact]
    public void Baska_isletmenin_garsonu_cagriyi_ilerletemez()
    {
        var c = Assert.IsType<CagriSonucu.Olusturuldu>(_cagrilar.Olustur(_isletme, _masa, CagriTuru.Garson)).Cagri;
        Assert.Null(_cagrilar.Ilerle(_isletme.Id + 999, c.Id));
        Assert.Equal(CagriDurumu.Bekliyor, _cagrilar.Durum(c.Id, _masa.Id)!.Durum);
    }

    [Fact]
    public void Kapali_isletmeye_cagri_yapilamaz()
    {
        // Şu an 12:00; işletme 18:00–02:00 arası açık
        var kapali = _isletme with { Acilis = "18:00", Kapanis = "02:00" };
        Assert.IsType<CagriSonucu.IsletmeKapali>(_cagrilar.Olustur(kapali, _masa, CagriTuru.Garson));
    }

    [Fact]
    public void QR_anahtari_baska_isletmenin_adresiyle_kullanilamaz()
    {
        Assert.Null(_menu.MasaBul("baska-kafe", _masa.Anahtar));
        Assert.Null(_menu.MasaBul(DemoVeri.Slug, _masa.Anahtar + "x"));
    }

    [Theory]
    [InlineData("08:00", "23:00", "07:59", false)]
    [InlineData("08:00", "23:00", "08:00", true)]
    [InlineData("08:00", "23:00", "23:00", false)]
    [InlineData("18:00", "02:00", "23:30", true)]
    [InlineData("18:00", "02:00", "01:59", true)]
    [InlineData("18:00", "02:00", "02:00", false)]
    [InlineData("18:00", "02:00", "12:00", false)]
    [InlineData(null, null, "04:00", true)]
    public void Calisma_saati(string? acilis, string? kapanis, string simdi, bool acik) =>
        Assert.Equal(acik, Saat.AcikMi(acilis, kapanis, TimeOnly.Parse(simdi)));

    [Theory]
    [InlineData(65000, "₺650")]
    [InlineData(150000, "₺1.500")]
    [InlineData(12550, "₺125,50")]
    public void Fiyat_bicimi(long kurus, string beklenen) => Assert.Equal(beklenen, Saat.Fiyat(kurus));

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_klasor, true); } catch (IOException) { }
    }
}
