using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace QrMenu.Services;

public sealed record OzelAlanBilgisi(string Alan, bool Aktif);

/// <summary>
/// Müşterinin kendi alan adı. İstek hangi adresle gelirse gelsin veri aynı veritabanından okunur:
///   menu.ornekkafe.com/          → /ornek-kafe
///   menu.ornekkafe.com/m/{kod}   → /ornek-kafe/m/{kod}
///   menu.ornekkafe.com/garson    → /garson/ornek-kafe
/// Panel, yönetim, kayıt sayfaları yalnızca ana adreste açılır.
/// </summary>
public sealed partial class AlanAdlari(Veritabani db, IConfiguration ayar, TimeProvider zaman)
{
    public string AnaAlan { get; } = (ayar["QrMenu:AnaAlan"] ?? "qrmenu.cevikpos.com").ToLowerInvariant();

    private static readonly TimeSpan OnbellekSuresi = TimeSpan.FromMinutes(1);
    private readonly ConcurrentDictionary<string, (string? Slug, DateTimeOffset Bitis)> _onbellek = new();

    /// <summary>Kısa ad değişince alan adı → kısa ad eşlemesi hemen yenilensin.</summary>
    public void OnbellekTemizle() => _onbellek.Clear();

    /// <summary>Gelen Host bir müşterinin alan adıysa işletmenin kısa adı; değilse null.</summary>
    public string? Slug(string host)
    {
        host = host.ToLowerInvariant();
        if (host == AnaAlan || host == "localhost" || IPAddress.TryParse(host, out _)) return null;
        var simdi = zaman.GetUtcNow();
        if (_onbellek.TryGetValue(host, out var o) && o.Bitis > simdi) return o.Slug;

        using var b = db.Ac();
        var slug = Veritabani.Calistir(b, "SELECT Slug FROM Isletme WHERE OzelAlan = $a AND DemoBitis IS NULL", ("$a", host)) as string;
        if (_onbellek.Count > 5_000) _onbellek.Clear();
        _onbellek[host] = (slug, simdi + OnbellekSuresi);
        return slug;
    }

    /// <summary>
    /// www.mardizon.com ile gelindiyse ve mardizon.com bir işletmenin alan adıysa tek adrese toplanması için
    /// "mardizon.com"; değilse null. (www'li adres ayrıca tanımlıysa o kendi başına çalışır.)
    /// </summary>
    public string? WwwYonlendirmesi(string host)
    {
        host = host.ToLowerInvariant();
        if (!host.StartsWith("www.", StringComparison.Ordinal) || Slug(host) is not null) return null;
        var kok = host[4..];
        return KokMu(kok) && Slug(kok) is not null ? kok : null;
    }

    public OzelAlanBilgisi? Bilgi(long isletmeId)
    {
        using var b = db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = "SELECT OzelAlan, OzelAlanAktif FROM Isletme WHERE Id = $i AND OzelAlan IS NOT NULL";
        k.Parameters.AddWithValue("$i", isletmeId);
        using var r = k.ExecuteReader();
        return r.Read() ? new OzelAlanBilgisi(r.GetString(0), r.GetInt64(1) == 1) : null;
    }

    /// <summary>Alan adını tanımlar (yayında değil olarak). Boş bırakılırsa kaldırır.</summary>
    public string? Kaydet(long isletmeId, string? girilen)
    {
        string? alan = null;
        if (!string.IsNullOrWhiteSpace(girilen))
        {
            alan = Normalle(girilen);
            if (alan is null) return "Geçerli bir alan adı girin (ör. menu.ornekkafe.com).";
            if (alan == AnaAlan || alan is "cevikpos.com" or "www.cevikpos.com") return "Bu adres sistemin kendi adresi.";
        }

        using var b = db.Ac();
        if (alan is not null && Convert.ToInt64(Veritabani.Calistir(b,
                "SELECT COUNT(*) FROM Isletme WHERE OzelAlan = $a AND Id <> $i", ("$a", alan), ("$i", isletmeId))) > 0)
            return "Bu alan adı başka bir işletmede tanımlı.";
        var degisen = Veritabani.Calistir(b,
            "UPDATE Isletme SET OzelAlan = $a, OzelAlanAktif = 0, OzelAlanDurum = NULL, OzelAlanMesaj = NULL, OzelAlanSira = NULL, OzelAlanDeneme = 0, OzelAlanPlesk = 0 WHERE Id = $i AND DemoBitis IS NULL RETURNING Id",
            ("$a", alan), ("$i", isletmeId));
        if (degisen is null) return "İşletme bulunamadı.";
        _onbellek.Clear();
        return null;
    }

    public void OnbellegiTemizle() => _onbellek.Clear();

    public bool YayinDurumu(long isletmeId, bool aktif)
    {
        using var b = db.Ac();
        var d = Veritabani.Calistir(b,
            "UPDATE Isletme SET OzelAlanAktif = $d, OzelAlanDurum = CASE WHEN $d = 1 THEN 'tamam' ELSE NULL END, OzelAlanMesaj = NULL, OzelAlanSira = NULL WHERE Id = $i AND OzelAlan IS NOT NULL RETURNING Id",
            ("$d", aktif ? 1 : 0), ("$i", isletmeId));
        _onbellek.Clear();
        return d is not null;
    }

    /// <summary>Alan adının DNS'te bizim sunucuya yönlenip yönlenmediği (yönetici ekranındaki kontrol için).</summary>
    public async Task<bool?> DnsYonleniyorMu(string alan, CancellationToken iptal)
    {
        try
        {
            using var zamanAsimi = CancellationTokenSource.CreateLinkedTokenSource(iptal);
            zamanAsimi.CancelAfter(TimeSpan.FromSeconds(3));
            var bizim = await Dns.GetHostAddressesAsync(AnaAlan, zamanAsimi.Token);
            var onun = await Dns.GetHostAddressesAsync(alan, zamanAsimi.Token);
            return onun.Any(bizim.Contains);
        }
        catch (Exception e) when (e is System.Net.Sockets.SocketException or OperationCanceledException or ArgumentException)
        {
            return e is System.Net.Sockets.SocketException ? false : null;
        }
    }

    /// <summary>Firmanın alan adı firmasına açtıracağı DNS kaydı.</summary>
    public sealed record DnsKaydi(string Tur, string Ad, string Deger, bool Kok);

    // İki seviyeli uzantılar: "denizkafe.com.tr" kök alan adıdır
    private static readonly string[] IkiliUzantilar =
        ["com.tr", "net.tr", "org.tr", "gen.tr", "web.tr", "biz.tr", "info.tr", "av.tr", "bel.tr", "tv.tr", "name.tr", "co.uk", "org.uk", "com.de"];

    /// <summary>
    /// Kök alan adı (denizkafe.com) → A kaydı "@" → sunucu IP'si (kökte CNAME olmaz);
    /// alt alan (menu.denizkafe.com) → CNAME "menu" → ana adres (sunucu IP'si değişse de çalışır).
    /// </summary>
    public DnsKaydi KayitTarifi(string alan, string? sunucuIp)
    {
        if (KokMu(alan)) return new("A", "@", sunucuIp ?? "(sunucu IP adresi)", true);
        var parcalar = alan.Split('.');
        return new("CNAME", string.Join('.', parcalar[..^KokParcaSayisi(alan)]), AnaAlan, false);
    }

    /// <summary>Kök alan adında "www" ile yazanlar için ikinci kayıt: www → kök (kök IP'ye yönlendiği için www de gelir).</summary>
    public static DnsKaydi? WwwKaydi(string alan) => KokMu(alan) ? new("CNAME", "www", alan, false) : null;

    /// <summary>denizkafe.com, denizkafe.com.tr → true; menu.denizkafe.com → false.</summary>
    public static bool KokMu(string alan) => alan.Split('.').Length <= KokParcaSayisi(alan);

    private static int KokParcaSayisi(string alan) =>
        (IkiliUzantilar.Any(u => alan.EndsWith("." + u, StringComparison.Ordinal)) ? 2 : 1) + 1;

    private string? _ip;
    /// <summary>Ana adresin IPv4 adresi (A kaydına yazılacak değer).</summary>
    public async Task<string?> SunucuIp(CancellationToken iptal)
    {
        if (_ip is not null) return _ip;
        try
        {
            using var sure = CancellationTokenSource.CreateLinkedTokenSource(iptal);
            sure.CancelAfter(TimeSpan.FromSeconds(3));
            var adresler = await Dns.GetHostAddressesAsync(AnaAlan, System.Net.Sockets.AddressFamily.InterNetwork, sure.Token);
            return _ip = adresler.FirstOrDefault()?.ToString();
        }
        catch (Exception e) when (e is System.Net.Sockets.SocketException or OperationCanceledException or ArgumentException) { return null; }
    }

    /// <summary>"https://Menü.ÖrnekKafe.com/" → "menu.xn--rnekkafe-....com"; geçersizse null.</summary>
    public static string? Normalle(string girilen)
    {
        var s = girilen.Trim().ToLowerInvariant();
        if (s.StartsWith("http://")) s = s[7..];
        else if (s.StartsWith("https://")) s = s[8..];
        s = s.TrimEnd('/').TrimEnd('.');
        try { s = new IdnMapping().GetAscii(s); }
        catch (ArgumentException) { return null; }
        if (!AlanDeseni().IsMatch(s)) return null;
        // "www.denizkafe.com" yazılırsa kök kaydedilir; www adresi kökün altında kendiliğinden çalışır
        if (s.StartsWith("www.", StringComparison.Ordinal) && KokMu(s[4..])) s = s[4..];
        return s;
    }

    [GeneratedRegex(@"^(?=.{4,253}$)(?:[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\.)+[a-z][a-z0-9-]{0,61}[a-z0-9]$")]
    private static partial Regex AlanDeseni();
}

/// <summary>Alan adına göre yol yeniden yazma (UseRouting'den önce çalışır).</summary>
public static class AlanYonlendirme
{
    private static readonly string[] AnaAdresSayfalari = ["/panel", "/yonetim", "/giris", "/kayit", "/demo", "/sifremi-unuttum", "/sifre-yenile"];

    public static void Kullan(WebApplication app) => app.Use(async (ctx, next) =>
    {
        var alanlar = ctx.RequestServices.GetRequiredService<AlanAdlari>();
        if (alanlar.WwwYonlendirmesi(ctx.Request.Host.Host) is { } kok)
        {
            // www.mardizon.com → mardizon.com: tek adres, tek sertifika kontrolü
            ctx.Response.Redirect($"https://{kok}{ctx.Request.PathBase}{ctx.Request.Path}{ctx.Request.QueryString}", permanent: true);
            return;
        }
        if (alanlar.Slug(ctx.Request.Host.Host) is not { } slug)
        {
            await next();
            return;
        }

        var yol = ctx.Request.Path;
        if (AnaAdresSayfalari.Any(s => yol.StartsWithSegments(s)))
        {
            ctx.Response.Redirect($"https://{alanlar.AnaAlan}{yol}{ctx.Request.QueryString}");
            return;
        }

        if (yol == "/" || !yol.HasValue) ctx.Request.Path = "/" + slug;
        else if (yol.StartsWithSegments("/m", out var kalan) && kalan.HasValue) ctx.Request.Path = $"/{slug}/m{kalan}";
        else if (yol.StartsWithSegments("/menu", out var alt) && alt.HasValue) ctx.Request.Path = $"/{slug}/menu{alt}";
        else if (yol == "/garson") ctx.Request.Path = "/garson/" + slug;
        // API kısa adı yolda/gövdede taşır, kendi kontrolünü yapar; hata sayfası ve robots her yerde açık.
        // Bunların dışında başka işletmenin menüsü müşterinin alan adında açılmasın.
        else if (!yol.StartsWithSegments("/api") && !yol.StartsWithSegments("/g") && !yol.StartsWithSegments("/hata") && yol != "/robots.txt")
        {
            ctx.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }
        await next();
    });
}
