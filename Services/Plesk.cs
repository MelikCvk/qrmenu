using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Security;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.DataProtection;

namespace QrMenu.Services;

/// <summary>
/// Plesk bağlantısı. Yönetici şifresi hiç saklanmaz: bir kez Plesk'ten API anahtarı alınır,
/// anahtar diskte şifreli durur (koda, gite ya da kayda yazılmaz).
/// </summary>
/// <param name="Adres">Plesk paneli, ör. https://127.0.0.1:8443</param>
/// <param name="Site">Uygulamanın Plesk'teki sitesi; takma adlar buna eklenir (ör. qrmenu.cevikpos.com).</param>
/// <param name="AltAlanKoku">Firmalara verilen alt alan adlarının kökü (ör. cevikpos.com → deniz-kafe.cevikpos.com). Boşsa kapalı.</param>
/// <param name="Eposta">Let's Encrypt bildirim adresi (isteğe bağlı).</param>
public sealed record PleskBilgi(string Adres, string Anahtar, string Site, string AltAlanKoku, string Eposta);

public sealed class PleskAyari(VeriYollari yollar, IDataProtectionProvider koruma)
{
    private readonly IDataProtector _koruyucu = koruma.CreateProtector("qrmenu.plesk.v1");
    private string Dosya => Path.Combine(yollar.Kok, "plesk.dat");

    public PleskBilgi? Oku()
    {
        if (!File.Exists(Dosya)) return null;
        try { return JsonSerializer.Deserialize<PleskBilgi>(_koruyucu.Unprotect(File.ReadAllText(Dosya))); }
        catch (Exception e) when (e is System.Security.Cryptography.CryptographicException or JsonException) { return null; }
    }

    public bool Hazir => Oku() is not null;

    public void Kaydet(PleskBilgi bilgi) => File.WriteAllText(Dosya, _koruyucu.Protect(JsonSerializer.Serialize(bilgi)));

    public void Sil() => File.Delete(Dosya);

    /// <summary>"deniz-kafe" → "deniz-kafe.cevikpos.com"; alt alan kapalıysa null.</summary>
    public string? AltAlan(string slug) => Oku() is { AltAlanKoku.Length: > 0 } b ? $"{slug}.{b.AltAlanKoku}" : null;
}

public sealed record PleskKomutSonucu(bool Basarili, string Cikti);

/// <summary>Yöneticiye gösterilecek Türkçe açıklamalı Plesk hatası.</summary>
public sealed class PleskHatasi(string mesaj, Exception? ic = null, bool ulasilamadi = false) : Exception(mesaj, ic)
{
    /// <summary>Plesk'e hiç bağlanılamadı (adres/port/güvenlik duvarı); başka adres denenebilir.</summary>
    public bool Ulasilamadi { get; } = ulasilamadi;
}

public interface IPlesk
{
    /// <summary>Yönetici girişiyle yeni API anahtarı üretir. Şifre yalnızca bu istekte kullanılır.</summary>
    Task<string> AnahtarAl(string adres, string kullanici, string sifre, CancellationToken iptal);
    /// <summary>Anahtarı dener; sunucunun adını döndürür.</summary>
    Task<string> Dene(string adres, string anahtar, CancellationToken iptal);
    /// <summary>Plesk komut satırı aracını REST üzerinden çalıştırır (ör. domalias --create ...).</summary>
    Task<PleskKomutSonucu> Komut(string arac, IReadOnlyList<string> parametreler, CancellationToken iptal);
}

/// <summary>Plesk REST API (/api/v2). Uygulama Plesk ile aynı sunucuda çalıştığı için varsayılan adres 127.0.0.1:8443.</summary>
public sealed class PleskIstemcisi : IPlesk
{
    private readonly PleskAyari _ayar;
    private readonly HttpClient _http;

    public PleskIstemcisi(PleskAyari ayar, HttpMessageHandler? isleyici = null)
    {
        _ayar = ayar;
        _http = new HttpClient(isleyici ?? Isleyici()) { Timeout = TimeSpan.FromMinutes(4) }; // SSL alma bir iki dakika sürebilir
    }

    /// <summary>Plesk kendi sunucusunda (127.0.0.1) çoğu zaman kendinden imzalı sertifikayla açılır; yalnızca orada sertifika hatası yok sayılır.</summary>
    private static SocketsHttpHandler Isleyici() => new()
    {
        ConnectTimeout = TimeSpan.FromSeconds(10), // ulaşılamayan adreste dakikalarca bekletmesin
        SslOptions = new SslClientAuthenticationOptions
        {
            RemoteCertificateValidationCallback = (gonderen, _, _, hatalar) =>
                hatalar == SslPolicyErrors.None || (gonderen is SslStream s && BuSunucuMu(s.TargetHostName)),
        },
    };

    public static bool YerelMi(string? host) =>
        host is not null && (host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || (IPAddress.TryParse(host.Trim('[', ']'), out var ip) && IPAddress.IsLoopback(ip)));

    /// <summary>Bu makinenin kendisi mi (127.0.0.1, localhost ya da sunucunun kendi IP'lerinden biri)?
    /// Plesk paneli kendi IP'sinde çoğu zaman kendinden imzalı sertifikayla açılır; yalnızca orada sertifika hatası yok sayılır.</summary>
    public static bool BuSunucuMu(string? host)
    {
        if (YerelMi(host)) return true;
        if (host is null || !IPAddress.TryParse(host.Trim('[', ']'), out var ip)) return false;
        return SunucuIpleri().Contains(ip);
    }

    /// <summary>Sunucunun kendi IP adresleri (IPv4 önce).</summary>
    public static List<IPAddress> SunucuIpleri()
    {
        try
        {
            return System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up)
                .SelectMany(n => n.GetIPProperties().UnicastAddresses.Select(a => a.Address))
                .Where(a => !IPAddress.IsLoopback(a) && !a.IsIPv6LinkLocal)
                .OrderBy(a => a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork ? 0 : 1)
                .Distinct().ToList();
        }
        catch (System.Net.NetworkInformation.NetworkInformationException) { return []; }
    }

    /// <summary>
    /// Sırayla denenecek adresler. Girilen adres bir IP ya da localhost ise (Plesk bu sunucuda) önce güvenli kapı (8443)
    /// 127.0.0.1, localhost, girilen IP ve sunucunun kendi IP'leriyle denenir; şifresiz kapı (http, 8880) en sona kalır
    /// ve yalnızca bu sunucunun kendi adresinde kullanılır (şifre ağa açık gitmesin).
    /// Alan adıyla girilen (ör. https://panel.ornek.com:8443) dışarıdaki Plesk'te yalnızca o adres denenir.
    /// </summary>
    public static List<string> DenenecekAdresler(string adres)
    {
        var u = new Uri(adres);
        var host = u.Host.Trim('[', ']');
        var ipMi = IPAddress.TryParse(host, out _);
        if (!ipMi && !YerelMi(host)) return u.Scheme == Uri.UriSchemeHttps ? [adres] : [];

        static string Ad(string h) => IPAddress.TryParse(h, out var i) && i.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6 ? $"[{h}]" : h;
        var hostlar = new List<string> { "127.0.0.1", "localhost" };
        if (ipMi) hostlar.Add(host);
        hostlar.AddRange(SunucuIpleri().Select(i => i.ToString()));
        hostlar = hostlar.Distinct().ToList();

        var guvenliPort = u.Scheme == Uri.UriSchemeHttps ? u.Port : 8443;
        var liste = new List<string>();
        if (u.Scheme == Uri.UriSchemeHttps) liste.Add(adres);
        liste.AddRange(hostlar.Select(h => $"https://{Ad(h)}:{guvenliPort}"));
        var acikPort = u.Scheme == Uri.UriSchemeHttp ? u.Port : 8880;
        liste.AddRange(hostlar.Where(BuSunucuMu).Select(h => $"http://{Ad(h)}:{acikPort}"));
        return liste.Distinct().ToList();
    }

    /// <summary>"127.0.0.1" → "https://127.0.0.1:8443", "http://1.2.3.4:8880" olduğu gibi; geçersizse null.</summary>
    public static string? AdresNormalle(string? girilen)
    {
        var s = (girilen ?? "").Trim().TrimEnd('/');
        if (s.Length == 0) return null;
        if (!s.Contains("://")) s = "https://" + s;
        if (!Uri.TryCreate(s, UriKind.Absolute, out var u) || (u.Scheme != Uri.UriSchemeHttps && u.Scheme != Uri.UriSchemeHttp)
            || u.AbsolutePath != "/" || u.Query.Length > 0) return null;
        var https = u.Scheme == Uri.UriSchemeHttps;
        var port = s.IndexOf(':', https ? 8 : 7) > 0 ? u.Port : https ? 8443 : 8880;
        return $"{u.Scheme}://{u.Host}:{port}";
    }

    private static string? AnahtarIpi(string host)
    {
        var h = host.Trim('[', ']');
        if (h.Equals("localhost", StringComparison.OrdinalIgnoreCase)) return "127.0.0.1";
        if (!IPAddress.TryParse(h, out var ip)) return null;
        if (IPAddress.IsLoopback(ip)) return ip.ToString();
        return SunucuIpleri().Contains(ip) ? ip.ToString() : null;
    }

    public async Task<string> AnahtarAl(string adres, string kullanici, string sifre, CancellationToken iptal)
    {
        using var istek = new HttpRequestMessage(HttpMethod.Post, adres + "/api/v2/auth/keys")
        {
            // Plesk aynı sunucudaysa anahtar yalnızca 127.0.0.1'den kullanılabilir: sızsa bile dışarıdan işe yaramaz
            // (sunucunun kendi IP'siyle bağlanılıyorsa o IP'den)
            Content = AnahtarIpi(new Uri(adres).Host) is { } ip
                ? JsonContent.Create(new { description = "QR Menü: firma alan adları", ip })
                : JsonContent.Create(new { description = "QR Menü: firma alan adları" }),
        };
        istek.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{kullanici}:{sifre}")));
        using var yanit = await Gonder(istek, iptal);
        if (yanit.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            throw new PleskHatasi("Plesk kullanıcı adı ya da şifre yanlış (Plesk'e 'admin' olarak girdiğiniz bilgiler gerekir).");
        if (yanit.StatusCode == HttpStatusCode.NotFound) // bu kapıda Plesk değil başka bir şey cevap veriyor: sıradaki adres denensin
            throw new PleskHatasi($"Plesk'e ulaşılamadı: {adres} (bu adreste Plesk API yok).", null, ulasilamadi: true);
        await HataVarsaAt(yanit, iptal);
        var govde = await yanit.Content.ReadFromJsonAsync<JsonElement>(iptal);
        return govde.TryGetProperty("key", out var k) && k.GetString() is { Length: > 0 } anahtar
            ? anahtar
            : throw new PleskHatasi("Plesk anahtar döndürmedi.");
    }

    public async Task<string> Dene(string adres, string anahtar, CancellationToken iptal)
    {
        using var istek = new HttpRequestMessage(HttpMethod.Get, adres + "/api/v2/server");
        istek.Headers.Add("X-API-Key", anahtar);
        using var yanit = await Gonder(istek, iptal);
        await HataVarsaAt(yanit, iptal);
        var govde = await yanit.Content.ReadFromJsonAsync<JsonElement>(iptal);
        return govde.TryGetProperty("hostname", out var h) && h.GetString() is { Length: > 0 } ad ? ad : "Plesk";
    }

    public async Task<PleskKomutSonucu> Komut(string arac, IReadOnlyList<string> parametreler, CancellationToken iptal)
    {
        var b = _ayar.Oku() ?? throw new PleskHatasi("Plesk bağlı değil (Yönetim → Sunucu).");
        using var istek = new HttpRequestMessage(HttpMethod.Post, $"{b.Adres}/api/v2/cli/{arac}/call")
        {
            Content = JsonContent.Create(new { @params = parametreler }),
        };
        istek.Headers.Add("X-API-Key", b.Anahtar);
        using var yanit = await Gonder(istek, iptal);
        await HataVarsaAt(yanit, iptal);
        var c = await yanit.Content.ReadFromJsonAsync<CliYaniti>(iptal) ?? new CliYaniti();
        var cikti = (string.IsNullOrWhiteSpace(c.Stderr) ? c.Stdout : c.Stderr)?.Trim() ?? "";
        return new PleskKomutSonucu(c.Code == 0, cikti.Length > 400 ? cikti[..400] + "…" : cikti);
    }

    private sealed class CliYaniti
    {
        [JsonPropertyName("code")] public int Code { get; set; }
        [JsonPropertyName("stdout")] public string? Stdout { get; set; }
        [JsonPropertyName("stderr")] public string? Stderr { get; set; }
    }

    private async Task<HttpResponseMessage> Gonder(HttpRequestMessage istek, CancellationToken iptal)
    {
        var adres = istek.RequestUri?.GetLeftPart(UriPartial.Authority);
        try { return await _http.SendAsync(istek, iptal); }
        catch (HttpRequestException e)
        {
            var sebep = e.InnerException is System.Security.Authentication.AuthenticationException ? "sertifika kabul edilmedi"
                : e.HttpRequestError switch
                {
                    HttpRequestError.ConnectionError => "bağlantı kurulamadı / reddedildi",
                    HttpRequestError.NameResolutionError => "adres bulunamadı",
                    HttpRequestError.SecureConnectionError => "güvenli bağlantı kurulamadı",
                    _ => e.InnerException?.Message ?? e.Message,
                };
            throw new PleskHatasi($"Plesk'e ulaşılamadı: {adres} ({sebep}).", e, ulasilamadi: true);
        }
        catch (TaskCanceledException e) when (!iptal.IsCancellationRequested)
        {
            throw new PleskHatasi($"Plesk zamanında cevap vermedi: {adres}.", e, ulasilamadi: true);
        }
    }

    private static async Task HataVarsaAt(HttpResponseMessage yanit, CancellationToken iptal)
    {
        if (yanit.IsSuccessStatusCode) return;
        if (yanit.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            throw new PleskHatasi("Plesk API anahtarı geçersiz ya da yetkisiz. Yönetim → Sunucu sayfasından yeniden bağlanın.");
        var metin = await yanit.Content.ReadAsStringAsync(iptal);
        string? mesaj = null;
        try { if (JsonDocument.Parse(metin).RootElement.TryGetProperty("message", out var m)) mesaj = m.GetString(); }
        catch (JsonException) { }
        throw new PleskHatasi($"Plesk hatası ({(int)yanit.StatusCode}): {mesaj ?? "beklenmeyen cevap"}");
    }
}
