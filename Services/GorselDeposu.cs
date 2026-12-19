using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace QrMenu.Services;

/// <summary>
/// Logo ve ürün fotoğrafları. Fotoğraf tarayıcıda küçültülüp gelir (panel.js); sunucu yalnızca
/// gerçekten JPEG / PNG / WebP olduğunu ve boyutunu denetler, rastgele adla App_Data/gorseller'e yazar.
/// Dosya adı her yüklemede yenidir: önbellekte süresiz tutulabilir. Hiçbir kayıtta geçmeyen dosyaları
/// temizlik siler (ürün silindi, fotoğraf değişti, demo kapandı).
/// </summary>
public sealed partial class GorselDeposu(VeriYollari yollar, Veritabani db, TimeProvider zaman, ILogger<GorselDeposu> log)
{
    public const long AzamiBoyut = 1_500_000;
    public const int SaatlikYukleme = 60;
    private static readonly TimeSpan YetimBeklemesi = TimeSpan.FromHours(1);
    private readonly ConcurrentDictionary<long, Queue<DateTimeOffset>> _yuklemeler = new();

    /// <summary>Dosyayı kaydedip adını döndürür; geçersizse hata metni verir.</summary>
    public async Task<(string? Ad, string? Hata)> Kaydet(long isletmeId, IFormFile dosya)
    {
        if (dosya.Length == 0) return (null, "Dosya boş.");
        if (dosya.Length > AzamiBoyut) return (null, "Fotoğraf en fazla 1,5 MB olabilir.");
        if (!HakVar(isletmeId)) return (null, "Kısa sürede çok fazla fotoğraf yüklendi. Biraz sonra tekrar deneyin.");

        using var bellek = new MemoryStream((int)dosya.Length);
        await dosya.CopyToAsync(bellek);
        var veri = bellek.ToArray();
        if (Uzanti(veri) is not { } uzanti) return (null, "Yalnızca JPG, PNG ya da WebP fotoğraf yüklenebilir.");

        Directory.CreateDirectory(yollar.GorselKlasoru);
        var ad = RastgeleAd() + uzanti;
        var gecici = Path.Combine(yollar.GorselKlasoru, ad + ".tmp");
        await File.WriteAllBytesAsync(gecici, veri);
        File.Move(gecici, Path.Combine(yollar.GorselKlasoru, ad));
        return (ad, null);
    }

    /// <summary>Kapak videosu: tarayıcıda küçültülüp sessiz gelir (panel.js); en fazla 12 MB, yalnızca MP4 / WebM.</summary>
    public const long AzamiVideoBoyutu = 12_000_000;

    public async Task<(string? Ad, string? Hata)> VideoKaydet(long isletmeId, IFormFile dosya)
    {
        if (dosya.Length == 0) return (null, "Dosya boş.");
        if (dosya.Length > AzamiVideoBoyutu) return (null, "Video en fazla 12 MB olabilir. Daha kısa bir video seçin.");
        if (!HakVar(isletmeId)) return (null, "Kısa sürede çok fazla dosya yüklendi. Biraz sonra tekrar deneyin.");
        using var bellek = new MemoryStream((int)dosya.Length);
        await dosya.CopyToAsync(bellek);
        var veri = bellek.ToArray();
        if (VideoUzantisi(veri) is not { } uzanti) return (null, "Video MP4 ya da WebM olmalı.");
        Directory.CreateDirectory(yollar.GorselKlasoru);
        var ad = RastgeleAd() + uzanti;
        var gecici = Path.Combine(yollar.GorselKlasoru, ad + ".tmp");
        await File.WriteAllBytesAsync(gecici, veri);
        File.Move(gecici, Path.Combine(yollar.GorselKlasoru, ad));
        return (ad, null);
    }

    /// <summary>MP4 (ISO BMFF: 4. bayttan itibaren "ftyp") ya da WebM (EBML başlığı).</summary>
    public static string? VideoUzantisi(ReadOnlySpan<byte> v) =>
        v.Length > 16 && v[4..8].SequenceEqual("ftyp"u8) ? ".mp4"
        : v.Length > 16 && v[..4].SequenceEqual(new byte[] { 0x1A, 0x45, 0xDF, 0xA3 }) ? ".webm"
        : null;

    /// <summary>Sunucudaki hazır bir görseli (Örnek Kafe illüstrasyonları) depoya alır.</summary>
    public string? IceAktar(byte[] veri)
    {
        if (Uzanti(veri) is not { } uzanti) return null;
        Directory.CreateDirectory(yollar.GorselKlasoru);
        var ad = RastgeleAd() + uzanti;
        File.WriteAllBytes(Path.Combine(yollar.GorselKlasoru, ad), veri);
        return ad;
    }

    /// <summary>Geçerli bir dosya adıysa tam yolu ve içerik türü; değilse null (yol dışına çıkılamaz).</summary>
    public (string Yol, string Tur)? Bul(string ad)
    {
        if (!AdDeseni().IsMatch(ad)) return null;
        var yol = Path.Combine(yollar.GorselKlasoru, ad);
        if (!File.Exists(yol)) return null;
        var tur = Path.GetExtension(ad) switch { ".webp" => "image/webp", ".png" => "image/png", ".mp4" => "video/mp4", ".webm" => "video/webm", _ => "image/jpeg" };
        return (yol, tur);
    }

    /// <summary>Hiçbir işletme ya da üründe geçmeyen, 1 saatten eski dosyaları siler.</summary>
    public int Temizle()
    {
        if (!Directory.Exists(yollar.GorselKlasoru)) return 0;
        var kullanilan = new HashSet<string>(StringComparer.Ordinal);
        using (var b = db.Ac())
        using (var k = b.CreateCommand())
        {
            k.CommandText = "SELECT Logo FROM Isletme WHERE Logo IS NOT NULL UNION SELECT Kapak FROM Isletme WHERE Kapak IS NOT NULL UNION SELECT KapakVideo FROM Isletme WHERE KapakVideo IS NOT NULL UNION SELECT KapakAfis FROM Isletme WHERE KapakAfis IS NOT NULL UNION SELECT Gorsel FROM Kampanya WHERE Gorsel IS NOT NULL UNION SELECT Gorsel FROM Urun WHERE Gorsel IS NOT NULL";
            using var r = k.ExecuteReader();
            while (r.Read()) kullanilan.Add(r.GetString(0));
        }
        // Tanıtım sitesindeki logo ve bölüm görselleri JSON içinde durur
        foreach (var ad in SiteDeposu.Gorseller(db)) kullanilan.Add(ad);

        var sinir = zaman.GetUtcNow().UtcDateTime - YetimBeklemesi;
        var silinen = 0;
        foreach (var yol in Directory.EnumerateFiles(yollar.GorselKlasoru))
        {
            if (kullanilan.Contains(Path.GetFileName(yol)) || File.GetLastWriteTimeUtc(yol) > sinir) continue;
            try { File.Delete(yol); silinen++; }
            catch (IOException e) { log.LogWarning(e, "Görsel silinemedi: {Yol}", yol); }
        }
        return silinen;
    }

    private bool HakVar(long isletmeId)
    {
        var simdi = zaman.GetUtcNow();
        var q = _yuklemeler.GetOrAdd(isletmeId, _ => new Queue<DateTimeOffset>());
        lock (q)
        {
            while (q.Count > 0 && simdi - q.Peek() >= TimeSpan.FromHours(1)) q.Dequeue();
            if (q.Count >= SaatlikYukleme) return false;
            q.Enqueue(simdi);
            return true;
        }
    }

    /// <summary>Dosyanın ilk baytlarından türü (uzantıya ya da tarayıcının söylediğine güvenilmez).</summary>
    internal static string? Uzanti(ReadOnlySpan<byte> v) =>
        v.Length > 12 && v[0] == 0xFF && v[1] == 0xD8 && v[2] == 0xFF ? ".jpg"
        : v.Length > 12 && v[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }) ? ".png"
        : v.Length > 12 && v[..4].SequenceEqual("RIFF"u8) && v[8..12].SequenceEqual("WEBP"u8) ? ".webp"
        : null;

    private static string RastgeleAd()
    {
        const string harfler = "abcdefghijklmnopqrstuvwxyz0123456789";
        return string.Create(24, 0, (s, _) => { for (var i = 0; i < s.Length; i++) s[i] = harfler[RandomNumberGenerator.GetInt32(harfler.Length)]; });
    }

    /// <summary>Geçerli bir fotoğraf adı (video adları fotoğraf yerine kullanılamaz).</summary>
    public static bool GecerliAd(string? ad) => ad is not null && AdDeseni().IsMatch(ad) && !VideoMu(ad);

    public static bool VideoMu(string ad) => ad.EndsWith(".mp4", StringComparison.Ordinal) || ad.EndsWith(".webm", StringComparison.Ordinal);

    [GeneratedRegex(@"^[a-z0-9]{24}\.(?:jpg|png|webp|mp4|webm)$")]
    private static partial Regex AdDeseni();
}
