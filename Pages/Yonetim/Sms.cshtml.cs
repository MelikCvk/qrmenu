using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Yonetim;

/// <summary>SMS ile giriş: Netgsm kullanıcı kodu, API şifresi (gösterilmez), gönderici adı ve günlük güvenlik sınırı.</summary>
public class SmsModel(SmsAyari ayar, ISmsGonderici sms) : PageModel
{
    public bool Hazir => ayar.Hazir;
    [BindProperty] public string Kullanici { get; set; } = "";
    [BindProperty] public string Sifre { get; set; } = "";
    [BindProperty] public string Baslik { get; set; } = "";
    [BindProperty] public int Gunluk { get; set; } = SmsAyari.VarsayilanGunlukSinir;
    [BindProperty] public string DenemeNo { get; set; } = "";
    public string? Hata { get; private set; }
    public string? Mesaj => TempData["Mesaj"] as string;

    public void OnGet() => (Kullanici, Baslik, Gunluk) = (ayar.Kullanici, ayar.Baslik, ayar.GunlukSinir);

    public IActionResult OnPost()
    {
        if ((Hata = ayar.Kaydet(Kullanici, Sifre, Baslik, Gunluk)) is not null) return Page();
        TempData["Mesaj"] = ayar.Hazir ? "Kaydedildi. Şimdi kendi numaranıza deneme SMS'i gönderin." : "SMS ile giriş kapatıldı.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeneme(CancellationToken iptal)
    {
        OnGet();
        if (!ayar.Hazir) { Hata = "Önce ayarları kaydedin."; return Page(); }
        if (TelefonGirisi.Temizle(DenemeNo, out var no) is { } th) { Hata = th; return Page(); }
        if (await sms.Gonder(no, "QR Menu deneme mesaji: SMS gonderimi calisiyor.", iptal) is { } h) { Hata = h; return Page(); }
        TempData["Mesaj"] = $"Deneme SMS'i {TelefonGirisi.Goster(no)} numarasına gönderildi. Geldiyse işletmeler panelden telefon ekleyebilir.";
        return RedirectToPage();
    }
}
