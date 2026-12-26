using System.Globalization;

namespace QrMenu.Services;

/// <summary>
/// Saate göre kategori: "08:00-12:00" (kahvaltı), "22:00-03:00" (gece yarısını geçebilir). Boş = her saat.
/// Saat Türkiye saatine göre değerlendirilir. Servis dışındaki kategori menüde gizlenmez, "şu an servis dışı" etiketiyle soluk gösterilir.
/// </summary>
public static class KategoriSaati
{
    public static bool SaatGecerli(string? s) =>
        s is { Length: 5 } && TimeOnly.TryParseExact(s, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    public static (string Bas, string Bit)? Coz(string? kayit)
    {
        var p = (kayit ?? "").Split('-');
        return p.Length == 2 && SaatGecerli(p[0]) && SaatGecerli(p[1]) ? (p[0], p[1]) : null;
    }

    /// <summary>Kategori şu an serviste mi? Saat girilmemişse her zaman evet.</summary>
    public static bool Serviste(string? kayit, TimeOnly simdi)
    {
        if (Coz(kayit) is not var (bas, bit)) return true;
        return Saat.AcikMi(bas, bit, simdi);
    }

    public static string Yazi(string? kayit) => Coz(kayit) is var (bas, bit) ? $"{bas}–{bit}" : "";
}
