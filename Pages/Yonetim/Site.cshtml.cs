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
    /// <summary>Rehber sayfası düzenleniyorsa o sayfa (yoksa ana sayfa düzenlenir).</summary>
    [BindProperty] public SiteSayfasi? Sayfa { get; set; }
    /// <summary>Düzenlenen rehber sayfasının kayıtlı adresi (adres değiştirilebildiği için ayrı tutulur).</summary>
    [BindProperty] public string? EskiAdres { get; set; }
    /// <summary>Formda düzenlenen bölüm listesi: ana sayfanınki ya da rehber sayfasınınki.</summary>
    public List<SiteBolum> Bolumler => Sayfa?.Bolumler ?? Icerik.Bolumler;
    public string OnEk => Sayfa is null ? "Icerik.Bolumler" : "Sayfa.Bolumler";
    public string? Hata { get; private set; }
    public string? Mesaj => TempData["Mesaj"] as string;
    /// <summary>Yapı değişti ama henüz kaydedilmedi.</summary>
    public bool Kirli { get; private set; }
    /// <summary>Açık gösterilecek bölümün kimliği.</summary>
    public string? Acik { get; private set; }

    public IActionResult OnGet(string? acik, string? sayfa)
    {
        Icerik = site.Kopya();
        Acik = acik;
        if (sayfa is null) return Page();
        Sayfa = Icerik.Sayfalar?.FirstOrDefault(x => x.Adres == sayfa);
        if (Sayfa is null) return RedirectToPage(new { sayfa = (string?)null });
        EskiAdres = Sayfa.Adres;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string? islem, string? yeniTur)
    {
        var kayitli = site.Kopya();
        // Hangi formun gönderildiğini gizli EskiAdres belirler (bağlayıcının boş öneke düşmesine güvenme)
        if (EskiAdres is null) Sayfa = null; else Sayfa ??= new SiteSayfasi();
        if (Sayfa is not null)
        {
            // Rehber sayfası: formda yalnızca o sayfa var; geri kalan kayıtlı içerikten gelir
            Icerik = kayitli;
            Sayfa.Bolumler ??= [];
        }
        else
        {
            Icerik.UstBaglantilar ??= [];
            Icerik.AltBaglantilar ??= [];
            Icerik.Bolumler ??= [];
            Icerik.Sayfalar = kayitli.Sayfalar; // rehber sayfaları bu formda düzenlenmez
            Icerik.SayfaSurumu = kayitli.SayfaSurumu;
            // Boş gizli alanlar "" gelir: görsel yok demek
            if (!GorselDeposu.GecerliAd(Icerik.Logo)) Icerik.Logo = null;
        }
        foreach (var b in Bolumler)
        {
            b.Dugmeler ??= [];
            b.Ogeler ??= [];
            if (!GorselDeposu.GecerliAd(b.Gorsel)) b.Gorsel = null;
        }

        if (await GorselleriAl() is { } gorselHatasi) { Hata = gorselHatasi; Kirli = true; Acik = "*"; return Page(); }

        var p = (islem ?? "kaydet").Split(':');
        int Sayi(int i) => p.Length > i && int.TryParse(p[i], out var n) ? n : -1;
        var bi = Sayi(1);
        var liste = Bolumler;
        var b0 = bi >= 0 && bi < liste.Count ? liste[bi] : null;
        Acik = b0?.Kimlik;

        switch (p[0])
        {
            case "kaydet":
                if (Sayfa is not null)
                {
                    var no = Icerik.Sayfalar?.FindIndex(x => x.Adres == EskiAdres) ?? -1;
                    if (no < 0) { TempData["Mesaj"] = "Sayfa bulunamadı (başka bir sekmede silinmiş olabilir)."; return RedirectToPage(new { sayfa = (string?)null }); }
                    Icerik.Sayfalar![no] = Sayfa;
                }
                Hata = site.Kaydet(Icerik);
                if (Hata is not null) { Kirli = true; Acik = "*"; ModelState.Clear(); return Page(); } // hatalı alanı bulmak kolay olsun: hepsi açık
                TempData["Mesaj"] = "Kaydedildi. Değişiklikler sitede yayında.";
                return RedirectToPage(new { sayfa = Sayfa?.Adres });
            case "bolum-ekle" when liste.Count < Site.AzamiBolum:
                var yeni = Site.YeniBolum(yeniTur ?? "metin");
                liste.Add(yeni);
                Acik = yeni.Kimlik;
                break;
            case "bolum-ekle":
                Hata = $"En fazla {Site.AzamiBolum} bölüm olabilir.";
                break;
            case "yukari" when b0 is not null && bi > 0:
                (liste[bi - 1], liste[bi]) = (liste[bi], liste[bi - 1]);
                break;
            case "asagi" when b0 is not null && bi < liste.Count - 1:
                (liste[bi + 1], liste[bi]) = (liste[bi], liste[bi + 1]);
                break;
            case "sil" when b0 is not null:
                liste.RemoveAt(bi);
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

    /// <summary>Yeni rehber sayfası: gizli başlar, hemen kaydedilir ve düzenlemeye açılır.</summary>
    public IActionResult OnPostSayfaEkle()
    {
        var icerik = site.Kopya();
        icerik.Sayfalar ??= [];
        if (icerik.Sayfalar.Count >= Site.AzamiSayfa) { TempData["Mesaj"] = $"En fazla {Site.AzamiSayfa} rehber sayfası olabilir."; return RedirectToPage(); }
        var n = 1;
        while (icerik.Sayfalar.Any(x => x.Adres == $"yeni-sayfa-{n}")) n++;
        var hero = Site.YeniBolum("hero");
        hero.Baslik = "Yeni rehber sayfası";
        var sayfa = new SiteSayfasi { Adres = $"yeni-sayfa-{n}", Ad = "Yeni sayfa", Gorunur = false, Bolumler = [hero] };
        icerik.Sayfalar.Add(sayfa);
        if (site.Kaydet(icerik) is { } hata) { TempData["Mesaj"] = hata; return RedirectToPage(); }
        TempData["Mesaj"] = "Sayfa eklendi (şimdilik gizli). Adresini ve içeriğini düzenleyip “Sitede göster”i işaretleyin.";
        return RedirectToPage(new { sayfa = sayfa.Adres });
    }

    public IActionResult OnPostSayfaSil(string adres)
    {
        var icerik = site.Kopya();
        icerik.Sayfalar?.RemoveAll(x => x.Adres == adres);
        TempData["Mesaj"] = site.Kaydet(icerik) ?? "Sayfa silindi.";
        return RedirectToPage();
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
            var logo = dosya.Name == "logoDosya" && Sayfa is null;
            var bolum = logo ? null : Bolumler.FirstOrDefault(b => "gorsel_" + b.Kimlik == dosya.Name);
            if (!logo && bolum is null) continue;
            var (ad, hata) = await gorseller.Kaydet(0, dosya);
            if (hata is not null) return hata;
            if (bolum is null) Icerik.Logo = ad; else bolum.Gorsel = ad;
        }
        return null;
    }
}
