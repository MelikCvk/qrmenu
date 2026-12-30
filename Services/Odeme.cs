using System.Globalization;
using System.Text.RegularExpressions;

namespace QrMenu.Services;

/// <summary>Paket fiyatları ve havale bilgileri (SistemAyari tablosu, Yönetim → Ödemeler).</summary>
public sealed record OdemeBilgisi(bool Acik, long Aylik, long Yillik, string Iban, string Alici, string Banka, string Not)
{
    /// <summary>Paket sayfasında havale bilgisi gösterilebilir mi?</summary>
    public bool Hazir => Acik && Iban.Length > 0 && Alici.Length > 0 && (Aylik > 0 || Yillik > 0);

    public long Fiyat(string paket) => paket == OdemePaketi.Yillik ? Yillik : Aylik;

    /// <summary>IBAN'ı 4'erli gruplar: "TR12 0006 ...".</summary>
    public string IbanGrupla => string.Join(' ', Enumerable.Range(0, (Iban.Length + 3) / 4).Select(i => Iban.Substring(i * 4, Math.Min(4, Iban.Length - i * 4))));
}

public static class OdemePaketi
{
    public const string Aylik = "aylik";
    public const string Yillik = "yillik";
    public static bool Gecerli(string? p) => p is Aylik or Yillik;
    public static string Ad(string p) => p == Yillik ? "Yıllık" : "Aylık";
    public static TimeSpan Sure(string p) => p == Yillik ? TimeSpan.FromDays(365) : TimeSpan.FromDays(30);
}

public sealed record OdemeBildirimi(long Id, long IsletmeId, string Paket, long Tutar, string Gonderen, string Not, long Olusturma, string Durum, string Sonuc, long? Islem,
    string IsletmeAdi = "", string Slug = "", string Kupon = "", long Indirim = 0);

/// <summary>İndirim kuponu (Yönetim → Ödemeler). <c>Deger</c>: yüzde (1–90) ya da kuruş.</summary>
public sealed record Kupon(long Id, string Kod, string Tur, long Deger, string Paket, long? SonTarih, long? Sinir, bool Aktif, int Kullanim)
{
    public string Aciklama => (Tur == "tutar" ? $"{Saat.Fiyat(Deger)} indirim" : $"%{Deger} indirim")
        + (Paket.Length > 0 ? $" · yalnız {OdemePaketi.Ad(Paket).ToLowerInvariant()}" : "");
    /// <summary>İndirim tutarı (kuruş); fiyatın en fazla %90'ı, kalan en az 1 ₺.</summary>
    public long Indirim(long fiyat)
    {
        var i = Tur == "tutar" ? Deger : fiyat * Deger / 100;
        return Math.Max(0, Math.Min(i, Math.Min(fiyat * 9 / 10, fiyat - 100)));
    }
}

public static class OdemeDurumu
{
    public const string Bekliyor = "bekliyor";
    public const string Onaylandi = "onaylandi";
    public const string Reddedildi = "reddedildi";
    public static string Ad(string d) => d switch { Onaylandi => "Onaylandı", Reddedildi => "Reddedildi", _ => "Kontrol ediliyor" };
}

/// <summary>
/// Paketim: işletme havale/EFT yapıp "ödemeyi yaptım" der, yönetici hesabı kontrol edip onaylar; onayda süre
/// bugünden ya da mevcut bitişten (hangisi ileriyse) 30 / 365 gün uzar. Online kart ödemesi (iyzico/PayTR) şirket
/// kurulunca aynı bildirim kaydına bağlanacak şekilde tasarlandı.
/// </summary>
public sealed partial class OdemeDeposu(Veritabani db, HesapDeposu hesaplar, TimeProvider zaman)
{
    public const long VarsayilanAylik = 500_00;
    public const long VarsayilanYillik = 4_990_00;

    [GeneratedRegex(@"^TR\d{24}$")]
    private static partial Regex IbanBicimi();

    public OdemeBilgisi Bilgi()
    {
        using var b = db.Ac();
        var d = new Dictionary<string, string>();
        using (var k = b.CreateCommand())
        {
            k.CommandText = "SELECT Ad, Deger FROM SistemAyari WHERE Ad LIKE 'odeme.%'";
            using var r = k.ExecuteReader();
            while (r.Read()) d[r.GetString(0)] = r.GetString(1);
        }
        long Kurus(string ad, long varsayilan) => d.TryGetValue(ad, out var v) && long.TryParse(v, out var n) && n >= 0 ? n : varsayilan;
        return new OdemeBilgisi(d.GetValueOrDefault("odeme.acik") == "1", Kurus("odeme.aylik", VarsayilanAylik), Kurus("odeme.yillik", VarsayilanYillik),
            d.GetValueOrDefault("odeme.iban", ""), d.GetValueOrDefault("odeme.alici", ""), d.GetValueOrDefault("odeme.banka", ""), d.GetValueOrDefault("odeme.not", ""));
    }

    /// <summary>IBAN'ı boşluksuz büyük harfe çevirir ve TR IBAN sağlama (mod 97) denetimi yapar.</summary>
    public static string? IbanTemizle(string? girdi, out string iban)
    {
        iban = new string((girdi ?? "").Where(c => !char.IsWhiteSpace(c) && c != '-').ToArray()).ToUpperInvariant();
        if (iban.Length == 0) return null;
        if (!IbanBicimi().IsMatch(iban)) return "IBAN TR ile başlamalı ve 26 karakter olmalı (TR + 24 rakam).";
        var duzen = iban[4..] + iban[..4];
        var kalan = 0;
        foreach (var c in duzen)
        {
            var deger = char.IsLetter(c) ? (c - 'A' + 10).ToString(CultureInfo.InvariantCulture) : c.ToString();
            foreach (var r in deger) kalan = (kalan * 10 + (r - '0')) % 97;
        }
        return kalan == 1 ? null : "IBAN hatalı görünüyor; rakamları kontrol edin.";
    }

    public string? BilgiKaydet(bool acik, string? aylik, string? yillik, string? iban, string? alici, string? banka, string? not)
    {
        if (PanelDeposu.FiyatOku(aylik ?? "") is not { } ay || ay > PanelDeposu.AzamiFiyat) return "Aylık fiyatı rakamla yazın (0 = aylık paket yok).";
        if (PanelDeposu.FiyatOku(yillik ?? "") is not { } yil || yil > PanelDeposu.AzamiFiyat) return "Yıllık fiyatı rakamla yazın (0 = yıllık paket yok).";
        if (IbanTemizle(iban, out var temizIban) is { } h) return h;
        var a = (alici ?? "").Trim(); var bk = (banka ?? "").Trim(); var n = (not ?? "").Trim();
        if (a.Length > 80) return "Alıcı adı en fazla 80 karakter olabilir.";
        if (bk.Length > 60) return "Banka adı en fazla 60 karakter olabilir.";
        if (n.Length > 300) return "Not en fazla 300 karakter olabilir.";
        if (acik && (temizIban.Length == 0 || a.Length == 0)) return "Satışı açmak için IBAN ve alıcı adını girin.";
        if (acik && ay == 0 && yil == 0) return "Satışı açmak için en az bir paketin fiyatını girin.";
        using var b = db.Ac();
        using var islem = b.BeginTransaction();
        void Yaz(string ad, string deger) => Veritabani.Calistir(b,
            "INSERT INTO SistemAyari (Ad, Deger) VALUES ($a, $d) ON CONFLICT (Ad) DO UPDATE SET Deger = excluded.Deger", ("$a", ad), ("$d", deger));
        Yaz("odeme.acik", acik ? "1" : "0");
        Yaz("odeme.aylik", ay.ToString(CultureInfo.InvariantCulture));
        Yaz("odeme.yillik", yil.ToString(CultureInfo.InvariantCulture));
        Yaz("odeme.iban", temizIban);
        Yaz("odeme.alici", a);
        Yaz("odeme.banka", bk);
        Yaz("odeme.not", n);
        islem.Commit();
        return null;
    }

    /// <summary>Havalede açıklamaya yazılacak kod: yönetici hangi işletmenin ödediğini buradan anlar.</summary>
    public static string AciklamaKodu(Isletme i) => $"QRM-{i.Id}";

    /// <summary>"Ödemeyi yaptım": yeni bildirim. İşletmenin bekleyen bildirimi varsa ikincisi açılmaz.</summary>
    public string? Bildir(long isletmeId, string? paket, string? gonderen, string? not, out long id) => Bildir(isletmeId, paket, gonderen, not, null, out id);

    public string? Bildir(long isletmeId, string? paket, string? gonderen, string? not, string? kupon, out long id)
    {
        id = 0;
        var bilgi = Bilgi();
        if (!bilgi.Hazir) return "Online paket alımı şu an kapalı. Bizimle iletişime geçin.";
        if (!OdemePaketi.Gecerli(paket) || bilgi.Fiyat(paket!) <= 0) return "Bir paket seçin.";
        var g = (gonderen ?? "").Trim();
        if (g.Length is < 3 or > 80) return "Havaleyi gönderen ad soyadı ya da firma adını yazın (3–80 karakter).";
        var n = (not ?? "").Trim();
        if (n.Length > 300) return "Not en fazla 300 karakter olabilir.";
        using var b = db.Ac();
        if (Veritabani.Calistir(b, "SELECT 1 FROM OdemeBildirimi WHERE IsletmeId = $i AND Durum = 'bekliyor'", ("$i", isletmeId)) is not null)
            return "Önceki ödeme bildiriminiz kontrol ediliyor. Onaylanınca süreniz kendiliğinden uzar.";
        if (Veritabani.Calistir(b, "SELECT 1 FROM Isletme WHERE Id = $i AND DemoBitis IS NULL", ("$i", isletmeId)) is null)
            return "Demo hesapta ödeme yapılamaz.";
        var fiyat = bilgi.Fiyat(paket!);
        long indirim = 0; var kod = "";
        if (!string.IsNullOrWhiteSpace(kupon))
        {
            if (KuponBul(kupon, paket!, out var k) is { } kh) return kh;
            indirim = k!.Indirim(fiyat); kod = k.Kod;
        }
        id = (long)Veritabani.Calistir(b, """
            INSERT INTO OdemeBildirimi (IsletmeId, Paket, Tutar, Gonderen, Not_, Olusturma, Kupon, Indirim) VALUES ($i, $p, $t, $g, $n, $o, $k, $d) RETURNING Id
            """, ("$i", isletmeId), ("$p", paket), ("$t", fiyat - indirim), ("$g", g), ("$n", n), ("$o", Saat.SimdiMs(zaman)), ("$k", kod), ("$d", indirim))!;
        return null;
    }

    // ---- İndirim kuponları ----

    [GeneratedRegex(@"^[A-Z0-9-]{3,20}$")]
    private static partial Regex KuponBicimi();

    public static string KuponTemizle(string? kod) => (kod ?? "").Trim().ToUpperInvariant().Replace('İ', 'I').Replace(" ", "");

    public IReadOnlyList<Kupon> Kuponlar()
    {
        using var b = db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = """
            SELECT c.Id, c.Kod, c.Tur, c.Deger, c.Paket, c.SonTarih, c.Sinir, c.Aktif,
                   (SELECT COUNT(*) FROM OdemeBildirimi o WHERE o.Kupon = c.Kod COLLATE NOCASE AND o.Durum <> 'reddedildi')
            FROM Kupon c ORDER BY c.Aktif DESC, c.Id DESC
            """;
        using var r = k.ExecuteReader();
        var l = new List<Kupon>();
        while (r.Read())
            l.Add(new Kupon(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetInt64(3), r.GetString(4), r.IsDBNull(5) ? null : r.GetInt64(5),
                r.IsDBNull(6) ? null : r.GetInt64(6), r.GetInt64(7) == 1, r.GetInt32(8)));
        return l;
    }

    /// <summary>Kodu doğrular: var mı, açık mı, süresi/sınırı dolmuş mu, bu pakete geçerli mi.</summary>
    public string? KuponBul(string? kod, string paket, out Kupon? kupon)
    {
        var temiz = KuponTemizle(kod);
        kupon = Kuponlar().FirstOrDefault(k => string.Equals(k.Kod, temiz, StringComparison.OrdinalIgnoreCase));
        if (kupon is null || !kupon.Aktif) { kupon = null; return "Bu indirim kodu geçerli değil."; }
        if (kupon.SonTarih is long son && Saat.SimdiMs(zaman) > son) { kupon = null; return "Bu indirim kodunun süresi dolmuş."; }
        if (kupon.Sinir is long s && kupon.Kullanim >= s) { kupon = null; return "Bu indirim kodunun kullanım hakkı dolmuş."; }
        if (kupon.Paket.Length > 0 && kupon.Paket != paket) { var p = kupon.Paket; kupon = null; return $"Bu kod yalnız {OdemePaketi.Ad(p).ToLowerInvariant()} pakette geçerli."; }
        return null;
    }

    /// <summary>Yeni kupon. <paramref name="sonTarih"/>: yyyy-MM-dd (o günün sonuna kadar, Türkiye saati).</summary>
    public string? KuponEkle(string? kod, string? tur, string? deger, string? paket, string? sonTarih, string? sinir)
    {
        var k = KuponTemizle(kod);
        if (!KuponBicimi().IsMatch(k)) return "Kod 3–20 karakter olmalı; harf, rakam ve tire kullanın (ör. YENI15).";
        var t = tur == "tutar" ? "tutar" : "yuzde";
        long d;
        if (t == "yuzde") { if (!int.TryParse(deger, out var y) || y is < 1 or > 90) return "Yüzde 1 ile 90 arasında olmalı."; d = y; }
        else { if (PanelDeposu.FiyatOku(deger ?? "") is not { } f || f < 100 || f > PanelDeposu.AzamiFiyat) return "İndirim tutarını ₺ olarak yazın (en az 1 ₺)."; d = f; }
        var p = OdemePaketi.Gecerli(paket) ? paket! : "";
        long? son = null;
        if (!string.IsNullOrWhiteSpace(sonTarih))
        {
            if (!DateOnly.TryParseExact(sonTarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var g)) return "Son tarihi seçin.";
            son = new DateTimeOffset(g.ToDateTime(new TimeOnly(23, 59, 59)), TimeSpan.FromHours(3)).ToUnixTimeMilliseconds();
            if (son < Saat.SimdiMs(zaman)) return "Son tarih geçmişte olamaz.";
        }
        long? sn = null;
        if (!string.IsNullOrWhiteSpace(sinir)) { if (!int.TryParse(sinir, out var x) || x is < 1 or > 100000) return "Kullanım sınırı 1 ya da daha büyük bir sayı olmalı."; sn = x; }
        using var b = db.Ac();
        if (Veritabani.Calistir(b, "SELECT 1 FROM Kupon WHERE Kod = $k COLLATE NOCASE", ("$k", k)) is not null) return "Bu kod zaten var.";
        Veritabani.Calistir(b, "INSERT INTO Kupon (Kod, Tur, Deger, Paket, SonTarih, Sinir, Olusturma) VALUES ($k, $t, $d, $p, $s, $n, $o)",
            ("$k", k), ("$t", t), ("$d", d), ("$p", p), ("$s", son), ("$n", sn), ("$o", Saat.SimdiMs(zaman)));
        return null;
    }

    public bool KuponAktif(long id, bool aktif)
    {
        using var b = db.Ac();
        return Veritabani.Calistir(b, "UPDATE Kupon SET Aktif = $a WHERE Id = $id RETURNING Id", ("$a", aktif ? 1 : 0), ("$id", id)) is not null;
    }

    public IReadOnlyList<OdemeBildirimi> Gecmis(long isletmeId) => Oku("WHERE o.IsletmeId = $i ORDER BY o.Id DESC LIMIT 20", ("$i", isletmeId));

    public IReadOnlyList<OdemeBildirimi> Bekleyenler() => Oku("WHERE o.Durum = 'bekliyor' ORDER BY o.Id");

    public IReadOnlyList<OdemeBildirimi> Sonuclananlar() => Oku("WHERE o.Durum <> 'bekliyor' ORDER BY o.Islem DESC LIMIT 30");

    /// <summary>Onaylanan ödemelerin toplamı: bu ay (Türkiye saatiyle) ve son 30 gün, kuruş.</summary>
    public (long BuAy, int BuAyAdet, long Son30) Gelir()
    {
        var yerel = Saat.YerelZaman(zaman);
        var ayBasi = new DateTimeOffset(yerel.Year, yerel.Month, 1, 0, 0, 0, TimeSpan.FromHours(3)).ToUnixTimeMilliseconds();
        var son30 = Saat.SimdiMs(zaman) - (long)TimeSpan.FromDays(30).TotalMilliseconds;
        using var b = db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = """
            SELECT COALESCE(SUM(CASE WHEN Islem >= $a THEN Tutar END), 0), COUNT(CASE WHEN Islem >= $a THEN 1 END), COALESCE(SUM(CASE WHEN Islem >= $s THEN Tutar END), 0)
            FROM OdemeBildirimi WHERE Durum = 'onaylandi'
            """;
        k.Parameters.AddWithValue("$a", ayBasi);
        k.Parameters.AddWithValue("$s", son30);
        using var r = k.ExecuteReader();
        r.Read();
        return (r.GetInt64(0), r.GetInt32(1), r.GetInt64(2));
    }

    public int BekleyenSayisi()
    {
        using var b = db.Ac();
        return Convert.ToInt32(Veritabani.Calistir(b, "SELECT COUNT(*) FROM OdemeBildirimi WHERE Durum = 'bekliyor'"));
    }

    public OdemeBildirimi? Bul(long id) => Oku("WHERE o.Id = $id", ("$id", id)).FirstOrDefault();

    /// <summary>Onay: süreyi uzatır. Yalnız bekleyen bildirim onaylanır (çift tıklama iki kez uzatmaz).</summary>
    public string? Onayla(long id)
    {
        using (var b = db.Ac())
        {
            if (Veritabani.Calistir(b, "UPDATE OdemeBildirimi SET Durum = 'onaylandi', Islem = $z WHERE Id = $id AND Durum = 'bekliyor' RETURNING Id",
                    ("$z", Saat.SimdiMs(zaman)), ("$id", id)) is null)
                return "Bildirim bulunamadı ya da zaten sonuçlandı.";
        }
        var o = Bul(id)!;
        if (!hesaplar.SureVer(o.IsletmeId, OdemePaketi.Sure(o.Paket)))
        {
            using var b = db.Ac();
            Veritabani.Calistir(b, "UPDATE OdemeBildirimi SET Durum = 'bekliyor', Islem = NULL WHERE Id = $id", ("$id", id));
            return "İşletme bulunamadı.";
        }
        return null;
    }

    public string? Reddet(long id, string? sebep)
    {
        var s = (sebep ?? "").Trim();
        if (s.Length > 200) return "Sebep en fazla 200 karakter olabilir.";
        using var b = db.Ac();
        return Veritabani.Calistir(b, "UPDATE OdemeBildirimi SET Durum = 'reddedildi', Sonuc = $s, Islem = $z WHERE Id = $id AND Durum = 'bekliyor' RETURNING Id",
            ("$s", s.Length > 0 ? s : "Ödeme hesabımızda görünmedi."), ("$z", Saat.SimdiMs(zaman)), ("$id", id)) is null
            ? "Bildirim bulunamadı ya da zaten sonuçlandı." : null;
    }

    private List<OdemeBildirimi> Oku(string kosul, params (string, object?)[] p)
    {
        using var b = db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = $"""
            SELECT o.Id, o.IsletmeId, o.Paket, o.Tutar, o.Gonderen, o.Not_, o.Olusturma, o.Durum, o.Sonuc, o.Islem, i.Ad, i.Slug, o.Kupon, o.Indirim
            FROM OdemeBildirimi o JOIN Isletme i ON i.Id = o.IsletmeId {kosul}
            """;
        foreach (var (ad, deger) in p) k.Parameters.AddWithValue(ad, deger ?? DBNull.Value);
        using var r = k.ExecuteReader();
        var sonuc = new List<OdemeBildirimi>();
        while (r.Read())
            sonuc.Add(new OdemeBildirimi(r.GetInt64(0), r.GetInt64(1), r.GetString(2), r.GetInt64(3), r.GetString(4), r.GetString(5), r.GetInt64(6),
                r.GetString(7), r.GetString(8), r.IsDBNull(9) ? null : r.GetInt64(9), r.GetString(10), r.GetString(11), r.GetString(12), r.GetInt64(13)));
        return sonuc;
    }
}
