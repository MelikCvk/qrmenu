using Microsoft.AspNetCore.Mvc;
using QrMenu.Services;

namespace QrMenu.Pages.Panel;

/// <summary>Misafir menüsünün şablonu ve rengi; seçim yapılırken telefonda canlı önizleme.</summary>
public class GorunumModel(PanelDeposu panel, MenuDeposu menu, GorselDeposu gorseller, CeviriServisi ceviri, EkCeviriServisi ekCeviri) : PanelSayfasi
{
    public EksikCeviri Eksik { get; private set; } = new(0, 0, 0, false);
    public bool CeviriHazir => ceviri.Hazir;

    public Isletme Isletme { get; private set; } = null!;
    [BindProperty] public string Sablon { get; set; } = Tema.VarsayilanSablon;
    [BindProperty] public string Renk { get; set; } = Tema.VarsayilanRenk;
    [BindProperty] public string OzelRenk { get; set; } = "#0f766e";
    [BindProperty] public string Yazi { get; set; } = "";
    [BindProperty] public string? Karsilama { get; set; }
    [BindProperty] public bool Ingilizce { get; set; }
    [BindProperty] public string? KarsilamaEn { get; set; }
    [BindProperty] public List<string> EkDiller { get; set; } = [];
    [BindProperty] public bool KapakKategori { get; set; }

    /// <summary>Açık ek dillerde henüz çevrilmemiş metin sayısı.</summary>
    public int EkEksik(string dil) => ekCeviri.Eksik(IsletmeId, dil);

    public void OnGet()
    {
        Isletme = menu.IsletmeBul(IsletmeId)!;
        Eksik = ceviri.Eksikler(IsletmeId);
        (Sablon, Renk, Karsilama, Ingilizce, KarsilamaEn) = (Isletme.Sablon, Isletme.Renk, Isletme.Karsilama, Isletme.Ingilizce, Isletme.KarsilamaEn);
        EkDiller = [.. Isletme.EkDilListesi];
        KapakKategori = Isletme.KapakKategori;
        if (Isletme.OzelRenk.Length > 0) OzelRenk = Isletme.OzelRenk;
        Yazi = Isletme.Yazi;
    }

    public IActionResult OnPost()
    {
        Isletme = menu.IsletmeBul(IsletmeId)!;
        Eksik = ceviri.Eksikler(IsletmeId);
        // Karşılama değişti, İngilizcesine dokunulmadı: eski çeviri silinir, otomatik yeniden çevrilir
        if ((Karsilama ?? "").Trim() != Isletme.Karsilama && (KarsilamaEn ?? "").Trim() == Isletme.KarsilamaEn) KarsilamaEn = "";
        Hata = panel.GorunumKaydet(IsletmeId, Sablon, Renk, OzelRenk, Yazi) ?? panel.KarsilamaKaydet(IsletmeId, Karsilama) ?? panel.DilKaydet(IsletmeId, Ingilizce, KarsilamaEn);
        if (Hata is not null) return Page();
        panel.EkDilKaydet(IsletmeId, EkDiller);
        panel.KapakKategoriKaydet(IsletmeId, KapakKategori);
        var s = Tema.Sablonlar.First(x => x.Kod == Sablon).Ad;
        var r = Tema.Renkler.FirstOrDefault(x => x.Kod == Renk)?.Ad ?? "Özel";
        MesajVer($"Menünüz artık “{s}” şablonunda, {r.ToLower(new System.Globalization.CultureInfo("tr-TR"))} renkte" + (Yazi.Length > 0 ? $", {Tema.Yazilar.First(y => y.Kod == Yazi).Ad} yazı tipiyle." : "."));
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostKapakAsync(IFormFile? kapak, bool kaldir)
    {
        if (Demo) { TempData["Hata"] = "Demoda fotoğraf yükleme kapalı."; return RedirectToPage(); }
        if (kaldir)
        {
            panel.KapakKaydet(IsletmeId, null);
            MesajVer("Kapak fotoğrafı kaldırıldı; kapakta öne çıkan ürününüzün fotoğrafı görünür.");
            return RedirectToPage();
        }
        if (kapak is not { Length: > 0 }) { TempData["Hata"] = "Bir fotoğraf seçin."; return RedirectToPage(); }
        var (ad, hata) = await gorseller.Kaydet(IsletmeId, kapak);
        if (hata is not null) { TempData["Hata"] = hata; return RedirectToPage(); }
        panel.KapakKaydet(IsletmeId, ad);
        MesajVer("Kapak fotoğrafı kaydedildi.");
        return RedirectToPage();
    }

    /// <summary>İngilizcesi boş olan her şeyi yapay zekâyla çevirir; elle girilmiş çeviriler korunur.</summary>
    public async Task<IActionResult> OnPostCevirAsync(string? geri, CancellationToken iptal)
    {
        IActionResult Don() => geri == "menu" ? RedirectToPage("/Panel/Menu") : RedirectToPage(null, null, "ceviri");
        if (Demo) { TempData["Hata"] = "Demoda otomatik çeviri kapalı. Örnek Kafe'nin İngilizcesini TR / EN düğmesiyle görebilirsiniz."; return Don(); }
        if (!ceviri.Hazir) { TempData["Hata"] = "Otomatik çeviri şu an kapalı."; return Don(); }
        try
        {
            var (cevrilen, kalan) = await ceviri.HepsiniCevir(IsletmeId, iptal);
            if (cevrilen == 0 && kalan == 0) MesajVer("Menünüzün İngilizcesi zaten tam.");
            else
            {
                panel.DilKaydet(IsletmeId, true, menu.IsletmeBul(IsletmeId)!.KarsilamaEn);
                MesajVer(kalan == 0
                    ? $"{cevrilen} metin İngilizceye çevrildi; İngilizce menü açık. Beğenmediğiniz çeviriyi ürün sayfasından düzeltebilirsiniz."
                    : $"{cevrilen} metin çevrildi, {kalan} metin kaldı. Devam etmek için düğmeye yeniden basın.");
            }
        }
        catch (CeviriHatasi ex) { TempData["Hata"] = ex.Message; }
        return Don();
    }
}
