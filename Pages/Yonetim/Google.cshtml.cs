using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Yonetim;

/// <summary>Google ile giriş ayarı: OAuth Client ID ve gizli anahtar (gizli anahtar sayfada gösterilmez).</summary>
public class GoogleModel(GoogleGirisi google) : PageModel
{
    public bool Hazir => google.Hazir;
    public string DonusAdresi => google.DonusAdresi;
    [BindProperty] public string IstemciId { get; set; } = "";
    [BindProperty] public string Gizli { get; set; } = "";
    public string? Hata { get; private set; }
    public string? Mesaj => TempData["Mesaj"] as string;

    public void OnGet() => IstemciId = google.IstemciId;

    public IActionResult OnPost()
    {
        Hata = google.Kaydet(IstemciId, Gizli);
        if (Hata is not null) return Page();
        TempData["Mesaj"] = google.Hazir ? "Kaydedildi: giriş sayfasında “Google ile giriş yap” düğmesi çıktı." : "Google ile giriş kapatıldı.";
        return RedirectToPage();
    }
}
