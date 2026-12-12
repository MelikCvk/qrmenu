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
public sealed class PleskHatasi(string mesaj, Exception? ic = null) : Exception(mesaj, ic);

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
        SslOptions = new SslClientAuthenticationOptions
        {
            RemoteCertificateValidationCallback = (gonderen, _, _, hatalar) =>
                hatalar == SslPolicyErrors.None || (gonderen is SslStream s && YerelMi(s.TargetHostName)),
        },
    };

    public static bool YerelMi(string? host) =>
        host is not null && (host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || (IPAddress.TryParse(host.Trim('[', ']'), out var ip) && IPAddress.IsLoopback(ip)));

    /// <summary>"127.0.0.1" → "https://127.0.0.1:8443"; geçersizse null.</summary>
    public static string? AdresNormalle(string? girilen)
    {
        var s = (girilen ?? "").Trim().TrimEnd('/');
        if (s.Length == 0) return null;
        if (!s.Contains("://")) s = "https://" + s;
        if (!Uri.TryCreate(s, UriKind.Absolute, out var u) || u.Scheme != Uri.UriSchemeHttps || u.AbsolutePath != "/" || u.Query.Length > 0) return null;
        var port = s.IndexOf(':', 8) > 0 ? u.Port : 8443;
        return $"https://{u.Host}:{port}";
    }

    public async Task<string> AnahtarAl(string adres, string kullanici, string sifre, CancellationToken iptal)
    {
        using var istek = new HttpRequestMessage(HttpMethod.Post, adres + "/api/v2/auth/keys")
        {
            // Plesk aynı sunucudaysa anahtar yalnızca 127.0.0.1'den kullanılabilir: sızsa bile dışarıdan işe yaramaz
            Content = YerelMi(new Uri(adres).Host)
                ? JsonContent.Create(new { description = "QR Menü: firma alan adları", ip = "127.0.0.1" })
                : JsonContent.Create(new { description = "QR Menü: firma alan adları" }),
        };
        istek.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{kullanici}:{sifre}")));
        using var yanit = await Gonder(istek, iptal);
        if (yanit.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            throw new PleskHatasi("Plesk kullanıcı adı ya da şifre yanlış (Plesk'e 'admin' olarak girdiğiniz bilgiler gerekir).");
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
        try { return await _http.SendAsync(istek, iptal); }
        catch (HttpRequestException e)
        {
            throw new PleskHatasi($"Plesk'e ulaşılamadı ({istek.RequestUri?.GetLeftPart(UriPartial.Authority)}). Adres ve port doğru mu? Uygulama Plesk ile aynı sunucudaysa https://127.0.0.1:8443 deneyin.", e);
        }
        catch (TaskCanceledException e) when (!iptal.IsCancellationRequested)
        {
            throw new PleskHatasi("Plesk zamanında cevap vermedi.", e);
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
