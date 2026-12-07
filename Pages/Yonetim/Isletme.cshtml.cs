using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Yonetim;

public class IsletmeModel(HesapDeposu hesap, AlanAdlari alanlar) : PageModel
{
    public IsletmeSatiri Isletme { get; private set; } = null!;
    /// <summary>Yalnızca oluşturma / yenileme sonrası ilk açılışta dolu.</summary>
    public string? YeniAnahtar { get; private set; }
    public string? Mesaj { get; private set; }
    public string? AlanHata { get; private set; }
    public OzelAlanBilgisi? Alan { get; private set; }
    public string AnaAlan => alanlar.AnaAlan;
    /// <summary>true: bize yönleniyor, false: yönlenmiyor, null: kontrol edilemedi.</summary>
    public bool? DnsDogru { get; private set; }

    public async Task<IActionResult> OnGetAsync(long id, CancellationToken iptal)
    {
        if (hesap.IsletmeSatiri(id) is not { } i) return NotFound();
        Isletme = i;
        YeniAnahtar = TempData["YeniAnahtar"] as string;
        Mesaj = TempData["Mesaj"] as string;
        AlanHata = TempData["AlanHata"] as string;
        Alan = alanlar.Bilgi(id);
        if (Alan is not null) DnsDogru = await alanlar.DnsYonleniyorMu(Alan.Alan, iptal);
        return Page();
    }

    public IActionResult OnPostAlan(long id, string? alan)
    {
        if (hesap.IsletmeSatiri(id) is null) return NotFound();
        if (alanlar.Kaydet(id, alan) is { } hata) TempData["AlanHata"] = hata;
        else TempData["Mesaj"] = string.IsNullOrWhiteSpace(alan) ? "Özel alan adı kaldırıldı; QR'lar ana adresle üretilir." : "Alan adı kaydedildi. Plesk ve SSL hazır olunca yayına alın.";
        return Redirect($"/yonetim/isletme/{id}");
    }

    public IActionResult OnPostAlanYayin(long id, bool aktif)
    {
        if (hesap.IsletmeSatiri(id) is null) return NotFound();
        TempData["Mesaj"] = alanlar.YayinDurumu(id, aktif)
            ? (aktif ? "Alan adı yayında. Müşterinin paneli ve QR'ları artık bu adresi kullanıyor." : "Alan adı yayından alındı; QR'lar ana adresle üretilir.")
            : "Önce alan adı tanımlayın.";
        return Redirect($"/yonetim/isletme/{id}");
    }

    public IActionResult OnPostAnahtarYenile(long id)
    {
        if (hesap.AnahtarYenile(id) is { } a) TempData["YeniAnahtar"] = a;
        else TempData["Mesaj"] = "Bu işletme kayıt olmuş; anahtar yenilenemez.";
        return Redirect($"/yonetim/isletme/{id}");
    }

    public IActionResult OnPostDurum(long id, bool askiya)
    {
        TempData["Mesaj"] = hesap.DurumDegistir(id, askiya)
            ? (askiya ? "İşletme askıya alındı: menüsü ve paneli kapandı." : "İşletme yeniden açıldı.")
            : "Durum değiştirilemedi.";
        return Redirect($"/yonetim/isletme/{id}");
    }
}
