using QrMenu.Services;

namespace QrMenu.Api;

/// <summary>
/// Misafir menüsünden gelen sayım olayları: POST /api/olay { i: kısa ad, t: "urun" | "yorum", u: ürün Id }.
/// Yalnızca sayı tutulur; yanıt her zaman boştur (menü sonucu beklemez).
/// </summary>
public static class OlayApi
{
    public const string Sinir = "misafir-olay";

    public sealed record OlayIstegi(string? I, string? T, long? U);

    public static void Esle(WebApplication app)
    {
        app.MapPost("/api/olay", (OlayIstegi o, HttpRequest r, MenuDeposu menu, Istatistik istatistik) =>
        {
            if (o.T is not (Istatistik.UrunOlayi or Istatistik.YorumOlayi)) return Results.BadRequest();
            if (Istatistik.SayilmazMi(r) || string.IsNullOrEmpty(o.I) || o.I.Length > 60) return Results.NoContent();
            if (menu.AktifIsletme(o.I) is not { } i || i.Slug == DemoVeri.Slug || DemoPanel.DemoMu(i.Slug)) return Results.NoContent();
            if (o.T == Istatistik.UrunOlayi)
            {
                if (o.U is not > 0 || !menu.UrunIsletmeninMi(i.Id, o.U.Value)) return Results.NoContent();
                istatistik.Olay(i.Id, Istatistik.UrunOlayi, o.U.Value);
            }
            else istatistik.Olay(i.Id, Istatistik.YorumOlayi);
            return Results.NoContent();
        }).RequireRateLimiting(Sinir);
    }
}
