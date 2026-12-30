using Microsoft.AspNetCore.Mvc;
using QrMenu.Services;

namespace QrMenu.Pages.Panel;

/// <summary>
/// Menü ve fiyatlar. Bütün fiyat kutuları tek formdadır; satırdaki düğmeler (gizle, taşı, sil) aynı formu
/// farklı işleyiciye gönderir ve önce yazılmış fiyatları da kaydeder, böylece yazılan fiyat kaybolmaz.
/// </summary>
public class MenuModel(PanelDeposu panel, MenuDeposu menu, CeviriServisi ceviri, TimeProvider zaman) : PanelSayfasi
{
    /// <summary>İngilizce menü açıksa ve çevirisi eksik bir şey varsa uyarı şeridi gösterilir.</summary>
    public EksikCeviri? Eksik { get; private set; }
    public (EksikCeviri, bool, bool, string?) CeviriKarti => (Eksik!, ceviri.Hazir, Demo, "menu");
    public IReadOnlyList<PanelKategori> Kategoriler { get; private set; } = [];
    public string Slug { get; private set; } = "";
    public string Bugun { get; private set; } = "";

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

    public IActionResult OnPostTukendi(long id, Dictionary<long, string>? fiyat)
    {
        var u = panel.Urun(IsletmeId, id);
        var bugun = Saat.Bugun(zaman);
        return Islem(fiyat, () => panel.UrunTukendi(IsletmeId, id, bugun), u is null ? null
            : u.TukendiGun == bugun ? $"“{u.Ad}” yeniden satışta." : $"“{u.Ad}” bugün için tükendi olarak işaretlendi; yarın kendiliğinden satışa döner.");
    }

    /// <summary>Toplu fiyat: yön (+1 zam / −1 indirim), yüzde, tutar (₺), kapsam (0 = tüm menü) ve yuvarlama (₺).</summary>
    public IActionResult OnPostTopluFiyat(int yon, string? yuzde, string? tutar, long kapsam, int yuvarla)
    {
        decimal y = 0; long t = 0;
        if (!string.IsNullOrWhiteSpace(yuzde) && !decimal.TryParse(yuzde.Replace(',', '.').Trim(), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out y))
            { Hata = "Yüzdeyi rakamla yazın (ör. 10)."; Yukle(); return Page(); }
        if (!string.IsNullOrWhiteSpace(tutar) && PanelDeposu.FiyatOku(tutar) is not { } tk) { Hata = "Tutarı rakamla yazın (ör. 15)."; Yukle(); return Page(); }
        else if (!string.IsNullOrWhiteSpace(tutar)) t = PanelDeposu.FiyatOku(tutar)!.Value;
        var isaret = yon < 0 ? -1 : 1;
        if (panel.TopluFiyat(IsletmeId, kapsam > 0 ? kapsam : null, isaret * y, isaret * t, Math.Clamp(yuvarla, 0, 100) * 100L, out var n) is { } h)
            { Hata = h; Yukle(); return Page(); }
        MesajVer(n == 0 ? "Hiçbir fiyat değişmedi." : $"{n} ürünün fiyatı güncellendi. Menünüzde hemen görünür.");
        return RedirectToPage();
    }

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
        Bugun = Saat.Bugun(zaman);
        if (isletme is { Ingilizce: true } && ceviri.Eksikler(IsletmeId) is { Toplam: > 0 } e) Eksik = e;
    }
}
