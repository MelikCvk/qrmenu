using System.Text.Json;
using System.Text.Json.Nodes;

namespace QrMenu.Services;

/// <summary>
/// İşletme menü sayfalarının arama motoru bilgileri: başlık, açıklama, kanonik adres, paylaşım görseli ve
/// schema.org Restaurant + Menu yapısal verisi (Google'ın menü ve fiyatları anlayabilmesi için).
/// Az ürünlü (deneme / boş) menüler dizine eklenmez; site haritasına da girmez.
/// </summary>
public static class MenuSeo
{
    /// <summary>Bundan az görünür ürünü olan menü "zayıf sayfa" sayılır: noindex ve site haritası dışı.</summary>
    public const int AzamiZayifUrun = 4;

    public static int UrunSayisi(IReadOnlyList<MenuKategori> k) => k.Sum(x => x.Urunler.Count);
    public static bool Indekslenir(IReadOnlyList<MenuKategori> k) => UrunSayisi(k) > AzamiZayifUrun;

    public static string Baslik(Isletme i) => $"{i.Ad} Menü ve Fiyatları";

    public static string Aciklama(Isletme i, IReadOnlyList<MenuKategori> kategoriler)
    {
        var adlar = kategoriler.Where(k => k.Urunler.Count > 0).Select(k => k.Ad.Trim()).Where(a => a.Length > 0).Take(4).ToList();
        var ornek = kategoriler.SelectMany(k => k.Urunler).Where(u => u.Rozet.Length > 0).Concat(kategoriler.SelectMany(k => k.Urunler))
            .Select(u => u.Ad.Trim()).Distinct().Take(3).ToList();
        var metin = $"{i.Ad} güncel menüsü ve fiyatları";
        if (adlar.Count > 0) metin += ": " + string.Join(", ", adlar);
        metin += ".";
        if (ornek.Count > 0) metin += $" {string.Join(", ", ornek)} ve daha fazlası.";
        metin += $" {UrunSayisi(kategoriler)} ürün, fotoğraflı ve fiyatlı.";
        return metin.Length > 160 ? metin[..157].TrimEnd(' ', ',', '.') + "…" : metin;
    }

    /// <summary>Kanonik adres: yayındaki özel alan adı varsa o, yoksa ana adresteki /slug (dil seçimi hariç sorgular atılır).</summary>
    public static string Kanonik(HttpRequest r, Isletme i, string dil)
    {
        var temel = i.OzelAlan is { } a ? $"https://{a}/" : Gorunum.TamAdres(r, "/" + i.Slug); // OzelAlan yalnız yayındaysa dolu gelir
        return dil is "tr" or "" ? temel : temel + (temel.Contains('?') ? "&" : "?") + "dil=" + Uri.EscapeDataString(dil);
    }

    public static string? Gorsel(HttpRequest r, Isletme i) =>
        (i.Kapak ?? i.KapakAfis ?? i.Logo) is { } g ? Gorunum.TamAdres(r, "/g/" + g) : null;

    /// <summary>schema.org Restaurant + Menu (bölümler ve fiyatlı ürünler). En çok 300 ürün; JSON metni döner.</summary>
    public static string YapisalVeri(HttpRequest r, Isletme i, IReadOnlyList<MenuKategori> kategoriler, string kanonik)
    {
        var iletisim = IletisimBilgisi.Coz(i.Iletisim);
        var kalan = 300;
        var bolumler = new JsonArray();
        foreach (var k in kategoriler.Where(k => k.Urunler.Count > 0))
        {
            if (kalan <= 0) break;
            var urunler = new JsonArray();
            foreach (var u in k.Urunler.Take(kalan))
            {
                var o = new JsonObject { ["@type"] = "MenuItem", ["name"] = u.Ad };
                if (u.Aciklama.Length > 0) o["description"] = u.Aciklama.Length > 300 ? u.Aciklama[..300] : u.Aciklama;
                if (u.Gorsel is not null) o["image"] = Gorunum.TamAdres(r, "/g/" + u.Gorsel);
                if (u.Fiyat > 0) o["offers"] = new JsonObject { ["@type"] = "Offer", ["price"] = (u.Fiyat / 100m).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture), ["priceCurrency"] = "TRY" };
                if (u.Kalori is { } kcal) o["nutrition"] = new JsonObject { ["@type"] = "NutritionInformation", ["calories"] = $"{kcal} kcal" };
                urunler.Add(o);
                kalan--;
            }
            bolumler.Add(new JsonObject { ["@type"] = "MenuSection", ["name"] = k.Ad, ["hasMenuItem"] = urunler });
        }
        var kok = new JsonObject
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "Restaurant",
            ["@id"] = kanonik + "#isletme",
            ["name"] = i.Ad,
            ["url"] = kanonik,
            ["hasMenu"] = new JsonObject { ["@type"] = "Menu", ["name"] = $"{i.Ad} menüsü", ["url"] = kanonik, ["inLanguage"] = "tr", ["hasMenuSection"] = bolumler },
        };
        if (Gorsel(r, i) is { } g) kok["image"] = g;
        if (i.Logo is not null) kok["logo"] = Gorunum.TamAdres(r, "/g/" + i.Logo);
        if (iletisim.Telefon.Length > 0) kok["telephone"] = "+" + iletisim.Telefon;
        if (iletisim.Harita.StartsWith("https://")) kok["hasMap"] = iletisim.Harita;
        var sameAs = new JsonArray();
        if (iletisim.Instagram.Length > 0) sameAs.Add(iletisim.InstagramAdresi);
        if (i.GoogleYorum.StartsWith("https://")) sameAs.Add(i.GoogleYorum);
        if (sameAs.Count > 0) kok["sameAs"] = sameAs;
        if (i.Acilis is { Length: > 0 } ac && i.Kapanis is { Length: > 0 } kp)
            kok["openingHoursSpecification"] = new JsonObject
            {
                ["@type"] = "OpeningHoursSpecification",
                ["dayOfWeek"] = new JsonArray("Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"),
                ["opens"] = ac, ["closes"] = kp,
            };
        if (i.Ingilizce || i.EkDilListesi.Count > 0) kok["hasMenu"]!["inLanguage"] = new JsonArray(new[] { "tr" }.Concat(i.Ingilizce ? ["en"] : []).Concat(i.EkDilListesi).Select(x => (JsonNode)JsonValue.Create(x)!).ToArray());
        // </script> kaçışı: JSON içinde "<" geçmesin
        return kok.ToJsonString(new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.Create(System.Text.Unicode.UnicodeRanges.All) });
    }
}
