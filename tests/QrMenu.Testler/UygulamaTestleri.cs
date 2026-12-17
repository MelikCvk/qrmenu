using System.Text.Json;
using Microsoft.AspNetCore.Http;
using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

public sealed class UygulamaTestleri
{
    [Theory]
    [InlineData("/panel", "panel")]
    [InlineData("/panel/menu", "panel")]
    [InlineData("/giris", "panel")]
    [InlineData("/kayit", "panel")]
    [InlineData("/sifre-yenile", "panel")]
    [InlineData("/yonetim", "yonetim")]
    [InlineData("/yonetim/giris", "yonetim")]
    public void Panel_ve_yonetim_sayfalari_kendi_uygulamasina_aittir(string yol, string kod) =>
        Assert.Equal(kod, Uygulama.Bul(new PathString(yol), "QR Menü")?.Kod);

    [Theory]
    [InlineData("/")]
    [InlineData("/ornek-kafe")]
    [InlineData("/ornek-kafe/m/abc")]
    [InlineData("/paneller")]
    [InlineData("/garson/ornek-kafe")] // garson ekranı kendini sayfada belirtir
    public void Tanitim_ve_menu_sayfalari_uygulama_degildir(string yol) =>
        Assert.Null(Uygulama.Bul(new PathString(yol), "QR Menü"));

    [Fact]
    public void Panel_bildirimi_marka_adini_ve_simgeleri_tasir()
    {
        using var j = JsonDocument.Parse(Uygulama.Manifest(Uygulama.Panel("Lezzet Menü")));
        var k = j.RootElement;
        Assert.Equal("Lezzet Menü Panel", k.GetProperty("name").GetString());
        Assert.Equal("/panel?kaynak=uygulama", k.GetProperty("start_url").GetString());
        Assert.Equal("standalone", k.GetProperty("display").GetString());
        Assert.Contains(k.GetProperty("icons").EnumerateArray(), i => i.GetProperty("purpose").GetString() == "maskable");
    }

    [Fact]
    public void Garson_bildirimi_gecerli_anahtari_acilis_adresine_ekler_gecersizi_eklemez()
    {
        var u = Uygulama.Garson("ornek-kafe", "Örnek Kafe", ozelAlan: false);
        string Baslangic(string? anahtar) => JsonDocument.Parse(Uygulama.Manifest(u, anahtar)).RootElement.GetProperty("start_url").GetString()!;
        Assert.Equal("/garson/ornek-kafe#nKzQJf4YFwq6bzaCK6LM4orc", Baslangic("nKzQJf4YFwq6bzaCK6LM4orc"));
        Assert.Equal("/garson/ornek-kafe", Baslangic(null));
        Assert.Equal("/garson/ornek-kafe", Baslangic("\"><script>"));
        Assert.Equal("/garson/ornek-kafe", JsonDocument.Parse(Uygulama.Manifest(u)).RootElement.GetProperty("scope").GetString());
    }

    [Fact]
    public void Ozel_alan_adinda_garson_ekrani_kisa_adrestedir() =>
        Assert.Equal("/garson", Uygulama.Garson("ornek-kafe", "Örnek Kafe", ozelAlan: true).Baslangic);

    [Fact]
    public void Her_acilis_gorseli_dosya_olarak_vardir()
    {
        var kok = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "wwwroot"));
        foreach (var gorsel in new[] { "qrmenu", "garson" })
        {
            var liste = Uygulama.AcilisGorselleri(gorsel).ToList();
            Assert.Equal(31, liste.Count);
            Assert.All(liste, g => Assert.True(File.Exists(Path.Combine(kok, g.Adres.TrimStart('/'))), g.Adres));
            foreach (var ek in new[] { "-192.png", "-512.png", "-maskable.png", "-apple.png" })
                Assert.True(File.Exists(Path.Combine(kok, "uygulama", gorsel + ek)), gorsel + ek);
        }
    }
}
