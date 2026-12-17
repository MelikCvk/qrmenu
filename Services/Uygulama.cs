using System.Text.Json;
using System.Text.RegularExpressions;

namespace QrMenu.Services;

/// <summary>Ana ekrana eklenebilen bir uygulama (PWA): adı, simgesi, açılış adresi ve kapsadığı sayfalar.</summary>
/// <param name="Kod">panel, yonetim ya da garson.</param>
/// <param name="Gorsel">wwwroot/uygulama altındaki simge ve açılış görsellerinin ön adı.</param>
public sealed record UygulamaBilgisi(string Kod, string Ad, string KisaAd, string Slogan, string Gorsel,
    string Baslangic, string Kapsam, string Kimlik, string Zemin, string ManifestAdresi);

/// <summary>Hangi sayfanın hangi uygulamaya ait olduğu ve uygulama bildirimi (manifest) içeriği.</summary>
public static partial class Uygulama
{
    /// <summary>iOS açılış görselleri: (CSS genişlik, CSS yükseklik, piksel oranı). iPad'ler yatay da üretilir.</summary>
    private static readonly (int G, int Y, int Oran)[] Iphone =
        [(440, 956, 3), (420, 912, 3), (402, 874, 3), (430, 932, 3), (393, 852, 3), (428, 926, 3), (390, 844, 3), (375, 812, 3), (414, 896, 3), (414, 896, 2), (414, 736, 3), (375, 667, 2), (320, 568, 2)];
    private static readonly (int G, int Y, int Oran)[] Ipad =
        [(1032, 1376, 2), (1024, 1366, 2), (834, 1210, 2), (834, 1194, 2), (834, 1112, 2), (820, 1180, 2), (810, 1080, 2), (768, 1024, 2), (744, 1133, 2)];

    /// <summary>Sayfanın ait olduğu uygulama; tanıtım ve menü sayfalarında null. Garson ekranı kendini sayfada belirtir.</summary>
    public static UygulamaBilgisi? Bul(PathString yol, string markaAdi)
    {
        if (yol.StartsWithSegments("/yonetim")) return Yonetim(markaAdi);
        if (yol.StartsWithSegments("/panel") || yol.StartsWithSegments("/giris") || yol.StartsWithSegments("/kayit") || yol.StartsWithSegments("/sifre-yenile") || yol.StartsWithSegments("/sifremi-unuttum")) return Panel(markaAdi);
        return null;
    }

    public static UygulamaBilgisi Panel(string markaAdi) => new("panel", $"{markaAdi} Panel", markaAdi, "Menünüz, cebinizde", "qrmenu",
        "/panel?kaynak=uygulama", "/", "/panel", "#0c0a09", "/api/uygulama/panel.webmanifest");

    public static UygulamaBilgisi Yonetim(string markaAdi) => new("yonetim", $"{markaAdi} Yönetim", "Yönetim", "Platform yönetimi", "qrmenu",
        "/yonetim?kaynak=uygulama", "/yonetim", "/yonetim", "#0c0a09", "/api/uygulama/yonetim.webmanifest");

    /// <param name="ozelAlan">Müşterinin kendi alan adındaysa true: garson ekranı orada /garson adresindedir.</param>
    public static UygulamaBilgisi Garson(string slug, string isletmeAdi, bool ozelAlan)
    {
        var yol = ozelAlan ? "/garson" : "/garson/" + slug;
        return new("garson", $"Garson · {isletmeAdi}", "Garson", "Çağrılar anında elinizde", "garson",
            yol, yol, yol, "#9a3412", "/api/uygulama/garson.webmanifest?i=" + Uri.EscapeDataString(slug));
    }

    /// <summary>Garson anahtarı adresin # kısmına konur; yalnızca güvenli karakterler kabul edilir.</summary>
    [GeneratedRegex("^[A-Za-z0-9_-]{8,128}$")]
    private static partial Regex AnahtarDeseni();

    /// <param name="garsonAnahtari">Ana ekrana eklenen garson ekranı anahtarla açılsın (iPhone'da tarayıcının kayıtları uygulamaya geçmez).</param>
    public static string Manifest(UygulamaBilgisi u, string? garsonAnahtari = null)
    {
        var baslangic = u.Baslangic;
        if (u.Kod == "garson" && garsonAnahtari is not null && AnahtarDeseni().IsMatch(garsonAnahtari)) baslangic += "#" + garsonAnahtari;
        var simge = $"/uygulama/{u.Gorsel}";
        return JsonSerializer.Serialize(new
        {
            id = u.Kimlik,
            name = u.Ad,
            short_name = u.KisaAd,
            description = u.Slogan,
            lang = "tr",
            start_url = baslangic,
            scope = u.Kapsam,
            display = "standalone",
            orientation = "any",
            background_color = u.Zemin,
            theme_color = u.Zemin,
            icons = new object[]
            {
                new { src = simge + "-192.png", sizes = "192x192", type = "image/png", purpose = "any" },
                new { src = simge + "-512.png", sizes = "512x512", type = "image/png", purpose = "any" },
                new { src = simge + "-maskable.png", sizes = "512x512", type = "image/png", purpose = "maskable" },
            },
        }, new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
    }

    /// <summary>iPhone ve iPad açılış görselleri: her cihaz yalnızca kendi boyutundakini indirir.</summary>
    public static IEnumerable<(string Medya, string Adres)> AcilisGorselleri(string gorsel)
    {
        foreach (var (g, y, oran) in Iphone) yield return Satir(gorsel, g, y, oran, "portrait");
        foreach (var (g, y, oran) in Ipad)
        {
            yield return Satir(gorsel, g, y, oran, "portrait");
            yield return Satir(gorsel, g, y, oran, "landscape");
        }
    }

    private static (string, string) Satir(string gorsel, int g, int y, int oran, string yon)
    {
        var (pg, py) = yon == "portrait" ? (g * oran, y * oran) : (y * oran, g * oran);
        return ($"(device-width: {g}px) and (device-height: {y}px) and (-webkit-device-pixel-ratio: {oran}) and (orientation: {yon})",
            $"/uygulama/acilis/{gorsel}-{pg}x{py}.png");
    }
}
