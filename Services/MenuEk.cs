using System.Globalization;

namespace QrMenu.Services;

public sealed record AlerjenBilgisi(string Kod, string Simge, string Tr, string En, bool Diyet = false);
public sealed record Secenek(string Ad, long Fiyat);
public sealed record Kampanya(long Id, string Baslik, string Aciklama, string? Gorsel, bool Aktif, string BaslikEn = "", string AciklamaEn = "");

/// <summary>
/// Alerjenler (Türk Gıda Kodeksi / AB'deki 14 alerjen) ve beslenme etiketleri.
/// Üründe virgülle ayrılmış kodlar olarak saklanır: "gluten,sut,vejetaryen".
/// </summary>
public static class Alerjen
{
    public static readonly IReadOnlyList<AlerjenBilgisi> Liste =
    [
        new("gluten", "🌾", "Gluten", "Gluten"),
        new("sut", "🥛", "Süt", "Milk"),
        new("yumurta", "🥚", "Yumurta", "Egg"),
        new("kuruyemis", "🌰", "Sert kabuklu yemiş", "Tree nuts"),
        new("yerfistigi", "🥜", "Yer fıstığı", "Peanuts"),
        new("susam", "⚪", "Susam", "Sesame"),
        new("soya", "🫘", "Soya", "Soy"),
        new("balik", "🐟", "Balık", "Fish"),
        new("kabuklu", "🦐", "Kabuklu deniz ürünü", "Crustaceans"),
        new("yumusakca", "🦪", "Yumuşakça", "Molluscs"),
        new("kereviz", "🥬", "Kereviz", "Celery"),
        new("hardal", "🟡", "Hardal", "Mustard"),
        new("sulfit", "🍷", "Sülfit", "Sulphites"),
        new("acibakla", "🫛", "Acı bakla", "Lupin"),
        new("vejetaryen", "🌱", "Vejetaryen", "Vegetarian", true),
        new("vegan", "🌿", "Vegan", "Vegan", true),
        new("aci", "🌶️", "Acılı", "Spicy", true),
    ];

    /// <summary>Bilinmeyen kodları atar, sırayı listeye göre düzeltir, tekrarları kaldırır.</summary>
    public static string Temizle(IEnumerable<string?>? kodlar)
    {
        var kume = (kodlar ?? []).Where(k => k is not null).Select(k => k!.Trim()).ToHashSet();
        return string.Join(",", Liste.Where(a => kume.Contains(a.Kod)).Select(a => a.Kod));
    }

    public static IReadOnlyList<AlerjenBilgisi> Coz(string? kayit)
    {
        if (string.IsNullOrEmpty(kayit)) return [];
        var kume = kayit.Split(',').ToHashSet();
        return Liste.Where(a => kume.Contains(a.Kod)).ToList();
    }
}

/// <summary>
/// Porsiyon / boy seçenekleri ("Küçük 120 ₺, Büyük 150 ₺"). Satır başına bir seçenek, "Ad\tKuruş" olarak saklanır.
/// </summary>
public static class Secenekler
{
    public const int Azami = 6;

    public static IReadOnlyList<Secenek> Coz(string? kayit)
    {
        if (string.IsNullOrEmpty(kayit)) return [];
        var sonuc = new List<Secenek>();
        foreach (var satir in kayit.Split('\n'))
        {
            var p = satir.Split('\t');
            if (p.Length == 2 && long.TryParse(p[1], NumberStyles.None, CultureInfo.InvariantCulture, out var f)) sonuc.Add(new(p[0], f));
        }
        return sonuc;
    }

    public static string Yaz(IEnumerable<Secenek> s) =>
        string.Join("\n", s.Select(x => $"{x.Ad}\t{x.Fiyat.ToString(CultureInfo.InvariantCulture)}"));
}

/// <summary>Misafir menüsünün sabit metinleri (Türkçe / İngilizce).</summary>
public static class Ceviri
{
    public static bool Gecerli(string? dil) => dil is "tr" or "en" || MenuDili.Bul(dil) is not null;

    private static readonly Dictionary<string, string> En = new()
    {
        ["Hoş geldiniz"] = "Welcome",
        ["Menüyü görüntüle"] = "View menu",
        ["Menüye in"] = "Go to menu",
        ["Menüde ara"] = "Search the menu",
        ["Ne yemek istersiniz?"] = "What would you like?",
        ["Kategoriler"] = "Categories",
        ["Öne çıkanlar"] = "Highlights",
        ["Kampanyalar"] = "Offers",
        ["ürün"] = "items",
        ["Açık"] = "Open",
        ["Kapalı"] = "Closed",
        ["Masa"] = "Table",
        ["Masanız"] = "Table",
        ["Aramanıza uyan ürün yok."] = "No items match your search.",
        ["Menü henüz hazırlanıyor."] = "The menu is being prepared.",
        ["Fiyatlara KDV dahildir."] = "Prices include VAT.",
        ["Garson çağır"] = "Call waiter",
        ["Hesap iste"] = "Request bill",
        ["Demo: çağrıyı garson ekranında görün →"] = "Demo: see the call on the waiter screen →",
        ["İşletme şu an kapalı; çağrı yapılamıyor."] = "We are closed right now; calls are unavailable.",
        ["Kapat"] = "Close",
        ["Alerjen ve içerik"] = "Allergens & diet",
        ["Seçenekler"] = "Options",
        ["Önceki"] = "Previous",
        ["Sonraki"] = "Next",
        ["Yeni"] = "New",
        ["Popüler"] = "Popular",
        ["Şefin önerisi"] = "Chef's pick",
        ["Acılı"] = "Spicy",
        ["Vegan"] = "Vegan",
        ["Vejetaryen"] = "Vegetarian",
        ["Mevsimlik"] = "Seasonal",
        ["Tükendi"] = "Sold out",
        ["Karşılama"] = "Welcome",
        ["Dil"] = "Language",
        // Sık kullanılan porsiyon / boy seçenekleri
        ["Yarım"] = "Half", ["Tam"] = "Full", ["Duble"] = "Double", ["Tek"] = "Single", ["Porsiyon"] = "Portion",
        ["Küçük"] = "Small", ["Orta"] = "Medium", ["Büyük"] = "Large", ["Bardak"] = "Glass", ["Şişe"] = "Bottle", ["Kutu"] = "Can",
        ["Sade"] = "Plain", ["Limonlu"] = "With lemon", ["Acısız"] = "Mild", ["Naneli"] = "With mint", ["Ekşi"] = "Sour", ["Yayık"] = "Churned",
    };

    /// <summary>Seçenek adı (ör. "1,5 Porsiyon" → "1.5 Portions"); bilinmeyen ad olduğu gibi kalır.</summary>
    public static string Secenek(string dil, string ad)
    {
        if (dil == "tr") return ad;
        if (dil != "en")
        {
            // "2 Porsiyon" → "2 Portion" / "2 Порция"; bilinen boy adları sözlükten
            var p = System.Text.RegularExpressions.Regex.Match(ad.Trim(), @"^(\d+(?:[.,]\d+)?)\s*Porsiyon$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            return p.Success ? $"{p.Groups[1].Value} {M(dil, "Porsiyon")}" : M(dil, ad.Trim());
        }
        var m = System.Text.RegularExpressions.Regex.Match(ad.Trim(), @"^(\d+(?:[.,]\d+)?)\s*Porsiyon$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (m.Success) { var n = m.Groups[1].Value.Replace(',', '.'); return n + (n == "1" ? " Portion" : " Portions"); }
        return M(dil, ad.Trim());
    }

    /// <summary>Çevirisi olmayan metin olduğu gibi döner (ör. işletmenin yazdığı özel rozet).</summary>
    public static string M(string dil, string metin) => dil switch
    {
        "tr" => metin,
        "en" => En.TryGetValue(metin, out var c) || MenuSozlugu.EnEk.TryGetValue(metin, out c) ? c : metin,
        _ => MenuSozlugu.Diller.TryGetValue(dil, out var s) && s.TryGetValue(metin, out var d) ? d : metin,
    };

    /// <summary>İşletmenin girdiği İngilizce metin boşsa Türkçesi gösterilir.</summary>
    public static string Sec(string dil, string tr, string? en) => dil == "en" && !string.IsNullOrWhiteSpace(en) ? en : tr;
}
