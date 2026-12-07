using Microsoft.AspNetCore.Mvc;
using QrMenu.Services;

namespace QrMenu.Pages.Panel;

/// <summary>Ürün ekleme (/panel/urun?kategori=5) ve düzenleme (/panel/urun/12).</summary>
public class UrunModel(PanelDeposu panel, GorselDeposu gorseller) : PanelSayfasi
{
    public IReadOnlyList<PanelKategori> Kategoriler { get; private set; } = [];
    public bool Yeni { get; private set; }

    [BindProperty] public string Ad { get; set; } = "";
    [BindProperty] public string Aciklama { get; set; } = "";
    [BindProperty] public string Fiyat { get; set; } = "";
    [BindProperty] public string Rozet { get; set; } = "";
    [BindProperty] public string Not { get; set; } = "";
    [BindProperty] public bool Gorunur { get; set; } = true;
    [BindProperty] public long KategoriId { get; set; }
    public string? Gorsel { get; private set; }

    public IActionResult OnGet(long? id, long? kategori)
    {
        Kategoriler = panel.Menu(IsletmeId);
        if (Kategoriler.Count == 0) { MesajVer("Ürün eklemeden önce bir kategori ekleyin."); return Redirect("/panel/menu"); }
        Yeni = id is null;
        if (id is { } urunId)
        {
            if (panel.Urun(IsletmeId, urunId) is not { } u) return NotFound();
            (Ad, Aciklama, Fiyat, Rozet, Not, Gorunur, KategoriId, Gorsel) = (u.Ad, u.Aciklama, PanelDeposu.FiyatYaz(u.Fiyat), u.Rozet, u.Not, u.Gorunur, u.KategoriId, u.Gorsel);
        }
        else
        {
            KategoriId = kategori is { } k && Kategoriler.Any(c => c.Id == k) ? k : Kategoriler[0].Id;
        }
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(long? id, string? sonra, IFormFile? gorsel, bool gorselKaldir)
    {
        Yeni = id is null;
        Kategoriler = panel.Menu(IsletmeId);
        if (id is { } mevcut) Gorsel = panel.Urun(IsletmeId, mevcut)?.Gorsel;
        if (PanelDeposu.FiyatOku(Fiyat) is not { } kurus) { Hata = "Fiyatı rakamla yazın (ör. 125 ya da 125,50)."; return Page(); }

        // Fotoğrafı önce denetle: geçersizse ürün de kaydedilmesin, kullanıcı formu düzeltsin
        string? yeniGorsel = null;
        if (gorsel is { Length: > 0 } && !Demo)
        {
            (yeniGorsel, Hata) = await gorseller.Kaydet(IsletmeId, gorsel);
            if (Hata is not null) return Page();
        }

        Hata = panel.UrunKaydet(IsletmeId, id, new UrunBilgisi(Ad, Aciklama, kurus, Rozet, Not, Gorunur, KategoriId), out var urunId);
        if (Hata is not null) return Page();
        if (yeniGorsel is not null) panel.UrunGorseli(IsletmeId, urunId, yeniGorsel);
        else if (gorselKaldir) panel.UrunGorseli(IsletmeId, urunId, null);

        MesajVer(Yeni ? $"“{Ad.Trim()}” eklendi." : $"“{Ad.Trim()}” kaydedildi.");
        // "Kaydet ve yeni ekle": aynı kategoriye art arda ürün girmek için
        return sonra == "yeni" ? Redirect($"/panel/urun?kategori={KategoriId}") : Redirect("/panel/menu");
    }

    public IActionResult OnPostSil(long id)
    {
        var ad = panel.Urun(IsletmeId, id)?.Ad;
        if (ad is not null && panel.UrunSil(IsletmeId, id)) MesajVer($"“{ad}” silindi.");
        return Redirect("/panel/menu");
    }
}
