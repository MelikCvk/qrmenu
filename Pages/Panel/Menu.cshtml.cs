using Microsoft.AspNetCore.Mvc;
using QrMenu.Services;

namespace QrMenu.Pages.Panel;

/// <summary>
/// Menü ve fiyatlar. Bütün fiyat kutuları tek formdadır; satırdaki düğmeler (gizle, taşı, sil) aynı formu
/// farklı işleyiciye gönderir ve önce yazılmış fiyatları da kaydeder, böylece yazılan fiyat kaybolmaz.
/// </summary>
public class MenuModel(PanelDeposu panel, MenuDeposu menu, CeviriServisi ceviri) : PanelSayfasi
{
    /// <summary>İngilizce menü açıksa ve çevirisi eksik bir şey varsa uyarı şeridi gösterilir.</summary>
    public EksikCeviri? Eksik { get; private set; }
    public (EksikCeviri, bool, bool, string?) CeviriKarti => (Eksik!, ceviri.Hazir, Demo, "menu");
    public IReadOnlyList<PanelKategori> Kategoriler { get; private set; } = [];
    public string Slug { get; private set; } = "";

    public void OnGet() => Yukle();

    public IActionResult OnPostKategoriEkle(string? yeniKategori)
    {
        SonucVer(panel.KategoriEkle(IsletmeId, yeniKategori), "Kategori eklendi.");
        return RedirectToPage();
    }

    public IActionResult OnPostFiyatlar(Dictionary<long, string>? fiyat)
    {
        if (FiyatlariUygula(fiyat) is { } h) { Hata = h; Yukle(); return Page(); }
        MesajVer("Fiyatlar kaydedildi. Menünüzde hemen görünür.");
        return RedirectToPage();
    }

    public IActionResult OnPostGizle(long id, Dictionary<long, string>? fiyat) =>
        Islem(fiyat, () => panel.UrunGorunurluk(IsletmeId, id), "Ürünün menüde görünürlüğü değişti.");

    public IActionResult OnPostUrunTasi(long id, int yon, Dictionary<long, string>? fiyat) =>
        Islem(fiyat, () => panel.UrunTasi(IsletmeId, id, yon), null);

    public IActionResult OnPostKategoriTasi(long id, int yon, Dictionary<long, string>? fiyat) =>
        Islem(fiyat, () => panel.KategoriTasi(IsletmeId, id, yon), null);

    public IActionResult OnPostUrunSil(long id, Dictionary<long, string>? fiyat)
    {
        var ad = panel.Urun(IsletmeId, id)?.Ad;
        return Islem(fiyat, () => panel.UrunSil(IsletmeId, id), ad is null ? null : $"“{ad}” silindi.");
    }

    private IActionResult Islem(Dictionary<long, string>? fiyat, Action islem, string? mesaj)
    {
        if (FiyatlariUygula(fiyat) is { } h) { Hata = h; Yukle(); return Page(); }
        islem();
        if (mesaj is not null) MesajVer(mesaj);
        return RedirectToPage();
    }

    private string? FiyatlariUygula(Dictionary<long, string>? fiyat) =>
        fiyat is { Count: > 0 } ? panel.FiyatlariKaydet(IsletmeId, fiyat) : null;

    private void Yukle()
    {
        Kategoriler = panel.Menu(IsletmeId);
        var isletme = menu.IsletmeBul(IsletmeId);
        Slug = isletme?.Slug ?? "";
        if (isletme is { Ingilizce: true } && ceviri.Eksikler(IsletmeId) is { Toplam: > 0 } e) Eksik = e;
    }
}
