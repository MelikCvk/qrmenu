using QrMenu.Services;

namespace QrMenu.Api;

/// <summary>Google ile giriş uç noktaları (yalnız ana adreste; ayar yapılmadıysa 404).</summary>
public static class GoogleGirisApi
{
    public static void Esle(WebApplication app)
    {
        app.MapGet("/giris/google", (HttpContext http, GoogleGirisi google) =>
        {
            if (!google.Hazir) return Results.NotFound();
            var durum = GoogleGirisi.DurumUret();
            http.Response.Cookies.Append(GoogleGirisi.DurumCerezi, durum, new CookieOptions
            {
                HttpOnly = true, Secure = http.Request.IsHttps, SameSite = SameSiteMode.Lax, MaxAge = TimeSpan.FromMinutes(10), Path = "/giris/google"
            });
            return Results.Redirect(google.YetkiAdresi(durum));
        });

        app.MapGet("/giris/google/donus", async (HttpContext http, GoogleGirisi google, HesapDeposu hesap, string? code, string? state, CancellationToken iptal) =>
        {
            if (!google.Hazir) return Results.NotFound();
            var beklenen = http.Request.Cookies[GoogleGirisi.DurumCerezi];
            http.Response.Cookies.Delete(GoogleGirisi.DurumCerezi, new CookieOptions { Path = "/giris/google" });
            if (string.IsNullOrEmpty(code) || string.IsNullOrEmpty(state) || beklenen != state) return Results.Redirect("/giris?google=hata");
            if (await google.EpostaAl(code, iptal) is not { } eposta) return Results.Redirect("/giris?google=hata");
            var k = hesap.EpostaIleBul(eposta, out var askida);
            if (askida) return Results.Redirect("/giris?google=askida");
            if (k is null) return Results.Redirect("/giris?google=yok");
            await Oturum.IsletmeGirisi(http, k, true);
            return Results.Redirect("/panel");
        });
    }
}
