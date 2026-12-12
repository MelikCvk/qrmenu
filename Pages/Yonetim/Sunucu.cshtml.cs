using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Yonetim;

/// <summary>
/// Plesk bağlantısı: firmaların alan adları buradan kendiliğinden bağlanır.
/// Plesk şifresi saklanmaz; yalnızca bir kez API anahtarı almak için kullanılır.
/// </summary>
public class SunucuModel(PleskAyari ayar, IPlesk plesk, AlanAdlari alanlar) : PageModel
{
    [BindProperty] public string Adres { get; set; } = "https://127.0.0.1:8443";
    [BindProperty] public string Kullanici { get; set; } = "admin";
    [BindProperty] public string Sifre { get; set; } = "";
    [BindProperty] public string Site { get; set; } = "";
    [BindProperty] public string AltAlanKoku { get; set; } = "cevikpos.com";
    [BindProperty] public string Eposta { get; set; } = "";

    public PleskBilgi? Bagli { get; private set; }
    public string? Hata { get; private set; }
    public string? Mesaj => TempData["Mesaj"] as string;

    public void OnGet()
    {
        Bagli = ayar.Oku();
        Site = Bagli?.Site ?? alanlar.AnaAlan;
        if (Bagli is not null)
        {
            Adres = Bagli.Adres;
            AltAlanKoku = Bagli.AltAlanKoku;
            Eposta = Bagli.Eposta;
        }
    }

    public async Task<IActionResult> OnPostBaglanAsync(CancellationToken iptal)
    {
        var sifre = Sifre;
        Sifre = "";
        if ((sifre.Length == 0 ? "Plesk şifresini girin." : Dogrula()) is { } h) { Hata = h; OnGetKoru(); return Page(); }
        // Girilen adres çalışmazsa sunucunun kendi adreslerini sırayla dener (localhost, 127.0.0.1, sunucu IP'leri)
        var denenen = new List<string>();
        foreach (var adres in PleskIstemcisi.DenenecekAdresler(PleskIstemcisi.AdresNormalle(Adres)!))
        {
            try
            {
                var taslak = new PleskBilgi(adres, "", Normal(Site)!, Normal(AltAlanKoku) ?? "", Eposta.Trim());
                var bilgi = await plesk.Baglan(adres, Kullanici.Trim(), sifre, taslak, iptal);
                ayar.Kaydet(bilgi);
                TempData["Mesaj"] = bilgi.Xml
                    ? $"Plesk'e bayi hesabıyla bağlandı ({adres}). Takma ad{(bilgi.KokId.Length > 0 ? " ve DNS kaydı" : "")} kendiliğinden eklenir; SSL için aşağıdaki tek seferlik ayarı yapın."
                      + (bilgi.AltAlanKoku.Length > 0 && bilgi.KokId.Length == 0 ? $" ({bilgi.AltAlanKoku} bu hesapta bulunamadı: DNS kaydı elle açılmalı.)" : "")
                    : $"Plesk'e yönetici olarak bağlandı ({adres}). Bundan sonra firmaya alan adı yazınca gerisi kendiliğinden yapılır.";
                return RedirectToPage();
            }
            catch (PleskHatasi e) when (e.Ulasilamadi)
            {
                denenen.Add(e.Message);
            }
            catch (PleskHatasi e)
            {
                // Plesk'e ulaşıldı ama başka bir sorun var (ör. şifre yanlış): diğer adresleri denemenin anlamı yok
                Hata = e.Message.Contains("(1006)")
                    ? "Plesk şifresiz (http) bağlantıda API'ye izin vermiyor, güvenli adres (https, 8443) gerekiyor. "
                      + (denenen.Count > 0 ? "Güvenli adresler denendi ama açılmadı: " + string.Join(" · ", denenen) : "")
                    : e.Message;
                OnGetKoru();
                return Page();
            }
        }
        if (denenen.Count == 0)
            Hata = "Şifresiz (http) adres yalnızca Plesk bu sunucudaysa kullanılabilir. Plesk'in güvenli adresini yazın (ör. https://panel-adi:8443).";
        else
            Hata = "Plesk'e hiçbir adresten ulaşılamadı. Plesk'e tarayıcıda hangi adresle giriyorsanız (ör. https://sunucu-adi:8443) onu yazıp tekrar deneyin. Denenenler: "
            + string.Join(" · ", denenen);
        OnGetKoru();
        return Page();
    }

    /// <summary>Bağlantıyı yeniden kurmadan site / alt alan / e-posta ayarlarını değiştirir.</summary>
    public IActionResult OnPostAyarlar()
    {
        if (ayar.Oku() is not { } b) return RedirectToPage();
        if (Normal(Site) is not { } site) { Hata = "Site adı geçerli değil (ör. qrmenu.cevikpos.com)."; OnGetKoru(); return Page(); }
        if (AltAlanKoku.Trim().Length > 0 && Normal(AltAlanKoku) is null) { Hata = "Alt alan adı kökü geçerli değil (ör. cevikpos.com)."; OnGetKoru(); return Page(); }
        if (Eposta.Trim().Length > 0 && !Eposta.Contains('@')) { Hata = "E-posta adresi geçerli değil."; OnGetKoru(); return Page(); }
        if (b.Xml && (site != b.Site || (Normal(AltAlanKoku) ?? "") != b.AltAlanKoku))
        {
            Hata = "Bayi hesabında site ya da alt alan kökünü değiştirmek için bağlantıyı kaldırıp yeniden bağlanın (Plesk kimlikleri yeniden bulunur).";
            OnGetKoru();
            return Page();
        }
        ayar.Kaydet(b with { Site = site, AltAlanKoku = Normal(AltAlanKoku) ?? "", Eposta = Eposta.Trim() });
        TempData["Mesaj"] = "Ayarlar kaydedildi.";
        return RedirectToPage();
    }

    public IActionResult OnPostKaldir()
    {
        ayar.Sil();
        TempData["Mesaj"] = "Plesk bağlantısı kaldırıldı. Alan adları yine elle bağlanabilir.";
        return RedirectToPage();
    }

    private string? Dogrula()
    {
        if (PleskIstemcisi.AdresNormalle(Adres) is null) return "Plesk adresi geçerli değil (ör. https://127.0.0.1:8443).";
        if (string.IsNullOrWhiteSpace(Kullanici)) return "Plesk kullanıcı adını girin.";
        if (Normal(Site) is null) return "Site adı geçerli değil (ör. qrmenu.cevikpos.com).";
        if (AltAlanKoku.Trim().Length > 0 && Normal(AltAlanKoku) is null) return "Alt alan adı kökü geçerli değil (ör. cevikpos.com).";
        if (Eposta.Trim().Length > 0 && !Eposta.Contains('@')) return "E-posta adresi geçerli değil.";
        return null;
    }

    private void OnGetKoru() => Bagli = ayar.Oku();

    private static string? Normal(string? s) => string.IsNullOrWhiteSpace(s) ? null : AlanAdlari.Normalle(s);
}
