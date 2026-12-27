using Microsoft.AspNetCore.Mvc;
using QrMenu.Services;

namespace QrMenu.Pages.Panel;

/// <summary>Ekip: işletmeye müdür ya da ortak sahip davet etme, rol değiştirme, çıkarma. Yalnız sahip açar.</summary>
[SahipGerekli]
public class EkipModel(EkipDeposu ekip, MenuDeposu menu, SistemEpostalari epostalar) : PanelSayfasi
{
    public IReadOnlyList<EkipUyesi> Uyeler { get; private set; } = [];
    public IReadOnlyList<EkipDaveti> Davetler { get; private set; } = [];
    public long BenimId => Oturum.KullaniciId(User);
    public bool EpostaHazir => epostalar.Hazir;
    /// <summary>Az önce oluşturulan davetin bağlantısı (WhatsApp ile de gönderilebilsin diye bir kez gösterilir).</summary>
    public string? YeniDavetAdresi => TempData["DavetAdresi"] as string;

    public IActionResult OnGet()
    {
        if (Demo || Oturum.YoneticiMi(User) || Oturum.OrnekMi(User)) return Redirect("/panel");
        Uyeler = ekip.Uyeler(IsletmeId);
        Davetler = ekip.Davetler(IsletmeId);
        return Page();
    }

    public IActionResult OnPostDavet(string? eposta, string? rol)
    {
        if (ekip.DavetOlustur(IsletmeId, eposta, rol, out var kod) is { } h) { TempData["Hata"] = h; return RedirectToPage(); }
        var adres = $"{Request.Scheme}://{Request.Host}/davet?k={Uri.EscapeDataString(kod!)}";
        var isletme = menu.IsletmeBul(IsletmeId)!.Ad;
        if (epostalar.Hazir) epostalar.EkipDaveti(eposta!.Trim(), isletme, User.Identity?.Name ?? "İşletme sahibi", EkipDeposu.RolAdi(rol!), kod!);
        TempData["DavetAdresi"] = adres;
        MesajVer(epostalar.Hazir
            ? $"Davet {eposta!.Trim()} adresine gönderildi. İsterseniz aşağıdaki bağlantıyı WhatsApp ile de iletebilirsiniz."
            : "Davet oluşturuldu. Aşağıdaki bağlantıyı kişiye WhatsApp ya da SMS ile gönderin.");
        return RedirectToPage();
    }

    public IActionResult OnPostDavetSil(long id)
    {
        ekip.DavetSil(IsletmeId, id);
        MesajVer("Davet iptal edildi; bağlantı artık çalışmaz.");
        return RedirectToPage();
    }

    public IActionResult OnPostRol(long kullanici, string? rol)
    {
        SonucVer(ekip.RolDegistir(IsletmeId, kullanici, rol), "Rol güncellendi.");
        return RedirectToPage();
    }

    public IActionResult OnPostCikar(long kullanici)
    {
        if (kullanici == BenimId) { TempData["Hata"] = "Kendinizi buradan çıkaramazsınız. Önce başka birini sahip yapın, o sizi çıkarsın."; return RedirectToPage(); }
        SonucVer(ekip.UyeCikar(IsletmeId, kullanici), "Kişi ekipten çıkarıldı; açık oturumu kapandı.");
        return RedirectToPage();
    }

    public static string Tarih(long? ms) => ms is { } m ? TanitimIzni.TarihYazisi(m) : "henüz girmedi";
}
