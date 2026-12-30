using System.Security.Cryptography;
using System.Text;

namespace QrMenu.Services;

public static class Anahtar
{
    private const string Harfler = "abcdefghijkmnopqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    /// <summary>Karışabilecek karakterler (0/O, 1/l/I) olmadan rastgele kod. 12 karakter ≈ 70 bit.</summary>
    public static string Uret(int uzunluk) => RandomNumberGenerator.GetString(Harfler, uzunluk);

    public static bool EsitMi(string? a, string? b) =>
        a is not null && b is not null &&
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));
}

/// <summary>Zaman: veritabanında UTC milisaniye, ekranda Türkiye saati.</summary>
public static class Saat
{
    private static readonly TimeZoneInfo Turkiye =
        TimeZoneInfo.TryFindSystemTimeZoneById("Europe/Istanbul", out var tz) ? tz
        : TimeZoneInfo.TryFindSystemTimeZoneById("Turkey Standard Time", out tz) ? tz
        : TimeZoneInfo.CreateCustomTimeZone("TRT", TimeSpan.FromHours(3), "TRT", "TRT");

    public static long SimdiMs(TimeProvider zaman) => zaman.GetUtcNow().ToUnixTimeMilliseconds();

    /// <summary>Türkiye saatiyle "14:05".</summary>
    public static string YerelSaatDegeri(DateTimeOffset an) => TimeZoneInfo.ConvertTime(an, Turkiye).ToString("HH:mm");

    /// <summary>Türkiye saatiyle şu an (gün ve saat istatistikleri için).</summary>
    public static DateTime YerelZaman(TimeProvider zaman) => TimeZoneInfo.ConvertTime(zaman.GetUtcNow(), Turkiye).DateTime;

    /// <summary>Türkiye saatiyle bugünün tarihi: "2026-12-30" (tükendi işareti için).</summary>
    public static string Bugun(TimeProvider zaman) => YerelZaman(zaman).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    public static TimeOnly YerelSaat(TimeProvider zaman) =>
        TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(zaman.GetUtcNow(), Turkiye).DateTime);

    /// <summary>Açılış/kapanış boşsa her zaman açık. Kapanış açılıştan küçükse gece yarısını geçer (18:00–02:00).</summary>
    public static bool AcikMi(string? acilis, string? kapanis, TimeOnly simdi)
    {
        if (!TimeOnly.TryParse(acilis, out var a) || !TimeOnly.TryParse(kapanis, out var k) || a == k) return true;
        return a < k ? simdi >= a && simdi < k : simdi >= a || simdi < k;
    }

    public static string Fiyat(long kurus) =>
        "₺" + (kurus % 100 == 0 ? (kurus / 100).ToString("N0", Tr) : (kurus / 100m).ToString("N2", Tr));

    private static readonly System.Globalization.CultureInfo Tr = new("tr-TR");
}
