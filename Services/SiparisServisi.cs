using System.Globalization;
using Microsoft.Data.Sqlite;

namespace QrMenu.Services;

public static class SiparisDurumu
{
    public const string Yeni = "yeni";
    public const string Hazirlaniyor = "hazirlaniyor";
    public const string Hazir = "hazir";
    public const string Teslim = "teslim";
    public const string Iptal = "iptal";
    public static bool Acik(string d) => d is Yeni or Hazirlaniyor or Hazir;
    public static string Ad(string d) => d switch
    {
        Yeni => "Yeni", Hazirlaniyor => "Hazırlanıyor", Hazir => "Hazır", Teslim => "Teslim edildi", Iptal => "İptal", _ => d
    };
}

/// <summary>Misafirin sepetindeki bir satır (istemciden gelir; fiyat sunucuda veritabanından okunur).</summary>
public sealed record SepetSatiri(long Urun, string? Secenek, int Adet);

public sealed record SiparisKalemi(string Ad, string Secenek, int Adet, long BirimFiyat, long? KategoriId = null)
{
    public long Tutar => BirimFiyat * Adet;
}

public sealed record Siparis(long Id, string Masa, string Durum, string Not, long Toplam, long Olusturma, long Guncelleme, IReadOnlyList<SiparisKalemi> Kalemler);

public abstract record SiparisSonucu
{
    public sealed record Olusturuldu(Siparis Siparis) : SiparisSonucu;
    public sealed record Gecersiz(string Mesaj) : SiparisSonucu;
    public sealed record Bekle(int Saniye) : SiparisSonucu;
    public sealed record Kapali(string Mesaj) : SiparisSonucu;
}

public sealed record GunlukSiparisOzeti(int Adet, long Ciro, IReadOnlyList<(string Ad, int Adet, long Tutar)> EnCokSatan);

/// <summary>
/// Masadan sipariş. Kurallar:
/// • yalnızca masa QR'ından, işletme siparişi açtıysa ve çalışma saatindeyse,
/// • fiyat ve ürün adı her zaman veritabanından okunur (istemcinin gönderdiği fiyat yok sayılır),
/// • gizli / başka işletmenin ürünü, geçersiz porsiyon reddedilir; satır başına 1–20 adet, en fazla 30 satır,
/// • aynı masadan art arda sipariş için 20 sn bekleme, masada en fazla 5 açık sipariş,
/// • 6 saat içinde kapatılmayan sipariş garson ekranından düşer (teslim sayılır).
/// </summary>
public sealed class SiparisServisi(Veritabani db, TimeProvider zaman)
{
    public const int AzamiSatir = 30;
    public const int AzamiAdet = 20;
    public const int AzamiAcikMasada = 5;
    public const int AzamiNot = 200;
    public static readonly TimeSpan BeklemeSuresi = TimeSpan.FromSeconds(20);
    public static readonly TimeSpan OtomatikKapanma = TimeSpan.FromHours(6);
    public static readonly TimeSpan GecmisSuresi = TimeSpan.FromMinutes(60);

    private readonly Lock _yazma = new();

    public bool AcikMi(long isletmeId)
    {
        using var b = db.Ac();
        return Veritabani.Calistir(b, "SELECT SiparisAcik FROM Isletme WHERE Id = $i", ("$i", isletmeId)) is long v && v == 1;
    }

    public void Ayarla(long isletmeId, bool acik)
    {
        using var b = db.Ac();
        Veritabani.Calistir(b, "UPDATE Isletme SET SiparisAcik = $a WHERE Id = $i", ("$a", acik ? 1 : 0), ("$i", isletmeId));
    }

    public SiparisSonucu Olustur(Isletme isletme, Masa masa, IReadOnlyList<SepetSatiri>? sepet, string? not)
    {
        if (!AcikMi(isletme.Id)) return new SiparisSonucu.Kapali("Bu işletmede masadan sipariş kapalı.");
        if (!Saat.AcikMi(isletme.Acilis, isletme.Kapanis, Saat.YerelSaat(zaman))) return new SiparisSonucu.Kapali("İşletme şu an kapalı; sipariş alınamıyor.");
        if (Sure.MenuKapaliMi(isletme.Bitis, zaman)) return new SiparisSonucu.Kapali("Menü şu an kapalı.");
        if (sepet is null || sepet.Count == 0) return new SiparisSonucu.Gecersiz("Sepetiniz boş.");
        if (sepet.Count > AzamiSatir) return new SiparisSonucu.Gecersiz($"Tek siparişte en fazla {AzamiSatir} çeşit olabilir.");
        if (sepet.Any(s => s.Adet is < 1 or > AzamiAdet)) return new SiparisSonucu.Gecersiz($"Bir üründen en fazla {AzamiAdet} adet sipariş verilebilir.");
        var temizNot = string.Join(' ', (not ?? "").Split(['\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries)).Trim();
        if (temizNot.Length > AzamiNot) return new SiparisSonucu.Gecersiz($"Not en fazla {AzamiNot} karakter olabilir.");

        lock (_yazma)
        {
            using var b = db.Ac();
            var simdi = Saat.SimdiMs(zaman);
            EskileriKapat(b, simdi);

            // Tanıtım sayfasındaki ortak masa: her ziyaretçi deneyebilsin (IP başına hız sınırı yine geçerli)
            var vitrin = isletme.Slug == DemoVeri.Slug && masa.Ad == DemoVeri.VitrinMasasi;
            if (vitrin)
                Veritabani.Calistir(b, "UPDATE Siparis SET Durum = 'teslim', Guncelleme = $s WHERE MasaId = $m AND Durum IN ('yeni','hazirlaniyor','hazir') AND Id NOT IN (SELECT Id FROM Siparis WHERE MasaId = $m ORDER BY Id DESC LIMIT 3)",
                    ("$s", simdi), ("$m", masa.Id));
            var son = vitrin ? null : Veritabani.Calistir(b, "SELECT MAX(Olusturma) FROM Siparis WHERE MasaId = $m", ("$m", masa.Id));
            if (son is long sonMs && simdi - sonMs < BeklemeSuresi.TotalMilliseconds)
                return new SiparisSonucu.Bekle((int)Math.Ceiling((BeklemeSuresi.TotalMilliseconds - (simdi - sonMs)) / 1000));
            if (Convert.ToInt32(Veritabani.Calistir(b, "SELECT COUNT(*) FROM Siparis WHERE MasaId = $m AND Durum IN ('yeni','hazirlaniyor','hazir')", ("$m", masa.Id))) >= AzamiAcikMasada)
                return new SiparisSonucu.Gecersiz("Masanızda çok sayıda açık sipariş var. Lütfen garsona danışın.");

            // Ürünler: yalnızca bu işletmenin görünür ürünleri, güncel fiyatla
            var urunler = new Dictionary<long, (string Ad, long Fiyat, IReadOnlyList<Secenek> Secenekler, bool Serviste, bool Tukendi)>();
            var bugun = Saat.Bugun(zaman);
            var yerel = Saat.YerelSaat(zaman);
            using (var k = b.CreateCommand())
            {
                k.CommandText = "SELECT u.Id, u.Ad, u.Fiyat, u.Secenek, c.Saat, u.TukendiGun FROM Urun u JOIN Kategori c ON c.Id = u.KategoriId WHERE c.IsletmeId = $i AND u.Gorunur = 1";
                k.Parameters.AddWithValue("$i", isletme.Id);
                using var r = k.ExecuteReader();
                while (r.Read()) urunler[r.GetInt64(0)] = (r.GetString(1), r.GetInt64(2), Secenekler.Coz(r.GetString(3)), KategoriSaati.Serviste(r.GetString(4), yerel), r.GetString(5) == bugun);
            }

            var kalemler = new List<(long Urun, SiparisKalemi Kalem)>();
            foreach (var s in sepet)
            {
                if (!urunler.TryGetValue(s.Urun, out var u)) return new SiparisSonucu.Gecersiz("Sepetinizdeki bir ürün artık menüde yok. Sayfayı yenileyip tekrar deneyin.");
                if (u.Tukendi) return new SiparisSonucu.Gecersiz($"“{u.Ad}” bugün tükendi.");
                if (!u.Serviste) return new SiparisSonucu.Gecersiz($"“{u.Ad}” şu an servis dışı.");
                var secenekAdi = (s.Secenek ?? "").Trim();
                long fiyat = u.Fiyat;
                if (u.Secenekler.Count > 0)
                {
                    var sec = u.Secenekler.FirstOrDefault(x => x.Ad == secenekAdi);
                    if (sec is null) return new SiparisSonucu.Gecersiz($"“{u.Ad}” için porsiyon seçin.");
                    fiyat = sec.Fiyat;
                }
                else if (secenekAdi.Length > 0) return new SiparisSonucu.Gecersiz("Geçersiz seçenek.");
                // Aynı ürün + aynı seçenek iki satırda geldiyse birleştir
                var i = kalemler.FindIndex(x => x.Urun == s.Urun && x.Kalem.Secenek == secenekAdi);
                if (i >= 0)
                {
                    var adet = kalemler[i].Kalem.Adet + s.Adet;
                    if (adet > AzamiAdet) return new SiparisSonucu.Gecersiz($"Bir üründen en fazla {AzamiAdet} adet sipariş verilebilir.");
                    kalemler[i] = (s.Urun, kalemler[i].Kalem with { Adet = adet });
                }
                else kalemler.Add((s.Urun, new SiparisKalemi(u.Ad, secenekAdi, s.Adet, fiyat)));
            }
            var toplam = kalemler.Sum(x => x.Kalem.Tutar);

            using var islem = b.BeginTransaction();
            var id = (long)Veritabani.Calistir(b, """
                INSERT INTO Siparis (IsletmeId, MasaId, Durum, Not_, Toplam, Olusturma, Guncelleme)
                VALUES ($i, $m, 'yeni', $n, $t, $s, $s) RETURNING Id
                """, ("$i", isletme.Id), ("$m", masa.Id), ("$n", temizNot), ("$t", toplam), ("$s", simdi))!;
            foreach (var (urun, k) in kalemler)
                Veritabani.Calistir(b, "INSERT INTO SiparisKalem (SiparisId, UrunId, Ad, Secenek, Adet, BirimFiyat) VALUES ($s, $u, $a, $c, $d, $f)",
                    ("$s", id), ("$u", urun), ("$a", k.Ad), ("$c", k.Secenek), ("$d", k.Adet), ("$f", k.BirimFiyat));
            islem.Commit();
            return new SiparisSonucu.Olusturuldu(new Siparis(id, masa.Ad, SiparisDurumu.Yeni, temizNot, toplam, simdi, simdi, kalemler.Select(x => x.Kalem).ToList()));
        }
    }

    /// <summary>Misafirin kendi siparişi; o masaya ait değilse null.</summary>
    public Siparis? Durum(long siparisId, long masaId)
    {
        using var b = db.Ac();
        EskileriKapat(b, Saat.SimdiMs(zaman));
        return Bul(b, "s.Id = $s AND s.MasaId = $m", ("$s", siparisId), ("$m", masaId)).FirstOrDefault();
    }

    /// <summary>Garson / mutfak ekranı: açık siparişler (eskiden yeniye) ve son 1 saatte kapananlar.</summary>
    public (IReadOnlyList<Siparis> Acik, IReadOnlyList<Siparis> Biten) Liste(long isletmeId)
    {
        using var b = db.Ac();
        var simdi = Saat.SimdiMs(zaman);
        EskileriKapat(b, simdi);
        var acik = Bul(b, "s.IsletmeId = $i AND s.Durum IN ('yeni','hazirlaniyor','hazir') ORDER BY s.Olusturma", ("$i", isletmeId));
        var biten = Bul(b, "s.IsletmeId = $i AND s.Durum IN ('teslim','iptal') AND s.Guncelleme >= $g ORDER BY s.Guncelleme DESC LIMIT 15",
            ("$i", isletmeId), ("$g", simdi - (long)GecmisSuresi.TotalMilliseconds));
        return (acik, biten);
    }

    /// <summary>yeni → hazirlaniyor → hazir → teslim. Bu işletmenin değilse ya da kapanmışsa null.</summary>
    public Siparis? Ilerle(long isletmeId, long siparisId) => Guncelle(isletmeId, siparisId, """
        Durum = CASE Durum WHEN 'yeni' THEN 'hazirlaniyor' WHEN 'hazirlaniyor' THEN 'hazir' ELSE 'teslim' END
        """);

    public Siparis? IptalEt(long isletmeId, long siparisId) => Guncelle(isletmeId, siparisId, "Durum = 'iptal'");

    private Siparis? Guncelle(long isletmeId, long siparisId, string atama)
    {
        lock (_yazma)
        {
            using var b = db.Ac();
            var simdi = Saat.SimdiMs(zaman);
            var degisen = Veritabani.Calistir(b, $"""
                UPDATE Siparis SET {atama}, Guncelleme = $z
                WHERE Id = $s AND IsletmeId = $i AND Durum IN ('yeni','hazirlaniyor','hazir') RETURNING Id
                """, ("$z", simdi), ("$s", siparisId), ("$i", isletmeId));
            return degisen is null ? null : Bul(b, "s.Id = $s", ("$s", siparisId)).FirstOrDefault();
        }
    }

    /// <summary>Panel özeti: bugünkü (Türkiye saatiyle) iptal edilmemiş siparişler.</summary>
    public GunlukSiparisOzeti Bugun(long isletmeId)
    {
        var yerel = Saat.YerelZaman(zaman);
        var gunBasi = new DateTimeOffset(yerel.Date, TimeSpan.FromHours(3)).ToUnixTimeMilliseconds();
        using var b = db.Ac();
        int adet; long ciro;
        using (var k = b.CreateCommand())
        {
            k.CommandText = "SELECT COUNT(*), COALESCE(SUM(Toplam), 0) FROM Siparis WHERE IsletmeId = $i AND Durum <> 'iptal' AND Olusturma >= $g";
            k.Parameters.AddWithValue("$i", isletmeId);
            k.Parameters.AddWithValue("$g", gunBasi);
            using var r = k.ExecuteReader();
            r.Read();
            (adet, ciro) = (r.GetInt32(0), r.GetInt64(1));
        }
        var enCok = new List<(string, int, long)>();
        using (var k = b.CreateCommand())
        {
            k.CommandText = """
                SELECT sk.Ad, SUM(sk.Adet), SUM(sk.Adet * sk.BirimFiyat) FROM SiparisKalem sk JOIN Siparis s ON s.Id = sk.SiparisId
                WHERE s.IsletmeId = $i AND s.Durum <> 'iptal' AND s.Olusturma >= $g
                GROUP BY sk.Ad ORDER BY SUM(sk.Adet) DESC LIMIT 5
                """;
            k.Parameters.AddWithValue("$i", isletmeId);
            k.Parameters.AddWithValue("$g", gunBasi);
            using var r = k.ExecuteReader();
            while (r.Read()) enCok.Add((r.GetString(0), r.GetInt32(1), r.GetInt64(2)));
        }
        return new GunlukSiparisOzeti(adet, ciro, enCok);
    }

    /// <summary>Panel: son siparişler (en fazla 100).</summary>
    /// <summary>
    /// İstasyon ekranı (ör. Bar): yalnız seçili kategorilerin satırları; hiç satırı kalmayan sipariş düşer.
    /// Silinmiş ürünün satırı (kategorisi bilinmez) hiçbir istasyona düşmez, ana mutfak ekranında görünür.
    /// </summary>
    public static IReadOnlyList<Siparis> IstasyonaSuz(IEnumerable<Siparis> liste, IReadOnlySet<long> kategoriler) =>
        liste.Select(s => s.Kalemler.Where(k => k.KategoriId is long id && kategoriler.Contains(id)).ToList())
            .Zip(liste, (kalem, s) => s with { Kalemler = kalem, Toplam = kalem.Sum(k => k.Tutar) })
            .Where(s => s.Kalemler.Count > 0).ToList();

    public IReadOnlyList<Siparis> Son(long isletmeId, int adet = 50)
    {
        using var b = db.Ac();
        EskileriKapat(b, Saat.SimdiMs(zaman));
        return Bul(b, $"s.IsletmeId = $i ORDER BY s.Id DESC LIMIT {Math.Clamp(adet, 1, 100).ToString(CultureInfo.InvariantCulture)}", ("$i", isletmeId));
    }

    private static void EskileriKapat(SqliteConnection b, long simdi) =>
        Veritabani.Calistir(b, "UPDATE Siparis SET Durum = 'teslim', Guncelleme = $s WHERE Durum IN ('yeni','hazirlaniyor','hazir') AND Olusturma < $sinir",
            ("$s", simdi), ("$sinir", simdi - (long)OtomatikKapanma.TotalMilliseconds));

    private static List<Siparis> Bul(SqliteConnection b, string kosul, params (string, object?)[] p)
    {
        var satirlar = new List<(long Id, string Masa, string Durum, string Not, long Toplam, long Olusturma, long Guncelleme)>();
        using (var k = b.CreateCommand())
        {
            k.CommandText = $"""
                SELECT s.Id, m.Ad, s.Durum, s.Not_, s.Toplam, s.Olusturma, s.Guncelleme
                FROM Siparis s JOIN Masa m ON m.Id = s.MasaId
                WHERE {kosul}
                """;
            foreach (var (ad, deger) in p) k.Parameters.AddWithValue(ad, deger ?? DBNull.Value);
            using var r = k.ExecuteReader();
            while (r.Read()) satirlar.Add((r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetInt64(4), r.GetInt64(5), r.GetInt64(6)));
        }
        if (satirlar.Count == 0) return [];
        var kalemler = satirlar.ToDictionary(s => s.Id, _ => new List<SiparisKalemi>());
        using (var k = b.CreateCommand())
        {
            k.CommandText = $"SELECT sk.SiparisId, sk.Ad, sk.Secenek, sk.Adet, sk.BirimFiyat, u.KategoriId FROM SiparisKalem sk LEFT JOIN Urun u ON u.Id = sk.UrunId WHERE sk.SiparisId IN ({string.Join(',', satirlar.Select(s => s.Id))}) ORDER BY sk.Id";
            using var r = k.ExecuteReader();
            while (r.Read()) kalemler[r.GetInt64(0)].Add(new SiparisKalemi(r.GetString(1), r.GetString(2), r.GetInt32(3), r.GetInt64(4), r.IsDBNull(5) ? null : r.GetInt64(5)));
        }
        return satirlar.Select(s => new Siparis(s.Id, s.Masa, s.Durum, s.Not, s.Toplam, s.Olusturma, s.Guncelleme, kalemler[s.Id])).ToList();
    }
}
