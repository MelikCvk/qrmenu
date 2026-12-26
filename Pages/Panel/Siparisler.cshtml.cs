using QrMenu.Services;

namespace QrMenu.Pages.Panel;

/// <summary>Masadan sipariş: bugünkü özet, en çok satanlar ve son siparişler. Canlı takip garson ekranındadır.</summary>
public class SiparislerModel(SiparisServisi siparisler, MenuDeposu menu) : PanelSayfasi
{
    public Isletme Isletme { get; private set; } = null!;
    public bool Acik { get; private set; }
    public GunlukSiparisOzeti Bugun { get; private set; } = null!;
    public IReadOnlyList<Siparis> Son { get; private set; } = [];

    public void OnGet()
    {
        Isletme = menu.IsletmeBul(IsletmeId)!;
        Acik = siparisler.AcikMi(IsletmeId);
        Bugun = siparisler.Bugun(IsletmeId);
        Son = siparisler.Son(IsletmeId, 50);
    }

    public static string Zaman(long ms) => Saat.YerelSaatDegeri(DateTimeOffset.FromUnixTimeMilliseconds(ms));
}
