using Microsoft.AspNetCore.Mvc;
using QrMenu.Services;

namespace QrMenu.Pages.Panel;

public class AyarlarModel(PanelDeposu panel, MenuDeposu menu, HesapDeposu hesap) : PanelSayfasi
{
    public Isletme Isletme { get; private set; } = null!;
    [BindProperty] public string Ad { get; set; } = "";
    [BindProperty] public string Acilis { get; set; } = "";
    [BindProperty] public string Kapanis { get; set; } = "";
    public string? SifreHata { get; private set; }

    public void OnGet()
    {
        Isletme = menu.IsletmeBul(IsletmeId)!;
        (Ad, Acilis, Kapanis) = (Isletme.Ad, Isletme.Acilis ?? "", Isletme.Kapanis ?? "");
    }

    public IActionResult OnPostBilgiler()
    {
        Isletme = menu.IsletmeBul(IsletmeId)!;
        Hata = panel.BilgileriKaydet(IsletmeId, Ad, Acilis, Kapanis);
        if (Hata is not null) return Page();
        MesajVer("İşletme bilgileri kaydedildi.");
        return RedirectToPage();
    }

    public IActionResult OnPostGarsonYenile()
    {
        panel.GarsonAnahtariYenile(IsletmeId);
        MesajVer("Garson bağlantısı yenilendi. Eski bağlantıyla açık ekranlar çalışmayı bıraktı; yeni bağlantıyı personelinizle paylaşın.");
        return Redirect("/panel");
    }

    public async Task<IActionResult> OnPostSifre(string? mevcut, string? yeni, string? yeniTekrar)
    {
        OnGet();
        if (Demo) return Page();
        if (yeni != yeniTekrar) { SifreHata = "Yeni şifreler aynı değil."; return Page(); }
        SifreHata = hesap.KullaniciSifreDegistir(Oturum.KullaniciId(User), mevcut, yeni, out var guncel);
        if (SifreHata is not null) return Page();
        // Bu cihaz açık kalsın; diğer cihazlar damga değiştiği için çıkış yapar
        await Oturum.IsletmeGirisi(HttpContext, guncel!, hatirla: true);
        MesajVer("Şifreniz değişti. Diğer cihazlardaki oturumlar kapatıldı.");
        return RedirectToPage();
    }
}
