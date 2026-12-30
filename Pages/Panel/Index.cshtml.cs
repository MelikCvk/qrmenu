using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Panel;

/// <summary>İşletme panelinin giriş sayfası. Menü düzenleme, masalar ve QR bir sonraki adımda buraya eklenecek.</summary>
public sealed record KurulumAdimi(string Ad, string Aciklama, string Adres, bool Tamam);

public class IndexModel(MenuDeposu menu, Istatistik istatistik, SiparisServisi siparisler) : PanelSayfasi
{
    public Isletme Isletme { get; private set; } = null!;
    public IReadOnlyList<Masa> Masalar { get; private set; } = [];
    public int UrunSayisi { get; private set; }
    public bool Hosgeldin { get; private set; }
    public IstatistikRaporu Rapor { get; private set; } = null!;
    public GunlukSiparisOzeti Siparis { get; private set; } = null!;
    public IReadOnlyList<KurulumAdimi> Kurulum { get; private set; } = [];
    public int KurulumYuzde => Kurulum.Count == 0 ? 100 : 100 * Kurulum.Count(a => a.Tamam) / Kurulum.Count;
    /// <summary>Son 7 günün önceki 7 güne göre değişimi (%); önceki hafta boşsa null.</summary>
    public int? Trend
    {
        get
        {
            if (Rapor.Gunler.Count < 14) return null;
            var once = Rapor.Gunler.Take(7).Sum(g => g.Sayi);
            var son = Rapor.Gunler.Skip(7).Sum(g => g.Sayi);
            return once == 0 ? null : (int)Math.Round(100.0 * (son - once) / once);
        }
    }

    public IActionResult OnGet()
    {
        if (menu.IsletmeBul(Oturum.IsletmeId(User)) is not { } i) return Redirect("/giris");
        Isletme = i;
        Masalar = menu.Masalar(i.Id);
        var urunler = menu.Menu(i.Id).SelectMany(k => k.Urunler).ToList();
        UrunSayisi = urunler.Count;
        Siparis = siparisler.Bugun(i.Id);
        var fotolu = urunler.Count(u => u.Gorsel is not null);
        var b = i.Baglantilar;
        Kurulum =
        [
            new("Menünüzü ekleyin", UrunSayisi >= 5 ? $"{UrunSayisi} ürün hazır" : "En az 5 ürün ekleyin; fotoğraftan tek seferde de aktarabilirsiniz", "/panel/menu", UrunSayisi >= 5),
            new("Ürün fotoğrafları", UrunSayisi == 0 ? "Fotoğraflı ürünler 2 kat daha çok sipariş alır" : $"{fotolu}/{UrunSayisi} ürün fotoğraflı", "/panel/menu", UrunSayisi > 0 && fotolu * 2 >= UrunSayisi),
            new("Logonuzu yükleyin", "Menünüzün açılışında görünür", "/panel/ayarlar#logo-baslik", i.Logo is not null),
            new("Masa QR'larını oluşturun", Masalar.Count > 0 ? $"{Masalar.Count} masa hazır" : "Masalarınızı ekleyip QR'ları yazdırın", "/panel/masalar", Masalar.Count > 0),
            new("İletişim bilgileri", "WhatsApp, telefon ve konum menüde düğme olur", "/panel/ayarlar#iletisim-baslik", b.Whatsapp.Length > 0 || b.Telefon.Length > 0),
            new("Google yorum bağlantısı", "Memnun misafiri Google'a yönlendirin", "/panel/ayarlar#yorum-baslik", i.GoogleYorum.Length > 0),
        ];
        Hosgeldin = TempData["Hosgeldin"] is true;
        Rapor = istatistik.Rapor(i.Id);
        return Page();
    }
}
