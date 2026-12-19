using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace QrMenu.Services;

/// <summary>
/// İşletmenin menüde görünen iletişim ve sosyal medya bilgileri (Isletme.Iletisim sütununda JSON).
/// Boş alanın düğmesi menüde hiç çıkmaz. Değerler kaydedilirken temizlenir: Instagram yalnızca kullanıcı
/// adı, numaralar yalnızca rakam (90 ile başlar), konum yalnızca harita servislerinin https adresi.
/// </summary>
public sealed partial record IletisimBilgisi(
    [property: JsonPropertyName("ig")] string Instagram = "",
    [property: JsonPropertyName("wa")] string Whatsapp = "",
    [property: JsonPropertyName("tel")] string Telefon = "",
    [property: JsonPropertyName("harita")] string Harita = "",
    [property: JsonPropertyName("wifi")] string WifiAd = "",
    [property: JsonPropertyName("wifiSifre")] string WifiSifre = "",
    [property: JsonPropertyName("rez")] bool Rezervasyon = false)
{
    public const int WifiAdSiniri = 32, WifiSifreSiniri = 63, HaritaSiniri = 500;

    public static readonly IletisimBilgisi Bos = new();

    /// <summary>Menüde gösterilecek bir şey var mı.</summary>
    [JsonIgnore] public bool Dolu => Instagram.Length + Whatsapp.Length + Telefon.Length + Harita.Length + WifiAd.Length > 0;

    /// <summary>Rezervasyon düğmesi ancak arayacak ya da yazacak bir numara varsa çıkar.</summary>
    [JsonIgnore] public bool RezervasyonVar => Rezervasyon && (Whatsapp.Length > 0 || Telefon.Length > 0);

    [JsonIgnore] public string InstagramAdresi => $"https://www.instagram.com/{Instagram}/";
    [JsonIgnore] public string WhatsappAdresi => $"https://wa.me/{Whatsapp}";
    [JsonIgnore] public string TelefonAdresi => $"tel:+{Telefon}";

    /// <summary>
    /// Telefon kamerasının "Ağa katıl" dediği standart Wi-Fi QR metni (iOS 11+, Android 10+):
    /// WIFI:T:WPA;S:ağ;P:şifre;; — özel karakterler (\ ; , : ") ters bölüyle kaçırılır.
    /// </summary>
    [JsonIgnore] public string WifiQrMetni =>
        WifiSifre.Length > 0
            ? $"WIFI:T:WPA;S:{WifiKacir(WifiAd)};P:{WifiKacir(WifiSifre)};;"
            : $"WIFI:T:nopass;S:{WifiKacir(WifiAd)};;";

    private static string WifiKacir(string s) =>
        string.Concat(s.Select(c => c is '\\' or ';' or ',' or ':' or '"' ? "\\" + c : c.ToString()));

    /// <summary>Rezervasyon: WhatsApp varsa hazır mesajla sohbet, yoksa telefon araması.</summary>
    public string RezervasyonAdresi(string mesaj) =>
        Whatsapp.Length > 0 ? $"{WhatsappAdresi}?text={Uri.EscapeDataString(mesaj)}" : TelefonAdresi;

    /// <summary>905321234567 → 0532 123 45 67 (yurt dışı numarası olduğu gibi + ile).</summary>
    public static string NumaraGoster(string numara) =>
        numara.Length == 12 && numara.StartsWith("90")
            ? $"0{numara[2..5]} {numara[5..8]} {numara[8..10]} {numara[10..12]}"
            : "+" + numara;

    private static readonly JsonSerializerOptions Ayar = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault };

    public static IletisimBilgisi Coz(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return Bos;
        try { return JsonSerializer.Deserialize<IletisimBilgisi>(json, Ayar) ?? Bos; }
        catch (JsonException) { return Bos; }
    }

    public string Yaz() => Dolu || Rezervasyon ? JsonSerializer.Serialize(this, Ayar) : "";

    /// <summary>Formdan gelen ham değerleri temizler; ilk hatada (alan adı, mesaj) döner.</summary>
    public static (IletisimBilgisi? Bilgi, string? Hata) Temizle(string? instagram, string? whatsapp, string? telefon, string? harita,
        string? wifiAd, string? wifiSifre, bool rezervasyon)
    {
        var ig = InstagramAdi(instagram);
        if (ig is null) return (null, "Instagram kullanıcı adı geçersiz. Ör. @ornekkafe ya da instagram.com/ornekkafe");
        var wa = Numara(whatsapp);
        if (wa is null) return (null, "WhatsApp numarası geçersiz. Ör. 0532 123 45 67");
        var tel = Numara(telefon);
        if (tel is null) return (null, "Telefon numarası geçersiz. Ör. 0212 123 45 67 ya da 0532 123 45 67");
        var konum = HaritaAdresi(harita);
        if (konum is null) return (null, "Konum bağlantısı Google Haritalar, Apple Haritalar ya da Yandex Haritalar bağlantısı olmalı.");
        wifiAd = (wifiAd ?? "").Trim();
        wifiSifre = (wifiSifre ?? "").Trim();
        if (wifiAd.Length > WifiAdSiniri) return (null, $"Wi-Fi ağ adı en fazla {WifiAdSiniri} karakter olabilir.");
        if (wifiSifre.Length > WifiSifreSiniri) return (null, $"Wi-Fi şifresi en fazla {WifiSifreSiniri} karakter olabilir.");
        if (wifiSifre.Length > 0 && wifiAd.Length == 0) return (null, "Wi-Fi şifresiyle birlikte ağ adını da yazın.");
        if (rezervasyon && wa.Length == 0 && tel.Length == 0) return (null, "Rezervasyon düğmesi için WhatsApp ya da telefon numarası yazın.");
        return (new IletisimBilgisi(ig, wa, tel, konum, wifiAd, wifiSifre, rezervasyon), null);
    }

    /// <summary>"@ornek.kafe", "ornek.kafe", "https://instagram.com/ornek.kafe?igsh=…" → "ornek.kafe". Boş → "". Geçersiz → null.</summary>
    internal static string? InstagramAdi(string? deger)
    {
        var s = (deger ?? "").Trim();
        if (s.Length == 0) return "";
        var m = InstagramAdresDeseni().Match(s);
        if (m.Success) s = m.Groups[1].Value;
        s = s.TrimStart('@').TrimEnd('/');
        return KullaniciAdiDeseni().IsMatch(s) && !s.StartsWith('.') && !s.EndsWith('.') && !s.Contains("..") ? s.ToLowerInvariant() : null;
    }

    /// <summary>Türk numarası: 0532 123 45 67, +90 532…, 532… → 905321234567. Başka ülke + ile yazılır. Boş → "". Geçersiz → null.</summary>
    internal static string? Numara(string? deger)
    {
        var s = (deger ?? "").Trim();
        if (s.Length == 0) return "";
        if (s.Any(c => !(char.IsAsciiDigit(c) || c is ' ' or '-' or '(' or ')' or '+' or '.'))) return null;
        var arti = s.StartsWith('+') || s.StartsWith("00");
        var r = new string(s.Where(char.IsAsciiDigit).ToArray());
        if (s.StartsWith("00")) r = r[2..];
        if (arti) return r.Length is >= 8 and <= 15 && r[0] != '0' ? r : null;
        if (r.StartsWith("90") && r.Length == 12) return r;
        if (r.StartsWith('0') && r.Length == 11) return "90" + r[1..];
        if (r.Length == 10 && r[0] != '0') return "90" + r;
        return null;
    }

    /// <summary>Yalnızca bilinen harita servislerinin https bağlantıları (menüde başka siteye yönlendirme olmasın).</summary>
    internal static string? HaritaAdresi(string? deger)
    {
        var s = (deger ?? "").Trim();
        if (s.Length == 0) return "";
        if (s.Length > HaritaSiniri) return null;
        if (!s.Contains("://")) s = "https://" + s;
        if (!Uri.TryCreate(s, UriKind.Absolute, out var u) || u.Scheme != Uri.UriSchemeHttps || u.UserInfo.Length > 0 || !u.IsDefaultPort) return null;
        var h = u.IdnHost.ToLowerInvariant();
        var yol = u.AbsolutePath.ToLowerInvariant();
        var gecerli = h is "maps.app.goo.gl" or "maps.google.com" or "maps.apple.com" or "g.co"
            || (h == "goo.gl" && yol.StartsWith("/maps"))
            || (h is "www.google.com" or "google.com" or "www.google.com.tr" or "google.com.tr" && yol.StartsWith("/maps"))
            || (h is "yandex.com.tr" or "www.yandex.com.tr" or "yandex.com" or "yandex.ru" && yol.StartsWith("/maps"))
            || (h == "g.page");
        return gecerli ? u.AbsoluteUri : null;
    }

    [GeneratedRegex(@"^(?:https?://)?(?:www\.|m\.)?instagram\.com/([^/?#]+)", RegexOptions.IgnoreCase)]
    private static partial Regex InstagramAdresDeseni();

    [GeneratedRegex(@"^[A-Za-z0-9._]{1,30}$")]
    private static partial Regex KullaniciAdiDeseni();
}
