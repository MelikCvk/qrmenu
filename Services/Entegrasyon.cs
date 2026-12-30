using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Microsoft.Data.Sqlite;

namespace QrMenu.Services;

public sealed record ApiAnahtarKaydi(long Id, string Ad, string Onek, long Olusturma, long? SonKullanim);

public sealed record SenkronKategori(string? Kod, string? Ad);
public sealed record SenkronSecenek(string? Ad, decimal? Fiyat);
public sealed record SenkronUrun(string? Kod, string? Kategori, string? Ad, decimal? Fiyat, string? Aciklama = null, bool? Gorunur = null,
    bool? Tukendi = null, List<SenkronSecenek>? Secenekler = null);
public sealed record SenkronIstegi(List<SenkronKategori>? Kategoriler, List<SenkronUrun>? Urunler, bool EksikleriGizle = false);
public sealed record SenkronSonucu(int Eklenen, int Guncellenen, int Gizlenen, int YeniKategori);
public sealed record UrunGuncelleme(decimal? Fiyat, bool? Gorunur, bool? Tukendi);
public sealed record StokSatiri(string? Kod, bool Tukendi);

public sealed record EntegrasyonUrun(long Id, string Kod, long KategoriId, string Ad, string Aciklama, long Fiyat, bool Gorunur, bool Tukendi,
    IReadOnlyList<Secenek> Secenekler);
public sealed record EntegrasyonKategori(long Id, string Kod, string Ad, IReadOnlyList<EntegrasyonUrun> Urunler);
public sealed record EntegrasyonKalemi(long? UrunId, string UrunKod, string Ad, string Secenek, int Adet, long BirimFiyat);
public sealed record EntegrasyonSiparisi(long Id, string Masa, string Durum, string Not, long Toplam, long Olusturma, long Guncelleme,
    IReadOnlyList<EntegrasyonKalemi> Kalemler);
public sealed record EntegrasyonCagrisi(long Id, string Masa, string Tur, string Durum, long Olusturma, long Guncelleme);

/// <summary>
/// Kasa programı (ÇevikPos vb.) entegrasyonu: işletmeye özel API anahtarı, kasadan menü/fiyat/stok senkronu,
/// kasanın masadan gelen sipariş ve çağrıları okuması. Ürün ve kategoriler kasadaki kodla (DisKod) eşlenir.
/// </summary>
public sealed class EntegrasyonDeposu(Veritabani db, TimeProvider zaman)
{
    public const string AnahtarOneki = "qrm_";
    public const int AzamiAnahtar = 5;
    public const int AzamiKod = 50;
    public const int AzamiSayfa = 200;
    private static readonly CultureInfo Tr = new("tr-TR");

    public static string Ozet(string anahtar) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(anahtar)));

    // ---------- API anahtarları ----------

    public IReadOnlyList<ApiAnahtarKaydi> Anahtarlar(long isletmeId)
    {
        using var b = db.Ac();
        using var k = Komut(b, "SELECT Id, Ad, Onek, Olusturma, SonKullanim FROM ApiAnahtari WHERE IsletmeId = $i ORDER BY Id", ("$i", isletmeId));
        using var r = k.ExecuteReader();
        var l = new List<ApiAnahtarKaydi>();
        while (r.Read()) l.Add(new(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetInt64(3), r.IsDBNull(4) ? null : r.GetInt64(4)));
        return l;
    }

    /// <summary>Yeni anahtar üretir; anahtarın kendisi yalnız burada döner (veritabanında özeti durur).</summary>
    public string? AnahtarOlustur(long isletmeId, string? ad, out string anahtar)
    {
        anahtar = "";
        var temiz = string.IsNullOrWhiteSpace(ad) ? "ÇevikPos" : ad.Trim();
        if (temiz.Length > 40) return "Anahtar adı en fazla 40 karakter olabilir.";
        using var b = db.Ac();
        if (Convert.ToInt32(Veritabani.Calistir(b, "SELECT COUNT(*) FROM ApiAnahtari WHERE IsletmeId = $i", ("$i", isletmeId))) >= AzamiAnahtar)
            return $"En fazla {AzamiAnahtar} anahtar oluşturulabilir. Kullanmadığınızı silin.";
        anahtar = AnahtarOneki + Anahtar.Uret(32);
        Veritabani.Calistir(b, "INSERT INTO ApiAnahtari (IsletmeId, Ad, Ozet, Onek, Olusturma) VALUES ($i, $a, $o, $on, $t)",
            ("$i", isletmeId), ("$a", temiz), ("$o", Ozet(anahtar)), ("$on", anahtar[..8]), ("$t", Saat.SimdiMs(zaman)));
        return null;
    }

    public bool AnahtarSil(long isletmeId, long id)
    {
        using var b = db.Ac();
        return Convert.ToInt32(Veritabani.Calistir(b, "DELETE FROM ApiAnahtari WHERE Id = $id AND IsletmeId = $i RETURNING 1", ("$id", id), ("$i", isletmeId))) == 1;
    }

    /// <summary>Anahtarın işletmesini döndürür; son kullanım dakikada en çok bir kez yazılır.</summary>
    public long? Dogrula(string? anahtar)
    {
        if (string.IsNullOrEmpty(anahtar) || anahtar.Length > 100 || !anahtar.StartsWith(AnahtarOneki, StringComparison.Ordinal)) return null;
        using var b = db.Ac();
        using var k = Komut(b, "SELECT Id, IsletmeId, SonKullanim FROM ApiAnahtari WHERE Ozet = $o", ("$o", Ozet(anahtar)));
        using var r = k.ExecuteReader();
        if (!r.Read()) return null;
        var (id, isletme, son) = (r.GetInt64(0), r.GetInt64(1), r.IsDBNull(2) ? 0 : r.GetInt64(2));
        r.Close();
        var simdi = Saat.SimdiMs(zaman);
        if (simdi - son > 60_000) Veritabani.Calistir(b, "UPDATE ApiAnahtari SET SonKullanim = $s WHERE Id = $id", ("$s", simdi), ("$id", id));
        return isletme;
    }

    // ---------- Webhook ayarı ----------

    public (string Adres, string Gizli) Webhook(long isletmeId)
    {
        using var b = db.Ac();
        using var k = Komut(b, "SELECT WebhookAdres, WebhookGizli FROM Isletme WHERE Id = $i", ("$i", isletmeId));
        using var r = k.ExecuteReader();
        return r.Read() ? (r.GetString(0), r.GetString(1)) : ("", "");
    }

    public static string? AdresHatasi(string adres)
    {
        if (adres.Length > 300) return "Adres en fazla 300 karakter olabilir.";
        if (!Uri.TryCreate(adres, UriKind.Absolute, out var u) || (u.Scheme != Uri.UriSchemeHttps && u.Scheme != Uri.UriSchemeHttp))
            return "Adres http:// ya da https:// ile başlayan tam bir adres olmalı.";
        if (u.IsLoopback || u.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || !string.IsNullOrEmpty(u.UserInfo))
            return "Bu adrese bildirim gönderilemez.";
        if (IPAddress.TryParse(u.Host.Trim('[', ']'), out var ip) && !WebhookGonderici.IzinliMi(ip))
            return "Yerel ağ adreslerine (192.168.x.x gibi) internetten bildirim gönderilemez. Kasanın internetten erişilen adresini yazın ya da webhook'u boş bırakıp kasanın siparişleri sorgulamasını kullanın.";
        return null;
    }

    /// <summary>Boş adres webhook'u kapatır. İmza anahtarı ilk kayıtta üretilir, sonra korunur.</summary>
    public string? WebhookKaydet(long isletmeId, string? adres)
    {
        var temiz = (adres ?? "").Trim();
        using var b = db.Ac();
        if (temiz.Length == 0)
        {
            Veritabani.Calistir(b, "UPDATE Isletme SET WebhookAdres = '', WebhookGizli = '' WHERE Id = $i", ("$i", isletmeId));
            return null;
        }
        if (AdresHatasi(temiz) is { } h) return h;
        Veritabani.Calistir(b, "UPDATE Isletme SET WebhookAdres = $a, WebhookGizli = CASE WHEN WebhookGizli = '' THEN $g ELSE WebhookGizli END WHERE Id = $i",
            ("$a", temiz), ("$g", YeniGizli()), ("$i", isletmeId));
        return null;
    }

    public void WebhookGizliYenile(long isletmeId)
    {
        using var b = db.Ac();
        Veritabani.Calistir(b, "UPDATE Isletme SET WebhookGizli = $g WHERE Id = $i AND WebhookAdres <> ''", ("$g", YeniGizli()), ("$i", isletmeId));
    }

    private static string YeniGizli() => "whsec_" + Anahtar.Uret(32);

    // ---------- Menü ----------

    public IReadOnlyList<EntegrasyonKategori> Menu(long isletmeId)
    {
        var bugun = Saat.Bugun(zaman);
        using var b = db.Ac();
        var urunler = new List<EntegrasyonUrun>();
        using (var k = Komut(b, """
            SELECT u.Id, u.DisKod, u.KategoriId, u.Ad, u.Aciklama, u.Fiyat, u.Gorunur, u.TukendiGun, u.Secenek
            FROM Urun u JOIN Kategori c ON c.Id = u.KategoriId WHERE c.IsletmeId = $i ORDER BY u.Sira, u.Id
            """, ("$i", isletmeId)))
        using (var r = k.ExecuteReader())
            while (r.Read())
                urunler.Add(new(r.GetInt64(0), r.GetString(1), r.GetInt64(2), r.GetString(3), r.GetString(4), r.GetInt64(5), r.GetInt64(6) == 1,
                    r.GetString(7) == bugun, Secenekler.Coz(r.GetString(8))));
        var sonuc = new List<EntegrasyonKategori>();
        using (var k = Komut(b, "SELECT Id, DisKod, Ad FROM Kategori WHERE IsletmeId = $i ORDER BY Sira, Id", ("$i", isletmeId)))
        using (var r = k.ExecuteReader())
            while (r.Read())
            {
                var id = r.GetInt64(0);
                sonuc.Add(new(id, r.GetString(1), r.GetString(2), urunler.Where(u => u.KategoriId == id).ToList()));
            }
        return sonuc;
    }

    public static long? Kurus(decimal? tl) =>
        tl is null ? null : decimal.Round(tl.Value * 100m, 0, MidpointRounding.AwayFromZero) is var k && k >= 0 && k <= PanelDeposu.AzamiFiyat ? (long)k : -1;

    private static string Kod(string? kod) => (kod ?? "").Trim();
    private static string Kucuk(string s) => s.Trim().ToLower(Tr);

    /// <summary>
    /// Kasadaki menüyü uygular. Önce hepsi doğrulanır; tek hata varsa hiçbir şey yazılmaz.
    /// Eşleme: kasa kodu (DisKod); kodu olmayan mevcut kayıt aynı adla bulunursa koda bağlanır (elle girilmiş menü kopyalanmaz).
    /// Gönderilmeyen alanlar (açıklama, görünürlük, seçenek) korunur. Ürün hiç silinmez; istenirse listede olmayanlar gizlenir.
    /// </summary>
    public List<string> Senkron(long isletmeId, SenkronIstegi istek, out SenkronSonucu sonuc)
    {
        sonuc = new(0, 0, 0, 0);
        var hatalar = new List<string>();
        var kategoriler = istek.Kategoriler ?? [];
        var urunler = istek.Urunler ?? [];
        if (kategoriler.Count == 0 && urunler.Count == 0) return ["Gönderilecek kategori ya da ürün yok."];
        if (kategoriler.Count > PanelDeposu.AzamiKategori) return [$"En fazla {PanelDeposu.AzamiKategori} kategori gönderilebilir."];
        if (urunler.Count > PanelDeposu.AzamiUrun) return [$"En fazla {PanelDeposu.AzamiUrun} ürün gönderilebilir."];

        var istekKategori = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var n = 0; n < kategoriler.Count; n++)
        {
            var (kod, ad) = (Kod(kategoriler[n].Kod), (kategoriler[n].Ad ?? "").Trim());
            var yer = $"kategoriler[{n}]";
            if (kod.Length is < 1 or > AzamiKod) hatalar.Add($"{yer}: kod 1–{AzamiKod} karakter olmalı.");
            else if (!istekKategori.TryAdd(kod, ad)) hatalar.Add($"{yer}: \"{kod}\" kodu iki kez gönderildi.");
            if (ad.Length is < 1 or > 40) hatalar.Add($"{yer}: ad 1–40 karakter olmalı.");
        }

        using var b = db.Ac();
        var mevcutKategori = new List<(long Id, string Kod, string Ad)>();
        using (var k = Komut(b, "SELECT Id, DisKod, Ad FROM Kategori WHERE IsletmeId = $i ORDER BY Sira, Id", ("$i", isletmeId)))
        using (var r = k.ExecuteReader())
            while (r.Read()) mevcutKategori.Add((r.GetInt64(0), r.GetString(1), r.GetString(2)));
        var dbKategoriKodlari = mevcutKategori.Where(c => c.Kod.Length > 0).Select(c => c.Kod).ToHashSet(StringComparer.Ordinal);

        var gorulenUrun = new HashSet<string>(StringComparer.Ordinal);
        var hazir = new List<(SenkronUrun U, string Kod, string Kategori, string Ad, long Fiyat, string? Aciklama, string? Secenek)>();
        for (var n = 0; n < urunler.Count && hatalar.Count < 50; n++)
        {
            var u = urunler[n];
            var yer = $"urunler[{n}]";
            var kod = Kod(u.Kod);
            var ad = (u.Ad ?? "").Trim();
            var kat = Kod(u.Kategori);
            if (kod.Length is < 1 or > AzamiKod) hatalar.Add($"{yer}: kod 1–{AzamiKod} karakter olmalı.");
            else if (!gorulenUrun.Add(kod)) hatalar.Add($"{yer}: \"{kod}\" kodu iki kez gönderildi.");
            if (ad.Length is < 1 or > 60) hatalar.Add($"{yer}: ad 1–60 karakter olmalı.");
            if (kat.Length == 0) hatalar.Add($"{yer}: kategori kodu gerekli.");
            else if (!istekKategori.ContainsKey(kat) && !dbKategoriKodlari.Contains(kat)) hatalar.Add($"{yer}: \"{kat}\" kategorisi yok; kategoriler listesinde gönderin.");
            var fiyat = Kurus(u.Fiyat);
            if (fiyat is null or < 0) hatalar.Add($"{yer}: fiyat 0 ile 1.000.000 TL arasında olmalı.");
            var aciklama = u.Aciklama?.Trim();
            if (aciklama is { Length: > 300 }) hatalar.Add($"{yer}: açıklama en fazla 300 karakter olabilir.");
            string? secenek = null;
            if (u.Secenekler is { } sl)
            {
                if (sl.Count > Secenekler.Azami) hatalar.Add($"{yer}: en fazla {Secenekler.Azami} seçenek olabilir.");
                var liste = new List<Secenek>();
                foreach (var s in sl)
                {
                    var sad = (s.Ad ?? "").Trim().Replace('\t', ' ').Replace('\n', ' ');
                    var sf = Kurus(s.Fiyat);
                    if (sad.Length is < 1 or > 20) hatalar.Add($"{yer}: seçenek adı 1–20 karakter olmalı.");
                    if (sf is null or < 0) hatalar.Add($"{yer}: seçenek fiyatı 0 ile 1.000.000 TL arasında olmalı.");
                    liste.Add(new(sad, sf ?? 0));
                }
                secenek = Secenekler.Yaz(liste);
            }
            hazir.Add((u, kod, kat, ad, fiyat ?? 0, aciklama, secenek));
        }
        if (hatalar.Count > 0) return hatalar.Take(50).ToList();

        using var islem = b.BeginTransaction();
        int yeniKategori = 0, eklenen = 0, guncellenen = 0, gizlenen = 0;
        var kategoriId = mevcutKategori.Where(c => c.Kod.Length > 0).ToDictionary(c => c.Kod, c => c.Id, StringComparer.Ordinal);
        var kodsuzKategori = new Dictionary<string, long>();
        foreach (var c in mevcutKategori.Where(c => c.Kod.Length == 0)) kodsuzKategori.TryAdd(Kucuk(c.Ad), c.Id);
        var kategoriSayisi = mevcutKategori.Count;
        foreach (var (kod, ad) in istekKategori)
        {
            if (kategoriId.TryGetValue(kod, out var id))
                Veritabani.Calistir(b, "UPDATE Kategori SET Ad = $a, AdEn = CASE WHEN Ad <> $a THEN '' ELSE AdEn END WHERE Id = $id", ("$a", ad), ("$id", id));
            else if (kodsuzKategori.Remove(Kucuk(ad), out id))
            {
                Veritabani.Calistir(b, "UPDATE Kategori SET DisKod = $k, Ad = $a WHERE Id = $id", ("$k", kod), ("$a", ad), ("$id", id));
                kategoriId[kod] = id;
            }
            else
            {
                if (++kategoriSayisi > PanelDeposu.AzamiKategori) return [$"En fazla {PanelDeposu.AzamiKategori} kategori olabilir."]; // geri alınır
                kategoriId[kod] = (long)Veritabani.Calistir(b, """
                    INSERT INTO Kategori (IsletmeId, Ad, DisKod, Sira) VALUES ($i, $a, $k, COALESCE((SELECT MAX(Sira) FROM Kategori WHERE IsletmeId = $i), 0) + 1)
                    RETURNING Id
                    """, ("$i", isletmeId), ("$a", ad), ("$k", kod))!;
                yeniKategori++;
            }
        }

        var urunId = new Dictionary<string, long>(StringComparer.Ordinal);
        var kodsuzUrun = new Dictionary<string, long>();
        var urunSayisi = 0;
        using (var k = Komut(b, "SELECT u.Id, u.DisKod, u.Ad FROM Urun u JOIN Kategori c ON c.Id = u.KategoriId WHERE c.IsletmeId = $i ORDER BY u.Id", ("$i", isletmeId)))
        using (var r = k.ExecuteReader())
            while (r.Read())
            {
                urunSayisi++;
                if (r.GetString(1).Length > 0) urunId.TryAdd(r.GetString(1), r.GetInt64(0));
                else kodsuzUrun.TryAdd(Kucuk(r.GetString(2)), r.GetInt64(0));
            }

        var bugun = Saat.Bugun(zaman);
        var dokunulan = new List<long>();
        foreach (var h in hazir)
        {
            var kat = kategoriId[h.Kategori];
            var tukendi = h.U.Tukendi is null ? null : h.U.Tukendi.Value ? bugun : "";
            if (urunId.TryGetValue(h.Kod, out var id) || kodsuzUrun.Remove(Kucuk(h.Ad), out id))
            {
                Veritabani.Calistir(b, """
                    UPDATE Urun SET
                        Sira = CASE WHEN KategoriId = $k THEN Sira ELSE COALESCE((SELECT MAX(Sira) FROM Urun WHERE KategoriId = $k), 0) + 1 END,
                        KategoriId = $k, DisKod = $d, Fiyat = $f,
                        AdEn = CASE WHEN Ad <> $a THEN '' ELSE AdEn END, Ad = $a,
                        AciklamaEn = CASE WHEN $c IS NOT NULL AND Aciklama <> $c THEN '' ELSE AciklamaEn END, Aciklama = COALESCE($c, Aciklama),
                        Gorunur = COALESCE($g, Gorunur), Secenek = COALESCE($s, Secenek), TukendiGun = COALESCE($t, TukendiGun)
                    WHERE Id = $id
                    """, ("$k", kat), ("$d", h.Kod), ("$f", h.Fiyat), ("$a", h.Ad), ("$c", h.Aciklama), ("$g", h.U.Gorunur is { } g ? (g ? 1 : 0) : null),
                    ("$s", h.Secenek), ("$t", tukendi), ("$id", id));
                guncellenen++;
            }
            else
            {
                if (++urunSayisi > PanelDeposu.AzamiUrun) return [$"En fazla {PanelDeposu.AzamiUrun} ürün olabilir."]; // geri alınır
                id = (long)Veritabani.Calistir(b, """
                    INSERT INTO Urun (KategoriId, Ad, Aciklama, Fiyat, Rozet, Not_, Gorunur, Alerjen, Secenek, AdEn, AciklamaEn, DisKod, TukendiGun, Sira)
                    VALUES ($k, $a, $c, $f, '', '', $g, '', $s, '', '', $d, $t, COALESCE((SELECT MAX(Sira) FROM Urun WHERE KategoriId = $k), 0) + 1)
                    RETURNING Id
                    """, ("$k", kat), ("$a", h.Ad), ("$c", h.Aciklama ?? ""), ("$f", h.Fiyat), ("$g", h.U.Gorunur == false ? 0 : 1),
                    ("$s", h.Secenek ?? ""), ("$d", h.Kod), ("$t", tukendi ?? ""))!;
                eklenen++;
            }
            urunId[h.Kod] = id;
            dokunulan.Add(id);
        }

        if (istek.EksikleriGizle && hazir.Count > 0)
            gizlenen = Degisen(b, $"""
                UPDATE Urun SET Gorunur = 0
                WHERE Gorunur = 1 AND KategoriId IN (SELECT Id FROM Kategori WHERE IsletmeId = $i) AND Id NOT IN ({string.Join(",", dokunulan)})
                """, ("$i", isletmeId));
        islem.Commit();
        sonuc = new(eklenen, guncellenen, gizlenen, yeniKategori);
        return [];
    }

    public EntegrasyonUrun? UrunBul(long isletmeId, string kod) =>
        Menu(isletmeId).SelectMany(c => c.Urunler).FirstOrDefault(u => u.Kod == kod);

    /// <summary>Tek ürünün fiyatı, görünürlüğü ya da "bugün tükendi" durumu.</summary>
    public string? UrunGuncelle(long isletmeId, string kod, UrunGuncelleme g)
    {
        var fiyat = Kurus(g.Fiyat);
        if (fiyat < 0) return "Fiyat 0 ile 1.000.000 TL arasında olmalı.";
        using var b = db.Ac();
        var n = Degisen(b, """
            UPDATE Urun SET Fiyat = COALESCE($f, Fiyat), Gorunur = COALESCE($g, Gorunur), TukendiGun = COALESCE($t, TukendiGun)
            WHERE DisKod = $d AND KategoriId IN (SELECT Id FROM Kategori WHERE IsletmeId = $i)
            """, ("$f", fiyat), ("$g", g.Gorunur is { } v ? (v ? 1 : 0) : null), ("$t", g.Tukendi is { } t ? (t ? Saat.Bugun(zaman) : "") : null),
            ("$d", Kod(kod)), ("$i", isletmeId));
        return n == 0 ? "Bu kodla ürün bulunamadı." : null;
    }

    /// <summary>Toplu "bugün tükendi" / yeniden satışta. Bulunamayan kodlar ayrıca döner.</summary>
    public (int Guncellenen, List<string> Bulunamayan) Stok(long isletmeId, IReadOnlyList<StokSatiri> satirlar)
    {
        var bugun = Saat.Bugun(zaman);
        var bulunamayan = new List<string>();
        var n = 0;
        using var b = db.Ac();
        using var islem = b.BeginTransaction();
        foreach (var s in satirlar.Take(PanelDeposu.AzamiUrun))
        {
            var kod = Kod(s.Kod);
            var etkilenen = kod.Length == 0 ? 0 : Degisen(b,
                "UPDATE Urun SET TukendiGun = $t WHERE DisKod = $d AND KategoriId IN (SELECT Id FROM Kategori WHERE IsletmeId = $i)",
                ("$t", s.Tukendi ? bugun : ""), ("$d", kod), ("$i", isletmeId));
            if (etkilenen == 0) bulunamayan.Add(kod);
            else n++;
        }
        islem.Commit();
        return (n, bulunamayan);
    }

    // ---------- Siparişler ve çağrılar ----------

    /// <summary>Yeni siparişler (sonra: son görülen sipariş no) ya da durumu değişenler (degisen: UTC ms).</summary>
    public IReadOnlyList<EntegrasyonSiparisi> Siparisler(long isletmeId, long sonra, long? degisen, int adet)
    {
        adet = Math.Clamp(adet, 1, AzamiSayfa);
        using var b = db.Ac();
        var kosul = degisen is null ? "s.Id > $s ORDER BY s.Id" : "s.Guncelleme > $g ORDER BY s.Guncelleme, s.Id";
        var satirlar = new List<(long Id, string Masa, string Durum, string Not, long Toplam, long Olusturma, long Guncelleme)>();
        using (var k = Komut(b, $"""
            SELECT s.Id, m.Ad, s.Durum, s.Not_, s.Toplam, s.Olusturma, s.Guncelleme
            FROM Siparis s JOIN Masa m ON m.Id = s.MasaId WHERE s.IsletmeId = $i AND {kosul} LIMIT $n
            """, ("$i", isletmeId), ("$s", sonra), ("$g", degisen ?? 0), ("$n", adet)))
        using (var r = k.ExecuteReader())
            while (r.Read()) satirlar.Add((r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetInt64(4), r.GetInt64(5), r.GetInt64(6)));
        if (satirlar.Count == 0) return [];
        var kalemler = satirlar.ToDictionary(s => s.Id, _ => new List<EntegrasyonKalemi>());
        using (var k = Komut(b, $"""
            SELECT k.SiparisId, k.UrunId, COALESCE(u.DisKod, ''), k.Ad, k.Secenek, k.Adet, k.BirimFiyat
            FROM SiparisKalem k LEFT JOIN Urun u ON u.Id = k.UrunId WHERE k.SiparisId IN ({string.Join(",", kalemler.Keys)}) ORDER BY k.Id
            """))
        using (var r = k.ExecuteReader())
            while (r.Read())
                kalemler[r.GetInt64(0)].Add(new(r.IsDBNull(1) ? null : r.GetInt64(1), r.GetString(2), r.GetString(3), r.GetString(4), r.GetInt32(5), r.GetInt64(6)));
        return satirlar.Select(s => new EntegrasyonSiparisi(s.Id, s.Masa, s.Durum, s.Not, s.Toplam, s.Olusturma, s.Guncelleme, kalemler[s.Id])).ToList();
    }

    public EntegrasyonSiparisi? Siparis(long isletmeId, long id) => Siparisler(isletmeId, id - 1, null, 1) is [{ } s] && s.Id == id ? s : null;

    public static readonly string[] KasaDurumlari = [SiparisDurumu.Hazirlaniyor, SiparisDurumu.Hazir, SiparisDurumu.Teslim, SiparisDurumu.Iptal];

    /// <summary>Kasadan sipariş durumu. Aynı duruma tekrar istek başarılı sayılır; kapanmış sipariş açılamaz.</summary>
    public (string? Hata, EntegrasyonSiparisi? Siparis) SiparisDurumu_(long isletmeId, long id, string? durum)
    {
        if (durum is null || !KasaDurumlari.Contains(durum)) return ($"Durum şunlardan biri olmalı: {string.Join(", ", KasaDurumlari)}.", null);
        var s = Siparis(isletmeId, id);
        if (s is null) return ("Sipariş bulunamadı.", null);
        if (s.Durum == durum) return (null, s);
        if (!SiparisDurumu.Acik(s.Durum)) return ("Bu sipariş zaten kapanmış.", s);
        using (var b = db.Ac())
            Veritabani.Calistir(b, "UPDATE Siparis SET Durum = $d, Guncelleme = $t WHERE Id = $id AND IsletmeId = $i",
                ("$d", durum), ("$t", Saat.SimdiMs(zaman)), ("$id", id), ("$i", isletmeId));
        return (null, Siparis(isletmeId, id));
    }

    public IReadOnlyList<EntegrasyonCagrisi> Cagrilar(long isletmeId, long sonra, int adet)
    {
        using var b = db.Ac();
        using var k = Komut(b, """
            SELECT c.Id, m.Ad, c.Tur, c.Durum, c.Olusturma, c.Guncelleme FROM Cagri c JOIN Masa m ON m.Id = c.MasaId
            WHERE c.IsletmeId = $i AND c.Id > $s ORDER BY c.Id LIMIT $n
            """, ("$i", isletmeId), ("$s", sonra), ("$n", Math.Clamp(adet, 1, AzamiSayfa)));
        using var r = k.ExecuteReader();
        var l = new List<EntegrasyonCagrisi>();
        while (r.Read()) l.Add(new(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetInt64(4), r.GetInt64(5)));
        return l;
    }

    /// <summary>Çağrıyı kapatır (garson masaya gitti). Kapalıysa da başarılı; yoksa null.</summary>
    public EntegrasyonCagrisi? CagriKapat(long isletmeId, long id)
    {
        using (var b = db.Ac())
            Veritabani.Calistir(b, "UPDATE Cagri SET Durum = 'tamam', Guncelleme = $t WHERE Id = $id AND IsletmeId = $i AND Durum IN ('bekliyor','yolda')",
                ("$t", Saat.SimdiMs(zaman)), ("$id", id), ("$i", isletmeId));
        return Cagrilar(isletmeId, id - 1, 1) is [{ } c] && c.Id == id ? c : null;
    }

    private static int Degisen(SqliteConnection b, string sql, params (string, object?)[] p)
    {
        using var k = Komut(b, sql, p);
        return k.ExecuteNonQuery();
    }

    private static SqliteCommand Komut(SqliteConnection b, string sql, params (string, object?)[] p)
    {
        var k = b.CreateCommand();
        k.CommandText = sql;
        foreach (var (ad, deger) in p) k.Parameters.AddWithValue(ad, deger ?? DBNull.Value);
        return k;
    }
}

/// <summary>API ve webhook'un ortak JSON biçimi (fiyatlar TL, zamanlar UTC Unix ms).</summary>
public static class EntegrasyonJson
{
    public static decimal Tl(long kurus) => kurus / 100m;

    public static object Urun(EntegrasyonUrun u) => new
    {
        id = u.Id, kod = u.Kod, ad = u.Ad, aciklama = u.Aciklama, fiyat = Tl(u.Fiyat), gorunur = u.Gorunur, tukendi = u.Tukendi,
        secenekler = u.Secenekler.Select(s => new { ad = s.Ad, fiyat = Tl(s.Fiyat) })
    };

    public static object Siparis(EntegrasyonSiparisi s) => new
    {
        id = s.Id, masa = s.Masa, durum = s.Durum, not = s.Not, toplam = Tl(s.Toplam), olusturma = s.Olusturma, guncelleme = s.Guncelleme,
        kalemler = s.Kalemler.Select(k => new
        {
            urunId = k.UrunId, urunKod = k.UrunKod, ad = k.Ad, secenek = k.Secenek, adet = k.Adet, birimFiyat = Tl(k.BirimFiyat), tutar = Tl(k.BirimFiyat * k.Adet)
        })
    };

    public static object Cagri(EntegrasyonCagrisi c) => new { id = c.Id, masa = c.Masa, tur = c.Tur, durum = c.Durum, olusturma = c.Olusturma, guncelleme = c.Guncelleme };
}

/// <summary>
/// Yeni sipariş ve çağrıyı işletmenin webhook adresine imzalı POST ile iletir (arka planda, 3 deneme).
/// Gövde HMAC-SHA256 ile imzalanır: "X-QrMenu-Imza: sha256=&lt;hex&gt;". Yerel ağ adreslerine bağlanılmaz.
/// Webhook iletilemese de kayıt kaybolmaz: kasa /api/v1/siparisler ile her zaman okuyabilir.
/// </summary>
/// <param name="isleyici">Yalnız testler için (sahte sunucu); uygulamada yerel ağa kapalı varsayılan kullanılır.</param>
public sealed class WebhookGonderici(EntegrasyonDeposu depo, ILogger<WebhookGonderici> log, HttpMessageHandler? isleyici = null) : BackgroundService
{
    public sealed record SonDurum(DateTimeOffset Zaman, bool Basarili, string Mesaj);
    private sealed record Is(long IsletmeId, string Olay, long KayitId);

    private readonly Channel<Is> _kuyruk = Channel.CreateBounded<Is>(new BoundedChannelOptions(1000) { FullMode = BoundedChannelFullMode.DropOldest });
    private readonly ConcurrentDictionary<long, SonDurum> _son = new();
    private readonly SemaphoreSlim _ayni = new(8);
    public TimeSpan[] Bekleme { get; init; } = [TimeSpan.Zero, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(30)];
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static readonly HttpMessageHandler Guvenli = new SocketsHttpHandler
    {
        ConnectCallback = GuvenliBaglan,
        AllowAutoRedirect = false,
        PooledConnectionLifetime = TimeSpan.FromMinutes(5),
        ConnectTimeout = TimeSpan.FromSeconds(5)
    };
    private readonly HttpClient Http = new(isleyici ?? Guvenli, disposeHandler: false) { Timeout = TimeSpan.FromSeconds(10) };

    public void SiparisYeni(long isletmeId, long siparisId) => _kuyruk.Writer.TryWrite(new(isletmeId, "siparis.yeni", siparisId));
    public void CagriYeni(long isletmeId, long cagriId) => _kuyruk.Writer.TryWrite(new(isletmeId, "cagri.yeni", cagriId));
    public SonDurum? Son(long isletmeId) => _son.GetValueOrDefault(isletmeId);

    protected override async Task ExecuteAsync(CancellationToken iptal)
    {
        await foreach (var i in _kuyruk.Reader.ReadAllAsync(iptal))
        {
            await _ayni.WaitAsync(iptal);
            _ = Task.Run(async () =>
            {
                try { await Isle(i, iptal); }
                catch (Exception e) when (e is not OperationCanceledException) { log.LogWarning(e, "Webhook işlenemedi ({Olay})", i.Olay); }
                finally { _ayni.Release(); }
            }, CancellationToken.None);
        }
    }

    private async Task Isle(Is i, CancellationToken iptal)
    {
        var (adres, gizli) = depo.Webhook(i.IsletmeId);
        if (adres.Length == 0) return;
        object? veri = i.Olay == "siparis.yeni"
            ? depo.Siparis(i.IsletmeId, i.KayitId) is { } s ? EntegrasyonJson.Siparis(s) : null
            : depo.Cagrilar(i.IsletmeId, i.KayitId - 1, 1) is [{ } c] && c.Id == i.KayitId ? EntegrasyonJson.Cagri(c) : null;
        if (veri is null) return;
        var govde = Govde(i.Olay, i.IsletmeId, veri);
        foreach (var bekle in Bekleme)
        {
            if (bekle > TimeSpan.Zero) await Task.Delay(bekle, iptal);
            if (await Gonder(i.IsletmeId, adres, gizli, i.Olay, govde, iptal)) return;
        }
    }

    /// <summary>Paneldeki "Deneme gönder": tek deneme, sonucu döner.</summary>
    public async Task<SonDurum> Dene(long isletmeId, CancellationToken iptal)
    {
        var (adres, gizli) = depo.Webhook(isletmeId);
        if (adres.Length == 0) return new(DateTimeOffset.UtcNow, false, "Önce webhook adresini kaydedin.");
        await Gonder(isletmeId, adres, gizli, "deneme", Govde("deneme", isletmeId, new { mesaj = "QR Menü bağlantı denemesi" }), iptal);
        return _son[isletmeId];
    }

    private static string Govde(string olay, long isletmeId, object veri) =>
        JsonSerializer.Serialize(new { olay, isletme = isletmeId, zaman = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), veri }, Json);

    public static string Imza(string gizli, string govde) =>
        "sha256=" + Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(gizli), Encoding.UTF8.GetBytes(govde)));

    private async Task<bool> Gonder(long isletmeId, string adres, string gizli, string olay, string govde, CancellationToken iptal)
    {
        try
        {
            using var istek = new HttpRequestMessage(HttpMethod.Post, adres) { Content = new StringContent(govde, Encoding.UTF8, "application/json") };
            istek.Headers.TryAddWithoutValidation("User-Agent", "QrMenu-Webhook/1");
            istek.Headers.Add("X-QrMenu-Olay", olay);
            istek.Headers.Add("X-QrMenu-Imza", Imza(gizli, govde));
            using var yanit = await Http.SendAsync(istek, iptal);
            var ok = yanit.IsSuccessStatusCode;
            _son[isletmeId] = new(DateTimeOffset.UtcNow, ok, ok ? $"{olay}: iletildi ({(int)yanit.StatusCode})" : $"{olay}: kasa {(int)yanit.StatusCode} yanıtı verdi");
            return ok;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or SocketException)
        {
            if (iptal.IsCancellationRequested) throw;
            _son[isletmeId] = new(DateTimeOffset.UtcNow, false, $"{olay}: adrese ulaşılamadı ({(e is TaskCanceledException ? "zaman aşımı" : e.Message)})");
            return false;
        }
    }

    /// <summary>İnternetteki adres mi? Yerel ağ, loopback, link-local, CGNAT ve çok noktaya yayın reddedilir (SSRF koruması).</summary>
    public static bool IzinliMi(IPAddress ip)
    {
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        if (IPAddress.IsLoopback(ip) || ip.Equals(IPAddress.Any) || ip.Equals(IPAddress.IPv6Any) || ip.Equals(IPAddress.Broadcast)) return false;
        if (ip.AddressFamily == AddressFamily.InterNetwork)
        {
            var b = ip.GetAddressBytes();
            return !(b[0] == 0 || b[0] == 10 || b[0] == 127 || (b[0] == 169 && b[1] == 254) || (b[0] == 172 && b[1] >= 16 && b[1] <= 31)
                || (b[0] == 192 && b[1] == 168) || (b[0] == 100 && b[1] >= 64 && b[1] <= 127) || b[0] >= 224);
        }
        if (ip.AddressFamily == AddressFamily.InterNetworkV6)
            return !(ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || ip.IsIPv6Multicast || ip.IsIPv6UniqueLocal);
        return false;
    }

    private static async ValueTask<Stream> GuvenliBaglan(SocketsHttpConnectionContext c, CancellationToken iptal)
    {
        var adresler = await Dns.GetHostAddressesAsync(c.DnsEndPoint.Host, iptal);
        var izinli = adresler.Where(IzinliMi).ToList();
        if (izinli.Count == 0) throw new HttpRequestException("yerel ağ adresine bağlanılmaz");
        var soket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await soket.ConnectAsync(izinli.ToArray(), c.DnsEndPoint.Port, iptal);
            return new NetworkStream(soket, ownsSocket: true);
        }
        catch
        {
            soket.Dispose();
            throw;
        }
    }
}
