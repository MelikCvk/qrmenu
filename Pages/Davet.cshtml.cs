using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages;

/// <summary>Ekip daveti: hesabı olan şifresiyle (ya da Google ile) kabul eder, olmayan ad + şifreyle hesap açar.</summary>
public class DavetModel(EkipDeposu ekip, HesapDeposu hesap, GirisSiniri sinir, GoogleGirisi google) : PageModel
{
    [BindProperty(SupportsGet = true, Name = "k")] public string Kod { get; set; } = "";
    [BindProperty] public string AdSoyad { get; set; } = "";
    [BindProperty] public string Sifre { get; set; } = "";
    [BindProperty] public string SifreTekrar { get; set; } = "";
    public DavetBilgisi? Davet { get; private set; }
    public string? Hata { get; private set; }
    public bool GoogleHazir => google.Hazir;

    public void OnGet()
    {
        if (!sinir.Sinir.KilitliMi(Oturum.Ip(HttpContext))) Davet = ekip.DavetBul(Kod);
        if (Request.Query["google"] == "farkli") Hata = "Google hesabınızın e-postası davetteki adresle aynı değil. Davet edilen e-postanın Google hesabını seçin.";
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var ip = Oturum.Ip(HttpContext);
        if (sinir.Sinir.KilitliMi(ip)) { Hata = "Çok fazla hatalı deneme. 15 dakika sonra tekrar deneyin."; return Page(); }
        Davet = ekip.DavetBul(Kod);
        if (Davet is null) { sinir.Sinir.Hata(ip); return Page(); }
        Kullanici? k;
        if (Davet.HesapVar)
        {
            k = hesap.KullaniciDogrula(Davet.Eposta, Sifre, out _);
            if (k is null) { sinir.Sinir.Hata(ip); Hata = "Şifre hatalı."; return Page(); }
            if (!ekip.DavetKabul(Kod, k.Id)) { Hata = "Davet kabul edilemedi."; return Page(); }
        }
        else
        {
            if (Sifre != SifreTekrar) { Hata = "Şifreler aynı değil."; return Page(); }
            var sonuc = ekip.DavetleHesapAc(Kod, AdSoyad, Sifre);
            if (sonuc is not KayitSonucu.Basarili b) { Hata = (sonuc as KayitSonucu.Hatali)?.Mesaj ?? "Hesap açılamadı."; return Page(); }
            k = b.Kullanici;
        }
        sinir.Sinir.Temizle(ip);
        await Oturum.IsletmeGirisi(HttpContext, k with { IsletmeId = Davet.IsletmeId }, hatirla: true);
        TempData["Mesaj"] = $"Hoş geldiniz! {Davet.IsletmeAdi} paneline {EkipDeposu.RolAdi(Davet.Rol).ToLowerInvariant()} olarak katıldınız.";
        return Redirect("/panel");
    }
}
