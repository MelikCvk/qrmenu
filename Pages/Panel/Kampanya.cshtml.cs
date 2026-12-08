using Microsoft.AspNetCore.Mvc;
using QrMenu.Services;

namespace QrMenu.Pages.Panel;

/// <summary>Kampanya ekleme (/panel/kampanya) ve düzenleme (/panel/kampanya/3).</summary>
public class KampanyaModel(PanelDeposu panel, GorselDeposu gorseller) : PanelSayfasi
{
    public bool Yeni { get; private set; }
    public string? Gorsel { get; private set; }
    [BindProperty] public string Baslik { get; set; } = "";
    [BindProperty] public string Aciklama { get; set; } = "";
    [BindProperty] public string BaslikEn { get; set; } = "";
    [BindProperty] public string AciklamaEn { get; set; } = "";
    [BindProperty] public bool Aktif { get; set; } = true;

    public IActionResult OnGet(long? id)
    {
        Yeni = id is null;
        if (id is { } k)
        {
            if (panel.Kampanya(IsletmeId, k) is not { } c) return NotFound();
            (Baslik, Aciklama, BaslikEn, AciklamaEn, Aktif, Gorsel) = (c.Baslik, c.Aciklama, c.BaslikEn, c.AciklamaEn, c.Aktif, c.Gorsel);
        }
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(long? id, IFormFile? gorsel, bool gorselKaldir)
    {
        Yeni = id is null;
        if (id is { } mevcut)
        {
            if (panel.Kampanya(IsletmeId, mevcut) is not { } c) return NotFound();
            Gorsel = c.Gorsel;
        }
        string? yeniGorsel = null;
        if (gorsel is { Length: > 0 } && !Demo)
        {
            (yeniGorsel, Hata) = await gorseller.Kaydet(IsletmeId, gorsel);
            if (Hata is not null) return Page();
        }
        Hata = panel.KampanyaKaydet(IsletmeId, id, new KampanyaBilgisi(Baslik, Aciklama, Aktif, BaslikEn, AciklamaEn), out var kayit);
        if (Hata is not null) return Page();
        if (yeniGorsel is not null) panel.KampanyaGorseli(IsletmeId, kayit, yeniGorsel);
        else if (gorselKaldir) panel.KampanyaGorseli(IsletmeId, kayit, null);
        MesajVer(Yeni ? "Kampanya eklendi; menünüzün en üstünde görünür." : "Kampanya kaydedildi.");
        return Redirect("/panel/kampanyalar");
    }

    public IActionResult OnPostSil(long id)
    {
        if (panel.KampanyaSil(IsletmeId, id)) MesajVer("Kampanya silindi.");
        return Redirect("/panel/kampanyalar");
    }
}
