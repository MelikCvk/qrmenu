using Microsoft.Extensions.Hosting;
using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

/// <summary>Anlık haber: değişiklik bekleyeni hemen uyandırır, başka işletme ve masa etkilenmez, kapanışta istek bırakılır.</summary>
public sealed class DegisimTestleri
{
    private sealed class Omur : IHostApplicationLifetime
    {
        public readonly CancellationTokenSource Kapanis = new();
        public CancellationToken ApplicationStarted => default;
        public CancellationToken ApplicationStopping => Kapanis.Token;
        public CancellationToken ApplicationStopped => default;
        public void StopApplication() => Kapanis.Cancel();
    }

    private static readonly TimeSpan Uzun = TimeSpan.FromSeconds(30), Kisa = TimeSpan.FromMilliseconds(80), Sinir = TimeSpan.FromSeconds(5);
    private readonly Omur _omur = new();
    private readonly Degisim _d;
    public DegisimTestleri() => _d = new(_omur);

    [Fact]
    public async Task Degisiklik_ekrani_ve_masadaki_misafiri_uyandirir()
    {
        var (ekran, masa) = (Degisim.Isletme(1), Degisim.Masa(1, "7"));
        var (s1, s2) = (await _d.Bekle(ekran, null, default), await _d.Bekle(masa, null, default));
        var (b1, b2) = (_d.Bekle(ekran, s1, default, Uzun), _d.Bekle(masa, s2, default, Uzun));
        Assert.False(b1.IsCompleted || b2.IsCompleted);
        _d.Bildir(1, "7");
        Assert.NotEqual(s1, await b1.WaitAsync(Sinir));
        Assert.NotEqual(s2, await b2.WaitAsync(Sinir));
    }

    [Fact]
    public async Task Istekler_arasinda_olan_degisiklik_kacmaz()
    {
        var s = await _d.Bekle(Degisim.Isletme(1), null, default);
        _d.Bildir(1, "7");
        Assert.NotEqual(s, await _d.Bekle(Degisim.Isletme(1), s, default, Uzun).WaitAsync(Sinir));
    }

    [Fact]
    public async Task Baska_isletme_ve_masa_uyanmaz_sure_dolunca_ayni_surum_doner()
    {
        foreach (var k in new[] { Degisim.Isletme(2), Degisim.Masa(1, "8") })
        {
            var s = await _d.Bekle(k, null, default);
            _d.Bildir(1, "7");
            Assert.Equal(s, await _d.Bekle(k, s, default, Kisa));
        }
    }

    [Fact]
    public async Task Site_kapanirken_bekleyen_istek_birakilir()
    {
        var s = await _d.Bekle(Degisim.Isletme(1), null, default);
        var b = _d.Bekle(Degisim.Isletme(1), s, default, Uzun);
        _omur.StopApplication();
        Assert.Equal(s, await b.WaitAsync(Sinir));
    }
}
