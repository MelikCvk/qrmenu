using Microsoft.AspNetCore.Mvc;
using QrMenu.Services;

namespace QrMenu.Pages.Panel;

/// <summary>Menüyü liste olarak yapıştırıp tek seferde ekleme (kategoriler, ürünler, porsiyon fiyatları).</summary>
public class TopluModel(PanelDeposu panel) : PanelSayfasi
{
    [BindProperty] public string Liste { get; set; } = "";
    public List<string> Hatalar { get; private set; } = [];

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

    public void OnGet() { }

    public IActionResult OnPost()
    {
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
