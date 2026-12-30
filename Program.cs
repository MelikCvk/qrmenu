using System.Threading.RateLimiting;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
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
builder.Services.AddSingleton<Degisim>();
builder.Services.AddSingleton<GorselHavuzu>();
builder.Services.AddSingleton<AltMenuDeposu>();
builder.Services.AddSingleton<GoogleGirisi>();
builder.Services.AddSingleton<TanitimIzni>();
builder.Services.AddSingleton<TanitimGonderimi>();
builder.Services.AddSingleton<SmsAyari>();
builder.Services.AddSingleton<ISmsGonderici, NetgsmGonderici>();
builder.Services.AddSingleton<TelefonGirisi>();
builder.Services.AddSingleton<EkipDeposu>();
builder.Services.AddSingleton<KampanyaDuyurusuDeposu>();
builder.Services.AddSingleton<SiparisServisi>();
builder.Services.AddSingleton<EntegrasyonDeposu>();
builder.Services.AddSingleton<WebhookGonderici>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<WebhookGonderici>());
builder.Services.AddSingleton<HesapDeposu>();
builder.Services.AddSingleton<PanelDeposu>();
builder.Services.AddSingleton<OdemeDeposu>();
builder.Services.AddSingleton<GirisSiniri>();
builder.Services.AddSingleton<KayitSiniri>();
builder.Services.AddSingleton<DenemeKayitSiniri>();
builder.Services.AddSingleton<SistemAyarlari>();
builder.Services.AddSingleton<DemoPanel>();
builder.Services.AddSingleton<AlanAdlari>();
builder.Services.AddSingleton<GorselDeposu>();
builder.Services.AddSingleton<YapayZekaAyari>();
builder.Services.AddSingleton<MarkaAyari>();
builder.Services.AddSingleton<SiteDeposu>();
builder.Services.AddSingleton(sp => new ClaudeCevirmen(sp.GetRequiredService<YapayZekaAyari>(), sp.GetRequiredService<ILogger<ClaudeCevirmen>>())
{
    // Yalnızca geliştirmede: uçtan uca denemeler için sahte Claude sunucusu
    Adres = builder.Environment.IsDevelopment() ? builder.Configuration["YapayZeka:TestAdresi"] : null,
});
builder.Services.AddSingleton(sp => new MenuOkuyucu(sp.GetRequiredService<YapayZekaAyari>(), sp.GetRequiredService<ILogger<MenuOkuyucu>>())
{
    Adres = builder.Environment.IsDevelopment() ? builder.Configuration["YapayZeka:TestAdresi"] : null,
});
// Ücretsiz otomatik çeviri: Azure (ücretsiz katman) → MyMemory (anahtarsız) → varsa Claude (ücretli yedek)
builder.Services.AddSingleton<EpostaAyari>();
builder.Services.AddSingleton<IEpostaGonderici, SmtpGonderici>();
builder.Services.AddSingleton<SistemEpostalari>();
builder.Services.AddSingleton<CeviriAyari>();
builder.Services.AddSingleton<CeviriSayaci>();
builder.Services.AddSingleton(_ =>
{
    var h = new HttpClient { Timeout = TimeSpan.FromSeconds(25) };
    h.DefaultRequestHeaders.UserAgent.ParseAdd("QrMenu-Ceviri/1.0");
    return new CeviriHttp(h);
});
builder.Services.AddSingleton(sp => new AzureCevirmen(sp.GetRequiredService<CeviriAyari>(), sp.GetRequiredService<CeviriHttp>().Istemci,
    sp.GetRequiredService<CeviriSayaci>(), sp.GetRequiredService<ILogger<AzureCevirmen>>()));
builder.Services.AddSingleton(sp => new MyMemoryCevirmen(sp.GetRequiredService<CeviriAyari>(), sp.GetRequiredService<CeviriHttp>().Istemci,
    sp.GetRequiredService<CeviriSayaci>(), sp.GetRequiredService<ILogger<MyMemoryCevirmen>>()));
builder.Services.AddSingleton(sp => new CeviriZinciri(
[
    (AzureCevirmen.Ad, sp.GetRequiredService<AzureCevirmen>()),
    (MyMemoryCevirmen.Ad, sp.GetRequiredService<MyMemoryCevirmen>()),
    ("claude", sp.GetRequiredService<ClaudeCevirmen>()),
], TimeProvider.System, sp.GetRequiredService<ILogger<CeviriZinciri>>()));
builder.Services.AddSingleton<ICevirmen>(sp => sp.GetRequiredService<CeviriZinciri>());
builder.Services.AddSingleton<CeviriServisi>();
builder.Services.AddSingleton<EkCeviriServisi>();
builder.Services.AddSingleton<Istatistik>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<Istatistik>());
builder.Services.AddSingleton<CeviriKuyrugu>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<CeviriKuyrugu>());
// Firma alan adları: Plesk'e takma ad + DNS + SSL + yayın, kendiliğinden (dosya kopyalanmaz, tek uygulama)
builder.Services.AddSingleton<PleskAyari>();
builder.Services.AddSingleton<IPlesk>(sp => new PleskIstemcisi(sp.GetRequiredService<PleskAyari>()));
builder.Services.AddSingleton<IAlanDenetci, AlanDenetci>();
builder.Services.AddSingleton<AlanKurulumu>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<AlanKurulumu>());
// Fotoğraflar tarayıcıda küçültülüp gelir; büyük yüklemeyi baştan kes
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o =>
{
    o.MultipartBodyLengthLimit = 2_000_000;
    o.ValueCountLimit = 4096; // site düzenleyicisi tek formda çok alan gönderir
});
builder.Services.AddHostedService<DemoTemizleyici>();
builder.Services.AddHostedService<SicakTutma>();
builder.Services.AddSingleton<YedekAnligi>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<YedekAnligi>()); // gece yedeği için tutarlı veritabanı kopyası // siteler uykuya düşmesin (ilk açılış gecikmesi)

// Oturum çerezleri uygulama yeniden başlasa da geçerli kalsın
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(yollar.AnahtarKlasoru))
    .SetApplicationName("qrmenu");
Oturum.Ekle(builder.Services);

builder.Services.AddRazorPages(o =>
    {
        // Masaya özel QR adresi: /ornek-kafe/m/x8F2aK9pQ3wE
        o.Conventions.AddPageRoute("/Menu", "{isletme}/m/{anahtar}");
        // Ayrı menü bağlantısı: /ornek-kafe/menu/paket-servis
        o.Conventions.AddPageRoute("/Menu", "{isletme}/menu/{altmenu}");
        o.Conventions.AuthorizeFolder("/Yonetim", Oturum.YoneticiPolitikasi);
        o.Conventions.AllowAnonymousToPage("/Yonetim/Giris");
        o.Conventions.AllowAnonymousToPage("/Yonetim/Kurulum");
        o.Conventions.AllowAnonymousToPage("/Yonetim/SifremiUnuttum");
        o.Conventions.AuthorizeFolder("/Panel", Oturum.IsletmePolitikasi);
    })
    .AddMvcOptions(o =>
    {
        // Boş bırakılan alanlar null değil "" olarak gelsin
        o.ModelMetadataDetailsProviders.Add(new BosMetinSaglayici());
        TurkceDogrulama.Ekle(o);
        o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    });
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
    // Ürün detayı sayımı: aynı Wi-Fi'daki bütün masalar tek IP; sınır yalnızca kötüye kullanımı keser
    o.AddPolicy(QrMenu.Api.OlayApi.Sinir, http => RateLimitPartition.GetFixedWindowLimiter(Ip(http),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 240, Window = TimeSpan.FromMinutes(1) }));
    o.AddPolicy(CagriApi.GarsonSiniri, http => RateLimitPartition.GetFixedWindowLimiter(Ip(http),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 300, Window = TimeSpan.FromMinutes(1) }));
    // Kasa entegrasyonu: anahtar başına (anahtarsız istek IP başına); 2 sn'de bir sorgulayan kasaya bol yeter
    o.AddPolicy(QrMenu.Api.EntegrasyonApi.Sinir, http => RateLimitPartition.GetFixedWindowLimiter(
        QrMenu.Api.EntegrasyonApi.AnahtarOku(http.Request) is { Length: > 12 } a ? "k:" + EntegrasyonDeposu.Ozet(a)[..16] : "ip:" + Ip(http),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 600, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

var db = app.Services.GetRequiredService<Veritabani>();
db.Hazirla();
DemoVeri.GerekirseOlustur(db, yollar, app.Services.GetRequiredService<TimeProvider>(), app.Logger);
DemoVeri.GorselleriEkle(db, yollar, app.Services.GetRequiredService<GorselDeposu>(), Path.Combine(AppContext.BaseDirectory, "Assets", "ornek"), app.Logger);
DemoVeri.GorunumuGuncelle(db, yollar);
DemoVeri.IcerikGuncelle(db, yollar);
{
    var tanitim = app.Services.GetRequiredService<SiteDeposu>().Oku();
    DemoVeri.Zenginlestir(db, yollar, app.Services.GetRequiredService<GorselDeposu>(), Path.Combine(AppContext.BaseDirectory, "Assets", "ornek"),
        tanitim.Whatsapp, tanitim.Telefon, app.Logger);
    DemoVeri.Baglantilar(db, yollar, app.Logger);
    DemoVeri.YeniGorseller(db, yollar, app.Services.GetRequiredService<GorselDeposu>(), Path.Combine(AppContext.BaseDirectory, "Assets", "ornek"), app.Logger);
}
IcerikPaketi.Uygula(db, yollar, app.Services.GetRequiredService<PanelDeposu>(), app.Services.GetRequiredService<GorselDeposu>(), Path.Combine(AppContext.BaseDirectory, "Assets", "paketler"), app.Logger);
app.Services.GetRequiredService<HesapDeposu>(); // kurulum kodu dosyası hemen oluşsun
app.Services.GetRequiredService<MarkaAyari>(); // güncelleme sayfası (bakim.htm) güncel ayarlarla yazılsın

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/hata");
}
app.UseStatusCodePagesWithReExecute("/hata", "?kod={0}");

app.Use(async (ctx, next) =>
{
    var b = ctx.Response.Headers;
    var yol = ctx.Request.Path;
    var ozel = yol.StartsWithSegments("/garson") || yol.StartsWithSegments("/api") || yol.StartsWithSegments("/yonetim")
        || yol.StartsWithSegments("/panel") || yol.StartsWithSegments("/giris") || yol.StartsWithSegments("/kayit") || yol.StartsWithSegments("/demo");
    b.XContentTypeOptions = "nosniff";
    // Menü sayfaları yalnızca kendi sitemizde çerçevelenebilir (paneldeki görünüm önizlemesi); gerisi hiç
    b.XFrameOptions = ozel ? "DENY" : "SAMEORIGIN";
    b["Referrer-Policy"] = "no-referrer";
    // Yalnızca kendi dosyalarımız; satır içi betik/stil yok
    b.ContentSecurityPolicy = "default-src 'self'; img-src 'self' data: blob:; media-src 'self' blob:; object-src 'none'; base-uri 'none'; "
        + (ozel ? "frame-ancestors 'none'" : "frame-ancestors 'self'") + "; form-action 'self'";
    if (ozel)
    {
        b.CacheControl = "no-store";
        b["X-Robots-Tag"] = "noindex, nofollow";
    }
    // Yönetici hesabı henüz yoksa yönetim sayfaları kurulum sayfasına gider
    if (yol.StartsWithSegments("/yonetim") && !yol.StartsWithSegments("/yonetim/kurulum")
        && !ctx.RequestServices.GetRequiredService<HesapDeposu>().YoneticiKurulduMu)
    {
        ctx.Response.Redirect("/yonetim/kurulum");
        return;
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

AlanYonlendirme.Kullan(app);
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();
CagriApi.Esle(app);
QrMenu.Api.SiparisApi.Esle(app);
QrMenu.Api.OlayApi.Esle(app);
QrMenu.Api.StilApi.Esle(app);
QrMenu.Api.GoogleGirisApi.Esle(app);
QrMenu.Api.EntegrasyonApi.Esle(app);

// Logo ve ürün fotoğrafları: adı her yüklemede yeni, süresiz önbelleğe alınabilir
app.MapGet("/g/{ad}", (string ad, GorselDeposu gorseller, HttpContext http) =>
{
    if (gorseller.Bul(ad) is not var (yol, tur)) return Results.NotFound();
    http.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
    // Kapak videosu: Safari yalnızca parça parça (Range) indirebildiği videoyu oynatır
    return Results.File(yol, tur, enableRangeProcessing: true);
});

// Sekme ve panel ikonu: yönetimde yüklenen logo, yoksa varsayılan işaret
app.MapGet("/site-ikonu", (MarkaAyari marka, HttpContext http) =>
{
    if (marka.Logo() is not var (yol, tur)) return Results.Redirect("/favicon.svg");
    http.Response.Headers.CacheControl = "public, max-age=300";
    return Results.File(yol, tur);
});

app.MapGet("/robots.txt", (HttpContext http) => Results.Text(
    "User-agent: *\nAllow: /\nDisallow: /garson\nDisallow: /api\nDisallow: /yonetim\nDisallow: /panel\nDisallow: /giris\nDisallow: /kayit\nDisallow: /demo\n"
    + $"\nSitemap: {Gorunum.TamAdres(http.Request, "/sitemap.xml")}\n", "text/plain; charset=utf-8"));

// Google için site haritası: tanıtım sayfaları ve yayındaki işletme menüleri
app.MapGet("/sitemap.xml", (SiteDeposu site, Veritabani db, HttpContext http) =>
{
    var s = site.Oku();
    var adresler = new List<string> { "/" };
    adresler.AddRange((s.Sayfalar ?? []).Where(x => x.Gorunur).Select(x => "/rehber/" + x.Adres));
    adresler.AddRange(["/hesapla", "/kvkk", "/gizlilik"]);
    using (var b = db.Ac())
    using (var k = b.CreateCommand())
    {
        // Özel alan adıyla yayında olan menülerin kanonik adresi kendi alanıdır: buraya eklenmez
        // Az ürünlü (deneme / boş) menüler zayıf sayfa sayılır: haritaya girmez (sayfada da noindex)
        k.CommandText = $"""
            SELECT i.Slug FROM Isletme i
            WHERE i.DemoBitis IS NULL AND i.Durum = 'aktif' AND (i.OzelAlan IS NULL OR i.OzelAlanAktif = 0)
              AND (SELECT COUNT(*) FROM Kategori c JOIN Urun u ON u.KategoriId = c.Id AND u.Gorunur = 1 WHERE c.IsletmeId = i.Id) > {MenuSeo.AzamiZayifUrun}
            ORDER BY i.Id
            """;
        using var r = k.ExecuteReader();
        while (r.Read()) adresler.Add("/" + r.GetString(0));
    }
    var xml = new System.Text.StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">\n");
    foreach (var a in adresler)
        xml.Append("  <url><loc>").Append(System.Security.SecurityElement.Escape(Gorunum.TamAdres(http.Request, a))).Append("</loc></url>\n");
    xml.Append("</urlset>\n");
    http.Response.Headers.CacheControl = "public, max-age=3600";
    return Results.Text(xml.ToString(), "application/xml; charset=utf-8");
});

// Ana ekrana eklenen uygulamaların bildirimleri (manifest). Garson ekranı işletmeye özeldir; anahtar
// yalnızca doğruysa açılış adresine eklenir (iPhone'da tarayıcının kayıtları uygulamaya geçmez).
app.MapGet("/api/uygulama/{kod}.webmanifest", (string kod, string? i, string? k, MarkaAyari marka, MenuDeposu menu, AlanAdlari alanlar, HttpContext http) =>
{
    UygulamaBilgisi? u = kod switch
    {
        "panel" => Uygulama.Panel(marka.Oku().MarkaAdi),
        "yonetim" => Uygulama.Yonetim(marka.Oku().MarkaAdi),
        "garson" when i is not null && menu.AktifIsletme(i) is { } isletme =>
            Uygulama.Garson(isletme.Slug, isletme.Ad, alanlar.Slug(http.Request.Host.Host) is not null),
        _ => null,
    };
    if (u is null) return Results.NotFound();
    var anahtar = u.Kod == "garson" && Anahtar.EsitMi(menu.AktifIsletme(i!)?.GarsonAnahtari, k) ? k : null;
    return Results.Text(Uygulama.Manifest(u, anahtar), "application/manifest+json; charset=utf-8");
});

// Bazı tarayıcılar ve Google, sayfada belirtilmese de /favicon.ico ister
app.MapGet("/favicon.ico", () => Results.Redirect("/site-ikonu", permanent: true));

app.Run();

static string Ip(HttpContext http) => http.Connection.RemoteIpAddress?.ToString() ?? "bilinmiyor";

public partial class Program;

/// <summary>Formdaki boş metin kutularını null yerine "" olarak bağlar.</summary>
sealed class BosMetinSaglayici : IDisplayMetadataProvider
{
    public void CreateDisplayMetadata(DisplayMetadataProviderContext context)
    {
        if (context.Key.ModelType == typeof(string)) context.DisplayMetadata.ConvertEmptyStringToNull = false;
    }
}
