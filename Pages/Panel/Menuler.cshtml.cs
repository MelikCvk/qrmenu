using Microsoft.AspNetCore.Mvc;
using QrMenu.Services;

namespace QrMenu.Pages.Panel;

/// <summary>Ayrı menü bağlantıları: seçili kategorilerden oluşan menüler (Paket servis, Bar…), her birinin adresi ve QR'ı.</summary>
public class MenulerModel(AltMenuDeposu altMenuler, PanelDeposu panel, MenuDeposu menu) : PanelSayfasi
{
    public Isletme Isletme { get; private set; } = null!;
    public IReadOnlyList<AltMenu> Liste { get; private set; } = [];
    public IReadOnlyList<PanelKategori> Kategoriler { get; private set; } = [];

    public string Adres(AltMenu m) => Gorunum.AltMenuAdresi(Request, Isletme, m.Kod);

    private void Yukle()
    {
        Isletme = menu.IsletmeBul(IsletmeId)!;
        Liste = altMenuler.Liste(IsletmeId);
        Kategoriler = panel.Menu(IsletmeId);
    }

    public void OnGet() => Yukle();

    public IActionResult OnPost(long? id, string? ad, List<long>? kategori)
    {
        Hata = altMenuler.Kaydet(IsletmeId, id, ad, kategori, out var m);
        if (Hata is not null) { Yukle(); return Page(); }
        MesajVer(id is null ? $"“{m!.Ad}” menüsü oluşturuldu. QR'ını indirip yazdırabilirsiniz." : $"“{m!.Ad}” kaydedildi.");
        return RedirectToPage();
    }

    public IActionResult OnPostSil(long id)
    {
        if (altMenuler.Sil(IsletmeId, id)) MesajVer("Menü silindi; bağlantısı artık ana menüye açılır.");
        return RedirectToPage();
    }

    public IActionResult OnGetQr(long id, bool indir)
    {
        Yukle();
        if (Liste.FirstOrDefault(m => m.Id == id) is not { } m) return NotFound();
        var png = QrKod.Png(Adres(m), indir ? 20 : 6);
        return indir ? File(png, "image/png", $"{Isletme.Slug}-{m.Kod}.png") : File(png, "image/png");
    }
}
