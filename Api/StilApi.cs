using QrMenu.Services;

namespace QrMenu.Api;

/// <summary>
/// Özel marka rengi: GET /stil/renk/1a7f5a.css → .renk-ozel değişkenleri. Satır içi stil (CSP) yasak olduğu için
/// renk ayrı, önbelleğe alınabilen bir dosya olarak verilir; aynı renk her zaman aynı içeriği üretir.
/// </summary>
public static class StilApi
{
    public static void Esle(WebApplication app)
    {
        app.MapGet("/stil/renk/{hex}.css", (string hex, HttpResponse yanit) =>
        {
            if (Tema.OzelRenkTemizle(hex) is not { } h) return Results.NotFound();
            yanit.Headers.CacheControl = "public, max-age=31536000, immutable";
            return Results.Text(Tema.OzelRenkCss(h), "text/css; charset=utf-8");
        });
    }
}
