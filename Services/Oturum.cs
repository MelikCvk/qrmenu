using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace QrMenu.Services;

/// <summary>
/// İki ayrı oturum çerezi: senin yönetim panelin (/yonetim) ve işletme paneli (/panel).
/// Biri diğerinin sayfalarını açamaz. Şifre değişirse ya da işletme askıya alınırsa açık oturumlar kapanır.
/// </summary>
public static class Oturum
{
    public const string Yonetim = "Yonetim";
    public const string Panel = "Panel";
    public const string YoneticiPolitikasi = "Yonetici";
    public const string IsletmePolitikasi = "Isletme";

    public static void Ekle(IServiceCollection s)
    {
        s.AddAuthentication(Panel)
            .AddCookie(Yonetim, o =>
            {
                o.LoginPath = "/yonetim/giris";
                o.AccessDeniedPath = "/yonetim/giris";
                o.Cookie.Name = "qrm_yonetim";
                o.Cookie.Path = "/yonetim";
                o.Cookie.HttpOnly = true;
                o.Cookie.SameSite = SameSiteMode.Strict;
                o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                o.ExpireTimeSpan = TimeSpan.FromHours(8);
                o.SlidingExpiration = true;
                o.Events.OnValidatePrincipal = async ctx =>
                {
                    var hesap = ctx.HttpContext.RequestServices.GetRequiredService<HesapDeposu>();
                    var damga = hesap.YoneticiDamgasi();
                    if (damga is null || !Anahtar.EsitMi(damga, ctx.Principal?.FindFirstValue("damga")))
                    {
                        ctx.RejectPrincipal();
                        await ctx.HttpContext.SignOutAsync(Yonetim);
                    }
                };
            })
            .AddCookie(Panel, o =>
            {
                o.LoginPath = "/giris";
                o.AccessDeniedPath = "/giris";
                o.Cookie.Name = "qrm_panel";
                o.Cookie.Path = "/panel";
                o.Cookie.HttpOnly = true;
                o.Cookie.SameSite = SameSiteMode.Lax;
                o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                o.ExpireTimeSpan = TimeSpan.FromDays(14);
                o.SlidingExpiration = true;
                o.Events.OnValidatePrincipal = async ctx =>
                {
                    var hesap = ctx.HttpContext.RequestServices.GetRequiredService<HesapDeposu>();
                    if (!long.TryParse(ctx.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
                        || !long.TryParse(ctx.Principal?.FindFirstValue("isletme"), out var isletme)
                        || !hesap.OturumGecerliMi(id, isletme, ctx.Principal?.FindFirstValue("damga") ?? ""))
                    {
                        ctx.RejectPrincipal();
                        await ctx.HttpContext.SignOutAsync(Panel);
                    }
                };
            });

        s.AddAuthorization(o =>
        {
            o.AddPolicy(YoneticiPolitikasi, p => p.AddAuthenticationSchemes(Yonetim).RequireAuthenticatedUser());
            o.AddPolicy(IsletmePolitikasi, p => p.AddAuthenticationSchemes(Panel).RequireAuthenticatedUser());
        });
    }

    public static Task YoneticiGirisi(HttpContext http, string kullaniciAdi, string damga) =>
        http.SignInAsync(Yonetim, new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, kullaniciAdi), new Claim("damga", damga)], Yonetim)),
            // Ana ekrana eklenen uygulama kapatılıp açılınca oturum düşmesin (süre yine 8 saat, kullandıkça uzar)
            new AuthenticationProperties { IsPersistent = true });

    /// <param name="demoBitis">Demo panelse kopyanın silineceği zaman (UTC ms); oturum tarayıcı kapanınca biter.</param>
    /// <param name="yonetici">Yönetici müşterinin paneline girdi (oturum tarayıcı kapanınca biter).</param>
    public static Task IsletmeGirisi(HttpContext http, Kullanici k, bool hatirla, long? demoBitis = null, bool ornek = false, bool yonetici = false)
    {
        List<Claim> c =
        [
            new(ClaimTypes.NameIdentifier, k.Id.ToString()),
            new(ClaimTypes.Name, k.AdSoyad),
            new("isletme", k.IsletmeId.ToString()),
            new("damga", k.Damga)
        ];
        if (demoBitis is { } d) c.Add(new("demo", d.ToString()));
        if (ornek) c.Add(new("ornek", "1"));
        if (yonetici) c.Add(new("yonetici", "1"));
        return http.SignInAsync(Panel, new ClaimsPrincipal(new ClaimsIdentity(c, Panel)),
            new AuthenticationProperties { IsPersistent = hatirla && demoBitis is null && !yonetici });
    }

    public static bool OrnekMi(ClaimsPrincipal u) => u.HasClaim("ornek", "1");

    public static bool YoneticiMi(ClaimsPrincipal u) => u.HasClaim("yonetici", "1");

    /// <summary>Demo oturumunda kopyanın silineceği zaman; gerçek hesapta null.</summary>
    public static long? DemoBitis(ClaimsPrincipal u) => long.TryParse(u.FindFirstValue("demo"), out var d) ? d : null;

    public static long IsletmeId(ClaimsPrincipal u) => long.Parse(u.FindFirstValue("isletme")!);
    public static long KullaniciId(ClaimsPrincipal u) => long.Parse(u.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static string Ip(HttpContext http) => http.Connection.RemoteIpAddress?.ToString() ?? "bilinmiyor";

    /// <summary>Yalnızca site içi göreli adreslere yönlendir (açık yönlendirme açığı olmasın).</summary>
    public static string GuvenliDonus(string? adres, string varsayilan) =>
        !string.IsNullOrEmpty(adres) && adres.StartsWith('/') && !adres.StartsWith("//") && !adres.StartsWith("/\\") ? adres : varsayilan;
}
