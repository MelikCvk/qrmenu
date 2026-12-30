using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

/// <summary>Paketim: havale bilgileri, ödeme bildirimi, onay → süre uzar, ret.</summary>
public sealed class OdemeTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "qrmenu-test-" + Guid.NewGuid().ToString("N"));
    private readonly FakeTimeProvider _zaman = new(new DateTimeOffset(2026, 12, 19, 9, 0, 0, TimeSpan.Zero));
    private readonly Veritabani _db;
    private readonly MenuDeposu _menu;
    private readonly OdemeDeposu _odeme;
    private readonly Isletme _isletme;
    private const string GecerliIban = "TR330006100519786457841326"; // bilinen geçerli örnek

    public OdemeTestleri()
    {
        var yollar = new VeriYollari(_klasor);
        _db = new Veritabani(yollar);
        _db.Hazirla();
        DemoVeri.GerekirseOlustur(_db, yollar, _zaman, NullLogger.Instance);
        _menu = new MenuDeposu(_db);
        var hesap = new HesapDeposu(_db, yollar, _zaman, NullLogger<HesapDeposu>.Instance);
        _odeme = new OdemeDeposu(_db, hesap, _zaman);
        _isletme = _menu.IsletmeBul(DemoVeri.Slug)!;
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_klasor, true); } catch { }
    }

    private void SatisiAc() => Assert.Null(_odeme.BilgiKaydet(true, "500", "4990", "TR33 0006 1005 1978 6457 8413 26", "Melik Çevik", "Ziraat", ""));

    [Fact]
    public void Varsayilan_kapali_ve_fiyatlar_hazir()
    {
        var b = _odeme.Bilgi();
        Assert.False(b.Acik);
        Assert.False(b.Hazir);
        Assert.Equal(OdemeDeposu.VarsayilanAylik, b.Aylik);
        Assert.Equal(OdemeDeposu.VarsayilanYillik, b.Yillik);
    }

    [Theory]
    [InlineData("TR33 0006 1005 1978 6457 8413 26", true)]
    [InlineData("tr330006100519786457841326", true)]
    [InlineData("TR330006100519786457841327", false)] // sağlama hatalı
    [InlineData("DE89370400440532013000", false)]
    [InlineData("TR33", false)]
    public void Iban_dogrulanir(string girdi, bool gecerli)
    {
        Assert.Equal(gecerli, OdemeDeposu.IbanTemizle(girdi, out var iban) is null);
        if (gecerli) Assert.Equal(GecerliIban, iban);
    }

    [Fact]
    public void Satis_acilirken_iban_ve_alici_zorunlu()
    {
        Assert.NotNull(_odeme.BilgiKaydet(true, "500", "4990", "", "Ad", "", ""));
        Assert.NotNull(_odeme.BilgiKaydet(true, "500", "4990", GecerliIban, "", "", ""));
        Assert.NotNull(_odeme.BilgiKaydet(true, "0", "0", GecerliIban, "Ad", "", ""));
        Assert.NotNull(_odeme.BilgiKaydet(false, "abc", "4990", "", "", "", ""));
        Assert.Null(_odeme.BilgiKaydet(false, "500", "4990", "", "", "", ""));
        SatisiAc();
        var b = _odeme.Bilgi();
        Assert.True(b.Hazir);
        Assert.Equal(GecerliIban, b.Iban);
        Assert.Equal("TR33 0006 1005 1978 6457 8413 26", b.IbanGrupla);
        Assert.Equal(50000, b.Aylik);
        Assert.Equal(499000, b.Yillik);
    }

    [Fact]
    public void Gelir_onaylananlari_ay_ve_30_gun_olarak_toplar()
    {
        Assert.Equal((0L, 0, 0L), _odeme.Gelir());
        SatisiAc();
        Assert.Null(_odeme.Bildir(_isletme.Id, OdemePaketi.Aylik, "Ali Veli", "", out var id));
        Assert.Equal((0L, 0, 0L), _odeme.Gelir()); // bekleyen sayılmaz
        Assert.Null(_odeme.Onayla(id));
        Assert.Equal((50000L, 1, 50000L), _odeme.Gelir());
        Assert.Null(_odeme.Bildir(_isletme.Id, OdemePaketi.Aylik, "Ali Veli", "", out var id2));
        Assert.Null(_odeme.Reddet(id2, "Havale gelmedi"));
        Assert.Equal((50000L, 1, 50000L), _odeme.Gelir()); // reddedilen sayılmaz
        // Türkiye saatiyle yeni ay: bu ay sıfırlanır, son 30 gün korunur
        _zaman.SetUtcNow(new DateTimeOffset(2026, 12, 31, 21, 30, 0, TimeSpan.Zero)); // 1 Ocak 00:30 (TR)
        Assert.Equal((0L, 0, 50000L), _odeme.Gelir());
        _zaman.Advance(TimeSpan.FromDays(30));
        Assert.Equal((0L, 0, 0L), _odeme.Gelir());
    }

    [Fact]
    public void Kapaliyken_bildirim_yapilamaz()
    {
        Assert.NotNull(_odeme.Bildir(_isletme.Id, OdemePaketi.Aylik, "Ali Veli", "", out _));
    }

    [Fact]
    public void Bildirim_onaylaninca_sure_uzar_ve_ikinci_onay_etkisiz()
    {
        SatisiAc();
        Assert.NotNull(_odeme.Bildir(_isletme.Id, "haftalik", "Ali Veli", "", out _));
        Assert.NotNull(_odeme.Bildir(_isletme.Id, OdemePaketi.Yillik, "Al", "", out _));
        Assert.Null(_odeme.Bildir(_isletme.Id, OdemePaketi.Yillik, "Ali Veli", "Vergi no 123", out var id));
        // Bekleyen varken ikincisi açılmaz
        Assert.NotNull(_odeme.Bildir(_isletme.Id, OdemePaketi.Aylik, "Ali Veli", "", out _));
        Assert.Equal(1, _odeme.BekleyenSayisi());
        var o = Assert.Single(_odeme.Bekleyenler());
        Assert.Equal(499000, o.Tutar);
        Assert.Equal(_isletme.Ad, o.IsletmeAdi);

        Assert.Null(_odeme.Onayla(id));
        var bitis = _menu.IsletmeBul(_isletme.Id)!.Bitis;
        Assert.Equal(Saat.SimdiMs(_zaman) + (long)TimeSpan.FromDays(365).TotalMilliseconds, bitis);
        Assert.NotNull(_odeme.Onayla(id)); // çift tıklama iki kez uzatmaz
        Assert.Equal(bitis, _menu.IsletmeBul(_isletme.Id)!.Bitis);
        Assert.Equal(OdemeDurumu.Onaylandi, _odeme.Gecmis(_isletme.Id)[0].Durum);
        Assert.Equal(0, _odeme.BekleyenSayisi());

        // Yeni bildirim mevcut bitişin üstüne eklenir
        Assert.Null(_odeme.Bildir(_isletme.Id, OdemePaketi.Aylik, "Ali Veli", "", out var id2));
        Assert.Null(_odeme.Onayla(id2));
        Assert.Equal(bitis + (long)TimeSpan.FromDays(30).TotalMilliseconds, _menu.IsletmeBul(_isletme.Id)!.Bitis);
    }

    [Fact]
    public void Ret_sebebi_saklanir_ve_sure_degismez()
    {
        SatisiAc();
        var once = _menu.IsletmeBul(_isletme.Id)!.Bitis;
        Assert.Null(_odeme.Bildir(_isletme.Id, OdemePaketi.Aylik, "Ali Veli", "", out var id));
        Assert.Null(_odeme.Reddet(id, ""));
        var g = _odeme.Gecmis(_isletme.Id)[0];
        Assert.Equal(OdemeDurumu.Reddedildi, g.Durum);
        Assert.Equal("Ödeme hesabımızda görünmedi.", g.Sonuc);
        Assert.Equal(once, _menu.IsletmeBul(_isletme.Id)!.Bitis);
        Assert.NotNull(_odeme.Reddet(id, "x"));
        Assert.Single(_odeme.Sonuclananlar());
    }

    [Fact]
    public void Demo_kopyasi_odeme_bildiremez()
    {
        SatisiAc();
        var demo = new DemoPanel(_db, _zaman, NullLogger<DemoPanel>.Instance).Olustur(DemoVeri.Slug)!.Value;
        Assert.NotNull(_odeme.Bildir(demo.Kullanici.IsletmeId, OdemePaketi.Aylik, "Ali Veli", "", out _));
    }

    [Fact]
    public void Kupon_dogrulanir_ve_eklenir()
    {
        Assert.NotNull(_odeme.KuponEkle("ab", "yuzde", "10", "", "", ""));          // kısa
        Assert.NotNull(_odeme.KuponEkle("YENI15", "yuzde", "95", "", "", ""));      // %90 üstü
        Assert.NotNull(_odeme.KuponEkle("YENI15", "tutar", "0,5", "", "", ""));     // 1 ₺ altı
        Assert.NotNull(_odeme.KuponEkle("YENI15", "yuzde", "15", "", "2026-01-01", "")); // geçmiş
        Assert.Null(_odeme.KuponEkle(" yeni15 ", "yuzde", "15", "", "2027-01-31", "2"));
        Assert.NotNull(_odeme.KuponEkle("YENI15", "yuzde", "10", "", "", ""));      // aynı kod
        var k = Assert.Single(_odeme.Kuponlar());
        Assert.Equal("YENI15", k.Kod);
        Assert.Equal(75_00, k.Indirim(500_00));
    }

    [Fact]
    public void Kuponla_bildirim_indirimli_tutar_ve_sinir()
    {
        SatisiAc();
        Assert.Null(_odeme.KuponEkle("YILLIK500", "tutar", "500", "yillik", "", "1"));
        Assert.NotNull(_odeme.Bildir(_isletme.Id, OdemePaketi.Aylik, "Ali Veli", "", "YILLIK500", out _)); // pakete uymuyor
        Assert.NotNull(_odeme.Bildir(_isletme.Id, OdemePaketi.Yillik, "Ali Veli", "", "YOKKOD", out _));
        Assert.Null(_odeme.Bildir(_isletme.Id, OdemePaketi.Yillik, "Ali Veli", "", "yillik500", out var id));
        var o = _odeme.Bul(id)!;
        Assert.Equal(4_490_00, o.Tutar);
        Assert.Equal(500_00, o.Indirim);
        Assert.Equal("YILLIK500", o.Kupon);
        Assert.Equal("Bu indirim kodunun kullanım hakkı dolmuş.", _odeme.KuponBul("YILLIK500", OdemePaketi.Yillik, out _));
        Assert.Null(_odeme.Reddet(id, ""));                                           // ret hakkı geri verir
        Assert.Null(_odeme.KuponBul("YILLIK500", OdemePaketi.Yillik, out _));
        var kupon = _odeme.Kuponlar()[0];
        Assert.True(_odeme.KuponAktif(kupon.Id, false));
        Assert.NotNull(_odeme.KuponBul("YILLIK500", OdemePaketi.Yillik, out _));
    }

    [Fact]
    public void Kupon_suresi_dolunca_gecersiz()
    {
        Assert.Null(_odeme.KuponEkle("KIS", "yuzde", "20", "", "2026-12-20", ""));
        Assert.Null(_odeme.KuponBul("KIS", OdemePaketi.Aylik, out _));
        _zaman.Advance(TimeSpan.FromDays(3));
        Assert.Equal("Bu indirim kodunun süresi dolmuş.", _odeme.KuponBul("KIS", OdemePaketi.Aylik, out _));
    }
}
