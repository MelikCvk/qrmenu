using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages;

/// <summary>İşletme sahibi, yöneticinin verdiği kayıt anahtarıyla hesabını açar.</summary>
public class KayitModel(HesapDeposu hesap, KayitSiniri sinir, TanitimIzni tanitim) : PageModel
{
    [BindProperty(SupportsGet = true)] public string Anahtar { get; set; } = "";
    [BindProperty] public string AdSoyad { get; set; } = "";
    [BindProperty] public string Eposta { get; set; } = "";
    [BindProperty] public string Sifre { get; set; } = "";
    [BindProperty] public string SifreTekrar { get; set; } = "";
    [BindProperty] public bool Ileti { get; set; }
    public string? IsletmeAdi { get; private set; }
    public string? Hata { get; private set; }

    public void OnGet()
    {
        if (Anahtar.Length > 0 && !sinir.Sinir.KilitliMi(Oturum.Ip(HttpContext)))
        {
            IsletmeAdi = hesap.AnahtarIsletmesi(Anahtar);
            if (IsletmeAdi is null) Hata = "Bu kayıt anahtarı geçersiz, kullanılmış ya da süresi dolmuş. Size anahtarı veren kişiden yenisini isteyin.";
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var ip = Oturum.Ip(HttpContext);
        if (sinir.Sinir.KilitliMi(ip)) { Hata = "Çok fazla hatalı deneme. 15 dakika sonra tekrar deneyin."; return Page(); }
        IsletmeAdi = hesap.AnahtarIsletmesi(Anahtar);
        if (Sifre != SifreTekrar) { Hata = "Şifreler aynı değil."; return Page(); }

        switch (hesap.KayitOl(Anahtar, AdSoyad, Eposta, Sifre))
        {
            case KayitSonucu.Basarili b:
                sinir.Sinir.Temizle(ip);
                if (Ileti) tanitim.Ayarla(b.Kullanici.Id, true, "kayit", ip);
                await Oturum.IsletmeGirisi(HttpContext, b.Kullanici, hatirla: true);
                TempData["Hosgeldin"] = true;
                return Redirect("/panel");
            case KayitSonucu.Hatali h:
                if (h.AnahtarHatasi) sinir.Sinir.Hata(ip);
                Hata = h.Mesaj;
                return Page();
            default:
                return StatusCode(500);
        }
    }
}
