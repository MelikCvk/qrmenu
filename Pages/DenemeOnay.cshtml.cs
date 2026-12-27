using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages;

/// <summary>
/// E-postadaki onay bağlantısı: şifre belirlenince işletme ve hesap açılır. Bağlantıyı açmak (GET) hiçbir şey değiştirmez;
/// e-posta güvenlik tarayıcıları bağlantıyı önceden açsa da kod harcanmaz.
/// </summary>
public class DenemeOnayModel(HesapDeposu hesap, SistemAyarlari ayarlar, KayitSiniri sinir, TanitimIzni tanitim) : PageModel
{
    [BindProperty(SupportsGet = true, Name = "k")] public string Kod { get; set; } = "";
    [BindProperty] public string Sifre { get; set; } = "";
    [BindProperty] public string SifreTekrar { get; set; } = "";
    public HesapDeposu.DenemeBasvurusu? Basvuru { get; private set; }
    public string? Hata { get; private set; }

    public IActionResult OnGet()
    {
        if (!ayarlar.DenemeAcik) return NotFound();
        if (!sinir.Sinir.KilitliMi(Oturum.Ip(HttpContext))) Basvuru = hesap.Basvuru(Kod);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ayarlar.DenemeAcik) return NotFound();
        var ip = Oturum.Ip(HttpContext);
        if (sinir.Sinir.KilitliMi(ip)) { Hata = "Çok fazla hatalı deneme. 15 dakika sonra tekrar deneyin."; return Page(); }
        Basvuru = hesap.Basvuru(Kod);
        if (Basvuru is null) { sinir.Sinir.Hata(ip); return Page(); }
        if (Sifre != SifreTekrar) { Hata = "Şifreler aynı değil."; return Page(); }

        switch (hesap.DenemeOnayla(Kod, Sifre, ayarlar.DenemeGunu))
        {
            case KayitSonucu.Basarili b:
                if (Basvuru.Ileti) tanitim.Ayarla(b.Kullanici.Id, true, "deneme", ip); // onay başvuruda verildi, e-posta artık doğrulandı
                await Oturum.IsletmeGirisi(HttpContext, b.Kullanici, hatirla: true);
                TempData["Hosgeldin"] = true;
                return Redirect("/panel");
            case KayitSonucu.Hatali h:
                Hata = h.Mesaj;
                return Page();
            default:
                return StatusCode(500);
        }
    }
}
