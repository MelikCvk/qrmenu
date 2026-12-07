using Microsoft.AspNetCore.Mvc;
using QrMenu.Services;

namespace QrMenu.Pages.Panel;

/// <summary>Misafir menüsünün şablonu ve rengi; seçim yapılırken telefonda canlı önizleme.</summary>
public class GorunumModel(PanelDeposu panel, MenuDeposu menu) : PanelSayfasi
{
    public Isletme Isletme { get; private set; } = null!;
    [BindProperty] public string Sablon { get; set; } = Tema.VarsayilanSablon;
    [BindProperty] public string Renk { get; set; } = Tema.VarsayilanRenk;

    public void OnGet()
    {
        Isletme = menu.IsletmeBul(IsletmeId)!;
        (Sablon, Renk) = (Isletme.Sablon, Isletme.Renk);
    }

    public IActionResult OnPost()
    {
        Isletme = menu.IsletmeBul(IsletmeId)!;
        Hata = panel.GorunumKaydet(IsletmeId, Sablon, Renk);
        if (Hata is not null) return Page();
        var s = Tema.Sablonlar.First(x => x.Kod == Sablon).Ad;
        var r = Tema.Renkler.First(x => x.Kod == Renk).Ad;
        MesajVer($"Menünüz artık “{s}” şablonunda, {r.ToLower(new System.Globalization.CultureInfo("tr-TR"))} renkte.");
        return RedirectToPage();
    }
}
