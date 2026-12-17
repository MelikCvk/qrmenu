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

    [BindProperty] public string Eposta { get; set; } = "";
    public string? EpostaMesaji { get; private set; }

    public void OnGet() => Eposta = hesap.YoneticiEpostasi();

    public IActionResult OnPostEposta()
    {
        Hata = hesap.YoneticiEpostasiKaydet(Eposta);
        if (Hata is null) EpostaMesaji = Eposta.Trim().Length > 0
            ? "Kurtarma e-postası kaydedildi. Şifrenizi unutursanız sıfırlama kodu bu adrese de gider (Yönetim › E-posta ayarlıysa)."
            : "Kurtarma e-postası kaldırıldı.";
        return Page();
    }

    public async Task<IActionResult> OnPostSifreAsync()
    {
        Eposta = hesap.YoneticiEpostasi();
        if (Yeni != YeniTekrar) { Hata = "Yeni şifreler aynı değil."; return Page(); }
        Hata = hesap.YoneticiSifreDegistir(Mevcut, Yeni);
        if (Hata is not null) return Page();
        // Bu cihazda oturum açık kalsın; diğer cihazlar damga değiştiği için çıkış yapar
        await Oturum.YoneticiGirisi(HttpContext, User.Identity!.Name!, hesap.YoneticiDamgasi()!);
        Tamam = true;
        return Page();
    }
}
