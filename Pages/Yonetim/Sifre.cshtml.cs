using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Yonetim;

public class SifreModel(HesapDeposu hesap) : PageModel
{
    [BindProperty] public string Mevcut { get; set; } = "";
    [BindProperty] public string Yeni { get; set; } = "";
    [BindProperty] public string YeniTekrar { get; set; } = "";
    public string? Hata { get; private set; }
    public bool Tamam { get; private set; }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if (Yeni != YeniTekrar) { Hata = "Yeni şifreler aynı değil."; return Page(); }
        Hata = hesap.YoneticiSifreDegistir(Mevcut, Yeni);
        if (Hata is not null) return Page();
        // Bu cihazda oturum açık kalsın; diğer cihazlar damga değiştiği için çıkış yapar
        await Oturum.YoneticiGirisi(HttpContext, User.Identity!.Name!, hesap.YoneticiDamgasi()!);
        Tamam = true;
        return Page();
    }
}
