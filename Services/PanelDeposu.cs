using System.Globalization;
using Microsoft.Data.Sqlite;

namespace QrMenu.Services;

public sealed record PanelUrun(long Id, long KategoriId, string Ad, string Aciklama, long Fiyat, string Rozet, string Not, bool Gorunur, string? Gorsel = null,
    string Alerjen = "", string Secenek = "", string AdEn = "", string AciklamaEn = "", string TukendiGun = "");
public sealed record PanelKategori(long Id, string Ad, IReadOnlyList<PanelUrun> Urunler, string AdEn = "", string Saat = "");
/// <summary>Ürünün ek bilgileri: kalori ve "yanında iyi gider" önerileri.</summary>
public sealed record UrunEki(int? Kalori, IReadOnlyList<long> Oneriler);
public sealed record UrunBilgisi(string Ad, string Aciklama, long Fiyat, string Rozet, string Not, bool Gorunur, long KategoriId,
    string Alerjen = "", string Secenek = "", string AdEn = "", string AciklamaEn = "");
public sealed record KampanyaBilgisi(string Baslik, string Aciklama, bool Aktif, string BaslikEn = "", string AciklamaEn = "");

/// <summary>
/// İşletme panelinin yazma işlemleri. HER sorgu işletme kimliğiyle sınırlıdır:
/// bir işletme başka işletmenin kategori, ürün ya da masasına dokunamaz (kimlik tahmin edilse bile).
/// </summary>
public sealed class PanelDeposu(Veritabani db)
{
    public const int AzamiKategori = 50;
    public const int AzamiUrun = 500;
    public const int AzamiMasa = 200;
    public const int AzamiKampanya = 10;
    public const long AzamiFiyat = 1_000_000_00; // 1 milyon TL (kuruş)

    // ================= Menü =================

    /// <summary>Panel için menü: gizli ürünler ve boş kategoriler dahil.</summary>
    public IReadOnlyList<PanelKategori> Menu(long isletmeId)
    {
        using var b = db.Ac();
        var kategoriler = new List<(long Id, string Ad, string AdEn, string Saat)>();
        using (var k = Komut(b, "SELECT Id, Ad, AdEn, Saat FROM Kategori WHERE IsletmeId = $i ORDER BY Sira, Id", ("$i", isletmeId)))
        using (var r = k.ExecuteReader())
            while (r.Read()) kategoriler.Add((r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3)));

        var urunler = new List<PanelUrun>();
        using (var k = Komut(b, """
            SELECT u.Id, u.KategoriId, u.Ad, u.Aciklama, u.Fiyat, u.Rozet, u.Not_, u.Gorunur, u.TukendiGun
            FROM Urun u JOIN Kategori c ON c.Id = u.KategoriId
            WHERE c.IsletmeId = $i ORDER BY u.Sira, u.Id
            """, ("$i", isletmeId)))
        using (var r = k.ExecuteReader())
            while (r.Read())
                urunler.Add(new PanelUrun(r.GetInt64(0), r.GetInt64(1), r.GetString(2), r.GetString(3), r.GetInt64(4),
                    r.GetString(5), r.GetString(6), r.GetInt64(7) == 1, TukendiGun: r.GetString(8)));

        return kategoriler.Select(c => new PanelKategori(c.Id, c.Ad, urunler.Where(u => u.KategoriId == c.Id).ToList(), c.AdEn, c.Saat)).ToList();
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

    public string? KategoriAdDegistir(long isletmeId, long kategoriId, string? ad, string? adEn = null)
    {
        if (MetinHatasi(ad, "Kategori adı", 1, 40, out var temiz) is { } h) return h;
        if (MetinHatasi(adEn, "İngilizce ad", 0, 40, out var temizEn) is { } h2) return h2;
        using var b = db.Ac();
        return Etkilenen(b, "UPDATE Kategori SET Ad = $a, AdEn = CASE WHEN Ad <> $a AND AdEn = $e THEN '' ELSE $e END WHERE Id = $k AND IsletmeId = $i RETURNING Id",
            ("$a", temiz), ("$e", temizEn), ("$k", kategoriId), ("$i", isletmeId)) ? null : "Kategori bulunamadı.";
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
            SELECT u.Id, u.KategoriId, u.Ad, u.Aciklama, u.Fiyat, u.Rozet, u.Not_, u.Gorunur, u.Gorsel, u.Alerjen, u.Secenek, u.AdEn, u.AciklamaEn, u.TukendiGun
            FROM Urun u JOIN Kategori c ON c.Id = u.KategoriId
            WHERE u.Id = $u AND c.IsletmeId = $i
            """, ("$u", urunId), ("$i", isletmeId));
        using var r = k.ExecuteReader();
        return r.Read()
            ? new PanelUrun(r.GetInt64(0), r.GetInt64(1), r.GetString(2), r.GetString(3), r.GetInt64(4), r.GetString(5), r.GetString(6), r.GetInt64(7) == 1, r.IsDBNull(8) ? null : r.GetString(8),
                r.GetString(9), r.GetString(10), r.GetString(11), r.GetString(12), r.GetString(13))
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
        if (MetinHatasi(u.AdEn, "İngilizce ad", 0, 60, out var adEn) is { } h5) return h5;
        if (MetinHatasi(u.AciklamaEn, "İngilizce açıklama", 0, 300, out var aciklamaEn) is { } h6) return h6;
        var alerjen = Alerjen.Temizle(u.Alerjen.Split(','));
        var secenekler = Secenekler.Coz(u.Secenek);
        if (secenekler.Count > Secenekler.Azami) return $"En fazla {Secenekler.Azami} seçenek eklenebilir.";
        foreach (var s in secenekler)
        {
            if (s.Ad.Trim().Length is < 1 or > 20) return "Seçenek adı 1–20 karakter olmalı.";
            if (s.Fiyat is < 0 or > AzamiFiyat) return "Seçenek fiyatı 0 ile 1.000.000 TL arasında olmalı.";
        }
        var secenek = Secenekler.Yaz(secenekler.Select(s => s with { Ad = s.Ad.Trim() }));

        using var b = db.Ac();
        // Hedef kategori de bu işletmenin olmalı
        if (Sayi(b, "SELECT COUNT(*) FROM Kategori WHERE Id = $k AND IsletmeId = $i", isletmeId, ("$k", u.KategoriId)) == 0)
            return "Kategori bulunamadı.";

        if (urunId is null)
        {
            if (Sayi(b, "SELECT COUNT(*) FROM Urun u JOIN Kategori c ON c.Id = u.KategoriId WHERE c.IsletmeId = $i", isletmeId) >= AzamiUrun)
                return $"En fazla {AzamiUrun} ürün eklenebilir.";
            kaydedilen = (long)Calistir(b, """
                INSERT INTO Urun (KategoriId, Ad, Aciklama, Fiyat, Rozet, Not_, Gorunur, Alerjen, Secenek, AdEn, AciklamaEn, Sira)
                VALUES ($k, $a, $c, $f, $r, $n, $g, $al, $se, $ae, $ce, COALESCE((SELECT MAX(Sira) FROM Urun WHERE KategoriId = $k), 0) + 1)
                RETURNING Id
                """, ("$k", u.KategoriId), ("$a", ad), ("$c", aciklama), ("$f", u.Fiyat), ("$r", rozet), ("$n", not), ("$g", u.Gorunur ? 1 : 0),
                ("$al", alerjen), ("$se", secenek), ("$ae", adEn), ("$ce", aciklamaEn))!;
            return null;
        }

        return Etkilenen(b, """
            UPDATE Urun SET KategoriId = $k, Ad = $a, Aciklama = $c, Fiyat = $f, Rozet = $r, Not_ = $n, Gorunur = $g,
                Alerjen = $al, Secenek = $se,
                -- Türkçe değişti, İngilizcesine elle dokunulmadı: eski çeviri silinir, otomatik yeniden çevrilir
                AdEn = CASE WHEN Ad <> $a AND AdEn = $ae THEN '' ELSE $ae END,
                AciklamaEn = CASE WHEN Aciklama <> $c AND AciklamaEn = $ce THEN '' ELSE $ce END,
                Sira = CASE WHEN KategoriId = $k THEN Sira ELSE COALESCE((SELECT MAX(Sira) FROM Urun WHERE KategoriId = $k), 0) + 1 END
            WHERE Id = $u AND KategoriId IN (SELECT Id FROM Kategori WHERE IsletmeId = $i)
            RETURNING Id
            """, ("$k", u.KategoriId), ("$a", ad), ("$c", aciklama), ("$f", u.Fiyat), ("$r", rozet), ("$n", not),
            ("$g", u.Gorunur ? 1 : 0), ("$u", urunId), ("$i", isletmeId),
            ("$al", alerjen), ("$se", secenek), ("$ae", adEn), ("$ce", aciklamaEn)) ? null : "Ürün bulunamadı.";
    }

    public const int AzamiOneri = 3;
    public const int AzamiKalori = 5000;

    public UrunEki UrunEk(long isletmeId, long urunId)
    {
        using var b = db.Ac();
        using var k = Komut(b, "SELECT u.Kalori, u.Oneri FROM Urun u JOIN Kategori c ON c.Id = u.KategoriId WHERE u.Id = $u AND c.IsletmeId = $i",
            ("$u", urunId), ("$i", isletmeId));
        using var r = k.ExecuteReader();
        return r.Read() ? new UrunEki(r.IsDBNull(0) ? null : (int)r.GetInt64(0), OneriCoz(r.GetString(1))) : new UrunEki(null, []);
    }

    public static IReadOnlyList<long> OneriCoz(string? kayit) =>
        (kayit ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(p => long.TryParse(p, out var n) ? n : 0).Where(n => n > 0).Distinct().Take(AzamiOneri).ToList();

    /// <summary>Kalori ve önerileri yazar. Öneriler yalnızca bu işletmenin başka ürünleri olabilir; geçersizleri sessizce atlanır.</summary>
    public string? UrunEkKaydet(long isletmeId, long urunId, int? kalori, IEnumerable<long> oneriler)
    {
        if (kalori is < 0 or > AzamiKalori) return $"Kalori 0 ile {AzamiKalori} kcal arasında olmalı.";
        using var b = db.Ac();
        var gecerli = new HashSet<long>();
        using (var k = Komut(b, "SELECT u.Id FROM Urun u JOIN Kategori c ON c.Id = u.KategoriId WHERE c.IsletmeId = $i", ("$i", isletmeId)))
        using (var r = k.ExecuteReader())
            while (r.Read()) gecerli.Add(r.GetInt64(0));
        var liste = oneriler.Where(o => o != urunId && gecerli.Contains(o)).Distinct().Take(AzamiOneri).ToList();
        return Etkilenen(b, "UPDATE Urun SET Kalori = $k, Oneri = $o WHERE Id = $u AND KategoriId IN (SELECT Id FROM Kategori WHERE IsletmeId = $i) RETURNING Id",
            ("$k", kalori), ("$o", string.Join(",", liste)), ("$u", urunId), ("$i", isletmeId)) ? null : "Ürün bulunamadı.";
    }

    /// <summary>Kategori saat aralığı: "08:00-12:00" ya da boş (her saat). Gece yarısını geçen aralık (22:00-03:00) geçerlidir.</summary>
    public string? KategoriSaatiKaydet(long isletmeId, long kategoriId, string? baslangic, string? bitis)
    {
        var bas = (baslangic ?? "").Trim();
        var bit = (bitis ?? "").Trim();
        string saat;
        if (bas.Length == 0 && bit.Length == 0) saat = "";
        else
        {
            if (!KategoriSaati.SaatGecerli(bas) || !KategoriSaati.SaatGecerli(bit)) return "Saatleri 08:00 biçiminde yazın ya da ikisini de boş bırakın.";
            if (bas == bit) return "Başlangıç ve bitiş saati aynı olamaz.";
            saat = $"{bas}-{bit}";
        }
        using var b = db.Ac();
        return Etkilenen(b, "UPDATE Kategori SET Saat = $s WHERE Id = $k AND IsletmeId = $i RETURNING Id", ("$s", saat), ("$k", kategoriId), ("$i", isletmeId))
            ? null : "Kategori bulunamadı.";
    }

    /// <summary>Demo kopyasında öneri kimliklerini yeni ürünlere çevirir (aynı kategori sırası + aynı ürün adı).</summary>
    internal static void OnerileriEsle(SqliteConnection b, long eskiIsletme, long yeniIsletme)
    {
        var esle = new Dictionary<long, long>();
        using (var k = b.CreateCommand())
        {
            k.CommandText = """
                SELECT o.Id, n.Id FROM Urun o
                JOIN Kategori oc ON oc.Id = o.KategoriId AND oc.IsletmeId = $e
                JOIN Kategori nc ON nc.IsletmeId = $y AND nc.Ad = oc.Ad AND nc.Sira = oc.Sira
                JOIN Urun n ON n.KategoriId = nc.Id AND n.Ad = o.Ad
                """;
            k.Parameters.AddWithValue("$e", eskiIsletme);
            k.Parameters.AddWithValue("$y", yeniIsletme);
            using var r = k.ExecuteReader();
            while (r.Read()) esle.TryAdd(r.GetInt64(0), r.GetInt64(1));
        }
        var guncelle = new List<(long Id, string Oneri)>();
        using (var k = b.CreateCommand())
        {
            k.CommandText = "SELECT u.Id, u.Oneri FROM Urun u JOIN Kategori c ON c.Id = u.KategoriId WHERE c.IsletmeId = $y AND u.Oneri <> ''";
            k.Parameters.AddWithValue("$y", yeniIsletme);
            using var r = k.ExecuteReader();
            while (r.Read())
                guncelle.Add((r.GetInt64(0), string.Join(",", OneriCoz(r.GetString(1)).Where(esle.ContainsKey).Select(o => esle[o]))));
        }
        foreach (var (id, oneri) in guncelle) Veritabani.Calistir(b, "UPDATE Urun SET Oneri = $o WHERE Id = $u", ("$o", oneri), ("$u", id));
    }

    /// <summary>
    /// Yapıştırılan listeyi tek seferde ekler (bkz. <see cref="TopluMenu"/>). Kategori yoksa açılır; aynı kategoride aynı adlı
    /// ürün varsa fiyatı ve porsiyonları güncellenir. Bir satır bile hatalıysa hiçbir şey kaydedilmez.
    /// </summary>
    public (List<string> Hatalar, int Eklenen, int Guncellenen, int YeniKategori) TopluEkle(long isletmeId, string? metin)
    {
        var (urunler, hatalar) = TopluMenu.Coz(metin);
        if (hatalar.Count > 0) return (hatalar, 0, 0, 0);
        if (urunler.Count == 0) return (["Listede ürün yok. Örnekteki gibi önce \"# Kategori\", altına \"Ürün adı fiyat\" yazın."], 0, 0, 0);

        var tr = new CultureInfo("tr-TR");
        string Anahtar(string s) => s.Trim().ToLower(tr);
        using var b = db.Ac();
        using var islem = b.BeginTransaction();

        var kategoriler = new Dictionary<string, long>();
        using (var k = Komut(b, "SELECT Id, Ad FROM Kategori WHERE IsletmeId = $i ORDER BY Sira, Id", ("$i", isletmeId)))
        using (var r = k.ExecuteReader())
            while (r.Read()) kategoriler.TryAdd(Anahtar(r.GetString(1)), r.GetInt64(0));
        var yeniKategoriler = urunler.Select(u => u.Kategori).DistinctBy(Anahtar).Where(a => !kategoriler.ContainsKey(Anahtar(a))).ToList();
        if (kategoriler.Count + yeniKategoriler.Count > AzamiKategori)
            return ([$"En fazla {AzamiKategori} kategori olabilir (şu an {kategoriler.Count}, listede {yeniKategoriler.Count} yeni)."], 0, 0, 0);

        var mevcut = new Dictionary<(long, string), long>();
        using (var k = Komut(b, "SELECT u.Id, u.KategoriId, u.Ad FROM Urun u JOIN Kategori c ON c.Id = u.KategoriId WHERE c.IsletmeId = $i", ("$i", isletmeId)))
        using (var r = k.ExecuteReader())
            while (r.Read()) mevcut.TryAdd((r.GetInt64(1), Anahtar(r.GetString(2))), r.GetInt64(0));
        var urunSayisi = mevcut.Count;

        foreach (var ad in yeniKategoriler)
            kategoriler[Anahtar(ad)] = (long)Calistir(b, """
                INSERT INTO Kategori (IsletmeId, Ad, Sira)
                VALUES ($i, $a, COALESCE((SELECT MAX(Sira) FROM Kategori WHERE IsletmeId = $i), 0) + 1)
                RETURNING Id
                """, ("$i", isletmeId), ("$a", ad))!;

        int eklenen = 0, guncellenen = 0;
        foreach (var u in urunler)
        {
            var kat = kategoriler[Anahtar(u.Kategori)];
            var secenek = Secenekler.Yaz(u.Secenekler);
            if (mevcut.TryGetValue((kat, Anahtar(u.Ad)), out var id))
            {
                Calistir(b, "UPDATE Urun SET Fiyat = $f, Secenek = $s, Aciklama = CASE WHEN $c = '' THEN Aciklama ELSE $c END WHERE Id = $u",
                    ("$f", u.Fiyat), ("$s", secenek), ("$c", u.Aciklama), ("$u", id));
                guncellenen++;
                continue;
            }
            if (++urunSayisi > AzamiUrun) return ([$"En fazla {AzamiUrun} ürün olabilir."], 0, 0, 0); // islem Commit edilmeden kapanır: geri alınır
            mevcut[(kat, Anahtar(u.Ad))] = (long)Calistir(b, """
                INSERT INTO Urun (KategoriId, Ad, Aciklama, Fiyat, Rozet, Not_, Gorunur, Alerjen, Secenek, AdEn, AciklamaEn, Sira)
                VALUES ($k, $a, $c, $f, '', '', 1, '', $s, '', '', COALESCE((SELECT MAX(Sira) FROM Urun WHERE KategoriId = $k), 0) + 1)
                RETURNING Id
                """, ("$k", kat), ("$a", u.Ad), ("$c", u.Aciklama), ("$f", u.Fiyat), ("$s", secenek))!;
            eklenen++;
        }
        islem.Commit();
        return ([], eklenen, guncellenen, yeniKategoriler.Count);
    }

    /// <summary>Ürün fotoğrafını değiştirir (null: kaldırır). Eski dosyayı temizlik siler.</summary>
    public bool UrunGorseli(long isletmeId, long urunId, string? dosya)
    {
        using var b = db.Ac();
        return Etkilenen(b, "UPDATE Urun SET Gorsel = $d, GorselKaynak = '' WHERE Id = $u AND KategoriId IN (SELECT Id FROM Kategori WHERE IsletmeId = $i) RETURNING Id",
            ("$d", dosya), ("$u", urunId), ("$i", isletmeId));
    }

    /// <summary>Hazır görsel havuzundan seçilen fotoğraf: dosya + menüde görünecek kaynak satırı.</summary>
    public bool UrunGorseli(long isletmeId, long urunId, string dosya, string kaynak)
    {
        using var b = db.Ac();
        return Etkilenen(b, "UPDATE Urun SET Gorsel = $d, GorselKaynak = $k WHERE Id = $u AND KategoriId IN (SELECT Id FROM Kategori WHERE IsletmeId = $i) RETURNING Id",
            ("$d", dosya), ("$k", kaynak), ("$u", urunId), ("$i", isletmeId));
    }

    public string? GorunumKaydet(long isletmeId, string? sablon, string? renk)
    {
        if (!Tema.SablonVar(sablon) || !Tema.RenkVar(renk) || renk == Tema.OzelRenkKodu) return "Geçersiz şablon ya da renk.";
        using var b = db.Ac();
        Calistir(b, "UPDATE Isletme SET Sablon = $s, Renk = $r WHERE Id = $i", ("$s", sablon), ("$r", renk), ("$i", isletmeId));
        return null;
    }

    /// <summary>Şablon, renk (hazır ya da "ozel" + hex) ve başlık yazı tipi ('' = şablonun kendi yazısı).</summary>
    public string? GorunumKaydet(long isletmeId, string? sablon, string? renk, string? ozelRenk, string? yazi)
    {
        if (!Tema.SablonVar(sablon) || !Tema.RenkVar(renk)) return "Geçersiz şablon ya da renk.";
        var hex = Tema.OzelRenkTemizle(ozelRenk);
        if (renk == Tema.OzelRenkKodu && hex is null) return "Özel renk için bir renk seçin.";
        if (!string.IsNullOrEmpty(yazi) && !Tema.YaziVar(yazi)) return "Geçersiz yazı tipi.";
        using var b = db.Ac();
        Calistir(b, "UPDATE Isletme SET Sablon = $s, Renk = $r, OzelRenk = $o, Yazi = $y WHERE Id = $i",
            ("$s", sablon), ("$r", renk), ("$o", hex ?? ""), ("$y", yazi ?? ""), ("$i", isletmeId));
        return null;
    }

    // ================= Kampanyalar =================

    public IReadOnlyList<Kampanya> Kampanyalar(long isletmeId)
    {
        using var b = db.Ac();
        using var k = Komut(b, "SELECT Id, Baslik, Aciklama, Gorsel, Aktif, BaslikEn, AciklamaEn FROM Kampanya WHERE IsletmeId = $i ORDER BY Sira, Id", ("$i", isletmeId));
        using var r = k.ExecuteReader();
        var sonuc = new List<Kampanya>();
        while (r.Read())
            sonuc.Add(new Kampanya(r.GetInt64(0), r.GetString(1), r.GetString(2), r.IsDBNull(3) ? null : r.GetString(3), r.GetInt64(4) == 1, r.GetString(5), r.GetString(6)));
        return sonuc;
    }

    public Kampanya? Kampanya(long isletmeId, long id) => Kampanyalar(isletmeId).FirstOrDefault(k => k.Id == id);

    public string? KampanyaKaydet(long isletmeId, long? id, KampanyaBilgisi k, out long kaydedilen)
    {
        kaydedilen = id ?? 0;
        if (MetinHatasi(k.Baslik, "Başlık", 1, 50, out var baslik) is { } h1) return h1;
        if (MetinHatasi(k.Aciklama, "Açıklama", 0, 140, out var aciklama) is { } h2) return h2;
        if (MetinHatasi(k.BaslikEn, "İngilizce başlık", 0, 50, out var baslikEn) is { } h3) return h3;
        if (MetinHatasi(k.AciklamaEn, "İngilizce açıklama", 0, 140, out var aciklamaEn) is { } h4) return h4;
        using var b = db.Ac();
        if (id is null)
        {
            if (Sayi(b, "SELECT COUNT(*) FROM Kampanya WHERE IsletmeId = $i", isletmeId) >= AzamiKampanya)
                return $"En fazla {AzamiKampanya} kampanya eklenebilir.";
            kaydedilen = (long)Calistir(b, """
                INSERT INTO Kampanya (IsletmeId, Baslik, Aciklama, BaslikEn, AciklamaEn, Aktif, Sira)
                VALUES ($i, $b, $a, $be, $ae, $ak, COALESCE((SELECT MAX(Sira) FROM Kampanya WHERE IsletmeId = $i), 0) + 1)
                RETURNING Id
                """, ("$i", isletmeId), ("$b", baslik), ("$a", aciklama), ("$be", baslikEn), ("$ae", aciklamaEn), ("$ak", k.Aktif ? 1 : 0))!;
            return null;
        }
        return Etkilenen(b, """
            UPDATE Kampanya SET Baslik = $b, Aciklama = $a, Aktif = $ak,
                BaslikEn = CASE WHEN Baslik <> $b AND BaslikEn = $be THEN '' ELSE $be END,
                AciklamaEn = CASE WHEN Aciklama <> $a AND AciklamaEn = $ae THEN '' ELSE $ae END
            WHERE Id = $k AND IsletmeId = $i RETURNING Id
            """, ("$b", baslik), ("$a", aciklama), ("$be", baslikEn), ("$ae", aciklamaEn), ("$ak", k.Aktif ? 1 : 0), ("$k", id), ("$i", isletmeId))
            ? null : "Kampanya bulunamadı.";
    }

    public bool KampanyaGorseli(long isletmeId, long id, string? dosya)
    {
        using var b = db.Ac();
        return Etkilenen(b, "UPDATE Kampanya SET Gorsel = $d WHERE Id = $k AND IsletmeId = $i RETURNING Id", ("$d", dosya), ("$k", id), ("$i", isletmeId));
    }

    public bool KampanyaSil(long isletmeId, long id)
    {
        using var b = db.Ac();
        return Etkilenen(b, "DELETE FROM Kampanya WHERE Id = $k AND IsletmeId = $i RETURNING Id", ("$k", id), ("$i", isletmeId));
    }

    public void KampanyaTasi(long isletmeId, long id, int yon) => Tasi("Kampanya", "IsletmeId = $i", id, yon, ("$i", isletmeId));

    /// <summary>İngilizce menü düğmesi ve kapaktaki İngilizce karşılama yazısı.</summary>
    public string? DilKaydet(long isletmeId, bool ingilizce, string? karsilamaEn)
    {
        if (MetinHatasi(karsilamaEn, "İngilizce karşılama yazısı", 0, KarsilamaSiniri, out var temiz) is { } h) return h;
        using var b = db.Ac();
        Calistir(b, "UPDATE Isletme SET Ingilizce = $e, KarsilamaEn = $k WHERE Id = $i", ("$e", ingilizce ? 1 : 0), ("$k", temiz), ("$i", isletmeId));
        return null;
    }

    /// <summary>Menünün ek dilleri (İngilizce hariç). Bilinmeyen kodlar atılır; boş liste ek dilleri kapatır.</summary>
    public void EkDilKaydet(long isletmeId, IEnumerable<string?>? diller)
    {
        using var b = db.Ac();
        Calistir(b, "UPDATE Isletme SET EkDiller = $d WHERE Id = $i", ("$d", MenuDili.Temizle(diller)), ("$i", isletmeId));
    }

    public const int YorumAdresiSiniri = 500;

    /// <summary>
    /// Google yorum bağlantısı: menünün sonunda "Google'da değerlendir" düğmesi çıkar. Boşsa düğme yok.
    /// Yalnızca Google adresleri kabul edilir (misafiri başka bir siteye yönlendirmek için kullanılamasın).
    /// </summary>
    public static string? YorumAdresiHatasi(string? girilen, out string temiz)
    {
        temiz = (girilen ?? "").Trim();
        if (temiz.Length == 0) return null;
        if (temiz.Length > YorumAdresiSiniri) return "Bağlantı çok uzun.";
        if (!temiz.Contains("://")) temiz = "https://" + temiz;
        if (!Uri.TryCreate(temiz, UriKind.Absolute, out var u) || (u.Scheme != "https" && u.Scheme != "http"))
            return "Geçerli bir bağlantı yapıştırın (ör. https://g.page/r/.../review).";
        var h = u.IdnHost.ToLowerInvariant();
        static bool Alan(string host, string kok) => host == kok || host.EndsWith("." + kok, StringComparison.Ordinal);
        if (!(Alan(h, "g.page") || Alan(h, "goo.gl") || h == "g.co" || Alan(h, "google.com") || Alan(h, "google.com.tr")))
            return "Yalnızca Google bağlantısı eklenebilir (g.page, maps.app.goo.gl ya da google.com).";
        temiz = new UriBuilder(u) { Scheme = "https", Port = -1 }.Uri.AbsoluteUri;
        return null;
    }

    public string? GoogleYorumKaydet(long isletmeId, string? adres)
    {
        if (YorumAdresiHatasi(adres, out var temiz) is { } h) return h;
        using var b = db.Ac();
        Calistir(b, "UPDATE Isletme SET GoogleYorum = $g WHERE Id = $i", ("$g", temiz), ("$i", isletmeId));
        return null;
    }

    /// <summary>Masadaki garson çağır / hesap iste düğmeleri açık mı.</summary>
    public void CagriKaydet(long isletmeId, bool acik)
    {
        using var b = db.Ac();
        Calistir(b, "UPDATE Isletme SET CagriAcik = $a WHERE Id = $i", ("$a", acik ? 1 : 0), ("$i", isletmeId));
    }

    public const int KarsilamaSiniri = 120;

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

    /// <summary>Kapak videosu ve ilk karesi (afiş); ikisi birlikte değişir, null ikisini de kaldırır.</summary>
    public void KapakVideoKaydet(long isletmeId, string? video, string? afis)
    {
        using var b = db.Ac();
        Calistir(b, "UPDATE Isletme SET KapakVideo = $v, KapakAfis = $a WHERE Id = $i", ("$v", video), ("$a", video is null ? null : afis), ("$i", isletmeId));
    }

    /// <summary>Kapakta "Menüyü görüntüle" yerine kategori düğmeleri.</summary>
    public void KapakKategoriKaydet(long isletmeId, bool acik)
    {
        using var b = db.Ac();
        Calistir(b, "UPDATE Isletme SET KapakKategori = $k WHERE Id = $i", ("$k", acik ? 1 : 0), ("$i", isletmeId));
    }

    /// <summary>Menüdeki iletişim ve sosyal medya düğmeleri.</summary>
    public void IletisimKaydet(long isletmeId, IletisimBilgisi bilgi)
    {
        using var b = db.Ac();
        Calistir(b, "UPDATE Isletme SET Iletisim = $d WHERE Id = $i", ("$d", bilgi.Yaz()), ("$i", isletmeId));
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

    /// <summary>"Bugün tükendi" aç/kapa: bugün işaretliyse kaldırır, değilse bugünün tarihini yazar.</summary>
    public bool UrunTukendi(long isletmeId, long urunId, string bugun)
    {
        using var b = db.Ac();
        return Etkilenen(b, """
            UPDATE Urun SET TukendiGun = CASE WHEN TukendiGun = $g THEN '' ELSE $g END
            WHERE Id = $u AND KategoriId IN (SELECT Id FROM Kategori WHERE IsletmeId = $i) RETURNING Id
            """, ("$g", bugun), ("$u", urunId), ("$i", isletmeId));
    }

    /// <summary>
    /// Toplu fiyat değişimi: yüzde ve/veya tutar (kuruş), tüm menüye ya da bir kategoriye. Porsiyon fiyatları da değişir.
    /// Yuvarlama (kuruş; 500 = ₺5'in katına) sonuca uygulanır. Fiyatı 0 olan ürüne dokunulmaz.
    /// </summary>
    public string? TopluFiyat(long isletmeId, long? kategoriId, decimal yuzde, long tutar, long yuvarla, out int degisen)
    {
        degisen = 0;
        if (yuzde == 0 && tutar == 0) return "Bir yüzde ya da tutar girin.";
        if (yuzde is < -90 or > 300) return "Yüzde −90 ile 300 arasında olmalı.";
        if (Math.Abs(tutar) > 10_000_00) return "Tutar en fazla ₺10.000 olabilir.";
        if (yuvarla is < 0 or > 100_00) return "Geçersiz yuvarlama.";
        long Hesapla(long f)
        {
            if (f <= 0) return f;
            var y = f * (1 + yuzde / 100m) + tutar;
            var sonuc = yuvarla > 1 ? (long)Math.Round(y / yuvarla, MidpointRounding.AwayFromZero) * yuvarla : (long)Math.Round(y, MidpointRounding.AwayFromZero);
            return Math.Clamp(sonuc, 0, AzamiFiyat);
        }
        using var b = db.Ac();
        using var islem = b.BeginTransaction();
        var liste = new List<(long Id, long Fiyat, string Secenek)>();
        using (var k = Komut(b, """
            SELECT u.Id, u.Fiyat, u.Secenek FROM Urun u JOIN Kategori c ON c.Id = u.KategoriId
            WHERE c.IsletmeId = $i AND ($k IS NULL OR c.Id = $k)
            """, ("$i", isletmeId), ("$k", (object?)kategoriId ?? DBNull.Value)))
        using (var r = k.ExecuteReader())
            while (r.Read()) liste.Add((r.GetInt64(0), r.GetInt64(1), r.GetString(2)));
        foreach (var (id, fiyat, secenek) in liste)
        {
            var secenekler = Secenekler.Coz(secenek);
            var yeniSecenek = secenekler.Count == 0 ? secenek : Secenekler.Yaz(secenekler.Select(s => s with { Fiyat = Hesapla(s.Fiyat) }));
            var yeni = Hesapla(fiyat);
            if (yeni == fiyat && yeniSecenek == secenek) continue;
            Calistir(b, "UPDATE Urun SET Fiyat = $f, Secenek = $s WHERE Id = $u", ("$f", yeni), ("$s", yeniSecenek), ("$u", id));
            degisen++;
        }
        islem.Commit();
        return null;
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
        if ((metin ?? "").Contains('-') || (metin ?? "").Contains('−')) return null; // eksi fiyat: sessizce artıya çevirme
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
