using Microsoft.AspNetCore.Mvc;
using QrMenu.Services;

namespace QrMenu.Pages.Panel;

/// <summary>Ürün ekleme (/panel/urun?kategori=5) ve düzenleme (/panel/urun/12).</summary>
public class UrunModel(PanelDeposu panel, GorselDeposu gorseller, MenuDeposu menu, GorselHavuzu havuz) : PanelSayfasi
{
    public IReadOnlyList<PanelKategori> Kategoriler { get; private set; } = [];
    public bool Yeni { get; private set; }

    [BindProperty] public string Ad { get; set; } = "";
    /// <summary>Hazır görsel havuzundan seçilen fotoğrafın kodu (yükleme yoksa kullanılır).</summary>
    [BindProperty] public string HazirGorsel { get; set; } = "";
    public IReadOnlyList<HavuzGorseli> Havuz => havuz.Tumu;
    [BindProperty] public string Aciklama { get; set; } = "";
    [BindProperty] public string Fiyat { get; set; } = "";
    [BindProperty] public string Rozet { get; set; } = "";
    [BindProperty] public string Not { get; set; } = "";
    [BindProperty] public bool Gorunur { get; set; } = true;
    [BindProperty] public long KategoriId { get; set; }
    public string? Gorsel { get; private set; }
    [BindProperty] public string AdEn { get; set; } = "";
    [BindProperty] public string AciklamaEn { get; set; } = "";
    [BindProperty] public List<string> Alerjenler { get; set; } = [];
    [BindProperty] public List<string> SecenekAd { get; set; } = [];
    [BindProperty] public List<string> SecenekFiyat { get; set; } = [];
    public bool Ingilizce { get; private set; }
    [BindProperty] public int? Kalori { get; set; }
    [BindProperty] public List<long> Oneriler { get; set; } = [];
    public long UrunId { get; private set; }

    private void Hazirla() => Ingilizce = menu.IsletmeBul(IsletmeId)?.Ingilizce ?? false;

    /// <summary>Formdaki seçenek satırları → saklama biçimi. Boş satırlar atlanır.</summary>
    private string? SecenekleriOku(out string kayit)
    {
        kayit = "";
        var liste = new List<Secenek>();
        for (var i = 0; i < Math.Max(SecenekAd.Count, SecenekFiyat.Count); i++)
        {
            var ad = i < SecenekAd.Count ? (SecenekAd[i] ?? "").Trim() : "";
            var f = i < SecenekFiyat.Count ? (SecenekFiyat[i] ?? "").Trim() : "";
            if (ad.Length == 0 && f.Length == 0) continue;
            if (ad.Length == 0) return "Seçeneğin adını yazın (ör. Büyük).";
            if (PanelDeposu.FiyatOku(f) is not { } kurus) return $"“{ad}” seçeneğinin fiyatını rakamla yazın.";
            if (ad.Contains('\t') || ad.Contains('\n')) return "Seçenek adı geçersiz.";
            liste.Add(new Secenek(ad, kurus));
        }
        kayit = Secenekler.Yaz(liste);
        return null;
    }

    public IActionResult OnGet(long? id, long? kategori)
    {
        Hazirla();
        Kategoriler = panel.Menu(IsletmeId);
        if (Kategoriler.Count == 0) { MesajVer("Ürün eklemeden önce bir kategori ekleyin."); return Redirect("/panel/menu"); }
        Yeni = id is null;
        if (id is { } urunId)
        {
            if (panel.Urun(IsletmeId, urunId) is not { } u) return NotFound();
            (Ad, Aciklama, Fiyat, Rozet, Not, Gorunur, KategoriId, Gorsel) = (u.Ad, u.Aciklama, PanelDeposu.FiyatYaz(u.Fiyat), u.Rozet, u.Not, u.Gorunur, u.KategoriId, u.Gorsel);
            (AdEn, AciklamaEn) = (u.AdEn, u.AciklamaEn);
            Alerjenler = u.Alerjen.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();
            var s = Secenekler.Coz(u.Secenek);
            SecenekAd = s.Select(x => x.Ad).ToList();
            SecenekFiyat = s.Select(x => PanelDeposu.FiyatYaz(x.Fiyat)).ToList();
            UrunId = urunId;
            var ek = panel.UrunEk(IsletmeId, urunId);
            (Kalori, Oneriler) = (ek.Kalori, ek.Oneriler.ToList());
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
        Hazirla();
        Kategoriler = panel.Menu(IsletmeId);
        if (id is { } mevcut) { Gorsel = panel.Urun(IsletmeId, mevcut)?.Gorsel; UrunId = mevcut; }
        if (Kalori is < 0 or > PanelDeposu.AzamiKalori) { Hata = $"Kalori 0 ile {PanelDeposu.AzamiKalori} kcal arasında olmalı."; return Page(); }
        if (PanelDeposu.FiyatOku(Fiyat) is not { } kurus) { Hata = "Fiyatı rakamla yazın (ör. 125 ya da 125,50)."; return Page(); }
        if (SecenekleriOku(out var secenek) is { } sh) { Hata = sh; return Page(); }

        // Fotoğrafı önce denetle: geçersizse ürün de kaydedilmesin, kullanıcı formu düzeltsin
        string? yeniGorsel = null;
        if (gorsel is { Length: > 0 } && !Demo)
        {
            (yeniGorsel, Hata) = await gorseller.Kaydet(IsletmeId, gorsel);
            if (Hata is not null) return Page();
        }

        Hata = panel.UrunKaydet(IsletmeId, id, new UrunBilgisi(Ad, Aciklama, kurus, Rozet, Not, Gorunur, KategoriId,
            string.Join(",", Alerjenler), secenek, AdEn, AciklamaEn), out var urunId);
        if (Hata is not null) return Page();
        panel.UrunEkKaydet(IsletmeId, urunId, Kalori, Oneriler);
        if (yeniGorsel is not null) panel.UrunGorseli(IsletmeId, urunId, yeniGorsel);
        else if (havuz.Bul(HazirGorsel) is { } hg && havuz.Oku(hg) is { } veri && gorseller.IceAktar(veri) is { } kopya)
            panel.UrunGorseli(IsletmeId, urunId, kopya, hg.KaynakSatiri);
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
