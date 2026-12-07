using QrMenu.Services;

namespace QrMenu.Pages.Panel;

/// <summary>A4 çıktı: sayfa başına 6 masa kartı (kesim çizgili). Tarayıcıdan "PDF olarak kaydet" ile PDF olur.</summary>
public class YazdirModel(PanelDeposu panel, MenuDeposu menu) : PanelSayfasi
{
    public Isletme Isletme { get; private set; } = null!;
    public IReadOnlyList<(Masa Masa, string Qr)> Kartlar { get; private set; } = [];
    public string Alan { get; private set; } = "";

    public void OnGet()
    {
        Isletme = menu.IsletmeBul(IsletmeId)!;
        Alan = Request.Host.Host;
        Kartlar = panel.Masalar(IsletmeId)
            .Select(m => (m, QrKod.DataUri(Gorunum.TamAdres(Request, $"/{Isletme.Slug}/m/{m.Anahtar}"), 10)))
            .ToList();
    }
}
