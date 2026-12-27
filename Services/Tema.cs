namespace QrMenu.Services;

public sealed record SablonBilgisi(string Kod, string Ad, string Aciklama);
public sealed record RenkBilgisi(string Kod, string Ad, string Ornek);
public sealed record YaziBilgisi(string Kod, string Ad, string Aile);

/// <summary>
/// Misafir menüsünün görünümü: şablon (yerleşim ve zemin) × renk (vurgu rengi).
/// Renkler beyaz ve koyu zeminde okunurluk (WCAG AA) gözetilerek seçildi.
/// </summary>
public static partial class Tema
{
    public const string VarsayilanSablon = "sade";
    public const string VarsayilanRenk = "turuncu";

    /// <summary>
    /// Kodlar veritabanında saklandığı için değişmez (eski kayıtlar bozulmasın); ad, açıklama ve tasarım değişebilir.
    /// </summary>
    public static readonly IReadOnlyList<SablonBilgisi> Sablonlar =
    [
        new("vitrin", "Büyük Fotoğraf", "Sade ve şık: tam ekran kapak, fotoğraflı kategori karoları, beyaz ürün kartları."),
        new("klasik", "Lokanta", "Geleneksel lokanta: kâğıt zemin, çerçeveli başlıklar, noktalı fiyat ve porsiyon çizgileri."),
        new("gece", "Lüks", "Dergi kapağı gibi: altın baş harf, Roma rakamlı bölümler, sağlı sollu büyük fotoğraflar. Fine dining, steakhouse ve bar için."),
        new("kart", "Fast Food", "Canlı sarı zemin, kalın yazılar, konturlu kartlar ve etiket fiyatlar. Burger, döner, pide için."),
        new("galeri", "Izgara", "Modern iki sütunlu ızgara, numaralı karolar, keskin çizgiler. Bölünmüş kapak."),
        new("sade", "Kafe", "Kapaksız, minimal ve en hızlısı: yulaf zemin, sade liste, sağda fiyat. Kafe ve kahveciler için."),
        new("tahta", "Kara Tahta", "Arduvaz tahta, tebeşir el yazısı, el çizimi çerçeveler. Köfteci, kebapçı ve esnaf lokantaları için."),
        new("gazete", "Gazete", "Gazete birinci sayfası: manşet logo, iki sütunlu haber düzeni, büyük ilk harf. Bistro ve burgerciler için."),
        new("pastane", "Pastane", "Pudra pembe, kemer pencereli kapak, el yazısı başlıklar. Pastane, tatlıcı ve butik kafeler için."),
        new("akdeniz", "Akdeniz", "Kartpostal: pul logo, posta damgası, üstü fotoğraflı kartlar ve pul fiyatlar. Balık, meze ve Ege mutfağı için."),
        new("neon", "Neon", "Gece moru zemin, parlayan neon tabela yazısı, ışıklı kartlar. Kokteyl bar, burger ve gece mekânları için."),
        new("kahvalti", "Kahvaltı", "Uygulama gibi: fotoğraf üstünde açılır alt sayfa, kademeli iki sütunlu fotoğraf kartları. Kahvaltı, brunch ve fırın için."),
        new("ocakbasi", "Ocakbaşı", "Kömür karası zemin, köz turuncusu ışık, fotoğraflı kategori kartları. Kebapçı, ocakbaşı ve ızgara için."),
        new("bahce", "Bahçe", "Yaprak biçimli fotoğraflar, altın dal süsleri, krem zemin ve koyu yeşil. Bahçe restoranı, çay bahçesi ve kafe için."),
        new("meyhane", "Meyhane", "Şişe etiketi gibi oval madalyon kapak, oval fotoğraflar, pirinç levha fiyatlar. Meyhane, balık ve meze restoranları için."),
        new("kahveci", "Kahvehane", "Dikey bölünmüş kapak: yan yatık isim ve tam boy fotoğraf, bakır para fiyatlar. Tarihi kahveci ve nargile kafe için."),
        new("sinema", "Sinematik", "Siyah perde, sinema şeridi kapak, tam genişlik fotoğraflı ürünler. Anlatısı güçlü restoranlar için."),
        new("atolye", "Atölye", "Kâğıt beyazı, iri numaralar, keskin ızgara ve grotesk yazı. Üçüncü dalga kahveci ve modern mutfak için."),
        new("bistro", "Bistro", "Krem zemin, siyah beyaz tente çizgileri, zarif Didone başlıklar. Bistro, brasserie ve şarap evi için."),
        new("lounge", "Lounge", "Plak kapağı ve dönen plak, yüzlere ayrılmış numaralı parça listesi. Lounge, nargile ve kokteyl mekânları için."),
        new("sokak", "Sokak", "Beton gri, etiket ve bant detayları, iri blok yazılar. Dürümcü, sokak lezzetleri ve pub için."),
        new("saray", "Saray", "Ferman: bordo üstünde rulo parşömen, madalyon fotoğraf, rumi ayraçlar, sekizgen görseller. Osmanlı mutfağı ve tarihi kebapçı için."),
        new("gunbatimi", "Gün Batımı", "Hikâye ekranı: tam ekran kapak, ilerleme çubukları, yana kayan dikey fotoğraf kartları. Sahil, beach bar ve genç mekânlar için."),
        new("kasap", "Kasap", "Çapraz kesilmiş fotoğraflar, delikli asma fiyat etiketleri, siyah tabela başlıklar. Burgerci, steakhouse ve kasap restoran için."),
        new("cayocagi", "Çay Ocağı", "Adisyon fişi: tırtıklı kâğıt, daktilo yazı, kesik çizgiler ve noktalı fiyat satırları. Çay ocağı, simitçi ve büfe için."),
        new("otel", "Otel", "Oda servisi kartı: çift çizgili çerçeve, arma logo, küçük büyük harf tipografi. Otel, butik otel ve fine dining için."),
        new("trattoria", "Trattoria", "Krem kâğıt, fesleğen yeşili ve domates kırmızısı, fotoğraflı kategoriler. Pizza, makarna ve İtalyan mutfağı için.")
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

    /// <summary>Başlık yazı tipleri ('' = şablonun kendi yazısı). Dosyalar wwwroot/fonts'ta, @font-face site.css'te.</summary>
    public static readonly IReadOnlyList<YaziBilgisi> Yazilar =
    [
        new("playfair", "Playfair", "\"Playfair Display\", Georgia, serif"),
        new("lora", "Lora", "Lora, Georgia, serif"),
        new("cormorant", "Cormorant", "\"Cormorant Garamond\", Georgia, serif"),
        new("dmserif", "DM Serif", "\"DM Serif Display\", Georgia, serif"),
        new("fraunces", "Fraunces", "Fraunces, Georgia, serif"),
        new("cinzel", "Cinzel", "Cinzel, Georgia, serif"),
        new("jost", "Jost", "Jost, system-ui, sans-serif"),
        new("grotesk", "Grotesk", "\"Space Grotesk\", system-ui, sans-serif"),
        new("oswald", "Oswald", "Oswald, \"Arial Narrow\", sans-serif"),
        new("bebas", "Bebas", "\"Bebas Neue\", Impact, sans-serif"),
        new("fredoka", "Fredoka", "Fredoka, system-ui, sans-serif"),
        new("pacifico", "Pacifico", "Pacifico, cursive"),
        new("caveat", "Caveat", "Caveat, cursive")
    ];

    public static bool YaziVar(string? kod) => Yazilar.Any(y => y.Kod == kod);
    public static string Yazi(string? kod) => YaziVar(kod) ? kod! : "";

    /// <summary>Seçilen başlık yazı tipinin önceden yüklenecek dosyaları.</summary>
    public static IReadOnlyList<string> YaziTipiDosyalari(string yazi) => yazi switch
    {
        "playfair" => Dosyalar("playfair-display", "700-normal"),
        "lora" => Dosyalar("lora", "600-normal"),
        "cormorant" => Dosyalar("cormorant-garamond", "600-normal"),
        "dmserif" => Dosyalar("dm-serif-display", "400-normal"),
        "fraunces" => Dosyalar("fraunces", "700-normal"),
        "cinzel" => Dosyalar("cinzel", "600-normal"),
        "jost" => Dosyalar("jost", "500-normal"),
        "grotesk" => Dosyalar("space-grotesk", "700-normal"),
        "oswald" => Dosyalar("oswald", "600-normal"),
        "bebas" => Dosyalar("bebas-neue", "400-normal"),
        "fredoka" => Dosyalar("fredoka", "600-normal"),
        "pacifico" => Dosyalar("pacifico", "400-normal"),
        "caveat" => Dosyalar("caveat", "700-normal"),
        _ => []
    };

    /// <summary>Serbest renk: panelde "Özel" seçilince kullanılır.</summary>
    public const string OzelRenkKodu = "ozel";

    [System.Text.RegularExpressions.GeneratedRegex("^#[0-9a-f]{6}$")]
    private static partial System.Text.RegularExpressions.Regex HexBicimi();

    /// <summary>"#1A7F5A" / "1a7f5a" → "#1a7f5a"; geçersizse null.</summary>
    public static string? OzelRenkTemizle(string? hex)
    {
        var h = (hex ?? "").Trim().ToLowerInvariant();
        if (h.Length == 6) h = "#" + h;
        return HexBicimi().IsMatch(h) ? h : null;
    }

    /// <summary>
    /// Tek renkten menünün beş vurgu değişkenini üretir. Açık zeminde okunsun diye beyaza karşı en az 4.5:1 olana kadar
    /// koyulaştırılır; koyu şablonlarda kullanılan ton koyu zemine karşı 4.5:1 olana kadar açılır.
    /// </summary>
    public static string OzelRenkCss(string hex)
    {
        var c = Rgb(hex);
        (double, double, double) beyaz = (255, 255, 255), siyah = (0, 0, 0), gece = (18, 16, 14);
        var v = c;
        for (var i = 0; i < 20 && Kontrast(v, beyaz) < 4.5; i++) v = Karistir(v, siyah, .08);
        var g = c;
        for (var i = 0; i < 20 && Kontrast(g, gece) < 4.5; i++) g = Karistir(g, beyaz, .1);
        var yumusak = Karistir(c, beyaz, .9);
        var lux = Karistir(g, (232, 220, 200), .4);
        var neon = Karistir(g, beyaz, .1);
        return $".renk-ozel {{ --v: {Hex(v)}; --v-yumusak: {Hex(yumusak)}; --v-gece: {Hex(g)}; --v-lux: {Hex(lux)}; --v-neon: {Hex(neon)}; }}\n";
    }

    private static (double R, double G, double B) Rgb(string hex) =>
        (Convert.ToInt32(hex.Substring(1, 2), 16), Convert.ToInt32(hex.Substring(3, 2), 16), Convert.ToInt32(hex.Substring(5, 2), 16));
    private static string Hex((double R, double G, double B) c) => $"#{(int)Math.Round(c.R):x2}{(int)Math.Round(c.G):x2}{(int)Math.Round(c.B):x2}";
    private static (double, double, double) Karistir((double R, double G, double B) a, (double R, double G, double B) b, double t) =>
        (a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t);
    private static double Parlaklik((double R, double G, double B) c)
    {
        static double K(double x) { x /= 255; return x <= 0.03928 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4); }
        return 0.2126 * K(c.R) + 0.7152 * K(c.G) + 0.0722 * K(c.B);
    }
    public static double Kontrast((double, double, double) a, (double, double, double) b)
    {
        double x = Parlaklik(a), y = Parlaklik(b);
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
    }
    public static double Kontrast(string hexA, string hexB) => Kontrast(Rgb(hexA), Rgb(hexB));

    public static bool SablonVar(string? kod) => Sablonlar.Any(s => s.Kod == kod);
    public static bool RenkVar(string? kod) => kod == OzelRenkKodu || Renkler.Any(r => r.Kod == kod);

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
        "akdeniz" => "#f3f6f9",
        "neon" => "#0d0b16",
        "kahvalti" => "#fff6ec",
        "ocakbasi" => "#14110f",
        "bahce" => "#f4efe1",
        "meyhane" => "#0f1d2b",
        "kahveci" => "#2a1a12",
        "sinema" => "#0a0a0a",
        "atolye" => "#f2f2ef",
        "bistro" => "#f7f2ea",
        "lounge" => "#141015",
        "sokak" => "#d9d6cf",
        "saray" => "#3a0d18",
        "gunbatimi" => "#fff6ef",
        "kasap" => "#e9dcc4",
        "cayocagi" => "#d9cbb8",
        "otel" => "#1b2a41",
        "trattoria" => "#fbf6ec",
        _ => Renkler.FirstOrDefault(r => r.Kod == renk)?.Ornek ?? "#ffffff"
    };

    /// <summary>
    /// Şablonun başlık yazı tipi dosyaları (latin + Türkçe harfler için latin-ext): sayfa başında önceden yüklenir,
    /// açılışta yazı tipi değişip sayfa zıplamasın.
    /// </summary>
    public static IReadOnlyList<string> YaziDosyalari(string sablon) => sablon switch
    {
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
        "ocakbasi" => Dosyalar("oswald", "600-normal"),
        "bahce" => Dosyalar("lora", "600-normal"),
        "meyhane" => Dosyalar("josefin-sans", "600-normal"),
        "kahveci" => Dosyalar("abril-fatface", "400-normal"),
        "sinema" => Dosyalar("bebas-neue", "400-normal"),
        "atolye" => Dosyalar("syne", "700-normal"),
        "bistro" => Dosyalar("bodoni-moda", "700-normal"),
        "lounge" => Dosyalar("tenor-sans", "400-normal"),
        "sokak" => Dosyalar("bungee", "400-normal"),
        "saray" => Dosyalar("cinzel", "600-normal"),
        "gunbatimi" => Dosyalar("pacifico", "400-normal"),
        "kasap" => Dosyalar("zilla-slab", "700-normal"),
        "otel" => Dosyalar("eb-garamond", "500-normal"),
        "trattoria" => Dosyalar("fraunces", "700-normal"),
        _ => []
    };

    private static string[] Dosyalar(string aile, string kesim) =>
        [$"/fonts/{aile}-latin-{kesim}.woff2", $"/fonts/{aile}-latin-ext-{kesim}.woff2"];
}
