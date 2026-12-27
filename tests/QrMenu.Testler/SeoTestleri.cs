using Microsoft.AspNetCore.Http;
using QrMenu.Services;
using System.Text.Json;
using Xunit;

namespace QrMenu.Testler;

public sealed class SeoTestleri
{
    private static HttpRequest Istek()
    {
        var h = new DefaultHttpContext();
        h.Request.Scheme = "https";
        h.Request.Host = new HostString("qrmenu.cevikpos.com");
        return h.Request;
    }

    private static List<MenuKategori> Menu(int urun) =>
    [
        new(1, "Kahvaltı", [.. Enumerable.Range(1, urun).Select(i => new MenuUrun(i, $"Ürün {i}", "Açıklama </script>", 12550, i == 1 ? "Popüler" : "", "", Kalori: 300))]),
    ];

    [Fact]
    public void Menu_yapisal_verisi_fiyat_ve_kanonik_icerir_az_urunlu_menu_gizlenir()
    {
        var i = new Isletme(7, "liman", "Liman Kafe", "g", "08:00", "23:00", Iletisim: """{"tel":"905321112233"}""");
        Assert.False(MenuSeo.Indekslenir(Menu(MenuSeo.AzamiZayifUrun)));
        Assert.True(MenuSeo.Indekslenir(Menu(MenuSeo.AzamiZayifUrun + 1)));
        Assert.Equal("https://qrmenu.cevikpos.com/liman", MenuSeo.Kanonik(Istek(), i, "tr"));
        Assert.Equal("https://menu.liman.com/", MenuSeo.Kanonik(Istek(), i with { OzelAlan = "menu.liman.com" }, "tr"));
        Assert.EndsWith("?dil=en", MenuSeo.Kanonik(Istek(), i, "en"));
        Assert.True(MenuSeo.Aciklama(i, Menu(40)).Length <= 160);

        var json = MenuSeo.YapisalVeri(Istek(), i, Menu(6), "https://qrmenu.cevikpos.com/liman");
        Assert.DoesNotContain("</script>", json);
        var d = JsonDocument.Parse(json).RootElement;
        Assert.Equal("Restaurant", d.GetProperty("@type").GetString());
        Assert.Equal("+905321112233", d.GetProperty("telephone").GetString());
        var urun = d.GetProperty("hasMenu").GetProperty("hasMenuSection")[0].GetProperty("hasMenuItem")[0];
        Assert.Equal("125.5", urun.GetProperty("offers").GetProperty("price").GetString());
        Assert.Equal("TRY", urun.GetProperty("offers").GetProperty("priceCurrency").GetString());
    }

    [Fact]
    public void Surum7_derin_icerik_ve_yeni_sayfalar_bir_kez_eklenir_yoneticinin_silgisi_geri_gelmez()
    {
        var s = Site.Varsayilan();
        Assert.Null(Site.Denetle(s));
        var nedir = s.Sayfalar!.First(x => x.Adres == "qr-menu-nedir");
        Assert.Equal("cagri", nedir.Bolumler[^1].Tur);
        foreach (var adres in new[] { "ucretsiz-qr-menu", "qr-menu-fiyatlari", "qr-menu-programi", "karekod-menu", "menu-tasarimi" })
            Assert.Contains(s.Sayfalar!, x => x.Adres == adres);

        // Tekrar çalışınca çoğalmaz
        var sayi = s.Sayfalar!.Sum(x => x.Bolumler.Count);
        SiteRehber.Surum7(s);
        Assert.Equal(sayi, s.Sayfalar!.Sum(x => x.Bolumler.Count));

        // Eski sürümdeki içerik yükseltilince eklenir; yöneticinin sildiği sayfa sürüm 7'den sonra geri gelmez
        var eski = Site.Varsayilan();
        eski.Sayfalar!.RemoveAll(x => x.Adres == "karekod-menu");
        eski.SayfaSurumu = Site.GuncelSayfaSurumu;
        Site.Yukselt(eski);
        Assert.DoesNotContain(eski.Sayfalar!, x => x.Adres == "karekod-menu");
    }
}
