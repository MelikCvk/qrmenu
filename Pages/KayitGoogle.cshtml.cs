using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Api;
using QrMenu.Services;

namespace QrMenu.Pages;

/// <summary>
/// Google ile ücretsiz deneme kaydı: e-posta ve ad Google'dan doğrulanmış gelir (onay e-postası gerekmez); yalnız işletme adı ve
/// telefon sorulur. Şifre rastgele atanır; kullanıcı Google ya da telefonla girer, isterse "Şifremi unuttum" ile şifre belirler.
/// </summary>
public class KayitGoogleModel(HesapDeposu hesap, SistemAyarlari ayarlar, TanitimIzni tanitim, DenemeKayitSiniri sinir, IDataProtectionProvider koruma) : PageModel
{
    [BindProperty] public string IsletmeAdi { get; set; } = "";
    [BindProperty] public string AdSoyad { get; set; } = "";
    [BindProperty] public string Telefon { get; set; } = "";
    [BindProperty] public bool Onay { get; set; }
    [BindProperty] public bool Ileti { get; set; }
    public string Eposta { get; private set; } = "";
    public string? Hata { get; private set; }
    public int Gun => ayarlar.DenemeGunu;

    private bool Oku()
    {
        var c = Request.Cookies[GoogleGirisApi.KayitCerezi];
        if (string.IsNullOrEmpty(c)) return false;
        try
        {
            var parca = koruma.CreateProtector(GoogleGirisApi.KayitKorumasi).ToTimeLimitedDataProtector().Unprotect(c).Split('\n', 2);
            Eposta = parca[0];
            if (AdSoyad.Length == 0 && parca.Length > 1) AdSoyad = parca[1];
            return Eposta.Contains('@');
        }
        catch (System.Security.Cryptography.CryptographicException) { return false; }
    }

    public IActionResult OnGet() => !ayarlar.DenemeAcik ? NotFound() : Oku() ? Page() : Redirect("/kayit/deneme");

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ayarlar.DenemeAcik) return NotFound();
        if (!Oku()) return Redirect("/kayit/deneme");
        var ip = Oturum.Ip(HttpContext);
        if (sinir.Sinir.KilitliMi(ip)) { Hata = "Çok fazla deneme yapıldı. 15 dakika sonra tekrar deneyin."; return Page(); }
        if (!Onay) { Hata = "Devam etmek için KVKK Aydınlatma Metni'ni onaylayın."; return Page(); }
        if (HesapDeposu.TelefonHatasi(Telefon, out var tel) is { } th) { Hata = th; return Page(); }
        if (hesap.TelefonKullanildi(tel)) { Hata = HesapDeposu.TelefonKullanildiMesaji; return Page(); }
        sinir.Sinir.Hata(ip);
        switch (hesap.DenemeAc(IsletmeAdi, AdSoyad, Eposta, tel, Anahtar.Uret(40), ayarlar.DenemeGunu))
        {
            case KayitSonucu.Basarili b:
                if (Ileti) tanitim.Ayarla(b.Kullanici.Id, true, "deneme", ip);
                Response.Cookies.Delete(GoogleGirisApi.KayitCerezi, new CookieOptions { Path = "/kayit" });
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
