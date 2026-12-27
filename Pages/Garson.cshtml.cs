using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages;

/// <summary>
/// Garson ekranı. Anahtar adresin # kısmındadır (/garson/ornek-kafe#ANAHTAR): tarayıcı onu sunucuya
/// göndermez; sayfa betiği okuyup API isteklerine başlık olarak ekler.
/// </summary>
public class GarsonModel(MenuDeposu menu, AltMenuDeposu altMenuler) : PageModel
{
    public Isletme Isletme { get; private set; } = null!;
    /// <summary>"" = tek ekran (çağrı + sipariş), "mutfak" = yalnız siparişler, "garson" = çağrılar + hazır siparişler, "istasyon" = ayrı menünün ürünleri.</summary>
    public string Ekran { get; private set; } = "";
    public string Istasyon { get; private set; } = "";
    public string EkranAdi { get; private set; } = "Garson ekranı";

    public IActionResult OnGet(string isletme)
    {
        if (menu.AktifIsletme(isletme) is not { } i)
            return menu.GuncelSlug(isletme) is { } yeni ? Redirect($"/garson/{yeni}?eski={Uri.EscapeDataString(isletme.ToLowerInvariant())}") : NotFound(); // #anahtar tarayıcıda kalır; ?eski= cihazda kayıtlı anahtarı taşır
        Isletme = i;
        string? e = Request.Query["ekran"], ist = Request.Query["istasyon"];
        if (!string.IsNullOrEmpty(ist) && altMenuler.Bul(i.Id, ist) is { } am) (Ekran, Istasyon, EkranAdi) = ("istasyon", am.Kod, $"{am.Ad} ekranı");
        else if (e == "mutfak") (Ekran, EkranAdi) = ("mutfak", "Mutfak ekranı");
        else if (e == "garson") (Ekran, EkranAdi) = ("garson", "Garson ekranı");
        else EkranAdi = "Garson ve mutfak ekranı";
        return Page();
    }
}
