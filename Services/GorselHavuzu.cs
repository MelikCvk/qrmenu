using System.Globalization;
using System.Text.Json;

namespace QrMenu.Services;

/// <summary>Havuzdaki bir fotoğraf: wwwroot/img/havuz/{Kod}.webp.</summary>
public sealed record HavuzGorseli(string Kod, string Ad, string Etiket, string Yazar, string Lisans, string Kaynak)
{
    public string Adres => $"/img/havuz/{Kod}.webp";
    /// <summary>Menüde görünen kaynak satırı.</summary>
    public string KaynakSatiri => $"Fotoğraf: {(Yazar.Length > 0 ? Yazar : "Wikimedia Commons")} · {Lisans}";
    public IEnumerable<string> Etiketler => Etiket.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}

/// <summary>
/// Hazır görsel havuzu: fotoğrafı olmayan ürüne tek dokunuşla lisanslı (Wikimedia Commons, CC0 / CC BY / CC BY-SA) yemek fotoğrafı.
/// Liste wwwroot/img/havuz/havuz.json'dadır; seçilen dosya işletmenin görsel deposuna kopyalanır, kaynak satırı ürünle saklanır.
/// </summary>
public sealed class GorselHavuzu
{
    private static readonly CultureInfo Tr = new("tr-TR");
    private readonly string _klasor;
    public IReadOnlyList<HavuzGorseli> Tumu { get; }

    public GorselHavuzu(IWebHostEnvironment ortam) : this(Path.Combine(ortam.WebRootPath, "img", "havuz")) { }

    public GorselHavuzu(string klasor)
    {
        _klasor = klasor;
        var json = Path.Combine(klasor, "havuz.json");
        Tumu = File.Exists(json)
            ? (JsonSerializer.Deserialize<List<HavuzGorseli>>(File.ReadAllText(json), new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? [])
                .Where(g => File.Exists(Path.Combine(klasor, g.Kod + ".webp"))).ToList()
            : [];
    }

    public HavuzGorseli? Bul(string? kod) => Tumu.FirstOrDefault(g => g.Kod == kod);

    public byte[]? Oku(HavuzGorseli g) => File.ReadAllBytes(Path.Combine(_klasor, g.Kod + ".webp"));

    /// <summary>Ürün adına uyan görseller, en iyi eşleşme başta (en uzun eşleşen etiket kazanır).</summary>
    public IReadOnlyList<HavuzGorseli> Oner(string? urunAdi, int adet = 6)
    {
        var ad = " " + Sade(urunAdi) + " ";
        if (ad.Trim().Length == 0) return [];
        return Tumu.Select(g => (g, puan: g.Etiketler.Select(Sade).Where(e => e.Length > 1 && ad.Contains(e)).Select(e => e.Length + (ad.Contains(" " + e + " ") ? 5 : 0)).DefaultIfEmpty(0).Max()))
            .Where(x => x.puan > 0).OrderByDescending(x => x.puan).Take(adet).Select(x => x.g).ToList();
    }

    private static string Sade(string? s) => new string((s ?? "").ToLower(Tr)
        .Replace('ı', 'i').Replace('ş', 's').Replace('ğ', 'g').Replace('ü', 'u').Replace('ö', 'o').Replace('ç', 'c')
        .Select(c => char.IsLetterOrDigit(c) ? c : ' ').ToArray()).Trim();
}
