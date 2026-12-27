using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages;

/// <summary>
/// Ücretsiz deneme başvurusu. İşletme burada AÇILMAZ: e-postaya onay bağlantısı gider, şifre orada belirlenir.
/// Yalnızca yönetimden açıldıysa ve e-posta gönderimi kuruluysa çalışır; yoksa sayfa yoktur (404).
/// </summary>
public class DenemeModel(HesapDeposu hesap, SistemAyarlari ayarlar, SistemEpostalari eposta, DenemeKayitSiniri sinir, GoogleGirisi google) : PageModel
{
    [BindProperty] public string IsletmeAdi { get; set; } = "";
    [BindProperty] public string AdSoyad { get; set; } = "";
    [BindProperty] public string Eposta { get; set; } = "";
    [BindProperty] public string Telefon { get; set; } = "";
    [BindProperty] public bool Onay { get; set; }
    [BindProperty] public bool Ileti { get; set; }
    /// <summary>Botlar için görünmez tuzak alan: doluysa hiçbir şey yapılmaz.</summary>
    [BindProperty] public string? Web { get; set; }
    public string? Hata { get; private set; }
    /// <summary>Onay e-postası gönderildi (ya da adres kayıtlıydı; ikisi aynı görünür).</summary>
    public string? GonderilenAdres { get; private set; }
    public int Gun => ayarlar.DenemeGunu;
    /// <summary>E-postayla başvuru (onay bağlantısı) için SMTP gerekir.</summary>
    public bool EpostaAcik => ayarlar.DenemeAcik && eposta.Hazir;
    /// <summary>Google ile kayıtta e-posta Google'dan doğrulanmış gelir; SMTP gerekmez.</summary>
    public bool GoogleAcik => ayarlar.DenemeAcik && google.Hazir;

    public IActionResult OnGet() => EpostaAcik || GoogleAcik ? Page() : NotFound();

    public IActionResult OnPost()
    {
        if (!EpostaAcik) return NotFound();
        var ip = Oturum.Ip(HttpContext);
        if (sinir.Sinir.KilitliMi(ip)) { Hata = "Çok fazla deneme yapıldı. 15 dakika sonra tekrar deneyin."; return Page(); }
        sinir.Sinir.Hata(ip);
        if (!string.IsNullOrEmpty(Web)) { GonderilenAdres = Eposta.Trim(); return Page(); } // bot: başarılı gibi görünür, hiçbir şey yapılmaz
        if (!Onay) { Hata = "Devam etmek için KVKK Aydınlatma Metni'ni onaylayın."; return Page(); }

        var s = hesap.DenemeBasvur(IsletmeAdi, AdSoyad, Eposta, Telefon, Ileti);
        if (s.Hata is not null) { Hata = s.Hata; return Page(); }
        if (s.Kod is { } kod) eposta.DenemeOnayi(s.Eposta, s.AdSoyad, IsletmeAdi.Trim(), kod);
        else if (s.KayitliHesap) eposta.HesapZatenVar(s.Eposta, s.AdSoyad);
        GonderilenAdres = s.Eposta;
        return Page();
    }
}
