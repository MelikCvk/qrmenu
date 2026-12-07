using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Yonetim;

public class IndexModel(HesapDeposu hesap) : PageModel
{
    public IReadOnlyList<IsletmeSatiri> Isletmeler { get; private set; } = [];
    [BindProperty] public string Ad { get; set; } = "";
    [BindProperty] public string Slug { get; set; } = "";
    public string? Hata { get; private set; }

    public void OnGet() => Isletmeler = hesap.Isletmeler();

    public IActionResult OnPost()
    {
        if (hesap.IsletmeEkle(Ad, Slug, out var hata) is not { } yeni)
        {
            Hata = hata;
            Isletmeler = hesap.Isletmeler();
            return Page();
        }
        // Anahtar yalnızca bir kez gösterilir; veritabanında özeti durur
        TempData["YeniAnahtar"] = yeni.Anahtar;
        return Redirect($"/yonetim/isletme/{yeni.Id}");
    }

    /// <summary>Örnek Kafe'nin panelini aç: ana sayfadaki telefon ve tüm demolar bu menüden kopyalanır.</summary>
    public async Task<IActionResult> OnPostOrnek()
    {
        if (hesap.OrnekKullanicisi() is not { } k) { Hata = "Örnek Kafe bulunamadı."; OnGet(); return Page(); }
        await Oturum.IsletmeGirisi(HttpContext, k, hatirla: false, ornek: true);
        return Redirect("/panel");
    }
}
