using System.Collections.Concurrent;

namespace QrMenu.Services;

public sealed record GunSayisi(DateOnly Gun, long Sayi);
public sealed record UrunSayisi(long Id, string Ad, long Sayi);

/// <summary>İşletmenin panelinde gösterilen menü istatistikleri (son 30 gün).</summary>
public sealed record IstatistikRaporu(
    long Bugun, long Son7, long Son30, long Masadan30,
    IReadOnlyList<GunSayisi> Gunler, IReadOnlyList<long> Saatler,
    IReadOnlyList<UrunSayisi> EnCokBakilan, long YorumTiklama30, long Cagri30)
{
    public int? YogunSaat => Saatler.Any(s => s > 0) ? Saatler.Select((s, i) => (s, i)).MaxBy(x => x.s).i : null;
}

/// <summary>
/// Menü görüntülenmelerini ve misafir olaylarını sayar. Sayaçlar bellekte birikir, dakikada bir toplu yazılır:
/// menünün açılışı veritabanı yazmasını beklemez. Kişisel veri tutulmaz (IP, çerez yok), yalnızca sayılar.
/// </summary>
public sealed class Istatistik(Veritabani db, TimeProvider zaman, ILogger<Istatistik> log) : BackgroundService
{
    public static readonly TimeSpan YazmaAraligi = TimeSpan.FromMinutes(1);
    public const string UrunOlayi = "urun", YorumOlayi = "yorum";

    private readonly ConcurrentDictionary<(long Isletme, string Gun, int Saat, bool Masali), int> _ziyaret = new();
    private readonly ConcurrentDictionary<(long Isletme, string Gun, string Tur, long Hedef), int> _olay = new();
    private readonly object _yazKilidi = new();

    private DateTime Yerel => Saat.YerelZaman(zaman);

    public void Ziyaret(long isletmeId, bool masali)
    {
        var an = Yerel;
        _ziyaret.AddOrUpdate((isletmeId, an.ToString("yyyy-MM-dd"), an.Hour, masali), 1, (_, n) => n + 1);
    }

    public void Olay(long isletmeId, string tur, long hedef = 0) =>
        _olay.AddOrUpdate((isletmeId, Yerel.ToString("yyyy-MM-dd"), tur, hedef), 1, (_, n) => n + 1);

    /// <summary>Tarayıcı ön yüklemesi, arama motoru ya da bağlantı önizlemesi sayılmaz.</summary>
    public static bool SayilmazMi(HttpRequest r)
    {
        if (r.Headers["Sec-Purpose"].ToString().Contains("prefetch", StringComparison.OrdinalIgnoreCase)
            || r.Headers["Purpose"].ToString().Contains("prefetch", StringComparison.OrdinalIgnoreCase)) return true;
        var ua = r.Headers.UserAgent.ToString();
        if (ua.Length == 0) return true;
        string[] botlar = ["bot", "spider", "crawl", "slurp", "preview", "facebookexternalhit", "whatsapp", "telegram", "headless", "lighthouse", "curl/", "wget/", "python-", "go-http"];
        return botlar.Any(b => ua.Contains(b, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Bellekteki sayaçları veritabanına ekler.</summary>
    public void Yaz()
    {
        lock (_yazKilidi)
        {
            var ziyaretler = Al(_ziyaret);
            var olaylar = Al(_olay);
            if (ziyaretler.Count == 0 && olaylar.Count == 0) return;
            try
            {
                using var b = db.Ac();
                using var islem = b.BeginTransaction();
                foreach (var ((i, g, s, m), n) in ziyaretler)
                    Veritabani.Calistir(b, """
                        INSERT INTO Ziyaret (IsletmeId, Gun, Saat, Masali, Sayi)
                        SELECT $i, $g, $s, $m, $n WHERE EXISTS (SELECT 1 FROM Isletme WHERE Id = $i)
                        ON CONFLICT (IsletmeId, Gun, Saat, Masali) DO UPDATE SET Sayi = Sayi + excluded.Sayi
                        """, ("$i", i), ("$g", g), ("$s", s), ("$m", m ? 1 : 0), ("$n", n));
                foreach (var ((i, g, t, h), n) in olaylar)
                    Veritabani.Calistir(b, """
                        INSERT INTO Olay (IsletmeId, Gun, Tur, Hedef, Sayi)
                        SELECT $i, $g, $t, $h, $n WHERE EXISTS (SELECT 1 FROM Isletme WHERE Id = $i)
                        ON CONFLICT (IsletmeId, Gun, Tur, Hedef) DO UPDATE SET Sayi = Sayi + excluded.Sayi
                        """, ("$i", i), ("$g", g), ("$t", t), ("$h", h), ("$n", n));
                islem.Commit();
            }
            catch (Exception ex)
            {
                // İstatistik hiçbir zaman menüyü bozmamalı: yazılamazsa sayılar kaybolur, hata günlüğe düşer
                log.LogWarning(ex, "İstatistik yazılamadı");
            }
        }
    }

    private static List<KeyValuePair<TKey, int>> Al<TKey>(ConcurrentDictionary<TKey, int> sozluk) where TKey : notnull
    {
        var l = new List<KeyValuePair<TKey, int>>();
        foreach (var k in sozluk.Keys)
            if (sozluk.TryRemove(k, out var n)) l.Add(new(k, n));
        return l;
    }

    public IstatistikRaporu Rapor(long isletmeId)
    {
        Yaz();
        var bugun = DateOnly.FromDateTime(Yerel);
        string G(int geri) => bugun.AddDays(-geri).ToString("yyyy-MM-dd");
        using var b = db.Ac();
        long Say(string sql, params (string, object?)[] p) => Convert.ToInt64(Veritabani.Calistir(b, sql, p) ?? 0L);
        const string z = "SELECT COALESCE(SUM(Sayi), 0) FROM Ziyaret WHERE IsletmeId = $i AND Gun >= $g";

        var gunler = new Dictionary<string, long>();
        using (var k = b.CreateCommand())
        {
            k.CommandText = "SELECT Gun, SUM(Sayi) FROM Ziyaret WHERE IsletmeId = $i AND Gun >= $g GROUP BY Gun";
            k.Parameters.AddWithValue("$i", isletmeId);
            k.Parameters.AddWithValue("$g", G(29));
            using var r = k.ExecuteReader();
            while (r.Read()) gunler[r.GetString(0)] = r.GetInt64(1);
        }
        var saatler = new long[24];
        using (var k = b.CreateCommand())
        {
            k.CommandText = "SELECT Saat, SUM(Sayi) FROM Ziyaret WHERE IsletmeId = $i AND Gun >= $g GROUP BY Saat";
            k.Parameters.AddWithValue("$i", isletmeId);
            k.Parameters.AddWithValue("$g", G(29));
            using var r = k.ExecuteReader();
            while (r.Read()) if (r.GetInt64(0) is >= 0 and < 24 and var s) saatler[s] = r.GetInt64(1);
        }
        var urunler = new List<UrunSayisi>();
        using (var k = b.CreateCommand())
        {
            // Silinen ürünler listede görünmez
            k.CommandText = """
                SELECT u.Id, u.Ad, SUM(o.Sayi) AS n FROM Olay o
                JOIN Urun u ON u.Id = o.Hedef JOIN Kategori c ON c.Id = u.KategoriId AND c.IsletmeId = o.IsletmeId
                WHERE o.IsletmeId = $i AND o.Tur = 'urun' AND o.Gun >= $g
                GROUP BY u.Id, u.Ad ORDER BY n DESC, u.Ad LIMIT 5
                """;
            k.Parameters.AddWithValue("$i", isletmeId);
            k.Parameters.AddWithValue("$g", G(29));
            using var r = k.ExecuteReader();
            while (r.Read()) urunler.Add(new(r.GetInt64(0), r.GetString(1), r.GetInt64(2)));
        }
        var otuzGunOnce = new DateTimeOffset(bugun.AddDays(-29).ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(3)).ToUnixTimeMilliseconds();

        return new IstatistikRaporu(
            Say(z, ("$i", isletmeId), ("$g", G(0))),
            Say(z, ("$i", isletmeId), ("$g", G(6))),
            Say(z, ("$i", isletmeId), ("$g", G(29))),
            Say(z + " AND Masali = 1", ("$i", isletmeId), ("$g", G(29))),
            Enumerable.Range(0, 14).Reverse().Select(geri => new GunSayisi(bugun.AddDays(-geri), gunler.GetValueOrDefault(G(geri)))).ToList(),
            saatler,
            urunler,
            Say("SELECT COALESCE(SUM(Sayi), 0) FROM Olay WHERE IsletmeId = $i AND Tur = 'yorum' AND Gun >= $g", ("$i", isletmeId), ("$g", G(29))),
            Say("SELECT COUNT(*) FROM Cagri WHERE IsletmeId = $i AND Olusturma >= $o", ("$i", isletmeId), ("$o", otuzGunOnce)));
    }

    protected override async Task ExecuteAsync(CancellationToken iptal)
    {
        try
        {
            while (!iptal.IsCancellationRequested)
            {
                await Task.Delay(YazmaAraligi, iptal);
                Yaz();
            }
        }
        catch (OperationCanceledException) when (iptal.IsCancellationRequested) { }
    }

    public override async Task StopAsync(CancellationToken iptal)
    {
        await base.StopAsync(iptal);
        Yaz(); // kapanırken bellekteki sayılar kaybolmasın
    }
}
