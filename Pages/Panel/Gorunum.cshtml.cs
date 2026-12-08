using Microsoft.AspNetCore.Mvc;
using QrMenu.Services;

namespace QrMenu.Pages.Panel;

/// <summary>Misafir menüsünün şablonu ve rengi; seçim yapılırken telefonda canlı önizleme.</summary>
public class GorunumModel(PanelDeposu panel, MenuDeposu menu, GorselDeposu gorseller) : PanelSayfasi
{
    public Isletme Isletme { get; private set; } = null!;
    [BindProperty] public string Sablon { get; set; } = Tema.VarsayilanSablon;
    [BindProperty] public string Renk { get; set; } = Tema.VarsayilanRenk;
    [BindProperty] public string? Karsilama { get; set; }
    [BindProperty] public bool Ingilizce { get; set; }
    [BindProperty] public string? KarsilamaEn { get; set; }

    public void OnGet()
    {
        Isletme = menu.IsletmeBul(IsletmeId)!;
        (Sablon, Renk, Karsilama, Ingilizce, KarsilamaEn) = (Isletme.Sablon, Isletme.Renk, Isletme.Karsilama, Isletme.Ingilizce, Isletme.KarsilamaEn);
    }

    public IActionResult OnPost()
    {
        Isletme = menu.IsletmeBul(IsletmeId)!;
        Hata = panel.GorunumKaydet(IsletmeId, Sablon, Renk) ?? panel.KarsilamaKaydet(IsletmeId, Karsilama) ?? panel.DilKaydet(IsletmeId, Ingilizce, KarsilamaEn);
        if (Hata is not null) return Page();
        var s = Tema.Sablonlar.First(x => x.Kod == Sablon).Ad;
        var r = Tema.Renkler.First(x => x.Kod == Renk).Ad;
        MesajVer($"Menünüz artık “{s}” şablonunda, {r.ToLower(new System.Globalization.CultureInfo("tr-TR"))} renkte.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostKapakAsync(IFormFile? kapak, bool kaldir)
    {
        if (Demo) { TempData["Hata"] = "Demoda fotoğraf yükleme kapalı."; return RedirectToPage(); }
        if (kaldir)
        {
            panel.KapakKaydet(IsletmeId, null);
            MesajVer("Kapak fotoğrafı kaldırıldı; kapakta öne çıkan ürününüzün fotoğrafı görünür.");
            return RedirectToPage();
        }
        if (kapak is not { Length: > 0 }) { TempData["Hata"] = "Bir fotoğraf seçin."; return RedirectToPage(); }
        var (ad, hata) = await gorseller.Kaydet(IsletmeId, kapak);
        if (hata is not null) { TempData["Hata"] = hata; return RedirectToPage(); }
        panel.KapakKaydet(IsletmeId, ad);
        MesajVer("Kapak fotoğrafı kaydedildi.");
        return RedirectToPage();
    }
}
