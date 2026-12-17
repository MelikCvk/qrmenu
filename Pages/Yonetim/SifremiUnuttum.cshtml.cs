using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Yonetim;

/// <summary>Yönetici şifresini unuttuysa: kod App_Data/sifre-sifirlama-kodu.txt dosyasına yazılır (Plesk Dosya Yöneticisi).</summary>
public class SifremiUnuttumModel(HesapDeposu hesap, GirisSiniri sinir, SistemEpostalari eposta) : PageModel
{
    [BindProperty] public string Kod { get; set; } = "";
    [BindProperty] public string KullaniciAdi { get; set; } = "";
    [BindProperty] public string Sifre { get; set; } = "";
    [BindProperty] public string SifreTekrar { get; set; } = "";
    public string? Hata { get; private set; }
    /// <summary>Kurtarma e-postası tanımlı ve gönderim açıksa maskeli adres (ör. m***@gmail.com).</summary>
    public string? EpostaIpucu { get; private set; }

    public IActionResult OnGet()
    {
        if (!hesap.YoneticiKurulduMu) return Redirect("/yonetim/kurulum");
        KodHazirla();
        return Page();
    }

    /// <summary>Yeni kod üretildiyse kurtarma e-postasına da gönderir (kod 30 dk geçerli: kendiliğinden sınırlı).</summary>
    private void KodHazirla()
    {
        var kod = hesap.YoneticiSifirlamaKoduHazirla();
        var adres = hesap.YoneticiEpostasi();
        if (adres.Length == 0 || !eposta.Hazir) return;
        var at = adres.IndexOf('@');
        EpostaIpucu = adres[..Math.Min(1, at)] + "***" + adres[at..];
        if (kod is not null) eposta.YoneticiKodu(adres, kod);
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
            KodHazirla(); // süresi dolduysa yenisi hazır olsun
            return Page();
        }
        sinir.Sinir.Temizle(ip);
        sinir.Sinir.Temizle("yonetim:" + Oturum.Ip(HttpContext)); // giriş kilidi de kalksın
        await Oturum.YoneticiGirisi(HttpContext, ad!, hesap.YoneticiDamgasi()!);
        return Redirect("/yonetim");
    }
}
