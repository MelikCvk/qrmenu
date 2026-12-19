using Microsoft.AspNetCore.Mvc;
using QrMenu.Services;

namespace QrMenu.Pages.Panel;

/// <summary>
/// Kapak videosu yükleme (yalnızca POST). Video tarayıcıda küçültülüp sessiz gelir (panel.js); genel 2 MB form
/// sınırı burada videoya göre yükseltilir. Sonuç mesajıyla Görünüm sayfasına döner.
/// </summary>
[RequestFormLimits(MultipartBodyLengthLimit = GorselDeposu.AzamiVideoBoyutu + 2_000_000)]
[RequestSizeLimit(GorselDeposu.AzamiVideoBoyutu + 2_500_000)]
public class KapakVideoModel(PanelDeposu panel, GorselDeposu gorseller) : PanelSayfasi
{
    public IActionResult OnGet() => Geri();

    public async Task<IActionResult> OnPostAsync(IFormFile? video, IFormFile? afis, bool kaldir)
    {
        if (Demo) { TempData["Hata"] = "Demoda video yükleme kapalı."; return Geri(); }
        if (kaldir)
        {
            panel.KapakVideoKaydet(IsletmeId, null, null);
            MesajVer("Kapak videosu kaldırıldı; kapakta fotoğraf görünür.");
            return Geri();
        }
        if (video is not { Length: > 0 }) { TempData["Hata"] = "Bir video seçin."; return Geri(); }
        var (ad, hata) = await gorseller.VideoKaydet(IsletmeId, video);
        if (hata is not null) { TempData["Hata"] = hata; return Geri(); }
        // İlk kare isteğe bağlı: yoksa ya da geçersizse kapak fotoğrafı afiş olur
        string? afisAd = null;
        if (afis is { Length: > 0 }) (afisAd, _) = await gorseller.Kaydet(IsletmeId, afis);
        panel.KapakVideoKaydet(IsletmeId, ad, afisAd);
        MesajVer("Kapak videosu kaydedildi: menünüz açılırken arkada sessizce oynuyor.");
        return Geri();
    }

    /// <summary>Betikle (XHR) gelen yüklemede sayfa kendini yeniler: yönlendirme izlenirse mesaj orada harcanırdı.</summary>
    private IActionResult Geri() => Request.Headers["X-Istek"] == "betik" ? new NoContentResult() : Redirect("/panel/gorunum#kapak-video");
}
