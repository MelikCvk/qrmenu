using Microsoft.AspNetCore.Mvc;
using QrMenu.Services;

namespace QrMenu.Pages;

/// <summary>Arama motorları için anahtar kelimeli rehber sayfası (/rehber/{adres}).</summary>
public class RehberModel(MenuDeposu menu, SiteDeposu site) : SiteSayfaModel(menu, site)
{
    public IActionResult OnGet(string adres)
    {
        var s = Oku();
        if (s.Sayfalar?.FirstOrDefault(x => x.Gorunur && x.Adres == adres) is not { } sayfa) return NotFound();
        Hazirla(sayfa.Bolumler, sayfa.SeoBaslik.Length > 0 ? sayfa.SeoBaslik : sayfa.Ad, sayfa.SeoAciklama, "/rehber/" + sayfa.Adres);
        return Page();
    }
}
