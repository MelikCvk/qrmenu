namespace QrMenu.Services;

public sealed record SablonBilgisi(string Kod, string Ad, string Aciklama);
public sealed record RenkBilgisi(string Kod, string Ad, string Ornek);

/// <summary>
/// Misafir menüsünün görünümü: şablon (yerleşim ve zemin) × renk (vurgu rengi).
/// Renkler beyaz ve koyu zeminde okunurluk (WCAG AA) gözetilerek seçildi.
/// </summary>
public static class Tema
{
    public const string VarsayilanSablon = "sade";
    public const string VarsayilanRenk = "turuncu";

    public static readonly IReadOnlyList<SablonBilgisi> Sablonlar =
    [
        new("vitrin", "Vitrin", "Tam ekran kapak, fotoğraflı kategori karoları. En gösterişlisi."),
        new("klasik", "Klasik", "Menü kâğıdı havası: krem zemin, noktalı fiyat çizgisi, zarif yazı."),
        new("gece", "Gece", "Koyu zemin, kapak fotoğrafı, zarif başlıklar. Restoran ve bar için."),
        new("kart", "Kart", "Kapak, renkli kartlar ve öne çıkanlar şeridi. Kafeler için."),
        new("galeri", "Galeri", "Kapak ve iki sütunlu fotoğraf ızgarası. Fotoğrafı bol menüler için."),
        new("sade", "Sade", "Kapaksız, beyaz zemin, çizgili liste. En hızlı ve en sade.")
    ];

    public static readonly IReadOnlyList<RenkBilgisi> Renkler =
    [
        new("turuncu", "Turuncu", "#c2410c"),
        new("zeytin", "Zeytin", "#4d6b2f"),
        new("lacivert", "Lacivert", "#1e3a8a"),
        new("bordo", "Bordo", "#9f1239"),
        new("kahve", "Kahve", "#7c4a24"),
        new("mono", "Siyah", "#1c1917")
    ];

    /// <summary>Tam ekran açılış kapağı gösterilen şablonlar (Sade hızlı açılsın diye kapaksız).</summary>
    public static bool KapakVar(string sablon) => sablon != "sade";

    public static bool SablonVar(string? kod) => Sablonlar.Any(s => s.Kod == kod);
    public static bool RenkVar(string? kod) => Renkler.Any(r => r.Kod == kod);

    /// <summary>Bilinmeyen değer gelirse varsayılana düşer (eski kayıt, elle yazılmış adres).</summary>
    public static string Sablon(string? kod) => SablonVar(kod) ? kod! : VarsayilanSablon;
    public static string Renk(string? kod) => RenkVar(kod) ? kod! : VarsayilanRenk;

    /// <summary>Tarayıcı çubuğu rengi: gece şablonunda koyu, diğerlerinde vurgu rengi ya da beyaz.</summary>
    public static string TarayiciRengi(string sablon, string renk) => sablon switch
    {
        "gece" or "vitrin" => "#12100e",
        "klasik" => "#f6f0e4",
        "kart" => Renkler.First(r => r.Kod == renk).Ornek,
        _ => "#ffffff"
    };
}
