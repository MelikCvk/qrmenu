using Microsoft.AspNetCore.Mvc;
using QrMenu.Services;

namespace QrMenu.Pages.Panel;

/// <summary>Ürün ekleme (/panel/urun?kategori=5) ve düzenleme (/panel/urun/12).</summary>
public class UrunModel(PanelDeposu panel) : PanelSayfasi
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

    public IActionResult OnGet(long? id, long? kategori)
    {
        Kategoriler = panel.Menu(IsletmeId);
        if (Kategoriler.Count == 0) { MesajVer("Ürün eklemeden önce bir kategori ekleyin."); return Redirect("/panel/menu"); }
        Yeni = id is null;
        if (id is { } urunId)
        {
            if (panel.Urun(IsletmeId, urunId) is not { } u) return NotFound();
            (Ad, Aciklama, Fiyat, Rozet, Not, Gorunur, KategoriId) = (u.Ad, u.Aciklama, PanelDeposu.FiyatYaz(u.Fiyat), u.Rozet, u.Not, u.Gorunur, u.KategoriId);
        }
        else
        {
            KategoriId = kategori is { } k && Kategoriler.Any(c => c.Id == k) ? k : Kategoriler[0].Id;
        }
        return Page();
    }

    public IActionResult OnPost(long? id, string? sonra)
    {
        Yeni = id is null;
        Kategoriler = panel.Menu(IsletmeId);
        if (PanelDeposu.FiyatOku(Fiyat) is not { } kurus) { Hata = "Fiyatı rakamla yazın (ör. 125 ya da 125,50)."; return Page(); }

        Hata = panel.UrunKaydet(IsletmeId, id, new UrunBilgisi(Ad, Aciklama, kurus, Rozet, Not, Gorunur, KategoriId));
        if (Hata is not null) return Page();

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
