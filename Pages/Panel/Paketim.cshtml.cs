using Microsoft.AspNetCore.Mvc;
using QrMenu.Services;

namespace QrMenu.Pages.Panel;

/// <summary>Paketim: kalan süre, paket fiyatları, havale bilgileri ve "Ödemeyi yaptım" bildirimi.</summary>
public class PaketimModel(OdemeDeposu odemeler, MenuDeposu menu, HesapDeposu hesaplar, SistemEpostalari epostalar, TimeProvider zaman) : PanelSayfasi
{
    public Isletme Isletme { get; private set; } = null!;
    public OdemeBilgisi Bilgi { get; private set; } = null!;
    public IReadOnlyList<OdemeBildirimi> Gecmis { get; private set; } = [];
    public int? KalanGun { get; private set; }
    public string? BitisTarihi { get; private set; }
    public bool Bekleyen => Gecmis.Any(g => g.Durum == OdemeDurumu.Bekliyor);
    public string Whatsapp { get; private set; } = "";

    [BindProperty] public string Paket { get; set; } = OdemePaketi.Yillik;
    [BindProperty] public string Gonderen { get; set; } = "";
    [BindProperty] public string Not { get; set; } = "";

    private IActionResult? Hazirla()
    {
        if (menu.IsletmeBul(IsletmeId) is not { } i) return NotFound();
        Isletme = i;
        Bilgi = odemeler.Bilgi();
        Gecmis = odemeler.Gecmis(IsletmeId);
        KalanGun = Sure.KalanGun(i, zaman);
        BitisTarihi = i.Bitis is long b ? Tarih(b) : null;
        if (Bilgi.Yillik <= 0) Paket = OdemePaketi.Aylik;
        return null;
    }

    public static string Tarih(long ms) =>
        DateTimeOffset.FromUnixTimeMilliseconds(ms).ToOffset(TimeSpan.FromHours(3)).ToString("d MMMM yyyy", new System.Globalization.CultureInfo("tr-TR"));

    public IActionResult OnGet() => Hazirla() ?? Page();

    public IActionResult OnPost()
    {
        if (Hazirla() is { } yok) return yok;
        if (Demo) { Hata = "Demoda ödeme bildirimi yapılamaz."; return Page(); }
        Hata = odemeler.Bildir(IsletmeId, Paket, Gonderen, Not, out _);
        if (Hata is not null) return Page();
        epostalar.OdemeBildirildi(hesaplar.YoneticiEpostasi(), Isletme.Ad, OdemePaketi.Ad(Paket), Saat.Fiyat(Bilgi.Fiyat(Paket)), Gonderen.Trim());
        MesajVer("Teşekkürler! Ödeme bildiriminiz alındı. Hesabımıza geçtiği görülünce süreniz kendiliğinden uzayacak (genellikle aynı iş günü).");
        return Redirect("/panel/paketim");
    }
}
