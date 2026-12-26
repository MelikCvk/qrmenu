using Microsoft.AspNetCore.Mvc;
using QrMenu.Services;

namespace QrMenu.Pages.Panel;

/// <summary>
/// Menüyü tek seferde ekleme. Üç başlangıç yolu, hepsi aynı listeye dolar ve kaydetmeden önce düzenlenebilir:
/// 1) menü fotoğrafı / PDF → yapay zekâ okur, 2) sektöre göre hazır menü, 3) listeyi elle yapıştırma.
/// </summary>
[RequestFormLimits(MultipartBodyLengthLimit = MenuOkuyucu.AzamiBoyut * MenuOkuyucu.AzamiDosya + 1_000_000)]
[RequestSizeLimit(MenuOkuyucu.AzamiBoyut * MenuOkuyucu.AzamiDosya + 1_500_000)]
public class TopluModel(PanelDeposu panel, MenuOkuyucu okuyucu, MenuDeposu menu) : PanelSayfasi
{
    [BindProperty] public string Liste { get; set; } = "";
    public List<string> Hatalar { get; private set; } = [];
    /// <summary>Liste bir kaynaktan doldu: kullanıcıya "kontrol edip kaydedin" uyarısı gösterilir.</summary>
    public string? Doldu { get; private set; }
    public bool YapayZekaHazir => okuyucu.Hazir;
    public bool MenuBos { get; private set; }

    public const string Ornek = """
        # Pilavlar
        Sade Pilav | Yarım 100 | 1 Porsiyon 130 | 1,5 Porsiyon 160 | Duble 200
        Bol Tavuklu Pilav | 1 Porsiyon 200 | 1,5 Porsiyon 250
        # Tatlılar
        Sütlaç 120
        # İçecekler
        Ayran | 30 | 300 ml
        Kutu Kola 80
        """;

    private void Hazirla() => MenuBos = panel.Menu(IsletmeId).All(k => k.Urunler.Count == 0);

    public void OnGet(string? hazir)
    {
        Hazirla();
        if (HazirMenuler.Bul(hazir) is { } h)
        {
            Liste = h.Liste;
            Doldu = $"“{h.Ad}” hazır menüsü listeye kondu. Ürünleri ve fiyatları kendinize göre düzeltin, istemediğiniz satırları silin, sonra “Listeyi ekle”ye basın.";
        }
    }

    public async Task<IActionResult> OnPostOkuAsync(List<IFormFile> dosyalar, CancellationToken iptal)
    {
        Hazirla();
        if (Demo) { Hata = "Demoda yapay zekâ ile aktarma kapalı. Hazır menülerden birini deneyebilirsiniz."; return Page(); }
        var secilen = dosyalar.Where(d => d is { Length: > 0 }).ToList();
        if (secilen.Count == 0) { Hata = "Menünün fotoğrafını ya da PDF'ini seçin."; return Page(); }
        if (secilen.Count > MenuOkuyucu.AzamiDosya) { Hata = $"Tek seferde en fazla {MenuOkuyucu.AzamiDosya} dosya yükleyin."; return Page(); }
        var okunan = new List<(byte[], string)>();
        foreach (var d in secilen)
        {
            if (d.Length > MenuOkuyucu.AzamiBoyut) { Hata = $"“{d.FileName}” çok büyük (en fazla 8 MB)."; return Page(); }
            using var ms = new MemoryStream();
            await d.CopyToAsync(ms, iptal);
            var veri = ms.ToArray();
            if (MenuOkuyucu.Tur(veri) is not { } tur) { Hata = $"“{d.FileName}” fotoğraf (JPG, PNG, WEBP) ya da PDF değil."; return Page(); }
            okunan.Add((veri, tur));
        }
        try
        {
            Liste = await okuyucu.Oku(okunan, iptal);
            var (urunler, _) = TopluMenu.Coz(Liste);
            Doldu = $"Yapay zekâ menünüzden {urunler.Count} ürün okudu. Lütfen adları ve fiyatları kontrol edin; eksik ya da yanlış satırları düzeltip “Listeyi ekle”ye basın.";
        }
        catch (AktarmaHatasi ex) { Hata = ex.Message; }
        return Page();
    }

    public IActionResult OnPost()
    {
        Hazirla();
        var (hatalar, eklenen, guncellenen, yeniKategori) = panel.TopluEkle(IsletmeId, Liste);
        if (hatalar.Count > 0)
        {
            Hatalar = hatalar.Take(30).ToList();
            if (hatalar.Count > 30) Hatalar.Add($"… ve {hatalar.Count - 30} hata daha.");
            Hata = "Liste kaydedilmedi; aşağıdaki satırları düzeltip tekrar deneyin. (Hiçbir şey eklenmedi.)";
            return Page();
        }
        var parcalar = new List<string>();
        if (eklenen > 0) parcalar.Add($"{eklenen} ürün eklendi");
        if (guncellenen > 0) parcalar.Add($"{guncellenen} ürünün fiyatı güncellendi");
        if (yeniKategori > 0) parcalar.Add($"{yeniKategori} yeni kategori açıldı");
        MesajVer(string.Join(", ", parcalar) + ". Menünüzde hemen görünür.");
        return Redirect("/panel/menu");
    }
}
