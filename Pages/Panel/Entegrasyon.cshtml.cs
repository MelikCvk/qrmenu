using Microsoft.AspNetCore.Mvc;
using QrMenu.Services;

namespace QrMenu.Pages.Panel;

/// <summary>Kasa entegrasyonu (ÇevikPos vb.): API anahtarları ve yeni sipariş/çağrı webhook'u. Yalnız sahip açar.</summary>
[SahipGerekli]
public class EntegrasyonModel(EntegrasyonDeposu depo, WebhookGonderici webhook) : PanelSayfasi
{
    public IReadOnlyList<ApiAnahtarKaydi> Anahtarlar { get; private set; } = [];
    public string WebhookAdres { get; private set; } = "";
    public string WebhookGizli { get; private set; } = "";
    public WebhookGonderici.SonDurum? SonWebhook { get; private set; }
    /// <summary>Demo ve Örnek Kafe oturumunda anahtar üretilmez (paylaşılan / geçici işletme).</summary>
    public bool Kapali => Demo || Oturum.OrnekMi(User);
    public string ApiAdresi => $"{Request.Scheme}://{Request.Host}/api/v1";
    /// <summary>Az önce oluşturulan anahtar: yalnız bir kez gösterilir.</summary>
    public string? YeniAnahtar => TempData["YeniAnahtar"] as string;

    public void OnGet()
    {
        Anahtarlar = depo.Anahtarlar(IsletmeId);
        (WebhookAdres, WebhookGizli) = depo.Webhook(IsletmeId);
        SonWebhook = webhook.Son(IsletmeId);
    }

    public IActionResult OnPostAnahtar(string? ad)
    {
        if (Kapali) return Kapalidir();
        if (depo.AnahtarOlustur(IsletmeId, ad, out var anahtar) is { } h) { TempData["Hata"] = h; return RedirectToPage(); }
        TempData["YeniAnahtar"] = anahtar;
        MesajVer("Anahtar oluşturuldu. Şimdi kopyalayıp ÇevikPos ayarlarına yapıştırın; bu sayfadan çıkınca bir daha gösterilmez.");
        return RedirectToPage();
    }

    public IActionResult OnPostAnahtarSil(long id)
    {
        SonucVer(depo.AnahtarSil(IsletmeId, id) ? null : "Anahtar bulunamadı.", "Anahtar silindi; bu anahtarı kullanan kasa artık bağlanamaz.");
        return RedirectToPage();
    }

    public IActionResult OnPostWebhook(string? adres)
    {
        if (Kapali) return Kapalidir();
        SonucVer(depo.WebhookKaydet(IsletmeId, adres), string.IsNullOrWhiteSpace(adres) ? "Webhook kapatıldı." : "Webhook adresi kaydedildi.");
        return RedirectToPage();
    }

    public IActionResult OnPostGizliYenile()
    {
        if (Kapali) return Kapalidir();
        depo.WebhookGizliYenile(IsletmeId);
        MesajVer("İmza anahtarı yenilendi. Yenisini ÇevikPos ayarlarına girin.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeneme(CancellationToken iptal)
    {
        if (Kapali) return Kapalidir();
        var s = await webhook.Dene(IsletmeId, iptal);
        SonucVer(s.Basarili ? null : "Deneme iletilemedi: " + s.Mesaj, "Deneme bildirimi iletildi: " + s.Mesaj);
        return RedirectToPage();
    }

    private IActionResult Kapalidir()
    {
        TempData["Hata"] = "Demo ve örnek menüde entegrasyon kapalı. Kendi işletmenizin panelinde kullanabilirsiniz.";
        return RedirectToPage();
    }

    public static string Tarih(long? ms) => ms is { } m ? TanitimIzni.TarihYazisi(m) : "henüz kullanılmadı";
}
