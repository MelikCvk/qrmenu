using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Yonetim;

/// <summary>
/// Tanıtım sitesinin bütün içeriği. Tek form: yapı düğmeleri (ekle, taşı, sil) sayfayı kaydetmeden
/// yeniden çizer; yalnızca "Kaydet" yayına alır. Böylece yarım bir düzenleme siteye çıkmaz.
/// </summary>
public class SiteModel(SiteDeposu site, GorselDeposu gorseller) : PageModel
{
    [BindProperty] public SiteIcerigi Icerik { get; set; } = new();
    public string? Hata { get; private set; }
    public string? Mesaj => TempData["Mesaj"] as string;
    /// <summary>Yapı değişti ama henüz kaydedilmedi.</summary>
    public bool Kirli { get; private set; }
    /// <summary>Açık gösterilecek bölümün kimliği.</summary>
    public string? Acik { get; private set; }

    public void OnGet(string? acik)
    {
        Icerik = site.Kopya();
        Acik = acik;
    }

    public async Task<IActionResult> OnPostAsync(string? islem, string? yeniTur)
    {
        Icerik.UstBaglantilar ??= [];
        Icerik.AltBaglantilar ??= [];
        Icerik.Bolumler ??= [];
        // Boş gizli alanlar "" gelir: görsel yok demek
        if (!GorselDeposu.GecerliAd(Icerik.Logo)) Icerik.Logo = null;
        foreach (var b in Icerik.Bolumler)
        {
            b.Dugmeler ??= [];
            b.Ogeler ??= [];
            if (!GorselDeposu.GecerliAd(b.Gorsel)) b.Gorsel = null;
        }

        if (await GorselleriAl() is { } gorselHatasi) { Hata = gorselHatasi; Kirli = true; Acik = "*"; return Page(); }

        var p = (islem ?? "kaydet").Split(':');
        int Sayi(int i) => p.Length > i && int.TryParse(p[i], out var n) ? n : -1;
        var bi = Sayi(1);
        var b0 = bi >= 0 && bi < Icerik.Bolumler.Count ? Icerik.Bolumler[bi] : null;
        Acik = b0?.Kimlik;

        switch (p[0])
        {
            case "kaydet":
                Hata = site.Kaydet(Icerik);
                if (Hata is not null) { Kirli = true; Acik = "*"; ModelState.Clear(); return Page(); } // hatalı alanı bulmak kolay olsun: hepsi açık
                TempData["Mesaj"] = "Kaydedildi. Değişiklikler sitede yayında.";
                return RedirectToPage();
            case "bolum-ekle" when Icerik.Bolumler.Count < Site.AzamiBolum:
                var yeni = Site.YeniBolum(yeniTur ?? "metin");
                Icerik.Bolumler.Add(yeni);
                Acik = yeni.Kimlik;
                break;
            case "bolum-ekle":
                Hata = $"En fazla {Site.AzamiBolum} bölüm olabilir.";
                break;
            case "yukari" when b0 is not null && bi > 0:
                (Icerik.Bolumler[bi - 1], Icerik.Bolumler[bi]) = (Icerik.Bolumler[bi], Icerik.Bolumler[bi - 1]);
                break;
            case "asagi" when b0 is not null && bi < Icerik.Bolumler.Count - 1:
                (Icerik.Bolumler[bi + 1], Icerik.Bolumler[bi]) = (Icerik.Bolumler[bi], Icerik.Bolumler[bi + 1]);
                break;
            case "sil" when b0 is not null:
                Icerik.Bolumler.RemoveAt(bi);
                Acik = null;
                break;
            case "oge-ekle" when b0 is not null && b0.Ogeler.Count < Site.AzamiOge:
                b0.Ogeler.Add(new SiteOge());
                break;
            case "oge-sil" when b0 is not null && Sayi(2) is var j and >= 0 && j < b0.Ogeler.Count:
                b0.Ogeler.RemoveAt(j);
                break;
            case "oge-yukari" when b0 is not null && Sayi(2) is var j and > 0 && j < b0.Ogeler.Count:
                (b0.Ogeler[j - 1], b0.Ogeler[j]) = (b0.Ogeler[j], b0.Ogeler[j - 1]);
                break;
            case "dugme-ekle" when b0 is not null && b0.Dugmeler.Count < Site.AzamiDugme:
                b0.Dugmeler.Add(new SiteBaglanti { Stil = b0.Dugmeler.Count == 0 ? "ana" : "cizgi" });
                break;
            case "dugme-sil" when b0 is not null && Sayi(2) is var j and >= 0 && j < b0.Dugmeler.Count:
                b0.Dugmeler.RemoveAt(j);
                break;
            case "gorsel-kaldir" when b0 is not null:
                b0.Gorsel = null;
                break;
            case "ust-ekle" when Icerik.UstBaglantilar.Count < Site.AzamiBaglanti:
                Icerik.UstBaglantilar.Add(new SiteBaglanti { Stil = "metin" });
                break;
            case "ust-sil" when bi >= 0 && bi < Icerik.UstBaglantilar.Count:
                Icerik.UstBaglantilar.RemoveAt(bi);
                break;
            case "alt-ekle" when Icerik.AltBaglantilar.Count < Site.AzamiBaglanti:
                Icerik.AltBaglantilar.Add(new SiteBaglanti { Stil = "metin" });
                break;
            case "alt-sil" when bi >= 0 && bi < Icerik.AltBaglantilar.Count:
                Icerik.AltBaglantilar.RemoveAt(bi);
                break;
            case "logo-kaldir":
                Icerik.Logo = null;
                break;
        }
        Kirli = true;
        ModelState.Clear(); // listeler yeniden sıralandı: eski form değerleri değil, yeni durum çizilsin
        return Page();
    }

    public IActionResult OnPostSifirla()
    {
        site.Sifirla();
        TempData["Mesaj"] = "Site ilk hâline döndürüldü.";
        return RedirectToPage();
    }

    /// <summary>Seçilen logo ve bölüm görsellerini kaydedip içeriğe bağlar.</summary>
    private async Task<string?> GorselleriAl()
    {
        foreach (var dosya in Request.Form.Files.Where(f => f.Length > 0))
        {
            var bolum = dosya.Name == "logoDosya" ? null : Icerik.Bolumler.FirstOrDefault(b => "gorsel_" + b.Kimlik == dosya.Name);
            if (dosya.Name != "logoDosya" && bolum is null) continue;
            var (ad, hata) = await gorseller.Kaydet(0, dosya);
            if (hata is not null) return hata;
            if (bolum is null) Icerik.Logo = ad; else bolum.Gorsel = ad;
        }
        return null;
    }
}
