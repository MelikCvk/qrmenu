using Microsoft.Data.Sqlite;

namespace QrMenu.Services;

public static class CagriTuru
{
    public const string Garson = "garson";
    public const string Hesap = "hesap";
    public static bool GecerliMi(string? t) => t is Garson or Hesap;
}

public static class CagriDurumu
{
    public const string Bekliyor = "bekliyor";
    public const string Yolda = "yolda";
    public const string Tamam = "tamam";
    public const string ZamanAsimi = "zamanasimi";
}

public sealed record Cagri(long Id, string Masa, string Tur, string Durum, long Olusturma, long Guncelleme);

public abstract record CagriSonucu
{
    public sealed record Olusturuldu(Cagri Cagri) : CagriSonucu;
    /// <summary>Aynı masada aynı türde açık çağrı zaten var; yenisi açılmaz, o döner.</summary>
    public sealed record ZatenVar(Cagri Cagri) : CagriSonucu;
    public sealed record Bekle(int Saniye) : CagriSonucu;
    public sealed record IsletmeKapali : CagriSonucu;
}

/// <summary>
/// Garson / hesap çağrıları. Kurallar:
/// • bir masada aynı türde aynı anda tek açık çağrı olur,
/// • aynı masa aynı türde 60 sn içinde yeniden çağıramaz,
/// • 10 dk içinde kapanmayan çağrı kendiliğinden düşer (zaman aşımı).
/// </summary>
public sealed class CagriServisi(Veritabani db, TimeProvider zaman)
{
    public static readonly TimeSpan BeklemeSuresi = TimeSpan.FromSeconds(60);
    public static readonly TimeSpan ZamanAsimiSuresi = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan GecmisSuresi = TimeSpan.FromMinutes(30);

    // Tek süreç: "kontrol et, sonra ekle" adımı aynı anda iki istekte çalışıp çift çağrı açmasın
    private readonly Lock _yazma = new();

    public CagriSonucu Olustur(Isletme isletme, Masa masa, string tur)
    {
        if (!Saat.AcikMi(isletme.Acilis, isletme.Kapanis, Saat.YerelSaat(zaman)))
            return new CagriSonucu.IsletmeKapali();

        lock (_yazma)
        {
            using var b = db.Ac();
            var simdi = Saat.SimdiMs(zaman);
            ZamanAsimlariniKapat(b, simdi);

            // Tanıtım sayfasındaki ortak masa: her ziyaretçinin çağrısı ekrana yeni çağrı olarak düşsün.
            // Önceki ziyaretçinin açık çağrısı kapatılır, bekleme süresi uygulanmaz (IP başına hız sınırı yine geçerli).
            var vitrin = isletme.Slug == DemoVeri.Slug && masa.Ad == DemoVeri.VitrinMasasi;
            if (vitrin)
                Veritabani.Calistir(b, "UPDATE Cagri SET Durum = 'zamanasimi', Guncelleme = $s WHERE MasaId = $m AND Tur = $t AND Durum IN ('bekliyor','yolda')",
                    ("$s", simdi), ("$m", masa.Id), ("$t", tur));

            var acik = Bul(b, "c.MasaId = $m AND c.Tur = $t AND c.Durum IN ('bekliyor','yolda')", ("$m", masa.Id), ("$t", tur));
            if (acik.Count > 0) return new CagriSonucu.ZatenVar(acik[0]);

            var son = vitrin ? null : Veritabani.Calistir(b, "SELECT MAX(Olusturma) FROM Cagri WHERE MasaId = $m AND Tur = $t", ("$m", masa.Id), ("$t", tur));
            if (son is long sonMs)
            {
                var kalan = BeklemeSuresi.TotalMilliseconds - (simdi - sonMs);
                if (kalan > 0) return new CagriSonucu.Bekle((int)Math.Ceiling(kalan / 1000));
            }

            var id = (long)Veritabani.Calistir(b, """
                INSERT INTO Cagri (IsletmeId, MasaId, Tur, Durum, Olusturma, Guncelleme)
                VALUES ($i, $m, $t, 'bekliyor', $s, $s) RETURNING Id
                """, ("$i", isletme.Id), ("$m", masa.Id), ("$t", tur), ("$s", simdi))!;
            return new CagriSonucu.Olusturuldu(new Cagri(id, masa.Ad, tur, CagriDurumu.Bekliyor, simdi, simdi));
        }
    }

    /// <summary>Misafirin kendi çağrısının durumu; çağrı o masaya ait değilse null.</summary>
    public Cagri? Durum(long cagriId, long masaId)
    {
        using var b = db.Ac();
        ZamanAsimlariniKapat(b, Saat.SimdiMs(zaman));
        var l = Bul(b, "c.Id = $c AND c.MasaId = $m", ("$c", cagriId), ("$m", masaId));
        return l.Count > 0 ? l[0] : null;
    }

    /// <summary>Garson ekranı: açık çağrılar (eskiden yeniye) ve son 30 dk'da kapananlar (yeniden eskiye).</summary>
    public (IReadOnlyList<Cagri> Acik, IReadOnlyList<Cagri> Biten) Liste(long isletmeId)
    {
        using var b = db.Ac();
        var simdi = Saat.SimdiMs(zaman);
        ZamanAsimlariniKapat(b, simdi);
        var acik = Bul(b, "c.IsletmeId = $i AND c.Durum IN ('bekliyor','yolda') ORDER BY c.Olusturma", ("$i", isletmeId));
        var biten = Bul(b, "c.IsletmeId = $i AND c.Durum IN ('tamam','zamanasimi') AND c.Guncelleme >= $g ORDER BY c.Guncelleme DESC LIMIT 20",
            ("$i", isletmeId), ("$g", simdi - (long)GecmisSuresi.TotalMilliseconds));
        return (acik, biten);
    }

    /// <summary>bekliyor → yolda → tamam. Çağrı bu işletmenin değilse ya da zaten kapanmışsa null.</summary>
    public Cagri? Ilerle(long isletmeId, long cagriId)
    {
        lock (_yazma)
        {
            using var b = db.Ac();
            var simdi = Saat.SimdiMs(zaman);
            ZamanAsimlariniKapat(b, simdi);
            var degisen = Veritabani.Calistir(b, """
                UPDATE Cagri SET
                    Durum = CASE Durum WHEN 'bekliyor' THEN 'yolda' ELSE 'tamam' END,
                    Guncelleme = $s
                WHERE Id = $c AND IsletmeId = $i AND Durum IN ('bekliyor','yolda')
                RETURNING Id
                """, ("$c", cagriId), ("$i", isletmeId), ("$s", simdi));
            if (degisen is null) return null;
            return Bul(b, "c.Id = $c", ("$c", cagriId))[0];
        }
    }

    private void ZamanAsimlariniKapat(SqliteConnection b, long simdi) =>
        Veritabani.Calistir(b, """
            UPDATE Cagri SET Durum = 'zamanasimi', Guncelleme = $s
            WHERE Durum IN ('bekliyor','yolda') AND Olusturma < $sinir
            """, ("$s", simdi), ("$sinir", simdi - (long)ZamanAsimiSuresi.TotalMilliseconds));

    private static List<Cagri> Bul(SqliteConnection b, string kosul, params (string, object?)[] p)
    {
        using var k = b.CreateCommand();
        k.CommandText = $"""
            SELECT c.Id, m.Ad, c.Tur, c.Durum, c.Olusturma, c.Guncelleme
            FROM Cagri c JOIN Masa m ON m.Id = c.MasaId
            WHERE {kosul}
            """;
        foreach (var (ad, deger) in p) k.Parameters.AddWithValue(ad, deger);
        using var r = k.ExecuteReader();
        var l = new List<Cagri>();
        while (r.Read()) l.Add(new Cagri(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetInt64(4), r.GetInt64(5)));
        return l;
    }
}
