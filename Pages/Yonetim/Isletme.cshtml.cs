using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Yonetim;

public class IsletmeModel(HesapDeposu hesap) : PageModel
{
    public IsletmeSatiri Isletme { get; private set; } = null!;
    /// <summary>Yalnızca oluşturma / yenileme sonrası ilk açılışta dolu.</summary>
    public string? YeniAnahtar { get; private set; }
    public string? Mesaj { get; private set; }

    public IActionResult OnGet(long id)
    {
        if (hesap.IsletmeSatiri(id) is not { } i) return NotFound();
        Isletme = i;
        YeniAnahtar = TempData["YeniAnahtar"] as string;
        Mesaj = TempData["Mesaj"] as string;
        return Page();
    }

    public IActionResult OnPostAnahtarYenile(long id)
    {
        if (hesap.AnahtarYenile(id) is { } a) TempData["YeniAnahtar"] = a;
        else TempData["Mesaj"] = "Bu işletme kayıt olmuş; anahtar yenilenemez.";
        return Redirect($"/yonetim/isletme/{id}");
    }

    public IActionResult OnPostDurum(long id, bool askiya)
    {
        TempData["Mesaj"] = hesap.DurumDegistir(id, askiya)
            ? (askiya ? "İşletme askıya alındı: menüsü ve paneli kapandı." : "İşletme yeniden açıldı.")
            : "Durum değiştirilemedi.";
        return Redirect($"/yonetim/isletme/{id}");
    }
}
