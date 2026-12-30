using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

public sealed class OrnekMenuTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "qrmenu-test-" + Guid.NewGuid().ToString("N"));
    private readonly FakeTimeProvider _zaman = new(new DateTimeOffset(2026, 12, 7, 9, 0, 0, TimeSpan.Zero));

    public void Dispose() { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); try { Directory.Delete(_klasor, true); } catch (IOException) { } }

    [Fact]
    public void Ornek_kafe_bir_kez_zenginlesir_panelde_degistirilen_alana_dokunulmaz()
    {
        var yollar = new VeriYollari(_klasor);
        var db = new Veritabani(yollar);
        db.Hazirla();
        DemoVeri.GerekirseOlustur(db, yollar, _zaman, NullLogger.Instance);
        DemoVeri.IcerikGuncelle(db, yollar);
        var gorsel = new GorselDeposu(yollar, db, _zaman, NullLogger<GorselDeposu>.Instance);
        using (var b = db.Ac())
        using (var k = b.CreateCommand())
        {
            // Yönetici Menemen'in kalorisini kendisi girmiş
            k.CommandText = "UPDATE Urun SET Kalori = 999 WHERE Ad = 'Menemen'";
            k.ExecuteNonQuery();
        }
        DemoVeri.Zenginlestir(db, yollar, gorsel, Path.Combine(_klasor, "yok"), "905385564769", "", NullLogger.Instance);
        DemoVeri.Zenginlestir(db, yollar, gorsel, Path.Combine(_klasor, "yok"), "905385564769", "", NullLogger.Instance);

        var menu = new MenuDeposu(db);
        var i = menu.AktifIsletme(DemoVeri.Slug)!;
        var kategoriler = menu.Menu(i.Id);
        var urunler = kategoriler.SelectMany(k => k.Urunler).ToList();
        Assert.Equal(["Kahvaltı", "Öğle Menüsü", "Ana Yemekler", "Sıcak İçecekler", "Soğuk İçecekler", "Tatlılar"], kategoriler.Select(k => k.Ad));
        Assert.Equal(29, urunler.Count);
        Assert.Equal(urunler.Count, urunler.Select(u => u.Ad).Distinct().Count());
        Assert.All(urunler, u => Assert.NotNull(u.Kalori));
        Assert.Equal(999, urunler.First(u => u.Ad == "Menemen").Kalori);
        Assert.Equal("12:00-16:00", kategoriler.First(k => k.Ad == "Öğle Menüsü").Saat);
        var burger = urunler.First(u => u.Ad == "Ev Burgeri");
        Assert.Equal(2, PanelDeposu.OneriCoz(burger.Oneri).Count);
        Assert.Equal(2, Secenekler.Coz(burger.Secenek).Count);
        var iletisim = IletisimBilgisi.Coz(i.Iletisim);
        Assert.Equal("905385564769", iletisim.Whatsapp);
        Assert.True(iletisim.Rezervasyon);
        Assert.Equal("OrnekKafe-Misafir", iletisim.WifiAd);
        Assert.Equal(["ar", "ru", "de"], i.EkDilListesi);
    }
}
