using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Security;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection;

namespace QrMenu.Services;

/// <summary>
/// Plesk bağlantısı. İki tür hesap:
///  - "rest": Plesk yöneticisi (admin). Şifre saklanmaz; bir kez API anahtarı alınır.
///  - "xml": bayi (reseller) ya da müşteri hesabı. Plesk'in XML API'si anahtar vermediği için şifre gerekir;
///    diskte şifreli durur (koda, gite ya da kayda yazılmaz). SSL bu hesapla otomatik alınamaz.
/// </summary>
/// <param name="Adres">Plesk paneli, ör. https://127.0.0.1:8443</param>
/// <param name="Site">Uygulamanın Plesk'teki sitesi; takma adlar buna eklenir (ör. qrmenu.cevikpos.com).</param>
/// <param name="AltAlanKoku">Firmalara verilen alt alan adlarının kökü (ör. cevikpos.com → deniz-kafe.cevikpos.com). Boşsa kapalı.</param>
/// <param name="Eposta">Let's Encrypt bildirim adresi (isteğe bağlı).</param>
/// <param name="SiteId">XML API: sitenin Plesk kimliği. <paramref name="KokId"/>: alt alan kökünün (DNS kaydı için).</param>
public sealed record PleskBilgi(string Adres, string Anahtar, string Site, string AltAlanKoku, string Eposta,
    string Tur = "rest", string Kullanici = "", string Sifre = "", string SiteId = "", string KokId = "")
{
    public bool Xml => Tur == "xml";
    public override string ToString() => $"PleskBilgi {{ Adres = {Adres}, Tur = {Tur}, Site = {Site} }}"; // anahtar/şifre kayda düşmesin
}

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
    /// <summary>Hesabı dener: yöneticiyse REST anahtarı alır, değilse XML API ile siteyi bulur. Doldurulmuş bağlantıyı döndürür.</summary>
    Task<PleskBilgi> Baglan(string adres, string kullanici, string sifre, PleskBilgi taslak, CancellationToken iptal);
    /// <summary>Firma adresini uygulamanın sitesine takma ad olarak ekler.</summary>
    Task<PleskKomutSonucu> TakmaAdEkle(string alan, CancellationToken iptal);
    Task<PleskKomutSonucu> TakmaAdSil(string alan, CancellationToken iptal);
    /// <summary>Alt alan kökünün DNS'ine "etiket CNAME site" kaydı ekler (mevcut kayda dokunmaz).</summary>
    Task<PleskKomutSonucu> DnsEkle(string etiket, CancellationToken iptal);
    /// <summary>Let's Encrypt sertifikası alır. Hesap buna izin vermiyorsa null.</summary>
    Task<PleskKomutSonucu?> SslAl(IReadOnlyList<string> adlar, CancellationToken iptal);
}

/// <summary>Plesk REST API (/api/v2, yönetici) ve XML API (/enterprise/control/agent.php, bayi/müşteri).</summary>
public sealed class PleskIstemcisi : IPlesk
{
    private readonly PleskAyari _ayar;
    private readonly HttpClient _http;

    public PleskIstemcisi(PleskAyari ayar, HttpMessageHandler? isleyici = null)
    {
        _ayar = ayar;
        _http = new HttpClient(isleyici ?? Isleyici(ayar)) { Timeout = TimeSpan.FromMinutes(4) }; // SSL alma bir iki dakika sürebilir
    }

    /// <summary>Plesk kendi sunucusunda çoğu zaman kendinden imzalı sertifikayla açılır.
    /// IP ile açılan panelin sertifikası hiçbir zaman IP'ye uymaz: bu istemci yalnızca bizim kurduğumuz Plesk adreslerine
    /// bağlandığından IP ile açılan her adreste (sunucunun kendisi ya da yöneticinin yazdığı IP) sertifika hatası yok sayılır.
    /// Alan adıyla girilen panelde sertifika geçerli olmak zorunda.</summary>
    private static SocketsHttpHandler Isleyici(PleskAyari ayar) => new()
    {
        ConnectTimeout = TimeSpan.FromSeconds(10), // ulaşılamayan adreste dakikalarca bekletmesin
        SslOptions = new SslClientAuthenticationOptions
        {
            RemoteCertificateValidationCallback = (gonderen, _, _, hatalar) =>
                hatalar == SslPolicyErrors.None || (gonderen is SslStream s && SertifikaHatasiYokSayilir(s.TargetHostName, ayar)),
        },
    };

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, byte> GirilenIpler = new();

    public static bool SertifikaHatasiYokSayilir(string? host, PleskAyari? ayar)
    {
        var h = (host ?? "").Trim('[', ']');
        if (h.Length == 0) return true; // IP ile bağlanınca bazı sistemler ad göndermez; ad ile girilen adreste hep dolu
        if (BuSunucuMu(h) || GirilenIpler.ContainsKey(h)) return true;
        if (!IPAddress.TryParse(h, out _)) return false;
        return ayar?.Oku() is { } b && Uri.TryCreate(b.Adres, UriKind.Absolute, out var u) && u.Host.Trim('[', ']') == h;
    }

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
        if (ipMi) GirilenIpler.TryAdd(host, 0);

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

    public async Task<PleskBilgi> Baglan(string adres, string kullanici, string sifre, PleskBilgi taslak, CancellationToken iptal)
    {
        // 1) Yönetici mi? REST anahtarı almayı dene
        try
        {
            var anahtar = await AnahtarAl(adres, kullanici, sifre, iptal);
            await Dene(adres, anahtar, iptal);
            return taslak with { Adres = adres, Anahtar = anahtar, Tur = "rest", Kullanici = "", Sifre = "" };
        }
        catch (PleskHatasi e) when (!e.Ulasilamadi || e.Message.Contains("Plesk API yok"))
        {
            // bayi/müşteri hesabında REST kapalı: XML API'yi dene
        }

        // 2) Bayi / müşteri: XML API ile siteyi bul
        var bilgi = taslak with { Adres = adres, Anahtar = "", Tur = "xml", Kullanici = kullanici, Sifre = sifre };
        var site = await Xml(bilgi, new XElement("site", new XElement("get",
            new XElement("filter", new XElement("name", taslak.Site)), new XElement("dataset", new XElement("gen_info")))), iptal);
        if (!site.Basarili)
            throw new PleskHatasi($"Plesk'te \"{taslak.Site}\" sitesi bu hesapta bulunamadı ({site.Cikti}). Site adını kontrol edin.");
        var kokId = "";
        if (taslak.AltAlanKoku.Length > 0)
        {
            var kok = await Xml(bilgi, new XElement("site", new XElement("get",
                new XElement("filter", new XElement("name", taslak.AltAlanKoku)), new XElement("dataset", new XElement("gen_info")))), iptal);
            if (kok.Basarili) kokId = kok.Id;
        }
        return bilgi with { SiteId = site.Id, KokId = kokId };
    }

    public async Task<PleskKomutSonucu> TakmaAdEkle(string alan, CancellationToken iptal)
    {
        var b = Bilgi();
        if (!b.Xml) return await Komut("domalias", ["--create", alan, "-domain", b.Site], iptal);
        var r = await Xml(b, new XElement("site-alias", new XElement("create",
            new XElement("site-id", b.SiteId), new XElement("name", alan))), iptal);
        return r.Basarili ? new(true, "") : new(false, r.Kod == "1007" ? "already exists: " + r.Cikti : r.Cikti);
    }

    public async Task<PleskKomutSonucu> TakmaAdSil(string alan, CancellationToken iptal)
    {
        var b = Bilgi();
        if (!b.Xml) return await Komut("domalias", ["--delete", alan], iptal);
        var r = await Xml(b, new XElement("site-alias", new XElement("delete",
            new XElement("filter", new XElement("name", alan)))), iptal);
        return r.Basarili ? new(true, "") : new(false, r.Kod == "1013" ? "does not exist: " + r.Cikti : r.Cikti);
    }

    public async Task<PleskKomutSonucu> DnsEkle(string etiket, CancellationToken iptal)
    {
        var b = Bilgi();
        if (!b.Xml) return await Komut("dns", ["--add", b.AltAlanKoku, "-cname", etiket, "-canonical", b.Site], iptal);
        if (b.KokId.Length == 0) return new(false, $"{b.AltAlanKoku} bu Plesk hesabında yok; DNS kaydı elle açılmalı.");
        var r = await Xml(b, new XElement("dns", new XElement("add_rec",
            new XElement("site-id", b.KokId), new XElement("type", "CNAME"), new XElement("host", etiket), new XElement("value", b.Site + "."))), iptal);
        return r.Basarili ? new(true, "") : new(false, r.Kod == "1007" ? "already exists: " + r.Cikti : r.Cikti);
    }

    public async Task<PleskKomutSonucu?> SslAl(IReadOnlyList<string> adlar, CancellationToken iptal)
    {
        var b = Bilgi();
        if (b.Xml) return null; // XML API'de Let's Encrypt yok: Plesk'teki "SSL It!" yapar
        var param = new List<string> { "--exec", "letsencrypt", "cli.php" };
        foreach (var a in adlar) param.AddRange(["-d", a]);
        if (b.Eposta.Length > 0) param.AddRange(["-m", b.Eposta]);
        return await Komut("extension", param, iptal);
    }

    private PleskBilgi Bilgi() => _ayar.Oku() ?? throw new PleskHatasi("Plesk bağlı değil (Yönetim → Sunucu).");

    private sealed record XmlSonuc(bool Basarili, string Cikti, string Kod, string Id);

    /// <summary>XML API isteği: bayi ve müşteri hesapları kendi kullanıcı adı / şifresiyle çalışır.</summary>
    private async Task<XmlSonuc> Xml(PleskBilgi b, XElement islem, CancellationToken iptal)
    {
        using var istek = new HttpRequestMessage(HttpMethod.Post, b.Adres + "/enterprise/control/agent.php")
        {
            Content = new StringContent(new XElement("packet", islem).ToString(SaveOptions.DisableFormatting), Encoding.UTF8, "text/xml"),
        };
        istek.Headers.TryAddWithoutValidation("HTTP_AUTH_LOGIN", b.Kullanici);
        istek.Headers.TryAddWithoutValidation("HTTP_AUTH_PASSWD", b.Sifre);
        using var yanit = await Gonder(istek, iptal);
        var metin = await yanit.Content.ReadAsStringAsync(iptal);
        XDocument belge;
        try { belge = XDocument.Parse(metin); }
        catch (System.Xml.XmlException)
        {
            throw new PleskHatasi($"Plesk'e ulaşılamadı: {b.Adres} (bu adreste Plesk XML API yok, HTTP {(int)yanit.StatusCode}).", null, ulasilamadi: true);
        }
        var sistem = belge.Root?.Element("system");
        if (sistem is not null && (string?)sistem.Element("status") == "error")
        {
            var kod = (string?)sistem.Element("errcode") ?? "";
            var yazi = (string?)sistem.Element("errtext") ?? "";
            throw new PleskHatasi(kod == "1001"
                ? $"Plesk girişi kabul edilmedi ({b.Adres}): kullanıcı adı ya da şifre yanlış."
                : $"Plesk hatası ({kod}): {yazi}");
        }
        var sonuc = belge.Descendants("result").FirstOrDefault();
        if (sonuc is null) return new(false, "Plesk boş cevap verdi.", "", "");
        var tamam = (string?)sonuc.Element("status") == "ok";
        return new(tamam, ((string?)sonuc.Element("errtext") ?? "").Trim(), (string?)sonuc.Element("errcode") ?? "", (string?)sonuc.Element("id") ?? "");
    }

    internal async Task<string> AnahtarAl(string adres, string kullanici, string sifre, CancellationToken iptal)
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
        if (yanit.StatusCode == HttpStatusCode.NotFound) // bu kapıda Plesk API yok: XML API ya da sıradaki adres denensin
            throw new PleskHatasi($"Plesk'e ulaşılamadı: {adres} (bu adreste Plesk API yok).", null, ulasilamadi: true);
        if (!yanit.IsSuccessStatusCode)
            throw new PleskHatasi($"Plesk yönetici girişi olmadı ({adres}) {await Ayrinti(yanit, iptal)}");
        var govde = await yanit.Content.ReadFromJsonAsync<JsonElement>(iptal);
        return govde.TryGetProperty("key", out var k) && k.GetString() is { Length: > 0 } anahtar
            ? anahtar
            : throw new PleskHatasi("Plesk anahtar döndürmedi.");
    }

    internal async Task<string> Dene(string adres, string anahtar, CancellationToken iptal)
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
        var b = Bilgi();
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

    /// <summary>Plesk'in kendi hata mesajı (varsa), kullanıcıya gösterilmek üzere.</summary>
    private static async Task<string> Ayrinti(HttpResponseMessage yanit, CancellationToken iptal)
    {
        var metin = await yanit.Content.ReadAsStringAsync(iptal);
        try { if (JsonDocument.Parse(metin).RootElement.TryGetProperty("message", out var m) && m.GetString() is { Length: > 0 } x) return $"Plesk'in mesajı: \"{(x.Length > 200 ? x[..200] : x)}\" (HTTP {(int)yanit.StatusCode})"; }
        catch (JsonException) { }
        var duz = System.Text.RegularExpressions.Regex.Replace(metin, "<[^>]+>", " ");
        duz = System.Text.RegularExpressions.Regex.Replace(duz, @"\s+", " ").Trim();
        return duz.Length > 0 ? $"(HTTP {(int)yanit.StatusCode}: {(duz.Length > 160 ? duz[..160] + "…" : duz)})" : $"(HTTP {(int)yanit.StatusCode})";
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
