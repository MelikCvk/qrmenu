using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

/// <summary>Kampanya duyurusu: geçerli kodla yayınlanır, görünümler birlikte seçilir, kod durdurulunca kendiliğinden kalkar.</summary>
public sealed class KampanyaDuyurusuTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "qrmenu-test-" + Guid.NewGuid().ToString("N"));
    private readonly FakeTimeProvider _zaman = new(new DateTimeOffset(2026, 12, 27, 9, 0, 0, TimeSpan.Zero));
    private readonly OdemeDeposu _odeme;
    private readonly KampanyaDuyurusuDeposu _kampanya;

    public KampanyaDuyurusuTestleri()
    {
        var yollar = new VeriYollari(_klasor);
        var db = new Veritabani(yollar);
        db.Hazirla();
        _odeme = new OdemeDeposu(db, new HesapDeposu(db, yollar, _zaman, NullLogger<HesapDeposu>.Instance), _zaman);
        _kampanya = new KampanyaDuyurusuDeposu(db, _odeme);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_klasor, true); } catch { }
    }

    private string? Kaydet(params string[] bicim) =>
        _kampanya.Kaydet(true, bicim, "ikisi", "Yeni üyelere özel %15", "Kodu kopyalayın", "yeni15", "Hemen üye ol", "/kayit/deneme");

    [Fact]
    public void Kodsuz_yayinlanmaz_gecerli_kodla_sirali_gorunumler_gelir()
    {
        Assert.NotNull(Kaydet("pencere")); // kod yok
        Assert.Null(_kampanya.Getir("site"));
        Assert.Null(_odeme.KuponEkle("YENI15", "yuzde", "15", "", "", ""));
        Assert.NotNull(Kaydet());                    // görünüm seçilmedi
        Assert.NotNull(Kaydet("serit", "kayan"));    // iki üst bant birden olmaz
        var surum = _kampanya.Oku().Surum;
        Assert.Null(Kaydet("serit", "pencere"));
        var d = _kampanya.Getir("site")!;
        Assert.Equal(["pencere", "serit"], d.Bicimler); // sıra sabit: önce pencere
        Assert.Equal("YENI15", d.Kod);
        Assert.Equal("%15 indirim", d.KuponAciklama);
        Assert.NotEqual(surum, d.Surum);             // kaydedince yeniden görünsün
        Assert.NotNull(_kampanya.Getir("panel"));
    }

    [Fact]
    public void Kod_durdurulunca_ve_yer_disinda_gosterilmez()
    {
        Assert.Null(_odeme.KuponEkle("YENI15", "yuzde", "15", "", "", ""));
        Assert.Null(_kampanya.Kaydet(true, ["kose"], "site", "Yeni üyelere özel", "", "YENI15", "", ""));
        Assert.NotNull(_kampanya.Getir("site"));
        Assert.Null(_kampanya.Getir("panel"));
        _odeme.KuponAktif(_odeme.Kuponlar().Single().Id, false);
        Assert.Null(_kampanya.Getir("site"));
    }
}
