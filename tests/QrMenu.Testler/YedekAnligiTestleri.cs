using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

public sealed class YedekAnligiTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "qrmenu-test-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void Tutarli_kopya_yazilir_ve_yenilenir()
    {
        var yollar = new VeriYollari(_klasor);
        var db = new Veritabani(yollar);
        db.Hazirla();
        var hesap = new HesapDeposu(db, yollar, new FakeTimeProvider(), NullLogger<HesapDeposu>.Instance);
        hesap.IsletmeEkle("Bir Kafe", "bir-kafe", out _);
        var anlik = new YedekAnligi(db, yollar, NullLogger<YedekAnligi>.Instance);

        Assert.True(anlik.Al());
        hesap.IsletmeEkle("İki Kafe", "iki-kafe", out _);
        Assert.True(anlik.Al()); // üzerine yazar
        Assert.False(File.Exists(anlik.Dosya + ".yeni"));

        using var b = new SqliteConnection($"Data Source={anlik.Dosya};Mode=ReadOnly;Pooling=False");
        b.Open();
        using var k = b.CreateCommand();
        k.CommandText = "PRAGMA integrity_check";
        Assert.Equal("ok", k.ExecuteScalar());
        k.CommandText = "SELECT COUNT(*) FROM Isletme WHERE Slug IN ('bir-kafe','iki-kafe')";
        Assert.Equal(2L, k.ExecuteScalar());
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try { Directory.Delete(_klasor, true); } catch (IOException) { }
    }
}
