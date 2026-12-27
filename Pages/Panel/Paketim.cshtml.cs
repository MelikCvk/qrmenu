using Microsoft.AspNetCore.Mvc;
using QrMenu.Services;

namespace QrMenu.Pages.Panel;

/// <summary>Paketim: kalan süre, paket fiyatları, havale bilgileri ve "Ödemeyi yaptım" bildirimi.</summary>
[SahipGerekli]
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
    [BindProperty] public string KuponKodu { get; set; } = "";
    /// <summary>Geçerli kupon girildiyse (Uygula ya da gönderimde).</summary>
    public Kupon? Kupon { get; private set; }
    public string? KuponHata { get; private set; }

    /// <summary>Kupon uygulanmış fiyat (kupon bu pakete geçmiyorsa liste fiyatı).</summary>
    public long Fiyat(string paket)
    {
        var f = Bilgi.Fiyat(paket);
        return Kupon is { } k && (k.Paket.Length == 0 || k.Paket == paket) ? f - k.Indirim(f) : f;
    }

    private void KuponDene()
    {
        if (string.IsNullOrWhiteSpace(KuponKodu)) return;
        KuponHata = odemeler.KuponBul(KuponKodu, Paket, out var k);
        if (KuponHata is not null && k is null && Paket != OdemePaketi.Aylik && odemeler.KuponBul(KuponKodu, OdemePaketi.Aylik, out var k2) is null) { Paket = OdemePaketi.Aylik; KuponHata = null; k = k2; }
        else if (KuponHata is not null && k is null && Paket != OdemePaketi.Yillik && odemeler.KuponBul(KuponKodu, OdemePaketi.Yillik, out var k3) is null) { Paket = OdemePaketi.Yillik; KuponHata = null; k = k3; }
        Kupon = k;
        if (k is not null) KuponKodu = k.Kod;
    }

    public IActionResult OnPostKupon()
    {
        if (Hazirla() is { } yok) return yok;
        ModelState.Clear();
        if (string.IsNullOrWhiteSpace(KuponKodu)) { KuponHata = "İndirim kodunu yazın."; return Page(); }
        KuponDene();
        return Page();
    }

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

    public IActionResult OnGet(string? kupon)
    {
        if (Hazirla() is { } yok) return yok;
        // Kampanya duyurusundan "Paketim'de kullan": kod hazır girilip uygulanır
        if (!string.IsNullOrWhiteSpace(kupon) && kupon.Length <= 20 && Bilgi.Hazir) { KuponKodu = kupon; KuponDene(); }
        return Page();
    }

    public IActionResult OnPost()
    {
        if (Hazirla() is { } yok) return yok;
        if (Demo) { Hata = "Demoda ödeme bildirimi yapılamaz."; return Page(); }
        Hata = odemeler.Bildir(IsletmeId, Paket, Gonderen, Not, KuponKodu, out _);
        if (Hata is not null) { KuponDene(); return Page(); }
        KuponDene();
        epostalar.OdemeBildirildi(hesaplar.YoneticiEpostasi(), Isletme.Ad, OdemePaketi.Ad(Paket),
            Saat.Fiyat(Fiyat(Paket)) + (Kupon is { } k ? $" ({k.Kod} kodu ile)" : ""), Gonderen.Trim());
        MesajVer("Teşekkürler! Ödeme bildiriminiz alındı. Hesabımıza geçtiği görülünce süreniz kendiliğinden uzayacak (genellikle aynı iş günü).");
        return Redirect("/panel/paketim");
    }
}
