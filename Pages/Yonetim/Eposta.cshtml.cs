using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Yonetim;

/// <summary>"Şifremi unuttum" e-postalarını gönderen hesap (ör. noreply@cevikpos.com). Şifre bir daha gösterilmez.</summary>
public class EpostaModel(EpostaAyari ayar, IEpostaGonderici gonderici, AlanAdlari alanlar) : PageModel
{
    public EpostaAyari.Degerler Degerler => ayar.Oku();
    public bool Hazir => ayar.Hazir;
    public string? Hata { get; private set; }
    public string? Mesaj => TempData["Mesaj"] as string;
    public string? DenemeMesaji { get; private set; }

    [BindProperty] public string Sunucu { get; set; } = "";
    [BindProperty] public int Port { get; set; } = 587;
    [BindProperty] public string Kullanici { get; set; } = "";
    [BindProperty] public string GonderenAd { get; set; } = "";

    public void OnGet()
    {
        var d = ayar.Oku();
        Sunucu = d.Sunucu.Length > 0 ? d.Sunucu : "mail." + string.Join('.', alanlar.AnaAlan.Split('.').TakeLast(2));
        Port = d.Port;
        Kullanici = d.Kullanici.Length > 0 ? d.Kullanici : "noreply@" + string.Join('.', alanlar.AnaAlan.Split('.').TakeLast(2));
        GonderenAd = d.GonderenAd;
    }

    public IActionResult OnPostKaydet(string? sifre)
    {
        Hata = ayar.Kaydet(Sunucu, Port, Kullanici, sifre, GonderenAd);
        if (Hata is not null) return Page();
        TempData["Mesaj"] = "Kaydedildi. Aşağıdan kendinize deneme e-postası gönderip çalıştığını doğrulayın.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeneAsync(string? alici, CancellationToken iptal)
    {
        OnGet();
        alici = (alici ?? "").Trim();
        if (alici.Length is < 3 or > 120 || !alici.Contains('@')) { Hata = "Deneme için geçerli bir e-posta yazın."; return Page(); }
        try
        {
            await gonderici.Gonder(alici, "Deneme e-postası", "E-posta gönderimi çalışıyor. Müşterileriniz \"Şifremi unuttum\" ile kendi şifrelerini yenileyebilir.",
                "<p>E-posta gönderimi çalışıyor. Müşterileriniz <strong>“Şifremi unuttum”</strong> ile kendi şifrelerini yenileyebilir.</p>", iptal);
            DenemeMesaji = $"✓ Deneme e-postası {alici} adresine gönderildi. Gelmediyse gereksiz (spam) klasörüne bakın.";
        }
        catch (EpostaHatasi ex) { Hata = ex.Message; }
        return Page();
    }

    public IActionResult OnPostSil()
    {
        ayar.Sil();
        TempData["Mesaj"] = "E-posta ayarı silindi; \"Şifremi unuttum\" sayfası müşteriyi size yönlendirir.";
        return RedirectToPage();
    }
}
