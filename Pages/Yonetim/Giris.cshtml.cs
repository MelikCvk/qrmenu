using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Yonetim;

public class GirisModel(HesapDeposu hesap, GirisSiniri sinir) : PageModel
{
    [BindProperty] public string KullaniciAdi { get; set; } = "";
    [BindProperty] public string Sifre { get; set; } = "";
    public string? Hata { get; private set; }
    public bool IsletmeHesabi { get; private set; }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync(string? returnUrl)
    {
        var ip = "yonetim:" + Oturum.Ip(HttpContext);
        if (sinir.Sinir.KilitliMi(ip)) { Hata = "Çok fazla hatalı deneme. 15 dakika sonra tekrar deneyin."; return Page(); }
        if (hesap.YoneticiDogrula(KullaniciAdi, Sifre) is not { } damga)
        {
            if (hesap.IsletmeEpostasiMi(KullaniciAdi))
            {
                // İşletme hesabı yanlış sayfaya yazıldı: şifre burada hiç denenmediği için hatalı deneme sayılmaz
                IsletmeHesabi = true;
                return Page();
            }
            sinir.Sinir.Hata(ip);
            Hata = "Kullanıcı adı ya da şifre hatalı.";
            return Page();
        }
        sinir.Sinir.Temizle(ip);
        await Oturum.YoneticiGirisi(HttpContext, KullaniciAdi.Trim(), damga);
        return Redirect(Oturum.GuvenliDonus(returnUrl, "/yonetim"));
    }
}
