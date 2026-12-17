using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages;

/// <summary>
/// Ücretsiz deneme: ziyaretçi kendi işletmesini açar. Yalnızca yönetimden açıldıysa çalışır (varsayılan kapalı);
/// kapalıyken sayfa yoktur (404).
/// </summary>
public class DenemeModel(HesapDeposu hesap, SistemAyarlari ayarlar, DenemeKayitSiniri sinir) : PageModel
{
    [BindProperty] public string IsletmeAdi { get; set; } = "";
    [BindProperty] public string AdSoyad { get; set; } = "";
    [BindProperty] public string Eposta { get; set; } = "";
    [BindProperty] public string Telefon { get; set; } = "";
    [BindProperty] public string Sifre { get; set; } = "";
    [BindProperty] public bool Onay { get; set; }
    /// <summary>Botlar için görünmez tuzak alan: doluysa kayıt yapılmaz.</summary>
    [BindProperty] public string? Web { get; set; }
    public string? Hata { get; private set; }
    public int Gun => ayarlar.DenemeGunu;

    public IActionResult OnGet() => ayarlar.DenemeAcik ? Page() : NotFound();

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ayarlar.DenemeAcik) return NotFound();
        var ip = Oturum.Ip(HttpContext);
        if (sinir.Sinir.KilitliMi(ip)) { Hata = "Çok fazla deneme yapıldı. 15 dakika sonra tekrar deneyin."; return Page(); }
        sinir.Sinir.Hata(ip);
        if (!string.IsNullOrEmpty(Web)) return Redirect("/"); // bot
        if (!Onay) { Hata = "Devam etmek için KVKK Aydınlatma Metni'ni onaylayın."; return Page(); }

        switch (hesap.DenemeAc(IsletmeAdi, AdSoyad, Eposta, Telefon, Sifre, Gun))
        {
            case KayitSonucu.Basarili b:
                await Oturum.IsletmeGirisi(HttpContext, b.Kullanici, hatirla: true);
                TempData["Hosgeldin"] = true;
                return Redirect("/panel");
            case KayitSonucu.Hatali h:
                Hata = h.Mesaj;
                return Page();
            default:
                return StatusCode(500);
        }
    }
}
