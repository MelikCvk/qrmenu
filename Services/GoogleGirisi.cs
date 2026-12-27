using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace QrMenu.Services;

/// <summary>
/// "Google ile giriş": yönetici Google Cloud'da OAuth istemcisi açıp Client ID ve gizli anahtarı Yönetim → Google ile giriş'e
/// girince giriş sayfasında düğme çıkar. Yalnız kayıtlı e-postayla eşleşen hesaba girer; yeni hesap açmaz.
/// Akış: /giris/google → Google → /giris/google/donus?code=… → kod sunucudan Google'a gizli anahtarla takas edilir.
/// </summary>
public sealed class GoogleGirisi(Veritabani db, AlanAdlari alanlar, ILogger<GoogleGirisi> log)
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };
    public const string DurumCerezi = "qrm-google";

    public string IstemciId => Oku("google.istemci");
    private string Gizli => Oku("google.gizli");
    public bool Hazir => IstemciId.Length > 0 && Gizli.Length > 0;
    public string DonusAdresi => $"https://{alanlar.AnaAlan}/giris/google/donus";

    public string? Kaydet(string? istemci, string? gizli)
    {
        var i = (istemci ?? "").Trim(); var g = (gizli ?? "").Trim();
        if (i.Length == 0 && g.Length == 0) { Yaz("google.istemci", ""); Yaz("google.gizli", ""); return null; }
        if (!i.EndsWith(".apps.googleusercontent.com", StringComparison.Ordinal) || i.Length > 200) return "Client ID “….apps.googleusercontent.com” ile biter.";
        if (g.Length == 0 && Gizli.Length == 0) return "Gizli anahtarı (Client secret) girin.";
        if (g.Length > 200) return "Gizli anahtar çok uzun.";
        Yaz("google.istemci", i);
        if (g.Length > 0) Yaz("google.gizli", g);
        return null;
    }

    public static string DurumUret() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();

    public string YetkiAdresi(string durum) =>
        "https://accounts.google.com/o/oauth2/v2/auth?response_type=code&scope=openid%20email%20profile&prompt=select_account"
        + $"&client_id={Uri.EscapeDataString(IstemciId)}&redirect_uri={Uri.EscapeDataString(DonusAdresi)}&state={durum}";

    /// <summary>Google'dan dönen kodu takas eder; doğrulanmış e-posta ya da null.</summary>
    public async Task<string?> EpostaAl(string kod, CancellationToken iptal) => (await BilgiAl(kod, iptal))?.Eposta;

    /// <summary>Doğrulanmış e-posta ve Google'daki ad soyad (ad yoksa boş).</summary>
    public async Task<(string Eposta, string Ad)?> BilgiAl(string kod, CancellationToken iptal)
    {
        try
        {
            using var yanit = await Http.PostAsync("https://oauth2.googleapis.com/token", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["code"] = kod, ["client_id"] = IstemciId, ["client_secret"] = Gizli, ["redirect_uri"] = DonusAdresi, ["grant_type"] = "authorization_code"
            }), iptal);
            if (!yanit.IsSuccessStatusCode) { log.LogWarning("Google kod takası başarısız: {Durum}", (int)yanit.StatusCode); return null; }
            var json = await yanit.Content.ReadFromJsonAsync<JsonElement>(iptal);
            if (!json.TryGetProperty("id_token", out var t) || t.GetString() is not { } jwt) return null;
            return KimliktenEposta(jwt, IstemciId) is { } e ? (e, KimliktenAd(jwt)) : null;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException)
        {
            log.LogWarning(e, "Google girişi tamamlanamadı");
            return null;
        }
    }

    /// <summary>
    /// id_token doğrudan Google'ın token adresinden TLS ile, gizli anahtarla alındığı için imza yerine içerik denetlenir
    /// (OpenID Connect 3.1.3.7): yayıncı, alıcı (bizim Client ID), süre ve e-postanın doğrulanmış olması.
    /// </summary>
    /// <summary>id_token'daki ad (yalnız <see cref="KimliktenEposta"/> doğruladıktan sonra kullanılır).</summary>
    public static string KimliktenAd(string jwt)
    {
        try
        {
            var p = jwt.Split('.')[1].Replace('-', '+').Replace('_', '/');
            p += new string('=', (4 - p.Length % 4) % 4);
            var j = JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(p))).RootElement;
            var ad = j.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
            return ad.Trim().Length > 80 ? ad.Trim()[..80] : ad.Trim();
        }
        catch (Exception ex) when (ex is FormatException or JsonException or IndexOutOfRangeException or InvalidOperationException) { return ""; }
    }

    public static string? KimliktenEposta(string jwt, string istemciId, DateTimeOffset? simdi = null)
    {
        var parca = jwt.Split('.');
        if (parca.Length != 3) return null;
        try
        {
            var p = parca[1].Replace('-', '+').Replace('_', '/');
            p += new string('=', (4 - p.Length % 4) % 4);
            var j = JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(p))).RootElement;
            var iss = j.GetProperty("iss").GetString();
            if (iss is not ("https://accounts.google.com" or "accounts.google.com")) return null;
            if (j.GetProperty("aud").GetString() != istemciId) return null;
            if (DateTimeOffset.FromUnixTimeSeconds(j.GetProperty("exp").GetInt64()) < (simdi ?? DateTimeOffset.UtcNow)) return null;
            var dogru = j.TryGetProperty("email_verified", out var v) && (v.ValueKind == JsonValueKind.True || v.ValueKind == JsonValueKind.String && v.GetString() == "true");
            return dogru && j.TryGetProperty("email", out var e) ? e.GetString()?.Trim().ToLowerInvariant() : null;
        }
        catch (Exception ex) when (ex is FormatException or JsonException or KeyNotFoundException or InvalidOperationException) { return null; }
    }

    private string Oku(string ad)
    {
        using var b = db.Ac();
        return Veritabani.Calistir(b, "SELECT Deger FROM SistemAyari WHERE Ad = $a", ("$a", ad)) as string ?? "";
    }

    private void Yaz(string ad, string deger)
    {
        using var b = db.Ac();
        Veritabani.Calistir(b, "INSERT INTO SistemAyari (Ad, Deger) VALUES ($a, $d) ON CONFLICT (Ad) DO UPDATE SET Deger = excluded.Deger", ("$a", ad), ("$d", deger));
    }
}
