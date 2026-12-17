using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Yonetim;

public class IndexModel(HesapDeposu hesap, PleskAyari plesk, AlanAdlari alanlar, AlanKurulumu kurulum) : PageModel
{
    public IReadOnlyList<IsletmeSatiri> Isletmeler { get; private set; } = [];
    [BindProperty] public string Ad { get; set; } = "";
    [BindProperty] public string Slug { get; set; } = "";
    [BindProperty] public bool AltAlanVer { get; set; } = true;
    [BindProperty] public string Domain { get; set; } = "";
    /// <summary>Plesk bağlı ve alt alan açıksa kök (ör. cevikpos.com).</summary>
    public string? AltAlanKoku => plesk.Oku() is { AltAlanKoku.Length: > 0 } b ? b.AltAlanKoku : null;
    public string? Hata { get; private set; }

    public IReadOnlyList<HesapDeposu.SifreTalebi> SifreTalepleri => hesap.SifreTalepleri();

    public void OnGet() => Isletmeler = hesap.Isletmeler();

    public IActionResult OnPost()
    {
        if (hesap.IsletmeEkle(Ad, Slug, out var hata) is not { } yeni)
        {
            Hata = hata;
            Isletmeler = hesap.Isletmeler();
            return Page();
        }
        // Anahtar yalnızca bir kez gösterilir; veritabanında özeti durur
        TempData["YeniAnahtar"] = yeni.Anahtar;
        // Alan adı: ayrı domain yazıldıysa o, yoksa kisa-ad.kök. Plesk → DNS → SSL → yayın arka planda kendiliğinden yürür.
        var alan = !string.IsNullOrWhiteSpace(Domain) ? Domain : AltAlanVer && plesk.Hazir ? plesk.AltAlan(Slug.Trim().ToLowerInvariant()) : null;
        if (alan is not null)
        {
            if (alanlar.Kaydet(yeni.Id, alan) is { } alanHata) TempData["AlanHata"] = alanHata;
            else kurulum.Baslat(yeni.Id);
        }
        return Redirect($"/yonetim/isletme/{yeni.Id}");
    }

    /// <summary>Örnek Kafe'nin panelini aç: ana sayfadaki telefon ve tüm demolar bu menüden kopyalanır.</summary>
    public async Task<IActionResult> OnPostOrnek()
    {
        if (hesap.OrnekKullanicisi() is not { } k) { Hata = "Örnek Kafe bulunamadı."; OnGet(); return Page(); }
        await Oturum.IsletmeGirisi(HttpContext, k, hatirla: false, ornek: true);
        return Redirect("/panel");
    }
}
