using System.Globalization;
using Microsoft.Data.Sqlite;

namespace QrMenu.Services;

public sealed record PanelUrun(long Id, long KategoriId, string Ad, string Aciklama, long Fiyat, string Rozet, string Not, bool Gorunur, string? Gorsel = null);
public sealed record PanelKategori(long Id, string Ad, IReadOnlyList<PanelUrun> Urunler);
public sealed record UrunBilgisi(string Ad, string Aciklama, long Fiyat, string Rozet, string Not, bool Gorunur, long KategoriId);

/// <summary>
/// İşletme panelinin yazma işlemleri. HER sorgu işletme kimliğiyle sınırlıdır:
/// bir işletme başka işletmenin kategori, ürün ya da masasına dokunamaz (kimlik tahmin edilse bile).
/// </summary>
public sealed class PanelDeposu(Veritabani db)
{
    public const int AzamiKategori = 50;
    public const int AzamiUrun = 500;
    public const int AzamiMasa = 200;
    public const long AzamiFiyat = 1_000_000_00; // 1 milyon TL (kuruş)

    // ================= Menü =================

    /// <summary>Panel için menü: gizli ürünler ve boş kategoriler dahil.</summary>
    public IReadOnlyList<PanelKategori> Menu(long isletmeId)
    {
        using var b = db.Ac();
        var kategoriler = new List<(long Id, string Ad)>();
        using (var k = Komut(b, "SELECT Id, Ad FROM Kategori WHERE IsletmeId = $i ORDER BY Sira, Id", ("$i", isletmeId)))
        using (var r = k.ExecuteReader())
            while (r.Read()) kategoriler.Add((r.GetInt64(0), r.GetString(1)));

        var urunler = new List<PanelUrun>();
        using (var k = Komut(b, """
            SELECT u.Id, u.KategoriId, u.Ad, u.Aciklama, u.Fiyat, u.Rozet, u.Not_, u.Gorunur
            FROM Urun u JOIN Kategori c ON c.Id = u.KategoriId
            WHERE c.IsletmeId = $i ORDER BY u.Sira, u.Id
            """, ("$i", isletmeId)))
        using (var r = k.ExecuteReader())
            while (r.Read())
                urunler.Add(new PanelUrun(r.GetInt64(0), r.GetInt64(1), r.GetString(2), r.GetString(3), r.GetInt64(4),
                    r.GetString(5), r.GetString(6), r.GetInt64(7) == 1));

        return kategoriler.Select(c => new PanelKategori(c.Id, c.Ad, urunler.Where(u => u.KategoriId == c.Id).ToList())).ToList();
    }

    public string? KategoriEkle(long isletmeId, string? ad)
    {
        if (MetinHatasi(ad, "Kategori adı", 1, 40, out var temiz) is { } h) return h;
        using var b = db.Ac();
        if (Sayi(b, "SELECT COUNT(*) FROM Kategori WHERE IsletmeId = $i", isletmeId) >= AzamiKategori)
            return $"En fazla {AzamiKategori} kategori eklenebilir.";
        Calistir(b, """
            INSERT INTO Kategori (IsletmeId, Ad, Sira)
            VALUES ($i, $a, COALESCE((SELECT MAX(Sira) FROM Kategori WHERE IsletmeId = $i), 0) + 1)
            """, ("$i", isletmeId), ("$a", temiz));
        return null;
    }

    public string? KategoriAdDegistir(long isletmeId, long kategoriId, string? ad)
    {
        if (MetinHatasi(ad, "Kategori adı", 1, 40, out var temiz) is { } h) return h;
        using var b = db.Ac();
        return Etkilenen(b, "UPDATE Kategori SET Ad = $a WHERE Id = $k AND IsletmeId = $i RETURNING Id",
            ("$a", temiz), ("$k", kategoriId), ("$i", isletmeId)) ? null : "Kategori bulunamadı.";
    }

    /// <summary>Kategoriyi içindeki ürünlerle birlikte siler.</summary>
    public bool KategoriSil(long isletmeId, long kategoriId)
    {
        using var b = db.Ac();
        return Etkilenen(b, "DELETE FROM Kategori WHERE Id = $k AND IsletmeId = $i RETURNING Id", ("$k", kategoriId), ("$i", isletmeId));
    }

    public void KategoriTasi(long isletmeId, long kategoriId, int yon) =>
        Tasi("Kategori", "IsletmeId = $i", kategoriId, yon, ("$i", isletmeId));

    public PanelUrun? Urun(long isletmeId, long urunId)
    {
        using var b = db.Ac();
        using var k = Komut(b, """
            SELECT u.Id, u.KategoriId, u.Ad, u.Aciklama, u.Fiyat, u.Rozet, u.Not_, u.Gorunur, u.Gorsel
            FROM Urun u JOIN Kategori c ON c.Id = u.KategoriId
            WHERE u.Id = $u AND c.IsletmeId = $i
            """, ("$u", urunId), ("$i", isletmeId));
        using var r = k.ExecuteReader();
        return r.Read()
            ? new PanelUrun(r.GetInt64(0), r.GetInt64(1), r.GetString(2), r.GetString(3), r.GetInt64(4), r.GetString(5), r.GetString(6), r.GetInt64(7) == 1, r.IsDBNull(8) ? null : r.GetString(8))
            : null;
    }

    /// <summary>urunId null ise yeni ürün ekler. Hata metni ya da null döner.</summary>
    public string? UrunKaydet(long isletmeId, long? urunId, UrunBilgisi u) => UrunKaydet(isletmeId, urunId, u, out _);

    public string? UrunKaydet(long isletmeId, long? urunId, UrunBilgisi u, out long kaydedilen)
    {
        kaydedilen = urunId ?? 0;
        if (MetinHatasi(u.Ad, "Ürün adı", 1, 60, out var ad) is { } h1) return h1;
        if (MetinHatasi(u.Aciklama, "Açıklama", 0, 300, out var aciklama) is { } h2) return h2;
        if (MetinHatasi(u.Rozet, "Rozet", 0, 20, out var rozet) is { } h3) return h3;
        if (MetinHatasi(u.Not, "Kısa not", 0, 30, out var not) is { } h4) return h4;
        if (u.Fiyat is < 0 or > AzamiFiyat) return "Fiyat 0 ile 1.000.000 TL arasında olmalı.";

        using var b = db.Ac();
        // Hedef kategori de bu işletmenin olmalı
        if (Sayi(b, "SELECT COUNT(*) FROM Kategori WHERE Id = $k AND IsletmeId = $i", isletmeId, ("$k", u.KategoriId)) == 0)
            return "Kategori bulunamadı.";

        if (urunId is null)
        {
            if (Sayi(b, "SELECT COUNT(*) FROM Urun u JOIN Kategori c ON c.Id = u.KategoriId WHERE c.IsletmeId = $i", isletmeId) >= AzamiUrun)
                return $"En fazla {AzamiUrun} ürün eklenebilir.";
            kaydedilen = (long)Calistir(b, """
                INSERT INTO Urun (KategoriId, Ad, Aciklama, Fiyat, Rozet, Not_, Gorunur, Sira)
                VALUES ($k, $a, $c, $f, $r, $n, $g, COALESCE((SELECT MAX(Sira) FROM Urun WHERE KategoriId = $k), 0) + 1)
                RETURNING Id
                """, ("$k", u.KategoriId), ("$a", ad), ("$c", aciklama), ("$f", u.Fiyat), ("$r", rozet), ("$n", not), ("$g", u.Gorunur ? 1 : 0));
            return null;
        }

        return Etkilenen(b, """
            UPDATE Urun SET KategoriId = $k, Ad = $a, Aciklama = $c, Fiyat = $f, Rozet = $r, Not_ = $n, Gorunur = $g,
                Sira = CASE WHEN KategoriId = $k THEN Sira ELSE COALESCE((SELECT MAX(Sira) FROM Urun WHERE KategoriId = $k), 0) + 1 END
            WHERE Id = $u AND KategoriId IN (SELECT Id FROM Kategori WHERE IsletmeId = $i)
            RETURNING Id
            """, ("$k", u.KategoriId), ("$a", ad), ("$c", aciklama), ("$f", u.Fiyat), ("$r", rozet), ("$n", not),
            ("$g", u.Gorunur ? 1 : 0), ("$u", urunId), ("$i", isletmeId)) ? null : "Ürün bulunamadı.";
    }

    /// <summary>Ürün fotoğrafını değiştirir (null: kaldırır). Eski dosyayı temizlik siler.</summary>
    public bool UrunGorseli(long isletmeId, long urunId, string? dosya)
    {
        using var b = db.Ac();
        return Etkilenen(b, "UPDATE Urun SET Gorsel = $d WHERE Id = $u AND KategoriId IN (SELECT Id FROM Kategori WHERE IsletmeId = $i) RETURNING Id",
            ("$d", dosya), ("$u", urunId), ("$i", isletmeId));
    }

    public string? GorunumKaydet(long isletmeId, string? sablon, string? renk)
    {
        if (!Tema.SablonVar(sablon) || !Tema.RenkVar(renk)) return "Geçersiz şablon ya da renk.";
        using var b = db.Ac();
        Calistir(b, "UPDATE Isletme SET Sablon = $s, Renk = $r WHERE Id = $i", ("$s", sablon), ("$r", renk), ("$i", isletmeId));
        return null;
    }

    public const int KarsilamaSiniri = 80;

    /// <summary>Açılış kapağındaki kısa yazı ("Közden sofraya, günün taze tarifleri.").</summary>
    public string? KarsilamaKaydet(long isletmeId, string? metin)
    {
        metin = (metin ?? "").Trim();
        if (metin.Length > KarsilamaSiniri) return $"Karşılama yazısı en fazla {KarsilamaSiniri} karakter olabilir.";
        using var b = db.Ac();
        Calistir(b, "UPDATE Isletme SET Karsilama = $m WHERE Id = $i", ("$m", metin), ("$i", isletmeId));
        return null;
    }

    public void KapakKaydet(long isletmeId, string? dosya)
    {
        using var b = db.Ac();
        Calistir(b, "UPDATE Isletme SET Kapak = $d WHERE Id = $i", ("$d", dosya), ("$i", isletmeId));
    }

    public void LogoKaydet(long isletmeId, string? dosya)
    {
        using var b = db.Ac();
        Calistir(b, "UPDATE Isletme SET Logo = $d WHERE Id = $i", ("$d", dosya), ("$i", isletmeId));
    }

    public bool UrunSil(long isletmeId, long urunId)
    {
        using var b = db.Ac();
        return Etkilenen(b, "DELETE FROM Urun WHERE Id = $u AND KategoriId IN (SELECT Id FROM Kategori WHERE IsletmeId = $i) RETURNING Id",
            ("$u", urunId), ("$i", isletmeId));
    }

    public bool UrunGorunurluk(long isletmeId, long urunId)
    {
        using var b = db.Ac();
        return Etkilenen(b, "UPDATE Urun SET Gorunur = 1 - Gorunur WHERE Id = $u AND KategoriId IN (SELECT Id FROM Kategori WHERE IsletmeId = $i) RETURNING Id",
            ("$u", urunId), ("$i", isletmeId));
    }

    public void UrunTasi(long isletmeId, long urunId, int yon)
    {
        long? kategori;
        using (var b = db.Ac())
            kategori = Calistir(b, "SELECT u.KategoriId FROM Urun u JOIN Kategori c ON c.Id = u.KategoriId WHERE u.Id = $u AND c.IsletmeId = $i",
                ("$u", urunId), ("$i", isletmeId)) as long?;
        if (kategori is { } k) Tasi("Urun", "KategoriId = $k", urunId, yon, ("$k", k));
    }

    /// <summary>Fiyat listesini tek seferde günceller. Geçersiz satır varsa hiçbiri kaydedilmez.</summary>
    public string? FiyatlariKaydet(long isletmeId, IReadOnlyDictionary<long, string> fiyatlar)
    {
        var ayrisan = new Dictionary<long, long>();
        foreach (var (id, metin) in fiyatlar)
        {
            if (FiyatOku(metin) is not { } kurus) return $"“{metin}” geçerli bir fiyat değil.";
            ayrisan[id] = kurus;
        }
        using var b = db.Ac();
        using var islem = b.BeginTransaction();
        foreach (var (id, kurus) in ayrisan)
            Calistir(b, "UPDATE Urun SET Fiyat = $f WHERE Id = $u AND KategoriId IN (SELECT Id FROM Kategori WHERE IsletmeId = $i)",
                ("$f", kurus), ("$u", id), ("$i", isletmeId));
        islem.Commit();
        return null;
    }

    /// <summary>"125", "125,50", "1.250", "1.250,75", "₺ 99.90" → kuruş. Geçersizse null.</summary>
    public static long? FiyatOku(string? metin)
    {
        var s = new string((metin ?? "").Where(c => char.IsDigit(c) || c is ',' or '.').ToArray());
        if (s.Length == 0 || s.Length > 15) return null;
        if (s.Contains(','))
        {
            s = s.Replace(".", "").Replace(',', '.');
        }
        else if (s.Count(c => c == '.') == 1 && s.Length - s.IndexOf('.') - 1 is 1 or 2)
        {
            // "99.90" ondalık; "1.250" binlik ayracı
        }
        else s = s.Replace(".", "");
        if (!decimal.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var tl)) return null;
        var kurus = (long)Math.Round(tl * 100, MidpointRounding.AwayFromZero);
        return kurus is >= 0 and <= AzamiFiyat ? kurus : null;
    }

    public static string FiyatYaz(long kurus) =>
        kurus % 100 == 0 ? (kurus / 100).ToString(CultureInfo.InvariantCulture) : (kurus / 100m).ToString("0.00", new CultureInfo("tr-TR"));

    // ================= Masalar =================

    public IReadOnlyList<Masa> Masalar(long isletmeId)
    {
        using var b = db.Ac();
        using var k = Komut(b, "SELECT Id, IsletmeId, Ad, Anahtar FROM Masa WHERE IsletmeId = $i AND Aktif = 1 ORDER BY Sira, Id", ("$i", isletmeId));
        using var r = k.ExecuteReader();
        var l = new List<Masa>();
        while (r.Read()) l.Add(new Masa(r.GetInt64(0), r.GetInt64(1), r.GetString(2), r.GetString(3)));
        return l;
    }

    /// <summary>"adet" kadar masa ekler; adlar mevcut en büyük numaradan devam eder (1, 2, 3…).</summary>
    public string? MasaEkle(long isletmeId, int adet)
    {
        if (adet is < 1 or > 50) return "Tek seferde 1–50 masa eklenebilir.";
        using var b = db.Ac();
        var mevcut = Masalar(isletmeId);
        if (mevcut.Count + adet > AzamiMasa) return $"En fazla {AzamiMasa} masa olabilir.";
        var sonNo = mevcut.Select(m => int.TryParse(m.Ad, out var n) ? n : 0).DefaultIfEmpty(0).Max();
        var sonSira = Convert.ToInt64(Calistir(b, "SELECT COALESCE(MAX(Sira), 0) FROM Masa WHERE IsletmeId = $i", ("$i", isletmeId)));
        using var islem = b.BeginTransaction();
        for (var i = 1; i <= adet; i++)
            Calistir(b, "INSERT INTO Masa (IsletmeId, Ad, Anahtar, Sira) VALUES ($i, $a, $k, $s)",
                ("$i", isletmeId), ("$a", (sonNo + i).ToString()), ("$k", Anahtar.Uret(12)), ("$s", sonSira + i));
        islem.Commit();
        return null;
    }

    public string? MasaAdDegistir(long isletmeId, long masaId, string? ad)
    {
        if (MetinHatasi(ad, "Masa adı", 1, 20, out var temiz) is { } h) return h;
        using var b = db.Ac();
        return Etkilenen(b, "UPDATE Masa SET Ad = $a WHERE Id = $m AND IsletmeId = $i AND Aktif = 1 RETURNING Id",
            ("$a", temiz), ("$m", masaId), ("$i", isletmeId)) ? null : "Masa bulunamadı.";
    }

    /// <summary>Masanın QR'ını yeniler: eski QR artık çalışmaz (kart çalındı / kopyalandı).</summary>
    public bool MasaQrYenile(long isletmeId, long masaId)
    {
        using var b = db.Ac();
        return Etkilenen(b, "UPDATE Masa SET Anahtar = $k WHERE Id = $m AND IsletmeId = $i AND Aktif = 1 RETURNING Id",
            ("$k", Anahtar.Uret(12)), ("$m", masaId), ("$i", isletmeId));
    }

    /// <summary>Masa kaldırılır; geçmiş çağrılar silinsin diye satır silinir.</summary>
    public bool MasaSil(long isletmeId, long masaId)
    {
        using var b = db.Ac();
        return Etkilenen(b, "DELETE FROM Masa WHERE Id = $m AND IsletmeId = $i RETURNING Id", ("$m", masaId), ("$i", isletmeId));
    }

    // ================= İşletme bilgileri =================

    public string? BilgileriKaydet(long isletmeId, string? ad, string? acilis, string? kapanis)
    {
        if (MetinHatasi(ad, "İşletme adı", 2, 60, out var temiz) is { } h) return h;
        acilis = string.IsNullOrWhiteSpace(acilis) ? null : acilis.Trim();
        kapanis = string.IsNullOrWhiteSpace(kapanis) ? null : kapanis.Trim();
        if ((acilis is null) != (kapanis is null)) return "Açılış ve kapanış saatini birlikte yazın ya da ikisini de boş bırakın.";
        if (acilis is not null && (!SaatGecerli(acilis) || !SaatGecerli(kapanis!))) return "Saatleri 08:00 biçiminde yazın.";
        using var b = db.Ac();
        Calistir(b, "UPDATE Isletme SET Ad = $a, Acilis = $ac, Kapanis = $ka WHERE Id = $i",
            ("$a", temiz), ("$ac", acilis), ("$ka", kapanis), ("$i", isletmeId));
        return null;
    }

    /// <summary>Garson bağlantısını yeniler; eski bağlantıyla açık garson ekranları çalışmayı bırakır.</summary>
    public void GarsonAnahtariYenile(long isletmeId)
    {
        using var b = db.Ac();
        Calistir(b, "UPDATE Isletme SET GarsonAnahtari = $g WHERE Id = $i", ("$g", Anahtar.Uret(24)), ("$i", isletmeId));
    }

    private static bool SaatGecerli(string s) =>
        TimeOnly.TryParseExact(s, ["H:mm", "HH:mm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    // ================= Yardımcılar =================

    /// <summary>Bir satırı aynı gruptaki komşusuyla yer değiştirir (yon: -1 yukarı, +1 aşağı).</summary>
    private void Tasi(string tablo, string grup, long id, int yon, (string, object) grupParametresi)
    {
        using var b = db.Ac();
        using var islem = b.BeginTransaction();
        var sirali = new List<long>();
        using (var k = Komut(b, $"SELECT Id FROM {tablo} WHERE {grup} ORDER BY Sira, Id", grupParametresi))
        using (var r = k.ExecuteReader())
            while (r.Read()) sirali.Add(r.GetInt64(0));
        var i = sirali.IndexOf(id);
        var j = i + Math.Sign(yon);
        if (i < 0 || j < 0 || j >= sirali.Count) return;
        (sirali[i], sirali[j]) = (sirali[j], sirali[i]);
        for (var s = 0; s < sirali.Count; s++)
            Calistir(b, $"UPDATE {tablo} SET Sira = $s WHERE Id = $id", ("$s", s + 1), ("$id", sirali[s]));
        islem.Commit();
    }

    private static string? MetinHatasi(string? metin, string alan, int enAz, int enCok, out string temiz)
    {
        temiz = (metin ?? "").Trim();
        if (temiz.Length < enAz) return enAz == 1 ? $"{alan} boş olamaz." : $"{alan} en az {enAz} karakter olmalı.";
        return temiz.Length > enCok ? $"{alan} en fazla {enCok} karakter olabilir." : null;
    }

    private static SqliteCommand Komut(SqliteConnection b, string sql, params (string, object?)[] p)
    {
        var k = b.CreateCommand();
        k.CommandText = sql;
        foreach (var (ad, deger) in p) k.Parameters.AddWithValue(ad, deger ?? DBNull.Value);
        return k;
    }

    private static object? Calistir(SqliteConnection b, string sql, params (string, object?)[] p) => Veritabani.Calistir(b, sql, p);
    private static bool Etkilenen(SqliteConnection b, string sql, params (string, object?)[] p) => Calistir(b, sql, p) is not null;
    private static long Sayi(SqliteConnection b, string sql, long isletmeId, params (string, object?)[] ek) =>
        Convert.ToInt64(Calistir(b, sql, [("$i", isletmeId), .. ek]));
}
