using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Yonetim;

/// <summary>Yönetici şifresini unuttuysa: kod App_Data/sifre-sifirlama-kodu.txt dosyasına yazılır (Plesk Dosya Yöneticisi).</summary>
public class SifremiUnuttumModel(HesapDeposu hesap, GirisSiniri sinir) : PageModel
{
    [BindProperty] public string Kod { get; set; } = "";
    [BindProperty] public string KullaniciAdi { get; set; } = "";
    [BindProperty] public string Sifre { get; set; } = "";
    [BindProperty] public string SifreTekrar { get; set; } = "";
    public string? Hata { get; private set; }

    public IActionResult OnGet()
    {
        if (!hesap.YoneticiKurulduMu) return Redirect("/yonetim/kurulum");
        hesap.YoneticiSifirlamaKoduHazirla();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!hesap.YoneticiKurulduMu) return Redirect("/yonetim/kurulum");
        var ip = "sifirla:" + Oturum.Ip(HttpContext);
        if (sinir.Sinir.KilitliMi(ip)) { Hata = "Çok fazla hatalı deneme. 15 dakika sonra tekrar deneyin."; return Page(); }
        if (Sifre != SifreTekrar) { Hata = "Şifreler aynı değil."; return Page(); }
        Hata = hesap.YoneticiSifirla(Kod, KullaniciAdi, Sifre, out var ad);
        if (Hata is not null)
        {
            if (Hata.StartsWith("Kod")) sinir.Sinir.Hata(ip);
            hesap.YoneticiSifirlamaKoduHazirla(); // süresi dolduysa yenisi hazır olsun
            return Page();
        }
        sinir.Sinir.Temizle(ip);
        sinir.Sinir.Temizle("yonetim:" + Oturum.Ip(HttpContext)); // giriş kilidi de kalksın
        await Oturum.YoneticiGirisi(HttpContext, ad!, hesap.YoneticiDamgasi()!);
        return Redirect("/yonetim");
    }
}
