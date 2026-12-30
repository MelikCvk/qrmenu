using QrMenu.Services;

namespace QrMenu.Api;

/// <summary>
/// Misafir:  POST /api/siparis                         { isletme, masa, kalemler: [{urun, secenek, adet}], not } → sipariş ver
///           GET  /api/siparis/{id}?isletme=&amp;masa=   → durumunu sor
/// Garson:   POST /api/garson/{isletme}/siparisler/{id}/ilerle  → yeni → hazırlanıyor → hazır → teslim
///           POST /api/garson/{isletme}/siparisler/{id}/iptal
/// Açık siparişler garson ekranına GET /api/garson/{isletme}/cagrilar yanıtının "siparis" alanında gelir.
/// </summary>
public static class SiparisApi
{
    public sealed record SiparisIstegi(string? Isletme, string? Masa, List<SepetSatiri>? Kalemler, string? Not);

    public static void Esle(WebApplication app)
    {
        var api = app.MapGroup("/api");

        api.MapPost("/siparis", (SiparisIstegi istek, MenuDeposu menu, SiparisServisi siparisler, Degisim degisim, WebhookGonderici webhook) =>
        {
            if (CagriApi.MasaBul(menu, istek.Isletme, istek.Masa) is not ({ } isletme, { } masa))
                return CagriApi.Hata(404, "Bu QR kod geçersiz ya da yenilenmiş. Lütfen masadaki güncel kodu okutun.");
            var sonuc = siparisler.Olustur(isletme, masa, istek.Kalemler, istek.Not);
            if (sonuc is SiparisSonucu.Olusturuldu yeni)
            {
                degisim.Bildir(isletme.Id, masa.Ad);
                webhook.SiparisYeni(isletme.Id, yeni.Siparis.Id); // kasa (ÇevikPos) webhook'u varsa
            }
            return sonuc switch
            {
                SiparisSonucu.Olusturuldu o => Results.Json(Disari(o.Siparis), statusCode: 201),
                SiparisSonucu.Bekle b => Results.Json(new { hata = $"Az önce sipariş verildi. {b.Saniye} sn sonra tekrar deneyin.", bekle = b.Saniye }, statusCode: 429),
                SiparisSonucu.Kapali k => CagriApi.Hata(409, k.Mesaj),
                SiparisSonucu.Gecersiz g => CagriApi.Hata(400, g.Mesaj),
                _ => Results.StatusCode(500)
            };
        }).RequireRateLimiting(CagriApi.MisafirSiniri);

        api.MapGet("/siparis/{id:long}", (long id, string? isletme, string? masa, MenuDeposu menu, SiparisServisi siparisler) =>
        {
            if (CagriApi.MasaBul(menu, isletme, masa) is not (_, { } m)) return CagriApi.Hata(404, "Masa bulunamadı.");
            var s = siparisler.Durum(id, m.Id);
            return s is null ? CagriApi.Hata(404, "Sipariş bulunamadı.") : Results.Json(Disari(s));
        });

        var garson = api.MapGroup("/garson/{isletme}/siparisler").RequireRateLimiting(CagriApi.GarsonSiniri);
        garson.MapPost("/{id:long}/ilerle", (string isletme, long id, HttpRequest r, MenuDeposu menu, SiparisServisi siparisler, Degisim degisim) =>
        {
            if (CagriApi.GarsonDogrula(menu, isletme, r) is not { } i) return CagriApi.Hata(401, "Garson anahtarı geçersiz.");
            var s = siparisler.Ilerle(i.Id, id);
            if (s is not null) degisim.Bildir(i.Id, s.Masa);
            return s is null ? CagriApi.Hata(409, "Bu sipariş zaten kapanmış.") : Results.Json(Disari(s));
        });
        garson.MapPost("/{id:long}/iptal", (string isletme, long id, HttpRequest r, MenuDeposu menu, SiparisServisi siparisler, Degisim degisim) =>
        {
            if (CagriApi.GarsonDogrula(menu, isletme, r) is not { } i) return CagriApi.Hata(401, "Garson anahtarı geçersiz.");
            var s = siparisler.IptalEt(i.Id, id);
            if (s is not null) degisim.Bildir(i.Id, s.Masa);
            return s is null ? CagriApi.Hata(409, "Bu sipariş zaten kapanmış.") : Results.Json(Disari(s));
        });
    }

    internal static object Disari(Siparis s) => new
    {
        id = s.Id, masa = s.Masa, durum = s.Durum, not = s.Not, toplam = Saat.Fiyat(s.Toplam), olusturma = s.Olusturma,
        kalemler = s.Kalemler.Select(k => new { ad = k.Ad, secenek = k.Secenek, adet = k.Adet, tutar = Saat.Fiyat(k.Tutar) })
    };
}
