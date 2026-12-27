using Microsoft.AspNetCore.DataProtection;
using QrMenu.Services;

namespace QrMenu.Api;

/// <summary>
/// Google ile giriş uç noktaları (yalnız ana adreste; ayar yapılmadıysa 404).
/// /giris/google            → kayıtlı hesapla giriş; hesap yoksa ve ücretsiz deneme açıksa Google ile kayda geçer
/// /giris/google?davet=KOD  → ekip davetini Google hesabıyla kabul (hesap yoksa açılır)
/// </summary>
public static class GoogleGirisApi
{
    private const string AmacCerezi = "qrm-google-amac";
    public const string KayitCerezi = "qrm-google-kayit";
    public const string KayitKorumasi = "qrmenu.google-kayit.v1";

    public static void Esle(WebApplication app)
    {
        app.MapGet("/giris/google", (HttpContext http, GoogleGirisi google, string? davet) =>
        {
            if (!google.Hazir) return Results.NotFound();
            var durum = GoogleGirisi.DurumUret();
            var secenek = new CookieOptions
            {
                HttpOnly = true, Secure = http.Request.IsHttps, SameSite = SameSiteMode.Lax, MaxAge = TimeSpan.FromMinutes(10), Path = "/giris/google"
            };
            http.Response.Cookies.Append(GoogleGirisi.DurumCerezi, durum, secenek);
            if (!string.IsNullOrEmpty(davet) && davet.Length <= 80) http.Response.Cookies.Append(AmacCerezi, "davet:" + davet, secenek);
            else http.Response.Cookies.Delete(AmacCerezi, new CookieOptions { Path = "/giris/google" });
            return Results.Redirect(google.YetkiAdresi(durum));
        });

        app.MapGet("/giris/google/donus", async (HttpContext http, GoogleGirisi google, HesapDeposu hesap, EkipDeposu ekip, SistemAyarlari ayarlar,
            IDataProtectionProvider koruma, string? code, string? state, CancellationToken iptal) =>
        {
            if (!google.Hazir) return Results.NotFound();
            var beklenen = http.Request.Cookies[GoogleGirisi.DurumCerezi];
            var amac = http.Request.Cookies[AmacCerezi] ?? "";
            http.Response.Cookies.Delete(GoogleGirisi.DurumCerezi, new CookieOptions { Path = "/giris/google" });
            http.Response.Cookies.Delete(AmacCerezi, new CookieOptions { Path = "/giris/google" });
            if (string.IsNullOrEmpty(code) || string.IsNullOrEmpty(state) || beklenen != state) return Results.Redirect("/giris?google=hata");
            if (await google.BilgiAl(code, iptal) is not var (eposta, ad)) return Results.Redirect("/giris?google=hata");

            // Ekip daveti
            if (amac.StartsWith("davet:"))
            {
                var kod = amac[6..];
                if (ekip.DavetBul(kod) is not { } d) return Results.Redirect("/giris?google=davet");
                if (!string.Equals(d.Eposta, eposta, StringComparison.OrdinalIgnoreCase))
                    return Results.Redirect($"/davet?k={Uri.EscapeDataString(kod)}&google=farkli");
                Kullanici? yeni = null;
                if (hesap.KullaniciIdBul(eposta) is { } kid) { if (!ekip.DavetKabul(kod, kid)) return Results.Redirect("/giris?google=hata"); }
                else if (ekip.DavetleHesapAc(kod, AdSoyad(ad, eposta), Anahtar.Uret(40)) is KayitSonucu.Basarili b) yeni = b.Kullanici;
                else return Results.Redirect("/giris?google=hata");
                var giren = yeni ?? hesap.IdIleBul(hesap.KullaniciIdBul(eposta)!.Value, out _);
                if (giren is null) return Results.Redirect("/giris?google=askida");
                await Oturum.IsletmeGirisi(http, giren with { IsletmeId = d.IsletmeId }, true);
                return Results.Redirect("/panel");
            }

            var k = hesap.EpostaIleBul(eposta, out var askida);
            if (askida) return Results.Redirect("/giris?google=askida");
            if (k is not null)
            {
                await Oturum.IsletmeGirisi(http, k, true);
                return Results.Redirect("/panel");
            }
            if (!ayarlar.DenemeAcik) return Results.Redirect("/giris?google=yok");
            // Hesap yok, ücretsiz deneme açık: Google'ın doğruladığı e-posta ve ad 20 dakikalığına şifreli çerezde, kayıt formuna geçer
            var korumali = koruma.CreateProtector(KayitKorumasi).ToTimeLimitedDataProtector().Protect($"{eposta}\n{ad}", TimeSpan.FromMinutes(20));
            http.Response.Cookies.Append(KayitCerezi, korumali, new CookieOptions
            {
                HttpOnly = true, Secure = http.Request.IsHttps, SameSite = SameSiteMode.Lax, MaxAge = TimeSpan.FromMinutes(20), Path = "/kayit"
            });
            return Results.Redirect("/kayit/google");
        });
    }

    private static string AdSoyad(string ad, string eposta)
    {
        if (ad.Trim().Length >= 3) return ad.Trim();
        var yerel = eposta.Split('@')[0];
        return yerel.Length >= 3 ? yerel[..Math.Min(80, yerel.Length)] : "Ekip üyesi";
    }
}
