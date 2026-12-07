using Microsoft.AspNetCore.Mvc;
using QrMenu.Services;

namespace QrMenu.Pages.Panel;

public class MasalarModel(PanelDeposu panel, MenuDeposu menu) : PanelSayfasi
{
    public IReadOnlyList<Masa> Masalar { get; private set; } = [];
    public Isletme Isletme { get; private set; } = null!;

    public void OnGet() => Yukle();

    public string QrAdresi(Masa m) => Gorunum.TamAdres(Request, $"/{Isletme.Slug}/m/{m.Anahtar}");

    public IActionResult OnPostEkle(int adet)
    {
        SonucVer(panel.MasaEkle(IsletmeId, adet), adet == 1 ? "Masa eklendi." : $"{adet} masa eklendi.");
        return RedirectToPage();
    }

    public IActionResult OnPostAd(long masaId, string? ad)
    {
        SonucVer(panel.MasaAdDegistir(IsletmeId, masaId, ad), "Masa adı kaydedildi.");
        return RedirectToPage();
    }

    public IActionResult OnPostQrYenile(long masaId)
    {
        if (panel.MasaQrYenile(IsletmeId, masaId))
            MesajVer("QR yenilendi. Eski QR artık çalışmaz; yenisini yazdırıp masaya koyun.");
        return RedirectToPage();
    }

    public IActionResult OnPostSil(long masaId)
    {
        if (panel.MasaSil(IsletmeId, masaId)) MesajVer("Masa silindi; QR'ı artık çalışmaz.");
        return RedirectToPage();
    }

    /// <summary>Tek masanın QR'ı (PNG). ?indir=1 ile dosya olarak iner.</summary>
    public IActionResult OnGetQr(long masaId, bool indir)
    {
        Yukle();
        if (Masalar.FirstOrDefault(m => m.Id == masaId) is not { } m) return NotFound();
        var png = QrKod.Png(QrAdresi(m), indir ? 20 : 6);
        return indir
            ? File(png, "image/png", $"{Isletme.Slug}-masa-{QrKod.DosyaAdi(m.Ad)}.png")
            : File(png, "image/png");
    }

    private void Yukle()
    {
        Isletme = menu.IsletmeBul(IsletmeId)!;
        Masalar = panel.Masalar(IsletmeId);
    }
}
