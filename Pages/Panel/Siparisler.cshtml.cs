using QrMenu.Services;

namespace QrMenu.Pages.Panel;

/// <summary>Masadan sipariş: bugünkü özet, en çok satanlar ve son siparişler. Canlı takip garson ekranındadır.</summary>
public class SiparislerModel(SiparisServisi siparisler, MenuDeposu menu, AltMenuDeposu altMenuler) : PanelSayfasi
{
    public Isletme Isletme { get; private set; } = null!;
    public bool Acik { get; private set; }
    public GunlukSiparisOzeti Bugun { get; private set; } = null!;
    public IReadOnlyList<Siparis> Son { get; private set; } = [];
    public IReadOnlyList<AltMenu> Istasyonlar { get; private set; } = [];

    /// <summary>Ekran bağlantısı: ?ekran=mutfak / garson ya da ?istasyon=bar; anahtar # kısmında (sunucuya gitmez).</summary>
    public string EkranAdresi(string sorgu) => $"/garson/{Isletme.Slug}{(sorgu.Length > 0 ? "?" + sorgu : "")}#{Isletme.GarsonAnahtari}";

    public void OnGet()
    {
        Isletme = menu.IsletmeBul(IsletmeId)!;
        Acik = siparisler.AcikMi(IsletmeId);
        Bugun = siparisler.Bugun(IsletmeId);
        Son = siparisler.Son(IsletmeId, 50);
        Istasyonlar = altMenuler.Liste(IsletmeId);
    }

    public static string Zaman(long ms) => Saat.YerelSaatDegeri(DateTimeOffset.FromUnixTimeMilliseconds(ms));
}
