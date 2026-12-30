using Microsoft.Data.Sqlite;

namespace QrMenu.Services;

/// <param name="OzelAlan">Yalnızca yayına alınmış özel alan adı; yoksa null.</param>
public sealed record Isletme(long Id, string Slug, string Ad, string GarsonAnahtari, string? Acilis, string? Kapanis, string Durum = IsletmeDurumu.Aktif, string? OzelAlan = null, string? Logo = null, string Sablon = Tema.VarsayilanSablon, string Renk = Tema.VarsayilanRenk, string? Kapak = null, string Karsilama = "", bool Ingilizce = false, string KarsilamaEn = "", bool CagriAcik = true,
    string GoogleYorum = "", string EkDiller = "", long? Bitis = null, bool Deneme = false,
    string Iletisim = "", string? KapakVideo = null, string? KapakAfis = null, bool KapakKategori = false, string OzelRenk = "", string Yazi = "")
{
    public bool Aktif => Durum == IsletmeDurumu.Aktif;
    /// <summary>Menüde seçilebilen ek diller (İngilizce hariç; o ayrı açılır).</summary>
    public IReadOnlyList<string> EkDilListesi => MenuDili.Coz(EkDiller);

    /// <summary>Menüde görünen iletişim ve sosyal medya bağlantıları.</summary>
    public IletisimBilgisi Baglantilar => IletisimBilgisi.Coz(Iletisim);
}
public sealed record Masa(long Id, long IsletmeId, string Ad, string Anahtar);
public sealed record MenuUrun(long Id, string Ad, string Aciklama, long Fiyat, string Rozet, string Not, string? Gorsel = null,
    string Alerjen = "", string Secenek = "", string AdEn = "", string AciklamaEn = "", int? Kalori = null, string Oneri = "", string GorselKaynak = "", string TukendiGun = "");
public sealed record MenuKategori(long Id, string Ad, IReadOnlyList<MenuUrun> Urunler, string AdEn = "", string Saat = "");

/// <summary>İşletme, masa ve menü okumaları (misafir tarafı).</summary>
public sealed class MenuDeposu(Veritabani db)
{
    /// <summary>Yalnızca aktif işletme (kayıt bekleyen ya da askıdaki işletmenin menüsü kapalı).</summary>
    public Isletme? AktifIsletme(string slug) => IsletmeBul(slug) is { Aktif: true } i ? i : null;

    public (Isletme, Masa)? AktifMasa(string slug, string anahtar) => MasaBul(slug, anahtar) is ({ Aktif: true }, _) s ? s : null;

    /// <summary>Eski kısa ad ise işletmenin güncel kısa adı (yönlendirme için); değilse null.</summary>
    public string? GuncelSlug(string eski)
    {
        using var b = db.Ac();
        return Veritabani.Calistir(b, "SELECT i.Slug FROM EskiSlug e JOIN Isletme i ON i.Id = e.IsletmeId WHERE e.Slug = $s", ("$s", eski)) as string;
    }

    public Isletme? IsletmeBul(long id)
    {
        using var b = db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = $"SELECT Id, Slug, Ad, GarsonAnahtari, Acilis, Kapanis, Durum, {AlanSutunu}, Logo, Sablon, Renk, Kapak, Karsilama, Ingilizce, KarsilamaEn, CagriAcik, GoogleYorum, EkDiller, Bitis, Deneme, Iletisim, KapakVideo, KapakAfis, KapakKategori, OzelRenk, Yazi FROM Isletme WHERE Id = $i";
        k.Parameters.AddWithValue("$i", id);
        using var r = k.ExecuteReader();
        return r.Read() ? IsletmeOku(r) : null;
    }

    public IReadOnlyList<Masa> Masalar(long isletmeId)
    {
        using var b = db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = "SELECT Id, IsletmeId, Ad, Anahtar FROM Masa WHERE IsletmeId = $i AND Aktif = 1 ORDER BY Sira, Id";
        k.Parameters.AddWithValue("$i", isletmeId);
        using var r = k.ExecuteReader();
        var l = new List<Masa>();
        while (r.Read()) l.Add(new Masa(r.GetInt64(0), r.GetInt64(1), r.GetString(2), r.GetString(3)));
        return l;
    }

    public Isletme? IsletmeBul(string slug)
    {
        using var b = db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = $"SELECT Id, Slug, Ad, GarsonAnahtari, Acilis, Kapanis, Durum, {AlanSutunu}, Logo, Sablon, Renk, Kapak, Karsilama, Ingilizce, KarsilamaEn, CagriAcik, GoogleYorum, EkDiller, Bitis, Deneme, Iletisim, KapakVideo, KapakAfis, KapakKategori, OzelRenk, Yazi FROM Isletme WHERE Slug = $s";
        k.Parameters.AddWithValue("$s", slug);
        using var r = k.ExecuteReader();
        return r.Read() ? IsletmeOku(r) : null;
    }

    /// <summary>QR adresindeki kodla masayı bulur; masa pasifse ya da başka işletmeninse null.</summary>
    public (Isletme Isletme, Masa Masa)? MasaBul(string slug, string anahtar)
    {
        using var b = db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = """
            SELECT i.Id, i.Slug, i.Ad, i.GarsonAnahtari, i.Acilis, i.Kapanis, i.Durum, m.Id, m.Ad, m.Anahtar,
                   CASE WHEN i.OzelAlanAktif = 1 THEN i.OzelAlan END, i.Logo, i.Sablon, i.Renk, i.Kapak, i.Karsilama, i.Ingilizce, i.KarsilamaEn, i.CagriAcik, i.GoogleYorum, i.EkDiller, i.Bitis, i.Deneme, i.Iletisim, i.KapakVideo, i.KapakAfis, i.KapakKategori, i.OzelRenk, i.Yazi
            FROM Masa m JOIN Isletme i ON i.Id = m.IsletmeId
            WHERE m.Anahtar = $a AND m.Aktif = 1
            """;
        k.Parameters.AddWithValue("$a", anahtar);
        using var r = k.ExecuteReader();
        if (!r.Read()) return null;
        var isletme = IsletmeOku(r, 10);
        // Anahtar sabit zamanlı karşılaştırılır; slug uyuşmazsa başka işletmenin QR'ı demektir
        if (isletme.Slug != slug || !Anahtar.EsitMi(r.GetString(9), anahtar)) return null;
        return (isletme, new Masa(r.GetInt64(7), isletme.Id, r.GetString(8), r.GetString(9)));
    }

    public bool UrunIsletmeninMi(long isletmeId, long urunId)
    {
        using var b = db.Ac();
        return Veritabani.Calistir(b, "SELECT 1 FROM Urun u JOIN Kategori c ON c.Id = u.KategoriId WHERE u.Id = $u AND c.IsletmeId = $i",
            ("$u", urunId), ("$i", isletmeId)) is not null;
    }

    public IReadOnlyList<MenuKategori> Menu(long isletmeId)
    {
        using var b = db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = """
            SELECT c.Id, c.Ad, u.Id, u.Ad, u.Aciklama, u.Fiyat, u.Rozet, u.Not_, u.Gorsel, u.Alerjen, u.Secenek, u.AdEn, u.AciklamaEn, c.AdEn, u.Kalori, u.Oneri, c.Saat, u.GorselKaynak, u.TukendiGun
            FROM Kategori c JOIN Urun u ON u.KategoriId = c.Id AND u.Gorunur = 1
            WHERE c.IsletmeId = $i
            ORDER BY c.Sira, c.Id, u.Sira, u.Id
            """;
        k.Parameters.AddWithValue("$i", isletmeId);
        using var r = k.ExecuteReader();
        var sonuc = new List<MenuKategori>();
        List<MenuUrun>? urunler = null;
        long sonKategori = -1;
        while (r.Read())
        {
            if (r.GetInt64(0) != sonKategori)
            {
                sonKategori = r.GetInt64(0);
                urunler = [];
                sonuc.Add(new MenuKategori(sonKategori, r.GetString(1), urunler, r.GetString(13), r.GetString(16)));
            }
            urunler!.Add(new MenuUrun(r.GetInt64(2), r.GetString(3), r.GetString(4), r.GetInt64(5), r.GetString(6), r.GetString(7), r.IsDBNull(8) ? null : r.GetString(8),
                r.GetString(9), r.GetString(10), r.GetString(11), r.GetString(12), r.IsDBNull(14) ? null : (int)r.GetInt64(14), r.GetString(15), r.GetString(17), r.GetString(18)));
        }
        return sonuc;
    }

    /// <summary>Misafire gösterilen (aktif) kampanyalar, panelde verilen sırayla.</summary>
    public IReadOnlyList<Kampanya> Kampanyalar(long isletmeId)
    {
        using var b = db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = "SELECT Id, Baslik, Aciklama, Gorsel, Aktif, BaslikEn, AciklamaEn FROM Kampanya WHERE IsletmeId = $i AND Aktif = 1 ORDER BY Sira, Id";
        k.Parameters.AddWithValue("$i", isletmeId);
        using var r = k.ExecuteReader();
        var sonuc = new List<Kampanya>();
        while (r.Read())
            sonuc.Add(new Kampanya(r.GetInt64(0), r.GetString(1), r.GetString(2), r.IsDBNull(3) ? null : r.GetString(3), true, r.GetString(5), r.GetString(6)));
        return sonuc;
    }

    private const string AlanSutunu = "CASE WHEN OzelAlanAktif = 1 THEN OzelAlan END";

    private static Isletme IsletmeOku(SqliteDataReader r, int alan = 7) => new(
        r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3),
        r.IsDBNull(4) ? null : r.GetString(4), r.IsDBNull(5) ? null : r.GetString(5), r.GetString(6),
        r.IsDBNull(alan) ? null : r.GetString(alan), r.IsDBNull(alan + 1) ? null : r.GetString(alan + 1),
        Tema.Sablon(r.GetString(alan + 2)), Tema.Renk(r.GetString(alan + 3)),
        r.IsDBNull(alan + 4) ? null : r.GetString(alan + 4), r.GetString(alan + 5), r.GetInt64(alan + 6) == 1, r.GetString(alan + 7), r.GetInt64(alan + 8) == 1,
        r.GetString(alan + 9), r.GetString(alan + 10), r.IsDBNull(alan + 11) ? null : r.GetInt64(alan + 11), r.GetInt64(alan + 12) == 1,
        r.GetString(alan + 13), r.IsDBNull(alan + 14) ? null : r.GetString(alan + 14), r.IsDBNull(alan + 15) ? null : r.GetString(alan + 15), r.GetInt64(alan + 16) == 1,
        Tema.OzelRenkTemizle(r.GetString(alan + 17)) ?? "", Tema.Yazi(r.GetString(alan + 18)));
}
