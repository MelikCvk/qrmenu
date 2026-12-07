using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages;

public class GirisModel(HesapDeposu hesap, GirisSiniri sinir) : PageModel
{
    [BindProperty] public string Eposta { get; set; } = "";
    [BindProperty] public string Sifre { get; set; } = "";
    [BindProperty] public bool Hatirla { get; set; } = true;
    public string? Hata { get; private set; }

    public IActionResult OnGet() =>
        User.Identity?.IsAuthenticated == true ? Redirect("/panel") : Page();

    public async Task<IActionResult> OnPostAsync(string? returnUrl)
    {
        var ip = "panel:" + Oturum.Ip(HttpContext);
        if (sinir.Sinir.KilitliMi(ip)) { Hata = "Çok fazla hatalı deneme. 15 dakika sonra tekrar deneyin."; return Page(); }
        var k = hesap.KullaniciDogrula(Eposta, Sifre, out var askida);
        if (askida) { Hata = "İşletmenizin hesabı askıya alınmış. Lütfen ÇevikPos ile iletişime geçin."; return Page(); }
        if (k is null)
        {
            sinir.Sinir.Hata(ip);
            Hata = "E-posta ya da şifre hatalı.";
            return Page();
        }
        sinir.Sinir.Temizle(ip);
        await Oturum.IsletmeGirisi(HttpContext, k, Hatirla);
        return Redirect(Oturum.GuvenliDonus(returnUrl, "/panel"));
    }
}
