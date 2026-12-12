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

    /// <summary>
    /// Kodlar veritabanında saklandığı için değişmez (eski kayıtlar bozulmasın); ad, açıklama ve tasarım değişebilir.
    /// </summary>
    public static readonly IReadOnlyList<SablonBilgisi> Sablonlar =
    [
        new("vitrin", "Büyük Fotoğraf", "Tam ekran kapak, kategori karoları, ürün adı fotoğrafın üstünde. Fotoğrafı bol menüler için."),
        new("klasik", "Lokanta", "Geleneksel lokanta: kâğıt zemin, çerçeveli başlıklar, noktalı fiyat ve porsiyon çizgileri."),
        new("gece", "Lüks", "Koyu zemin, metalik vurgu, ortalanmış ince serif yazı. Restoran, steakhouse ve bar için."),
        new("kart", "Fast Food", "Canlı sarı zemin, kalın yazılar, konturlu kartlar ve etiket fiyatlar. Burger, döner, pide için."),
        new("galeri", "Izgara", "Modern iki sütunlu ızgara, numaralı karolar, keskin çizgiler. Bölünmüş kapak."),
        new("sade", "Kafe", "Kapaksız, minimal ve en hızlısı: yulaf zemin, sade liste, sağda fiyat. Kafe ve kahveciler için."),
        new("tahta", "Kara Tahta", "Arduvaz tahta, tebeşir el yazısı, el çizimi çerçeveler. Köfteci, kebapçı ve esnaf lokantaları için."),
        new("gazete", "Gazete", "Gazete birinci sayfası: manşet logo, iki sütunlu haber düzeni, büyük ilk harf. Bistro ve burgerciler için."),
        new("pastane", "Pastane", "Pudra pembe, kemer pencereli kapak, el yazısı başlıklar. Pastane, tatlıcı ve butik kafeler için."),
        new("akdeniz", "Akdeniz", "Kireç beyazı ve lacivert çini bantları, klasik serif başlıklar. Balık, meze ve Ege mutfağı için."),
        new("neon", "Neon", "Gece moru zemin, parlayan neon tabela yazısı, ışıklı kartlar. Kokteyl bar, burger ve gece mekânları için."),
        new("kahvalti", "Kahvaltı", "Şeftali tonları, güneş motifi, yuvarlak formlar ve sıcak yazı. Kahvaltı ve brunch mekânları için.")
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

    /// <summary>Tam ekran açılış kapağı gösterilen şablonlar (Kafe hızlı açılsın diye kapaksız).</summary>
    public static bool KapakVar(string sablon) => sablon != "sade";

    public static bool SablonVar(string? kod) => Sablonlar.Any(s => s.Kod == kod);
    public static bool RenkVar(string? kod) => Renkler.Any(r => r.Kod == kod);

    /// <summary>Bilinmeyen değer gelirse varsayılana düşer (eski kayıt, elle yazılmış adres).</summary>
    public static string Sablon(string? kod) => SablonVar(kod) ? kod! : VarsayilanSablon;
    public static string Renk(string? kod) => RenkVar(kod) ? kod! : VarsayilanRenk;

    /// <summary>Tarayıcı çubuğu rengi: şablonun zemin rengi (kapaklı koyu şablonlarda koyu).</summary>
    public static string TarayiciRengi(string sablon, string renk) => sablon switch
    {
        "gece" or "vitrin" => "#12100e",
        "klasik" => "#f4ecd8",
        "kart" => "#ffd23f",
        "galeri" => "#efefec",
        "sade" => "#f5f0e8",
        "tahta" => "#232a2b",
        "gazete" => "#f3efe6",
        "pastane" => "#fdf1f3",
        "akdeniz" => "#fbfaf6",
        "neon" => "#0d0b16",
        "kahvalti" => "#fff3e8",
        _ => Renkler.FirstOrDefault(r => r.Kod == renk)?.Ornek ?? "#ffffff"
    };

    /// <summary>
    /// Şablonun başlık yazı tipi dosyaları (latin + Türkçe harfler için latin-ext): sayfa başında önceden yüklenir,
    /// açılışta yazı tipi değişip sayfa zıplamasın.
    /// </summary>
    public static IReadOnlyList<string> YaziDosyalari(string sablon) => sablon switch
    {
        "vitrin" => Dosyalar("dm-serif-display", "400-normal"),
        "klasik" => Dosyalar("alegreya", "700-normal"),
        "gece" => Dosyalar("cormorant-garamond", "600-normal"),
        "kart" => Dosyalar("anton", "400-normal"),
        "galeri" => Dosyalar("space-grotesk", "700-normal"),
        "sade" => Dosyalar("jost", "500-normal"),
        "tahta" => Dosyalar("caveat", "700-normal"),
        "gazete" => Dosyalar("playfair-display", "900-normal"),
        "pastane" => Dosyalar("dancing-script", "700-normal"),
        "akdeniz" => Dosyalar("marcellus", "400-normal"),
        "neon" => Dosyalar("unbounded", "600-normal"),
        "kahvalti" => Dosyalar("fredoka", "600-normal"),
        _ => []
    };

    private static string[] Dosyalar(string aile, string kesim) =>
        [$"/fonts/{aile}-latin-{kesim}.woff2", $"/fonts/{aile}-latin-ext-{kesim}.woff2"];
}
