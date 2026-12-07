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
        new("sade", "Sade", "Beyaz zemin, çizgilerle ayrılmış liste. En az süs, en kolay okuma."),
        new("kart", "Kart", "Renkli üst bant, kartlar ve öne çıkanlar vitrini. Kafeler için."),
        new("gece", "Gece", "Koyu zemin, zarif başlıklar. Restoran, bar ve akşam mekânları için."),
        new("galeri", "Galeri", "İki sütunlu fotoğraf ızgarası. Fotoğrafları güçlü menüler için.")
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

    public static bool SablonVar(string? kod) => Sablonlar.Any(s => s.Kod == kod);
    public static bool RenkVar(string? kod) => Renkler.Any(r => r.Kod == kod);

    /// <summary>Bilinmeyen değer gelirse varsayılana düşer (eski kayıt, elle yazılmış adres).</summary>
    public static string Sablon(string? kod) => SablonVar(kod) ? kod! : VarsayilanSablon;
    public static string Renk(string? kod) => RenkVar(kod) ? kod! : VarsayilanRenk;

    /// <summary>Tarayıcı çubuğu rengi: gece şablonunda koyu, diğerlerinde vurgu rengi ya da beyaz.</summary>
    public static string TarayiciRengi(string sablon, string renk) => sablon switch
    {
        "gece" => "#12100e",
        "kart" => Renkler.First(r => r.Kod == renk).Ornek,
        _ => "#ffffff"
    };
}
