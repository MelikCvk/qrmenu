using Microsoft.AspNetCore.Mvc;
using QrMenu.Services;

namespace QrMenu.Pages.Panel;

public class KategoriModel(PanelDeposu panel) : PanelSayfasi
{
    public PanelKategori Kategori { get; private set; } = null!;
    [BindProperty] public string Ad { get; set; } = "";
    [BindProperty] public string AdEn { get; set; } = "";
    [BindProperty] public string SaatBas { get; set; } = "";
    [BindProperty] public string SaatBit { get; set; } = "";

    public IActionResult OnGet(long id)
    {
        if (Bul(id) is not { } k) return NotFound();
        Kategori = k;
        (Ad, AdEn) = (k.Ad, k.AdEn);
        if (KategoriSaati.Coz(k.Saat) is var (bas, bit)) (SaatBas, SaatBit) = (bas, bit);
        return Page();
    }

    public IActionResult OnPost(long id)
    {
        if (Bul(id) is not { } k) return NotFound();
        Kategori = k;
        Hata = panel.KategoriAdDegistir(IsletmeId, id, Ad, AdEn);
        if (Hata is not null) return Page();
        Hata = panel.KategoriSaatiKaydet(IsletmeId, id, SaatBas, SaatBit);
        if (Hata is not null) return Page();
        MesajVer("Kategori kaydedildi.");
        return Redirect("/panel/menu");
    }

    public IActionResult OnPostSil(long id)
    {
        if (Bul(id) is { } k && panel.KategoriSil(IsletmeId, id))
            MesajVer($"“{k.Ad}” kategorisi {(k.Urunler.Count > 0 ? $"ve içindeki {k.Urunler.Count} ürün " : "")}silindi.");
        return Redirect("/panel/menu");
    }

    private PanelKategori? Bul(long id) => panel.Menu(IsletmeId).FirstOrDefault(k => k.Id == id);
}
