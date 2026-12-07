using System.Threading.RateLimiting;
using QrMenu.Api;
using QrMenu.Services;

var builder = WebApplication.CreateBuilder(args);

VeriYollari yollar;
try
{
    yollar = new VeriYollari(Path.Combine(builder.Environment.ContentRootPath, "App_Data"));
    yollar.YazmaDene();
}
catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
{
    // Sunucuda App_Data'ya yazma izni yoksa çökmek yerine açıklayıcı bir bakım sayfası göster
    var bakim = builder.Build();
    bakim.Logger.LogCritical(ex, "App_Data klasörüne yazılamıyor. Uygulama havuzu kullanıcısına yazma izni verin.");
    bakim.Run(async ctx =>
    {
        ctx.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        ctx.Response.ContentType = "text/html; charset=utf-8";
        await ctx.Response.WriteAsync("<!DOCTYPE html><html lang=\"tr\"><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>Kurulum sürüyor</title><body style=\"font-family:system-ui,sans-serif;max-width:40rem;margin:15vh auto;padding:0 16px;line-height:1.6\"><h1>Site kuruluyor</h1><p>Sunucuda <code>App_Data</code> klasörüne yazma izni verilmesi gerekiyor (Plesk → Dosya Yöneticisi → App_Data → İzinler).</p></body></html>");
    });
    bakim.Run();
    return;
}

builder.Services.AddSingleton(yollar);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<Veritabani>();
builder.Services.AddSingleton<MenuDeposu>();
builder.Services.AddSingleton<CagriServisi>();

builder.Services.AddRazorPages(o =>
    // Masaya özel QR adresi: /ornek-kafe/m/x8F2aK9pQ3wE
    o.Conventions.AddPageRoute("/Menu", "{isletme}/m/{anahtar}"));
builder.Services.Configure<RouteOptions>(o => o.LowercaseUrls = true);
// Türkçe karakterler HTML'de &#x131; gibi kodlanmadan, olduğu gibi yazılsın
builder.Services.Configure<Microsoft.Extensions.WebEncoders.WebEncoderOptions>(o =>
    o.TextEncoderSettings = new System.Text.Encodings.Web.TextEncoderSettings(System.Text.Unicode.UnicodeRanges.All));

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.OnRejected = async (ctx, ct) =>
    {
        ctx.HttpContext.Response.ContentType = "application/json; charset=utf-8";
        await ctx.HttpContext.Response.WriteAsync("{\"hata\":\"Çok fazla istek. Lütfen biraz bekleyin.\"}", ct);
    };
    // Restoranın Wi-Fi'ındaki bütün misafirler aynı IP'den gelir: sınır geniş, amaç kötüye kullanımı kesmek
    o.AddPolicy(CagriApi.MisafirSiniri, http => RateLimitPartition.GetFixedWindowLimiter(Ip(http),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1) }));
    o.AddPolicy(CagriApi.GarsonSiniri, http => RateLimitPartition.GetFixedWindowLimiter(Ip(http),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 300, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

var db = app.Services.GetRequiredService<Veritabani>();
db.Hazirla();
DemoVeri.GerekirseOlustur(db, yollar, app.Services.GetRequiredService<TimeProvider>(), app.Logger);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/hata");
}
app.UseStatusCodePagesWithReExecute("/hata", "?kod={0}");

app.Use(async (ctx, next) =>
{
    var b = ctx.Response.Headers;
    b.XContentTypeOptions = "nosniff";
    b.XFrameOptions = "DENY";
    b["Referrer-Policy"] = "no-referrer";
    // Yalnızca kendi dosyalarımız; satır içi betik/stil yok
    b.ContentSecurityPolicy = "default-src 'self'; img-src 'self' data:; object-src 'none'; base-uri 'none'; frame-ancestors 'none'; form-action 'self'";
    if (ctx.Request.Path.StartsWithSegments("/garson") || ctx.Request.Path.StartsWithSegments("/api"))
    {
        b.CacheControl = "no-store";
        b["X-Robots-Tag"] = "noindex, nofollow";
    }
    await next();
});

app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = c =>
    {
        // ?v= ile sürümlenen dosyalar uzun süre, diğerleri kısa süre önbellekte kalır
        c.Context.Response.Headers.CacheControl = c.Context.Request.Query.ContainsKey("v")
            ? "public, max-age=31536000, immutable"
            : "public, max-age=3600";
    }
});

app.UseRouting();
app.UseRateLimiter();
app.MapRazorPages();
CagriApi.Esle(app);

app.MapGet("/robots.txt", () => Results.Text(
    "User-agent: *\nAllow: /\nDisallow: /garson\nDisallow: /api\n", "text/plain; charset=utf-8"));

app.Run();

static string Ip(HttpContext http) => http.Connection.RemoteIpAddress?.ToString() ?? "bilinmiyor";

public partial class Program;
