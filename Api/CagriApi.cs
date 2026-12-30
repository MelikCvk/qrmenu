using QrMenu.Services;

namespace QrMenu.Api;

/// <summary>
/// Misafir:  POST /api/cagri                  { isletme, masa, tur }  → çağrı aç
///           GET  /api/cagri/{id}?isletme=&amp;masa=                     → durumunu sor
/// Garson:   GET  /api/garson/{isletme}/cagrilar                       → açık + son kapanan çağrılar
///           POST /api/garson/{isletme}/cagrilar/{id}/ilerle           → bekliyor → yolda → tamam
/// Garson uçları "X-Garson-Anahtari" başlığını ister.
/// </summary>
public static class CagriApi
{
    public const string MisafirSiniri = "misafir-cagri";
    public const string GarsonSiniri = "garson";
    private const string GarsonBasligi = "X-Garson-Anahtari";

    public sealed record CagriIstegi(string? Isletme, string? Masa, string? Tur);

    public static void Esle(WebApplication app)
    {
        var api = app.MapGroup("/api");

        api.MapPost("/cagri", (CagriIstegi istek, MenuDeposu menu, CagriServisi cagrilar, Degisim degisim, WebhookGonderici webhook) =>
        {
            if (!CagriTuru.GecerliMi(istek.Tur)) return Hata(400, "Geçersiz çağrı türü.");
            if (MasaBul(menu, istek.Isletme, istek.Masa) is not ({ } isletme, { } masa))
                return Hata(404, "Bu QR kod geçersiz ya da yenilenmiş. Lütfen masadaki güncel kodu okutun.");
            if (!isletme.CagriAcik) return Hata(409, "Bu işletmede garson çağrısı kapalı.");

            var sonuc = cagrilar.Olustur(isletme, masa, istek.Tur!);
            if (sonuc is CagriSonucu.Olusturuldu yeni)
            {
                degisim.Bildir(isletme.Id, masa.Ad);
                webhook.CagriYeni(isletme.Id, yeni.Cagri.Id);
            }
            return sonuc switch
            {
                CagriSonucu.Olusturuldu o => Results.Json(Disari(o.Cagri), statusCode: 201),
                CagriSonucu.ZatenVar z => Results.Json(Disari(z.Cagri)),
                CagriSonucu.Bekle b => Results.Json(new { hata = $"Az önce çağrı yapıldı. {b.Saniye} sn sonra tekrar deneyebilirsiniz.", bekle = b.Saniye }, statusCode: 429),
                CagriSonucu.IsletmeKapali => Hata(409, "İşletme şu an kapalı; çağrı iletilemedi."),
                _ => Results.StatusCode(500)
            };
        }).RequireRateLimiting(MisafirSiniri);

        api.MapGet("/cagri/{id:long}", (long id, string? isletme, string? masa, MenuDeposu menu, CagriServisi cagrilar) =>
        {
            if (MasaBul(menu, isletme, masa) is not (_, { } m)) return Hata(404, "Masa bulunamadı.");
            var c = cagrilar.Durum(id, m.Id);
            return c is null ? Hata(404, "Çağrı bulunamadı.") : Results.Json(Disari(c));
        });

        // Misafir: masasında bir şey değişene kadar bekler (en çok 20 sn)
        api.MapGet("/bekle", async (string? isletme, string? masa, long? surum, MenuDeposu menu, Degisim degisim, CancellationToken iptal) =>
            MasaBul(menu, isletme, masa) is ({ } i, { } m)
                ? Results.Json(new { surum = await degisim.Bekle(Degisim.Masa(i.Id, m.Ad), surum, iptal) })
                : Hata(404, "Masa bulunamadı."));

        var garson = api.MapGroup("/garson/{isletme}").RequireRateLimiting(GarsonSiniri);

        garson.MapGet("/cagrilar", (string isletme, string? istasyon, HttpRequest r, MenuDeposu menu, CagriServisi cagrilar, SiparisServisi siparisler, AltMenuDeposu altMenuler, TimeProvider zaman) =>
        {
            if (GarsonDogrula(menu, isletme, r) is not { } i) return Hata(401, "Garson anahtarı geçersiz.");
            var (acik, biten) = cagrilar.Liste(i.Id);
            // Masadan sipariş açıksa siparişler de aynı istekte gelir (tek sorgu turu)
            object? siparis = null;
            if (siparisler.AcikMi(i.Id))
            {
                var (sAcik, sBiten) = siparisler.Liste(i.Id);
                // İstasyon ekranı: yalnız o ayrı menünün kategorilerindeki ürünler
                if (!string.IsNullOrEmpty(istasyon) && altMenuler.Bul(i.Id, istasyon) is { } am)
                {
                    var kume = am.Kategoriler.ToHashSet();
                    (sAcik, sBiten) = (SiparisServisi.IstasyonaSuz(sAcik, kume), SiparisServisi.IstasyonaSuz(sBiten, kume));
                }
                siparis = new { acik = sAcik.Select(SiparisApi.Disari), biten = sBiten.Select(SiparisApi.Disari) };
            }
            return Results.Json(new
            {
                isletme = i.Ad,
                simdi = Saat.SimdiMs(zaman),
                acik = acik.Select(Disari),
                biten = biten.Select(Disari),
                siparis
            });
        });

        // Garson, mutfak ve istasyon ekranları: işletmede bir şey değişene kadar bekler (en çok 20 sn)
        garson.MapGet("/bekle", async (string isletme, long? surum, HttpRequest r, MenuDeposu menu, Degisim degisim, CancellationToken iptal) =>
            GarsonDogrula(menu, isletme, r) is { } i
                ? Results.Json(new { surum = await degisim.Bekle(Degisim.Isletme(i.Id), surum, iptal) })
                : Hata(401, "Garson anahtarı geçersiz."));

        garson.MapPost("/cagrilar/{id:long}/ilerle", (string isletme, long id, HttpRequest r, MenuDeposu menu, CagriServisi cagrilar, Degisim degisim) =>
        {
            if (GarsonDogrula(menu, isletme, r) is not { } i) return Hata(401, "Garson anahtarı geçersiz.");
            var c = cagrilar.Ilerle(i.Id, id);
            if (c is not null) degisim.Bildir(i.Id, c.Masa);
            return c is null ? Hata(409, "Bu çağrı zaten kapanmış.") : Results.Json(Disari(c));
        });
    }

    internal static (Isletme, Masa)? MasaBul(MenuDeposu menu, string? isletme, string? anahtar) =>
        string.IsNullOrEmpty(isletme) || string.IsNullOrEmpty(anahtar) || anahtar.Length > 64
            ? null
            : menu.AktifMasa(isletme, anahtar);

    internal static Isletme? GarsonDogrula(MenuDeposu menu, string slug, HttpRequest r)
    {
        var i = menu.AktifIsletme(slug);
        return i is not null && Anahtar.EsitMi(i.GarsonAnahtari, r.Headers[GarsonBasligi].ToString()) ? i : null;
    }

    private static object Disari(Cagri c) => new { id = c.Id, masa = c.Masa, tur = c.Tur, durum = c.Durum, olusturma = c.Olusturma };

    internal static IResult Hata(int kod, string mesaj) => Results.Json(new { hata = mesaj }, statusCode: kod);
}
