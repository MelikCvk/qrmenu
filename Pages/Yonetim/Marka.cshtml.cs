using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Yonetim;

/// <summary>Platform logosu, marka adı ve güncelleme sayfası metinleri.</summary>
public class MarkaModel(MarkaAyari marka) : PageModel
{
    [BindProperty] public IFormFile? Logo { get; set; }
    [BindProperty] public bool LogoKaldir { get; set; }
    [BindProperty] public string MarkaAdi { get; set; } = "";
    [BindProperty] public string BakimBaslik { get; set; } = "";
    [BindProperty] public string BakimMetin { get; set; } = "";

    public bool LogoVar => marka.Logo() is not null;
    public long Surum => marka.Logo() is { } l ? System.IO.File.GetLastWriteTimeUtc(l.Yol).Ticks : 0;
    public string? Hata { get; private set; }
    public string? Mesaj => TempData["Mesaj"] as string;

    public void OnGet()
    {
        var m = marka.Oku();
        (MarkaAdi, BakimBaslik, BakimMetin) = (m.MarkaAdi, m.BakimBaslik, m.BakimMetin);
    }

    public async Task<IActionResult> OnPost()
    {
        Hata = marka.Kaydet(MarkaAdi, BakimBaslik, BakimMetin);
        if (Hata is null && Logo is { Length: > 0 }) Hata = await marka.LogoKaydet(Logo);
        else if (Hata is null && LogoKaldir) marka.LogoSil();
        if (Hata is not null) return Page();
        TempData["Mesaj"] = "Kaydedildi. Güncelleme sayfası bir sonraki yayında bu hâliyle görünür.";
        return RedirectToPage();
    }

    public IActionResult OnGetOnizle() => Content(marka.BakimSayfasi(), "text/html; charset=utf-8");
}
