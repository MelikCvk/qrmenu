using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

/// <summary>İstatistik, Google yorum bağlantısı ve ek diller.</summary>
public sealed class YeniOzellikTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "qrmenu-test-" + Guid.NewGuid().ToString("N"));
    // 2026-12-07 12:00 Türkiye saati
    private readonly FakeTimeProvider _zaman = new(new DateTimeOffset(2026, 12, 7, 9, 0, 0, TimeSpan.Zero));
    private readonly Veritabani _db;
    private readonly MenuDeposu _menu;
    private readonly Isletme _isletme;

    public YeniOzellikTestleri()
    {
        var yollar = new VeriYollari(_klasor);
        _db = new Veritabani(yollar);
        _db.Hazirla();
        DemoVeri.GerekirseOlustur(_db, yollar, _zaman, NullLogger.Instance);
        _menu = new MenuDeposu(_db);
        _isletme = _menu.IsletmeBul(DemoVeri.Slug)!;
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_klasor, true); } catch { }
    }

    private Istatistik Yeni() => new(_db, _zaman, NullLogger<Istatistik>.Instance);

    [Fact]
    public void Istatistik_ziyaretleri_ve_urun_bakislarini_raporlar()
    {
        var ist = Yeni();
        var urun = _menu.Menu(_isletme.Id).SelectMany(k => k.Urunler).First();
        ist.Ziyaret(_isletme.Id, masali: true);
        ist.Ziyaret(_isletme.Id, masali: false);
        ist.Olay(_isletme.Id, Istatistik.UrunOlayi, urun.Id);
        ist.Olay(_isletme.Id, Istatistik.UrunOlayi, urun.Id);
        ist.Olay(_isletme.Id, Istatistik.YorumOlayi);

        _zaman.Advance(TimeSpan.FromDays(1));
        ist.Ziyaret(_isletme.Id, masali: false);

        var r = ist.Rapor(_isletme.Id);
        Assert.Equal(1, r.Bugun);
        Assert.Equal(3, r.Son7);
        Assert.Equal(3, r.Son30);
        Assert.Equal(1, r.Masadan30);
        Assert.Equal(14, r.Gunler.Count);
        Assert.Equal(new DateOnly(2026, 12, 8), r.Gunler[^1].Gun);
        Assert.Equal(2, r.Gunler[^2].Sayi);
        Assert.Equal(12, r.YogunSaat);
        var enCok = Assert.Single(r.EnCokBakilan);
        Assert.Equal(urun.Id, enCok.Id);
        Assert.Equal(2, enCok.Sayi);
        Assert.Equal(1, r.YorumTiklama30);

        // Tekrar yazmak sayıları ikiye katlamaz
        ist.Yaz();
        Assert.Equal(3, ist.Rapor(_isletme.Id).Son30);
    }

    [Fact]
    public void Istatistik_baska_isletmeye_karismaz_ve_bos_rapor_sifirdir()
    {
        var ist = Yeni();
        ist.Ziyaret(_isletme.Id, false);
        ist.Ziyaret(999_999, false); // olmayan işletme yazılmaz, hata da vermez
        var r = ist.Rapor(123_456);
        Assert.Equal(0, r.Son30);
        Assert.Null(r.YogunSaat);
        Assert.Empty(r.EnCokBakilan);
        Assert.Equal(1, ist.Rapor(_isletme.Id).Son30);
    }

    [Theory]
    [InlineData("Mozilla/5.0 (iPhone) Safari", null, false)]
    [InlineData("", null, true)]
    [InlineData("Googlebot/2.1", null, true)]
    [InlineData("WhatsApp/2.23", null, true)]
    [InlineData("Mozilla/5.0 Chrome", "prefetch", true)]
    public void Botlar_ve_on_yuklemeler_sayilmaz(string ua, string? amac, bool beklenen)
    {
        var c = new DefaultHttpContext();
        c.Request.Headers.UserAgent = ua;
        if (amac is not null) c.Request.Headers["Sec-Purpose"] = amac;
        Assert.Equal(beklenen, Istatistik.SayilmazMi(c.Request));
    }

    [Theory]
    [InlineData("https://g.page/r/abc/review", "https://g.page/r/abc/review")]
    [InlineData("g.page/r/abc/review", "https://g.page/r/abc/review")]
    [InlineData("http://search.google.com/local/writereview?placeid=X", "https://search.google.com/local/writereview?placeid=X")]
    [InlineData("https://maps.app.goo.gl/xyz", "https://maps.app.goo.gl/xyz")]
    [InlineData("https://www.google.com.tr/maps/place/X", "https://www.google.com.tr/maps/place/X")]
    public void Google_yorum_adresi_kabul_edilir(string girilen, string beklenen)
    {
        Assert.Null(PanelDeposu.YorumAdresiHatasi(girilen, out var temiz));
        Assert.Equal(beklenen, temiz);
    }

    [Theory]
    [InlineData("https://kotu.com/review")]
    [InlineData("https://google.com.kotu.com/x")]
    [InlineData("javascript:alert(1)")]
    [InlineData("https://notgoogle.com/x")]
    public void Google_disi_yorum_adresi_reddedilir(string girilen) =>
        Assert.NotNull(PanelDeposu.YorumAdresiHatasi(girilen, out _));

    [Fact]
    public void Google_yorum_adresi_kaydedilir_ve_bos_birakilinca_kalkar()
    {
        var panel = new PanelDeposu(_db);
        Assert.Null(panel.GoogleYorumKaydet(_isletme.Id, "g.page/r/abc/review"));
        Assert.Equal("https://g.page/r/abc/review", _menu.IsletmeBul(_isletme.Id)!.GoogleYorum);
        Assert.Null(panel.GoogleYorumKaydet(_isletme.Id, ""));
        Assert.Equal("", _menu.IsletmeBul(_isletme.Id)!.GoogleYorum);
    }

    [Fact]
    public void Ek_dil_listesi_gecersizleri_atar_ve_sirayi_sabitler()
    {
        Assert.Equal(["ar", "de"], MenuDili.Coz("de, xx, ar,AR,en,tr"));
        Assert.Equal("ar,de", MenuDili.Temizle(["de", "ar", "en", "zz"]));
        Assert.Empty(MenuDili.Coz(""));
        Assert.True(MenuDili.SagdanMi("ar"));
        Assert.False(MenuDili.SagdanMi("de"));
    }

    [Fact]
    public void Ingilizce_ceviriler_degismedi_ek_diller_sozlukten_gelir()
    {
        Assert.Equal("Categories", Ceviri.M("en", "Kategoriler"));
        Assert.Equal("Kategoriler", Ceviri.M("tr", "Kategoriler"));
        foreach (var d in MenuDili.Liste)
        {
            Assert.True(Ceviri.Gecerli(d.Kod));
            Assert.False(string.IsNullOrWhiteSpace(Ceviri.M(d.Kod, "Kategoriler")));
            Assert.NotEqual("Kategoriler", Ceviri.M(d.Kod, "Kategoriler"));
        }
        Assert.False(Ceviri.Gecerli("xx"));
    }
}
