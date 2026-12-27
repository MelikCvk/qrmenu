using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

/// <summary>SMS koduyla giriş: kod yalnız doğrulanmış numaraya gider, 5 dk geçerli, 5 deneme; sınırlar bakiyeyi korur.</summary>
public sealed class TelefonGirisiTestleri : IDisposable
{
    private sealed class SahteSms : ISmsGonderici
    {
        public List<(string No, string Metin)> Giden { get; } = [];
        public bool Hazir => true;
        public Task<string?> Gonder(string no, string metin, CancellationToken iptal = default) { Giden.Add((no, metin)); return Task.FromResult<string?>(null); }
        public string SonKod => System.Text.RegularExpressions.Regex.Match(Giden[^1].Metin, @"\d{6}").Value;
    }

    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "qrmenu-test-" + Guid.NewGuid().ToString("N"));
    private readonly FakeTimeProvider _zaman = new(new DateTimeOffset(2026, 12, 27, 9, 0, 0, TimeSpan.Zero));
    private readonly Veritabani _db;
    private readonly HesapDeposu _hesap;
    private readonly SahteSms _sms = new();
    private readonly TelefonGirisi _tel;

    public TelefonGirisiTestleri()
    {
        var yollar = new VeriYollari(_klasor);
        _db = new Veritabani(yollar);
        _db.Hazirla();
        _hesap = new HesapDeposu(_db, yollar, _zaman, NullLogger<HesapDeposu>.Instance);
        var ayar = new SmsAyari(_db, new EphemeralDataProtectionProvider());
        _tel = new TelefonGirisi(_db, _sms, ayar, new MarkaAyari(yollar, NullLogger<MarkaAyari>.Instance), _zaman, NullLogger<TelefonGirisi>.Instance);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_klasor, true); } catch { }
    }

    private Kullanici Hesap(string eposta = "ali@example.com", string tel = "0212 555 00 00") =>
        Assert.IsType<KayitSonucu.Basarili>(_hesap.DenemeAc("Kafe " + eposta[..3], "Ali Veli", eposta, tel, "guclu-sifre-123", 14)).Kullanici;

    [Theory]
    [InlineData("0532 123 45 67", "5321234567")]
    [InlineData("+90 (532) 123-45-67", "5321234567")]
    [InlineData("5321234567", "5321234567")]
    public void Numara_temizlenir(string girilen, string beklenen)
    {
        Assert.Null(TelefonGirisi.Temizle(girilen, out var no));
        Assert.Equal(beklenen, no);
    }

    [Theory]
    [InlineData("0212 555 00 00")] // sabit hat
    [InlineData("123")]
    [InlineData("+44 7700 900123")]
    public void Cep_olmayan_reddedilir(string girilen) => Assert.NotNull(TelefonGirisi.Temizle(girilen, out _));

    [Fact]
    public async Task Dogrula_bagla_ve_telefonla_gir()
    {
        var k = Hesap();
        Assert.Null(await _tel.KodGonder(TelefonGirisi.AmacDogrula, "5321234567", k.Id, "1.1.1.1"));
        Assert.Null(_tel.KodDogrula(TelefonGirisi.AmacDogrula, "5321234567", "000000" == _sms.SonKod ? "111111" : "000000")); // yanlış kod
        Assert.Equal(k.Id, _tel.KodDogrula(TelefonGirisi.AmacDogrula, "5321234567", _sms.SonKod));
        Assert.Null(_tel.KodDogrula(TelefonGirisi.AmacDogrula, "5321234567", _sms.SonKod)); // kod bir kez kullanılır
        Assert.Null(_tel.TelefonBagla(k.Id, "5321234567"));
        Assert.Equal("5321234567", _tel.KayitliTelefon(k.Id));

        _zaman.Advance(TimeSpan.FromMinutes(2));
        Assert.Null(await _tel.KodGonder(TelefonGirisi.AmacGiris, "5321234567", null, "1.1.1.1"));
        Assert.Contains("giris kodunuz", _sms.Giden[^1].Metin);
        Assert.Equal(k.Id, _tel.KodDogrula(TelefonGirisi.AmacGiris, "5321234567", _sms.SonKod));
        Assert.Equal(k.Id, _hesap.IdIleBul(k.Id, out var askida)!.Id);
        Assert.False(askida);

        // aynı numara başka hesaba bağlanamaz
        var k2 = Hesap("veli@example.com", "0212 555 00 01");
        Assert.NotNull(_tel.TelefonBagla(k2.Id, "5321234567"));
    }

    [Fact]
    public async Task Kayitsiz_numaraya_sms_gitmez_ama_basarili_gorunur()
    {
        Assert.Null(await _tel.KodGonder(TelefonGirisi.AmacGiris, "5329999999", null, "1.1.1.1"));
        Assert.Empty(_sms.Giden);
    }

    [Fact]
    public async Task Sure_deneme_ve_gonderim_sinirlari()
    {
        var k = Hesap();
        Assert.Null(await _tel.KodGonder(TelefonGirisi.AmacDogrula, "5321234567", k.Id, "1.1.1.1"));
        Assert.NotNull(await _tel.KodGonder(TelefonGirisi.AmacDogrula, "5321234567", k.Id, "1.1.1.1")); // 60 sn bekleme
        var kod = _sms.SonKod;
        for (var i = 0; i < TelefonGirisi.AzamiDeneme; i++) Assert.Null(_tel.KodDogrula(TelefonGirisi.AmacDogrula, "5321234567", "999999" == kod ? "888888" : "999999"));
        Assert.Null(_tel.KodDogrula(TelefonGirisi.AmacDogrula, "5321234567", kod)); // 5 hatadan sonra doğru kod da geçmez

        _zaman.Advance(TimeSpan.FromMinutes(1.1));
        Assert.Null(await _tel.KodGonder(TelefonGirisi.AmacDogrula, "5321234567", k.Id, "1.1.1.1"));
        _zaman.Advance(TimeSpan.FromMinutes(6));
        Assert.Null(_tel.KodDogrula(TelefonGirisi.AmacDogrula, "5321234567", _sms.SonKod)); // süresi doldu

        for (var i = 0; i < 3; i++) { _zaman.Advance(TimeSpan.FromMinutes(1.1)); Assert.Null(await _tel.KodGonder(TelefonGirisi.AmacDogrula, "5321234567", k.Id, "1.1.1.1")); }
        _zaman.Advance(TimeSpan.FromMinutes(1.1));
        Assert.Contains("çok sayıda", await _tel.KodGonder(TelefonGirisi.AmacDogrula, "5321234567", k.Id, "1.1.1.1")); // numara: saatte 5
    }
}
