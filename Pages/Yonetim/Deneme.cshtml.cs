using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Yonetim;

/// <summary>Ücretsiz deneme kaydını açar/kapatır. Kapalıyken /kayit/deneme sayfası yoktur.</summary>
public class DenemeModel(SistemAyarlari ayarlar, AlanAdlari alanlar, SistemEpostalari eposta) : PageModel
{
    public bool EpostaHazir => eposta.Hazir;
    [BindProperty] public bool Acik { get; set; }
    [BindProperty] public int Gun { get; set; } = SistemAyarlari.VarsayilanDenemeGunu;
    public string? Hata { get; private set; }
    public string? Mesaj => TempData["Mesaj"] as string;
    public string Adres => $"https://{alanlar.AnaAlan}/kayit/deneme";

    public void OnGet() => (Acik, Gun) = (ayarlar.DenemeAcik, ayarlar.DenemeGunu);

    public IActionResult OnPost()
    {
        Hata = ayarlar.DenemeKaydet(Acik, Gun);
        if (Hata is not null) return Page();
        TempData["Mesaj"] = Acik ? $"Açıldı: ziyaretçiler {Gun} günlük deneme hesabı açabilir." : "Kapatıldı: kayıt sayfası artık açılmıyor. Açılmış hesaplar etkilenmez.";
        return RedirectToPage();
    }
}
