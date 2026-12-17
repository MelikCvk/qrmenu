namespace QrMenu.Services;

/// <summary>Yönetimden değiştirilen genel ayarlar (SistemAyari tablosu). Hepsi varsayılan olarak kapalıdır.</summary>
public sealed class SistemAyarlari(Veritabani db)
{
    public const int VarsayilanDenemeGunu = 14;

    /// <summary>Herkes /kayit/deneme sayfasından kendi işletmesini açabilir (deneme süreli).</summary>
    public bool DenemeAcik => Oku("deneme.acik") == "1";

    public int DenemeGunu => int.TryParse(Oku("deneme.gun"), out var g) && g is >= 1 and <= 90 ? g : VarsayilanDenemeGunu;

    public string? DenemeKaydet(bool acik, int gun)
    {
        if (gun is < 1 or > 90) return "Deneme süresi 1–90 gün olmalı.";
        Yaz("deneme.acik", acik ? "1" : "0");
        Yaz("deneme.gun", gun.ToString());
        return null;
    }

    private string? Oku(string ad)
    {
        using var b = db.Ac();
        return Veritabani.Calistir(b, "SELECT Deger FROM SistemAyari WHERE Ad = $a", ("$a", ad)) as string;
    }

    private void Yaz(string ad, string deger)
    {
        using var b = db.Ac();
        Veritabani.Calistir(b, "INSERT INTO SistemAyari (Ad, Deger) VALUES ($a, $d) ON CONFLICT (Ad) DO UPDATE SET Deger = excluded.Deger",
            ("$a", ad), ("$d", deger));
    }
}

/// <summary>
/// Deneme ve kullanım süresi. Bitis NULL olan işletmenin süresi yoktur (bugüne kadar açılan tüm işletmeler böyle);
/// süre dolunca panel açık kalır, menü <see cref="EkSure"/> sonra kapanır.
/// </summary>
public static class Sure
{
    public static readonly TimeSpan EkSure = TimeSpan.FromDays(3);
    public const int UyariGunu = 5;

    /// <summary>Kalan gün, yukarı yuvarlanır (14 günlük deneme ilk gün "14 gün"); süre geçtiyse 0 ya da eksi. Süresizse null.</summary>
    public static int? KalanGun(Isletme i, TimeProvider zaman) => KalanGun(i.Bitis, zaman);

    public static int? KalanGun(long? bitis, TimeProvider zaman) =>
        bitis is long b ? (int)Math.Ceiling((b - Saat.SimdiMs(zaman)) / (double)TimeSpan.FromDays(1).TotalMilliseconds) : null;

    public static bool DolduMu(long? bitis, TimeProvider zaman) => bitis is long b && Saat.SimdiMs(zaman) >= b;

    /// <summary>Süre doldu ve ek süre de geçti: misafir menüsü kapanır.</summary>
    public static bool MenuKapaliMi(long? bitis, TimeProvider zaman) =>
        bitis is long b && Saat.SimdiMs(zaman) >= b + (long)EkSure.TotalMilliseconds;
}
