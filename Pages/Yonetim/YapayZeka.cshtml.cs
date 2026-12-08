using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Yonetim;

/// <summary>Otomatik İngilizce çeviri için Claude API anahtarı. Anahtar bir daha gösterilmez; yalnızca değiştirilir ya da silinir.</summary>
public class YapayZekaModel(YapayZekaAyari ayar) : PageModel
{
    [BindProperty] public string Anahtar { get; set; } = "";
    public bool AnahtarVar => ayar.AnahtarVar;
    public string? Hata { get; private set; }
    public string? Mesaj => TempData["Mesaj"] as string;

    public void OnGet() { }

    public IActionResult OnPost()
    {
        Hata = ayar.Kaydet(Anahtar);
        Anahtar = "";
        if (Hata is not null) return Page();
        TempData["Mesaj"] = "Anahtar şifrelenip kaydedildi. İşletmeler artık menülerini tek düğmeyle çevirebilir.";
        return RedirectToPage();
    }

    public IActionResult OnPostSil()
    {
        ayar.Sil();
        TempData["Mesaj"] = "Anahtar silindi; otomatik çeviri kapandı.";
        return RedirectToPage();
    }
}
