using QrMenu.Services;

namespace QrMenu.Api;

/// <summary>
/// Kasa entegrasyonu (ÇevikPos vb.), sürüm 1. Kimlik: "Authorization: Bearer qrm_..." ya da "X-Api-Anahtari: qrm_...".
/// Anahtar panelde (Entegrasyon) işletmeye özel üretilir; işletme anahtardan bulunur, adreste işletme yoktur.
///
///   GET   /api/v1/isletme                         bağlantı denemesi, işletme ve masa adları
///   GET   /api/v1/menu                            kategoriler + ürünler (kasa kodlarıyla)
///   PUT   /api/v1/menu                            kasadan menü/fiyat senkronu (kodla eşler, ekler, günceller)
///   PATCH /api/v1/urunler/{kod}                   tek ürün: fiyat, görünür, tükendi
///   POST  /api/v1/stok                            toplu tükendi / yeniden satışta
///   GET   /api/v1/siparisler?sonra=&amp;degisen=&amp;adet=   yeni (no'dan sonra) ya da durumu değişen (ms'den sonra) siparişler
///   POST  /api/v1/siparisler/{id}/durum           { durum: hazirlaniyor | hazir | teslim | iptal }
///   GET   /api/v1/cagrilar?sonra=&amp;adet=           yeni garson / hesap çağrıları
///   POST  /api/v1/cagrilar/{id}/kapat
///   GET   /api/v1/bekle?surum=                    yeni sipariş/çağrı olana kadar bekler (en çok 20 sn)
/// </summary>
public static class EntegrasyonApi
{
    public const string Sinir = "entegrasyon";
    private const string Anahtar_ = "entegrasyon-isletme";

    public sealed record StokIstegi(List<StokSatiri>? Urunler);
    public sealed record DurumIstegi(string? Durum);

    public static string? AnahtarOku(HttpRequest r)
    {
        var yetki = r.Headers.Authorization.ToString();
        if (yetki.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return yetki[7..].Trim();
        var baslik = r.Headers["X-Api-Anahtari"].ToString();
        return baslik.Length > 0 ? baslik.Trim() : null;
    }

    private static Isletme I(HttpContext h) => (Isletme)h.Items[Anahtar_]!;

    public static void Esle(WebApplication app)
    {
        var v1 = app.MapGroup("/api/v1").RequireRateLimiting(Sinir);
        v1.AddEndpointFilter(async (ctx, next) =>
        {
            var h = ctx.HttpContext;
            var depo = h.RequestServices.GetRequiredService<EntegrasyonDeposu>();
            var menu = h.RequestServices.GetRequiredService<MenuDeposu>();
            if (depo.Dogrula(AnahtarOku(h.Request)) is not { } id)
                return CagriApi.Hata(401, "API anahtarı geçersiz. Panel > Entegrasyon bölümünden anahtar oluşturun.");
            if (menu.IsletmeBul(id) is not { Aktif: true } isletme)
                return CagriApi.Hata(403, "İşletme etkin değil (askıda ya da kayıt bekliyor).");
            h.Items[Anahtar_] = isletme;
            return await next(ctx);
        });

        v1.MapGet("/isletme", (HttpContext h, MenuDeposu menu, SiparisServisi siparisler) =>
        {
            var i = I(h);
            return Results.Json(new
            {
                id = i.Id, ad = i.Ad, slug = i.Slug, siparisAcik = siparisler.AcikMi(i.Id), cagriAcik = i.CagriAcik,
                masalar = menu.Masalar(i.Id).Select(m => m.Ad), surum = 1
            });
        });

        v1.MapGet("/menu", (HttpContext h, EntegrasyonDeposu depo) => Results.Json(new
        {
            kategoriler = depo.Menu(I(h).Id).Select(c => new { id = c.Id, kod = c.Kod, ad = c.Ad, urunler = c.Urunler.Select(EntegrasyonJson.Urun) })
        }));

        v1.MapPut("/menu", (HttpContext h, SenkronIstegi? istek, EntegrasyonDeposu depo, CeviriKuyrugu ceviri) =>
        {
            if (istek is null) return CagriApi.Hata(400, "Gövde boş ya da JSON değil.");
            var hatalar = depo.Senkron(I(h).Id, istek, out var s);
            if (hatalar.Count > 0) return Results.Json(new { hata = "Menü uygulanmadı; hiçbir değişiklik yapılmadı.", hatalar }, statusCode: 400);
            ceviri.Durt(I(h).Id); // yeni/değişen adların İngilizcesi arka planda
            return Results.Json(new { eklenen = s.Eklenen, guncellenen = s.Guncellenen, gizlenen = s.Gizlenen, yeniKategori = s.YeniKategori });
        });

        v1.MapMethods("/urunler/{kod}", ["PATCH"], (HttpContext h, string kod, UrunGuncelleme? g, EntegrasyonDeposu depo) =>
        {
            if (g is null) return CagriApi.Hata(400, "Gövde boş ya da JSON değil.");
            if (depo.UrunGuncelle(I(h).Id, kod, g) is { } hata) return CagriApi.Hata(hata.StartsWith("Bu kodla") ? 404 : 400, hata);
            return Results.Json(EntegrasyonJson.Urun(depo.UrunBul(I(h).Id, kod.Trim())!));
        });

        v1.MapPost("/stok", (HttpContext h, StokIstegi? istek, EntegrasyonDeposu depo) =>
        {
            if (istek?.Urunler is not { Count: > 0 } l) return CagriApi.Hata(400, "\"urunler\" listesi gerekli: [{ kod, tukendi }].");
            var (n, yok) = depo.Stok(I(h).Id, l);
            return Results.Json(new { guncellenen = n, bulunamayan = yok });
        });

        v1.MapGet("/siparisler", (HttpContext h, long? sonra, long? degisen, int? adet, EntegrasyonDeposu depo) =>
        {
            var l = depo.Siparisler(I(h).Id, sonra ?? 0, degisen, adet ?? 50);
            return Results.Json(new
            {
                siparisler = l.Select(EntegrasyonJson.Siparis),
                sonra = l.Count > 0 && degisen is null ? l[^1].Id : sonra ?? 0,
                degisen = l.Count > 0 && degisen is not null ? l[^1].Guncelleme : degisen
            });
        });

        v1.MapPost("/siparisler/{id:long}/durum", (HttpContext h, long id, DurumIstegi? istek, EntegrasyonDeposu depo, Degisim degisim) =>
        {
            var (hata, s) = depo.SiparisDurumu_(I(h).Id, id, istek?.Durum);
            if (hata is not null) return CagriApi.Hata(s is null ? (hata.StartsWith("Sipariş bulunamadı") ? 404 : 400) : 409, hata);
            degisim.Bildir(I(h).Id, s!.Masa); // garson/mutfak ekranı ve misafir anında görsün
            return Results.Json(EntegrasyonJson.Siparis(s));
        });

        v1.MapGet("/cagrilar", (HttpContext h, long? sonra, int? adet, EntegrasyonDeposu depo) =>
        {
            var l = depo.Cagrilar(I(h).Id, sonra ?? 0, adet ?? 50);
            return Results.Json(new { cagrilar = l.Select(EntegrasyonJson.Cagri), sonra = l.Count > 0 ? l[^1].Id : sonra ?? 0 });
        });

        v1.MapPost("/cagrilar/{id:long}/kapat", (HttpContext h, long id, EntegrasyonDeposu depo, Degisim degisim) =>
        {
            if (depo.CagriKapat(I(h).Id, id) is not { } c) return CagriApi.Hata(404, "Çağrı bulunamadı.");
            degisim.Bildir(I(h).Id, c.Masa);
            return Results.Json(EntegrasyonJson.Cagri(c));
        });

        v1.MapGet("/bekle", async (HttpContext h, long? surum, Degisim degisim, CancellationToken iptal) =>
            Results.Json(new { surum = await degisim.Bekle(Degisim.Isletme(I(h).Id), surum, iptal) }));
    }
}
