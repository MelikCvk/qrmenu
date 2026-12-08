using QrMenu.Services;

namespace QrMenu.Pages;

/// <summary>Tanıtım sitesinin ana sayfası; içerik yönetimdeki "Site" ekranından gelir.</summary>
public class IndexModel(MenuDeposu menu, SiteDeposu site) : SiteSayfaModel(menu, site)
{
    public void OnGet()
    {
        var s = Oku();
        Hazirla(s.Bolumler, s.SeoBaslik, s.SeoAciklama, "/");
    }
}
