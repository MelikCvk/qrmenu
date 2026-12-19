using QrMenu.Services;

namespace QrMenu.Pages.Panel;

/// <summary>A4 çıktı: sayfa başına 6 masa kartı (kesim çizgili). Tarayıcıdan "PDF olarak kaydet" ile PDF olur.</summary>
public class YazdirModel(PanelDeposu panel, MenuDeposu menu) : PanelSayfasi
{
    public Isletme Isletme { get; private set; } = null!;
    public IReadOnlyList<(Masa Masa, string Qr)> Kartlar { get; private set; } = [];
    public string Alan { get; private set; } = "";
    /// <summary>Wi-Fi girilmişse kartın altına basılan Wi-Fi QR kodu.</summary>
    public string? WifiQr { get; private set; }
    public IletisimBilgisi Wifi { get; private set; } = IletisimBilgisi.Bos;

    public void OnGet()
    {
        Isletme = menu.IsletmeBul(IsletmeId)!;
        Alan = Request.Host.Host;
        Wifi = Isletme.Baglantilar;
        if (Wifi.WifiAd.Length > 0) WifiQr = QrKod.DataUri(Wifi.WifiQrMetni, 8);
        Kartlar = panel.Masalar(IsletmeId)
            .Select(m => (m, QrKod.DataUri(Gorunum.MasaAdresi(Request, Isletme, m.Anahtar), 10)))
            .ToList();
    }
}
