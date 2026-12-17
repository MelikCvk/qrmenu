using System.Collections.Concurrent;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages;

/// <summary>
/// İşletme kullanıcısı şifresini unuttu: kayıtlı e-postasına 1 saatlik tek kullanımlık bağlantı gider.
/// E-posta kayıtlı olsun olmasın aynı yanıt verilir; gönderim arka planda yapılır (süreden de anlaşılmaz).
/// </summary>
public class SifremiUnuttumModel(HesapDeposu hesap, SistemEpostalari eposta, KayitSiniri sinir) : PageModel
{
    /// <summary>Aynı adrese art arda e-posta yağdırılmasın.</summary>
    private static readonly ConcurrentDictionary<string, DateTimeOffset> SonGonderim = new(StringComparer.OrdinalIgnoreCase);
    public static readonly TimeSpan AdresBeklemesi = TimeSpan.FromMinutes(2);

    [BindProperty] public string Eposta { get; set; } = "";
    public bool Gonderildi { get; private set; }
    /// <summary>E-posta gönderimi ayarlı değil: talep yöneticiye düşer.</summary>
    public bool Hazir => eposta.Hazir;
    public string? Hata { get; private set; }

    public void OnGet() { }

    public IActionResult OnPost()
    {
        var ip = "sifremi-unuttum:" + Oturum.Ip(HttpContext);
        if (sinir.Sinir.KilitliMi(ip)) { Hata = "Çok fazla istek yapıldı. 15 dakika sonra tekrar deneyin."; return Page(); }
        sinir.Sinir.Hata(ip); // her istek sayılır: bir IP'den 15 dakikada en çok 5 istek
        var adres = (Eposta ?? "").Trim();
        if (adres.Length is < 3 or > 120 || !adres.Contains('@')) { Hata = "Geçerli bir e-posta adresi yazın."; return Page(); }

        if (!eposta.Hazir)
        {
            hesap.SifreTalebiKaydet(adres);
            Gonderildi = true;
            return Page();
        }

        var simdi = DateTimeOffset.UtcNow;
        var bekle = SonGonderim.TryGetValue(adres, out var son) && simdi - son < AdresBeklemesi;
        if (!bekle && hesap.EpostaIleSifirlamaKoduUret(adres) is var (kod, adSoyad, kayitli))
        {
            SonGonderim[adres] = simdi;
            eposta.SifreBaglantisi(kayitli, adSoyad, kod);
        }
        Gonderildi = true;
        return Page();
    }
}
