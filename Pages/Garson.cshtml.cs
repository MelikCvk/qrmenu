using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages;

/// <summary>
/// Garson ekranı. Anahtar adresin # kısmındadır (/garson/ornek-kafe#ANAHTAR): tarayıcı onu sunucuya
/// göndermez; sayfa betiği okuyup API isteklerine başlık olarak ekler.
/// </summary>
public class GarsonModel(MenuDeposu menu) : PageModel
{
    public Isletme Isletme { get; private set; } = null!;

    public IActionResult OnGet(string isletme)
    {
        if (menu.AktifIsletme(isletme) is not { } i)
            return menu.GuncelSlug(isletme) is { } yeni ? Redirect($"/garson/{yeni}?eski={Uri.EscapeDataString(isletme.ToLowerInvariant())}") : NotFound(); // #anahtar tarayıcıda kalır; ?eski= cihazda kayıtlı anahtarı taşır
        Isletme = i;
        return Page();
    }
}
