using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages;

/// <summary>
/// /demo: ziyaretçiye Örnek Kafe'nin kendine ait kopyasını açar ve panele sokar.
/// Sayfa açılınca form kendiliğinden gönderilir (betik); arama motorları ve bağlantı önizlemeleri
/// GET yaptığı için boşuna demo açmaz.
/// </summary>
public class DemoModel(DemoPanel demo) : PageModel
{
    public string? Hata { get; private set; }
    public bool Bitti { get; private set; }

    public void OnGet(string? bitti) => Bitti = bitti == "1";

    public async Task<IActionResult> OnPostAsync()
    {
        if (!demo.HakKullan(Oturum.Ip(HttpContext)))
        {
            Hata = "Bu bağlantıdan son bir saatte çok sayıda demo açıldı. Biraz sonra tekrar deneyin.";
            return Page();
        }
        if (demo.Olustur(DemoVeri.Slug) is not ({ } kullanici, var bitis))
        {
            Hata = "Demo şu an çok yoğun. Birkaç dakika sonra tekrar deneyin.";
            return Page();
        }
        await Oturum.IsletmeGirisi(HttpContext, kullanici, hatirla: false, demoBitis: bitis);
        return Redirect("/panel");
    }
}
