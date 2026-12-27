using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

/// <summary>Ekip (sahip/müdür) ve şubeler: mevcut hesaplar sahip olarak taşınır, son sahip korunur, çıkarılan oturumdan düşer.</summary>
public sealed class EkipTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "qrmenu-test-" + Guid.NewGuid().ToString("N"));
    private readonly FakeTimeProvider _zaman = new(new DateTimeOffset(2026, 12, 27, 9, 0, 0, TimeSpan.Zero));
    private readonly Veritabani _db;
    private readonly HesapDeposu _hesap;
    private readonly EkipDeposu _ekip;

    public EkipTestleri()
    {
        var yollar = new VeriYollari(_klasor);
        _db = new Veritabani(yollar);
        _db.Hazirla();
        _hesap = new HesapDeposu(_db, yollar, _zaman, NullLogger<HesapDeposu>.Instance);
        _ekip = new EkipDeposu(_db, _zaman, NullLogger<EkipDeposu>.Instance);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_klasor, true); } catch { }
    }

    private (long Id, Kullanici K) Isletme(string ad, string slug, string eposta, string sifre = "guclu-sifre-123")
    {
        var (id, a) = _hesap.IsletmeEkle(ad, slug, out _)!.Value;
        return (id, Assert.IsType<KayitSonucu.Basarili>(_hesap.KayitOl(a, "Ali Veli", eposta, sifre)).Kullanici);
    }

    [Fact]
    public void Kayitla_sahip_olur_ve_ikinci_isletme_ayni_hesaba_eklenir()
    {
        var (i1, k) = Isletme("Bir Kafe", "bir-kafe", "ali@example.com");
        Assert.Equal(EkipDeposu.Sahip, _ekip.Rol(k.Id, i1));
        var (i2, k2) = Isletme("İki Kafe", "iki-kafe", "ALI@example.com");
        Assert.Equal(k.Id, k2.Id);
        Assert.Equal(i2, k2.IsletmeId);
        Assert.Equal(2, _ekip.Isletmeleri(k.Id).Count);
        Assert.True(_hesap.OturumGecerliMi(k.Id, i1, k.Damga));
        Assert.True(_hesap.OturumGecerliMi(k.Id, i2, k.Damga));
        // girişte son açılan (varsayılan) işletme açılır
        Assert.Equal(i2, _hesap.KullaniciDogrula("ali@example.com", "guclu-sifre-123", out _)!.IsletmeId);
        _ekip.VarsayilanYap(k.Id, i1);
        Assert.Equal(i1, _hesap.KullaniciDogrula("ali@example.com", "guclu-sifre-123", out _)!.IsletmeId);
        // varsayılan işletme askıya alınırsa diğeri açılır
        using (var b = _db.Ac()) { using var c = b.CreateCommand(); c.CommandText = $"UPDATE Isletme SET Durum = 'askida' WHERE Id = {i1}"; c.ExecuteNonQuery(); }
        Assert.Equal(i2, _hesap.KullaniciDogrula("ali@example.com", "guclu-sifre-123", out var askida)!.IsletmeId);
        Assert.False(askida);
        Assert.False(_hesap.OturumGecerliMi(k.Id, i1, k.Damga));
    }

    [Fact]
    public void Davet_mudur_olarak_hesap_acar_son_sahip_korunur_cikarilan_duser()
    {
        var (i1, sahip) = Isletme("Bir Kafe", "bir-kafe", "ali@example.com");
        Assert.NotNull(_ekip.DavetOlustur(i1, "ali@example.com", EkipDeposu.Mudur, out _)); // zaten ekipte
        Assert.Null(_ekip.DavetOlustur(i1, "ayse@example.com", EkipDeposu.Mudur, out var kod));
        var d = _ekip.DavetBul(kod)!;
        Assert.Equal("Bir Kafe", d.IsletmeAdi);
        Assert.False(d.HesapVar);
        var mudur = Assert.IsType<KayitSonucu.Basarili>(_ekip.DavetleHesapAc(kod, "Ayşe Yıldız", "ayse-sifresi-1")).Kullanici;
        Assert.Equal(EkipDeposu.Mudur, _ekip.Rol(mudur.Id, i1));
        Assert.Null(_ekip.DavetBul(kod)); // bir kez kullanılır
        Assert.Equal(2, _ekip.Uyeler(i1).Count);

        Assert.NotNull(_ekip.RolDegistir(i1, sahip.Id, EkipDeposu.Mudur)); // tek sahip düşürülemez
        Assert.NotNull(_ekip.UyeCikar(i1, sahip.Id));                      // tek sahip çıkarılamaz
        Assert.Null(_ekip.RolDegistir(i1, mudur.Id, EkipDeposu.Sahip));
        Assert.Null(_ekip.RolDegistir(i1, sahip.Id, EkipDeposu.Mudur));    // artık iki sahip vardı

        Assert.True(_hesap.OturumGecerliMi(mudur.Id, i1, mudur.Damga));
        Assert.Null(_ekip.UyeCikar(i1, sahip.Id));
        Assert.False(_hesap.OturumGecerliMi(sahip.Id, i1, sahip.Damga));
        Assert.Null(_hesap.KullaniciDogrula("ali@example.com", "guclu-sifre-123", out _)); // başka işletmesi yoktu: hesap silindi
    }

    [Fact]
    public void Kayitli_kisi_daveti_kabul_eder_ve_isletme_silinince_hesabi_kalir()
    {
        var (i1, ali) = Isletme("Bir Kafe", "bir-kafe", "ali@example.com");
        var (i2, veli) = Isletme("İki Kafe", "iki-kafe", "veli@example.com");
        Assert.Null(_ekip.DavetOlustur(i1, "veli@example.com", EkipDeposu.Mudur, out var kod));
        Assert.True(_ekip.DavetBul(kod)!.HesapVar);
        Assert.False(_ekip.DavetKabul(kod, ali.Id));   // davet başkasının e-postasına
        Assert.True(_ekip.DavetKabul(kod, veli.Id));
        Assert.Equal(2, _ekip.Isletmeleri(veli.Id).Count);

        // Veli'nin varsayılanı Bir Kafe; Bir Kafe silinince hesabı İki Kafe ile kalır
        using (var b = _db.Ac()) { using var c = b.CreateCommand(); c.CommandText = $"DELETE FROM Isletme WHERE Id = {i1}"; c.ExecuteNonQuery(); }
        var giris = _hesap.KullaniciDogrula("veli@example.com", "guclu-sifre-123", out _);
        Assert.Equal(i2, giris!.IsletmeId);
        Assert.Null(_hesap.KullaniciDogrula("ali@example.com", "guclu-sifre-123", out _)); // tek işletmesi silinen hesap da silindi
    }
}
