using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages;

/// <summary>İşletme kullanıcısı: yöneticinin ürettiği tek kullanımlık bağlantıyla yeni şifre.</summary>
public class SifreYenileModel(HesapDeposu hesap, KayitSiniri sinir, SistemEpostalari eposta) : PageModel
{
    [BindProperty(SupportsGet = true, Name = "k")] public string Kod { get; set; } = "";
    [BindProperty] public string Sifre { get; set; } = "";
    [BindProperty] public string SifreTekrar { get; set; } = "";
    public string? Eposta { get; private set; }
    public string? Hata { get; private set; }

    public void OnGet() => Eposta = hesap.SifirlamaEpostasi(Kod);

    public async Task<IActionResult> OnPostAsync()
    {
        var ip = "sifre-yenile:" + Oturum.Ip(HttpContext);
        Eposta = hesap.SifirlamaEpostasi(Kod);
        if (sinir.Sinir.KilitliMi(ip)) { Hata = "Çok fazla hatalı deneme. 15 dakika sonra tekrar deneyin."; return Page(); }
        if (Eposta is null) { sinir.Sinir.Hata(ip); return Page(); }
        if (Sifre != SifreTekrar) { Hata = "Şifreler aynı değil."; return Page(); }
        Hata = hesap.KullaniciSifirla(Kod, Sifre, out var k);
        if (k is null) return Page();
        eposta.SifreDegisti(k.Eposta, k.AdSoyad);
        await Oturum.IsletmeGirisi(HttpContext, k, true);
        return Redirect("/panel");
    }
}
