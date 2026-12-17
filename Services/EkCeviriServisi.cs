using System.Diagnostics;

namespace QrMenu.Services;

/// <summary>Bir dilin menüdeki çevirileri: Türkçe metin değiştiyse eski çeviri gösterilmez, Türkçesi görünür.</summary>
public sealed class EkCeviriSozlugu(IReadOnlyDictionary<string, (string Kaynak, string Metin)> satirlar)
{
    public static readonly EkCeviriSozlugu Bos = new(new Dictionary<string, (string, string)>());

    public string Ver(string kimlik, string turkce) =>
        turkce.Length > 0 && satirlar.TryGetValue(kimlik, out var s) && s.Kaynak == turkce && s.Metin.Length > 0 ? s.Metin : turkce;
}

/// <summary>
/// İşletmenin seçtiği ek dillere (Arapça, Rusça…) otomatik çeviri. İngilizceden tamamen ayrıdır:
/// EkCeviri tablosuna yazar, *En sütunlarına ve elle girilmiş İngilizceye dokunmaz.
/// Her çeviri, çevrildiği andaki Türkçe metinle saklanır; Türkçe değişince yeniden çevrilir.
/// </summary>
public sealed class EkCeviriServisi(Veritabani db, ICevirmen cevirmen)
{
    public const int ParcaBoyu = 60;
    public static readonly TimeSpan SureSiniri = TimeSpan.FromSeconds(40);

    public bool Hazir => cevirmen.Hazir;

    private sealed record Kaynak(string Kimlik, string Metin, int EnCok);

    public EkCeviriSozlugu Sozluk(long isletmeId, string dil)
    {
        if (MenuDili.Bul(dil) is null) return EkCeviriSozlugu.Bos;
        return new EkCeviriSozlugu(Mevcut(isletmeId, dil));
    }

    /// <summary>Çevrilmemiş ya da Türkçesi değişmiş metin sayısı.</summary>
    public int Eksik(long isletmeId, string dil)
    {
        var mevcut = Mevcut(isletmeId, dil);
        return Kaynaklar(isletmeId).Count(k => !mevcut.TryGetValue(k.Kimlik, out var m) || m.Kaynak != k.Metin);
    }

    /// <summary>Eksikleri parça parça çevirir; kalan eksik sayısını döndürür.</summary>
    public async Task<int> Cevir(long isletmeId, string dil, CancellationToken iptal = default)
    {
        if (MenuDili.Bul(dil) is null) return 0;
        var kaynaklar = Kaynaklar(isletmeId);
        Temizle(isletmeId, dil, kaynaklar);
        var mevcut = Mevcut(isletmeId, dil);
        var eksik = kaynaklar.Where(k => !mevcut.TryGetValue(k.Kimlik, out var m) || m.Kaynak != k.Metin).ToList();
        var sure = Stopwatch.StartNew();
        foreach (var parca in eksik.Chunk(ParcaBoyu))
        {
            if (sure.Elapsed > SureSiniri) break;
            var ceviri = await cevirmen.Cevir(parca.Select(k => new CeviriOgesi(k.Kimlik, k.Metin, k.EnCok)).ToList(), dil, iptal);
            using var b = db.Ac();
            using var islem = b.BeginTransaction();
            foreach (var k in parca)
            {
                if (!ceviri.TryGetValue(k.Kimlik, out var m)) continue;
                m = Kisalt(m, k.EnCok);
                if (m.Length == 0) continue;
                Veritabani.Calistir(b, """
                    INSERT INTO EkCeviri (IsletmeId, Dil, Kimlik, Kaynak, Metin) VALUES ($i, $d, $k, $s, $m)
                    ON CONFLICT (IsletmeId, Dil, Kimlik) DO UPDATE SET Kaynak = excluded.Kaynak, Metin = excluded.Metin
                    """, ("$i", isletmeId), ("$d", dil), ("$k", k.Kimlik), ("$s", k.Metin), ("$m", m));
            }
            islem.Commit();
        }
        return Eksik(isletmeId, dil);
    }

    private static string Kisalt(string metin, int enCok)
    {
        metin = string.Join(' ', metin.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (metin.Length <= enCok) return metin;
        var kes = metin.LastIndexOf(' ', enCok);
        return (kes > enCok / 2 ? metin[..kes] : metin[..enCok]).TrimEnd(',', ';', ' ');
    }

    /// <summary>Silinen ürün, kategori ya da kampanyanın çevirisi kalmasın.</summary>
    private void Temizle(long isletmeId, string dil, List<Kaynak> kaynaklar)
    {
        var gecerli = kaynaklar.Select(k => k.Kimlik).ToHashSet();
        var silinecek = Mevcut(isletmeId, dil).Keys.Where(k => !gecerli.Contains(k)).ToList();
        if (silinecek.Count == 0) return;
        using var b = db.Ac();
        using var islem = b.BeginTransaction();
        foreach (var k in silinecek)
            Veritabani.Calistir(b, "DELETE FROM EkCeviri WHERE IsletmeId = $i AND Dil = $d AND Kimlik = $k", ("$i", isletmeId), ("$d", dil), ("$k", k));
        islem.Commit();
    }

    private Dictionary<string, (string Kaynak, string Metin)> Mevcut(long isletmeId, string dil)
    {
        var d = new Dictionary<string, (string, string)>();
        using var b = db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = "SELECT Kimlik, Kaynak, Metin FROM EkCeviri WHERE IsletmeId = $i AND Dil = $d";
        k.Parameters.AddWithValue("$i", isletmeId);
        k.Parameters.AddWithValue("$d", dil);
        using var r = k.ExecuteReader();
        while (r.Read()) d[r.GetString(0)] = (r.GetString(1), r.GetString(2));
        return d;
    }

    /// <summary>Menüde görünen tüm Türkçe metinler (kimlikler İngilizce çeviriyle aynı biçimde).</summary>
    private List<Kaynak> Kaynaklar(long isletmeId)
    {
        var l = new List<Kaynak>();
        using var b = db.Ac();
        void Oku(string sql, Action<Microsoft.Data.Sqlite.SqliteDataReader> satir)
        {
            using var k = b.CreateCommand();
            k.CommandText = sql;
            k.Parameters.AddWithValue("$i", isletmeId);
            using var r = k.ExecuteReader();
            while (r.Read()) satir(r);
        }
        static bool Dolu(string s) => s.Trim().Length > 0;

        Oku("SELECT Id, Ad FROM Kategori WHERE IsletmeId = $i ORDER BY Sira", r =>
        {
            if (Dolu(r.GetString(1))) l.Add(new("k" + r.GetInt64(0), r.GetString(1), 40));
        });
        Oku("""
            SELECT u.Id, u.Ad, u.Aciklama FROM Urun u JOIN Kategori k ON k.Id = u.KategoriId
            WHERE k.IsletmeId = $i AND u.Gorunur = 1 ORDER BY k.Sira, u.Sira
            """, r =>
        {
            var id = r.GetInt64(0);
            if (Dolu(r.GetString(1))) l.Add(new($"u{id}.a", r.GetString(1), 60));
            if (Dolu(r.GetString(2))) l.Add(new($"u{id}.d", r.GetString(2), 300));
        });
        Oku("SELECT Id, Baslik, Aciklama FROM Kampanya WHERE IsletmeId = $i ORDER BY Sira", r =>
        {
            var id = r.GetInt64(0);
            if (Dolu(r.GetString(1))) l.Add(new($"c{id}.b", r.GetString(1), 50));
            if (Dolu(r.GetString(2))) l.Add(new($"c{id}.d", r.GetString(2), 140));
        });
        Oku("SELECT Karsilama FROM Isletme WHERE Id = $i", r =>
        {
            if (Dolu(r.GetString(0))) l.Add(new("i.karsilama", r.GetString(0), PanelDeposu.KarsilamaSiniri));
        });
        return l;
    }
}
