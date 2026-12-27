using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Yonetim;

/// <summary>Ödemeler: paket fiyatları ve havale bilgileri; işletmelerin ödeme bildirimlerini onaylama / reddetme.</summary>
public class OdemelerModel(OdemeDeposu odemeler, HesapDeposu hesaplar, MenuDeposu menu, SistemEpostalari epostalar, KampanyaDuyurusuDeposu kampanya) : PageModel
{
    public IReadOnlyList<OdemeBildirimi> Bekleyenler { get; private set; } = [];
    public IReadOnlyList<OdemeBildirimi> Sonuclananlar { get; private set; } = [];
    public OdemeBilgisi Bilgi { get; private set; } = null!;
    public IReadOnlyList<Kupon> Kuponlar { get; private set; } = [];
    public string? Hata { get => _hata ?? TempData["Hata"] as string; private set => _hata = value; }
    private string? _hata;
    public string? Mesaj => TempData["Mesaj"] as string;
    public bool EpostaHazir => epostalar.Hazir;

    [BindProperty] public bool Acik { get; set; }
    [BindProperty] public string Aylik { get; set; } = "";
    [BindProperty] public string Yillik { get; set; } = "";
    [BindProperty] public string Iban { get; set; } = "";
    [BindProperty] public string Alici { get; set; } = "";
    [BindProperty] public string Banka { get; set; } = "";
    [BindProperty] public string Not { get; set; } = "";

    private void Yukle()
    {
        Bekleyenler = odemeler.Bekleyenler();
        Sonuclananlar = odemeler.Sonuclananlar();
        Bilgi = odemeler.Bilgi();
        Kuponlar = odemeler.Kuponlar();
        Kampanya = kampanya.Oku();
    }

    public KampanyaDuyurusuDeposu.Ayar Kampanya { get; private set; } = null!;
    public (bool Yayinda, string Yazi) KampanyaDurumu => kampanya.Durum();
    /// <summary>Kampanya kaydının sonucu kartın içinde gösterilir (sayfa #kampanya'ya kaydığı için üstteki mesaj görünmüyordu).</summary>
    public string? KampanyaHata => TempData["KampanyaHata"] as string;
    public string? KampanyaMesaj => TempData["KampanyaMesaj"] as string;

    public IActionResult OnPostKampanya(bool acik, string[]? bicim, string? yer, string? baslik, string? metin, string? kod, string? dugme, string? adres)
    {
        if (kampanya.Kaydet(acik, bicim, yer, baslik, metin, kod, dugme, adres) is { } h) { TempData["KampanyaHata"] = h; return Redirect("/yonetim/odemeler#kampanya"); }
        TempData["KampanyaMesaj"] = acik ? "Kaydedildi. Görmek için “Ana sayfada gör”e dokunun." : "Kaydedildi; duyuru kapalı.";
        return Redirect("/yonetim/odemeler#kampanya");
    }

    public void OnGet()
    {
        Yukle();
        (Acik, Aylik, Yillik, Iban, Alici, Banka, Not) = (Bilgi.Acik, PanelDeposu.FiyatYaz(Bilgi.Aylik), PanelDeposu.FiyatYaz(Bilgi.Yillik), Bilgi.IbanGrupla, Bilgi.Alici, Bilgi.Banka, Bilgi.Not);
    }

    public IActionResult OnPostAyar()
    {
        Hata = odemeler.BilgiKaydet(Acik, Aylik, Yillik, Iban, Alici, Banka, Not);
        if (Hata is not null) { Yukle(); return Page(); }
        TempData["Mesaj"] = Acik ? "Kaydedildi. İşletmeler Paketim sayfasından havale bilgilerini görüp ödeme bildirebilir." : "Kaydedildi. Online paket satışı kapalı; Paketim sayfası iletişime yönlendirir.";
        return RedirectToPage();
    }

    public IActionResult OnPostOnayla(long id)
    {
        var o = odemeler.Bul(id);
        var hata = odemeler.Onayla(id);
        if (hata is null && o is not null)
        {
            var bitis = menu.IsletmeBul(o.IsletmeId)?.Bitis;
            if (hesaplar.IsletmeKullanicisi(o.IsletmeId) is { } k && bitis is long b)
                epostalar.OdemeOnaylandi(k.Eposta, k.AdSoyad, OdemePaketi.Ad(o.Paket), Panel.PaketimModel.Tarih(b));
            TempData["Mesaj"] = $"{o.IsletmeAdi}: {OdemePaketi.Ad(o.Paket).ToLowerInvariant()} paket onaylandı, süre {OdemePaketi.Sure(o.Paket).Days} gün uzatıldı.";
        }
        else TempData["Mesaj"] = hata;
        return RedirectToPage();
    }

    public IActionResult OnPostReddet(long id, string? sebep)
    {
        var hata = odemeler.Reddet(id, sebep);
        TempData["Mesaj"] = hata ?? "Bildirim reddedildi; işletme Paketim sayfasında sebebi görür.";
        return RedirectToPage();
    }

    public IActionResult OnPostKupon(string? kod, string? tur, string? deger, string? paket, string? sonTarih, string? sinir)
    {
        Hata = odemeler.KuponEkle(kod, tur, deger, paket, sonTarih, sinir);
        if (Hata is not null) { OnGet(); return Page(); }
        TempData["Mesaj"] = $"{OdemeDeposu.KuponTemizle(kod)} kodu eklendi. İşletmeler Paketim sayfasında bu kodu girerek indirim alır.";
        return RedirectToPage(null, null, "kuponlar");
    }

    public IActionResult OnPostKuponDurum(long id, bool aktif)
    {
        odemeler.KuponAktif(id, aktif);
        TempData["Mesaj"] = aktif ? "Kod yeniden açıldı." : "Kod durduruldu; artık kullanılamaz.";
        return RedirectToPage(null, null, "kuponlar");
    }
}
