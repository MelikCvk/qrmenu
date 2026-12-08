using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

public sealed class MarkaTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "qrmenu-marka-" + Guid.NewGuid().ToString("N"));
    private readonly MarkaAyari _marka;

    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52];

    public MarkaTestleri() => _marka = new MarkaAyari(new VeriYollari(_klasor), NullLogger<MarkaAyari>.Instance);

    public void Dispose() => Directory.Delete(_klasor, true);

    private string Bakim => File.ReadAllText(Path.Combine(_klasor, "bakim.htm"));

    private static FormFile Dosya(byte[] veri) => new(new MemoryStream(veri), 0, veri.Length, "Logo", "logo.png");

    [Fact]
    public void Acilista_varsayilan_guncelleme_sayfasi_yazilir()
    {
        Assert.Contains(System.Net.WebUtility.HtmlEncode(Marka.VarsayilanBakimBaslik), Bakim);
        Assert.Contains("<svg", Bakim);
    }

    [Fact]
    public void Kaydedilen_metinler_kodlanarak_sayfaya_yazilir()
    {
        Assert.Null(_marka.Kaydet("Deniz <b>", "Az sonra", "Bekleyin"));

        Assert.Contains("Deniz &lt;b&gt;", Bakim);
        Assert.Contains("<h1>Az sonra</h1>", Bakim);
        Assert.Equal("Az sonra", new MarkaAyari(new VeriYollari(_klasor), NullLogger<MarkaAyari>.Instance).Oku().BakimBaslik);
    }

    [Fact]
    public void Bos_ya_da_uzun_metin_reddedilir()
    {
        Assert.NotNull(_marka.Kaydet("", "Başlık", "Metin"));
        Assert.NotNull(_marka.Kaydet("Ad", new string('a', 81), "Metin"));
        Assert.Equal(Marka.VarsayilanMarka, _marka.Oku().MarkaAdi);
    }

    [Fact]
    public async Task Logo_sayfaya_gomulur_ve_kaldirilinca_varsayilana_doner()
    {
        Assert.Null(await _marka.LogoKaydet(Dosya(Png)));
        Assert.Equal("image/png", _marka.Logo()?.Tur);
        Assert.Contains("data:image/png;base64,", Bakim);

        _marka.LogoSil();
        Assert.Null(_marka.Logo());
        Assert.DoesNotContain("data:image", Bakim);
    }

    [Fact]
    public async Task Gorsel_olmayan_ya_da_buyuk_logo_reddedilir()
    {
        Assert.NotNull(await _marka.LogoKaydet(Dosya("<svg onload=alert(1)>"u8.ToArray())));
        Assert.NotNull(await _marka.LogoKaydet(Dosya(new byte[MarkaAyari.AzamiLogo + 1])));
        Assert.Null(_marka.Logo());
    }
}
