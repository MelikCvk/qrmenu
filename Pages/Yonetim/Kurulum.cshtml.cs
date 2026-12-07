using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Yonetim;

/// <summary>İlk açılışta yönetici hesabı. Kod: App_Data/kurulum-kodu.txt (Plesk Dosya Yöneticisi).</summary>
public class KurulumModel(HesapDeposu hesap, GirisSiniri sinir) : PageModel
{
    [BindProperty] public string Kod { get; set; } = "";
    [BindProperty] public string KullaniciAdi { get; set; } = "";
    [BindProperty] public string Sifre { get; set; } = "";
    [BindProperty] public string SifreTekrar { get; set; } = "";
    public string? Hata { get; private set; }

    public IActionResult OnGet() => hesap.YoneticiKurulduMu ? Redirect("/yonetim") : Page();

    public async Task<IActionResult> OnPostAsync()
    {
        if (hesap.YoneticiKurulduMu) return Redirect("/yonetim");
        var ip = "kurulum:" + Oturum.Ip(HttpContext);
        if (sinir.Sinir.KilitliMi(ip)) { Hata = "Çok fazla hatalı deneme. 15 dakika sonra tekrar deneyin."; return Page(); }
        if (Sifre != SifreTekrar) { Hata = "Şifreler aynı değil."; return Page(); }

        Hata = hesap.YoneticiKur(Kod, KullaniciAdi, Sifre);
        if (Hata is not null)
        {
            if (Hata == "Kurulum kodu hatalı.") sinir.Sinir.Hata(ip);
            return Page();
        }
        await Oturum.YoneticiGirisi(HttpContext, KullaniciAdi.Trim(), hesap.YoneticiDamgasi()!);
        return Redirect("/yonetim");
    }
}
