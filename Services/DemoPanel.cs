using System.Collections.Concurrent;
using System.Security.Cryptography;
using Microsoft.Data.Sqlite;

namespace QrMenu.Services;

/// <summary>
/// Herkese açık demo panel. Her ziyaretçiye Örnek Kafe'nin kendine ait bir kopyası açılır;
/// istediği gibi oynar, çıkışta ya da en geç 2 saat sonra kopya silinir. Asıl Örnek Kafe hiç değişmez.
/// Demo işletmelerin kısa adı "demo-" ile başlar, yönetici listesinde görünmez.
/// </summary>
public sealed class DemoPanel(Veritabani db, TimeProvider zaman, ILogger<DemoPanel> log)
{
    public const string SlugOneki = "demo-";
    public static readonly TimeSpan Omur = TimeSpan.FromHours(2);
    public const int AzamiAcikDemo = 300;
    public const int IpBasinaSaatlik = 5;

    private readonly object _kilit = new();
    private readonly ConcurrentDictionary<string, Queue<DateTimeOffset>> _acilislar = new();

    /// <summary>Bu IP son bir saatte 5 demo açtıysa false. Açabiliyorsa hakkı hemen düşer.</summary>
    public bool HakKullan(string ip)
    {
        var simdi = zaman.GetUtcNow();
        var kuyruk = _acilislar.GetOrAdd(ip, _ => new Queue<DateTimeOffset>());
        lock (kuyruk)
        {
            while (kuyruk.Count > 0 && simdi - kuyruk.Peek() >= TimeSpan.FromHours(1)) kuyruk.Dequeue();
            if (kuyruk.Count >= IpBasinaSaatlik) return false;
            kuyruk.Enqueue(simdi);
        }
        if (_acilislar.Count > 10_000)
            foreach (var (anahtar, k) in _acilislar)
                lock (k) if (k.Count == 0 || simdi - k.Peek() >= TimeSpan.FromHours(1)) _acilislar.TryRemove(anahtar, out _);
        return true;
    }

    /// <summary>Şablon işletmenin menüsünü ve masalarını kopyalayıp oturum açılacak demo kullanıcısını döndürür.</summary>
    public (Kullanici Kullanici, long Bitis)? Olustur(string sablonSlug)
    {
        Temizle();
        lock (_kilit)
        {
            using var b = db.Ac();
            if (Convert.ToInt64(Veritabani.Calistir(b, "SELECT COUNT(*) FROM Isletme WHERE DemoBitis IS NOT NULL")) >= AzamiAcikDemo)
                return null;
            if (Veritabani.Calistir(b, "SELECT Id FROM Isletme WHERE Slug = $s AND DemoBitis IS NULL", ("$s", sablonSlug)) is not long sablon)
                return null;

            var simdi = Saat.SimdiMs(zaman);
            var bitis = simdi + (long)Omur.TotalMilliseconds;
            var slug = SlugOneki + KucukKod(10);
            using var islem = b.BeginTransaction();

            var id = (long)Veritabani.Calistir(b, """
                INSERT INTO Isletme (Slug, Ad, GarsonAnahtari, Acilis, Kapanis, Durum, Olusturma, DemoBitis, Logo, Sablon, Renk, Kapak, Karsilama, Ingilizce, KarsilamaEn, CagriAcik, Iletisim, KapakVideo, KapakAfis, KapakKategori, SiparisAcik, OzelRenk, Yazi)
                SELECT $s, Ad, $g, Acilis, Kapanis, 'aktif', $o, $b, Logo, Sablon, Renk, Kapak, Karsilama, Ingilizce, KarsilamaEn, CagriAcik, Iletisim, KapakVideo, KapakAfis, KapakKategori, SiparisAcik, OzelRenk, Yazi FROM Isletme WHERE Id = $sablon
                RETURNING Id
                """, ("$s", slug), ("$g", Anahtar.Uret(24)), ("$o", simdi), ("$b", bitis), ("$sablon", sablon))!;

            // Kategoriler ve ürünler: eski → yeni kategori kimliği eşlemesiyle
            var kategoriler = new List<(long Id, string Ad, long Sira, string AdEn)>();
            using (var k = b.CreateCommand())
            {
                k.CommandText = "SELECT Id, Ad, Sira, AdEn FROM Kategori WHERE IsletmeId = $i ORDER BY Sira, Id";
                k.Parameters.AddWithValue("$i", sablon);
                using var r = k.ExecuteReader();
                while (r.Read()) kategoriler.Add((r.GetInt64(0), r.GetString(1), r.GetInt64(2), r.GetString(3)));
            }
            foreach (var (eski, ad, sira, adEn) in kategoriler)
            {
                var yeni = (long)Veritabani.Calistir(b, "INSERT INTO Kategori (IsletmeId, Ad, Sira, AdEn, Saat) SELECT $i, $a, $s, $e, Saat FROM Kategori WHERE Id = $eski RETURNING Id",
                    ("$i", id), ("$a", ad), ("$s", sira), ("$e", adEn), ("$eski", eski))!;
                Veritabani.Calistir(b, """
                    INSERT INTO Urun (KategoriId, Ad, Aciklama, Fiyat, Rozet, Not_, Sira, Gorunur, Gorsel, Alerjen, Secenek, AdEn, AciklamaEn, Kalori, Oneri, GorselKaynak)
                    SELECT $yeni, Ad, Aciklama, Fiyat, Rozet, Not_, Sira, Gorunur, Gorsel, Alerjen, Secenek, AdEn, AciklamaEn, Kalori, Oneri, GorselKaynak FROM Urun WHERE KategoriId = $eski ORDER BY Sira, Id
                    """, ("$yeni", yeni), ("$eski", eski));
            }

            PanelDeposu.OnerileriEsle(b, sablon, id);

            Veritabani.Calistir(b, """
                INSERT INTO Kampanya (IsletmeId, Baslik, Aciklama, BaslikEn, AciklamaEn, Gorsel, Aktif, Sira)
                SELECT $i, Baslik, Aciklama, BaslikEn, AciklamaEn, Gorsel, Aktif, Sira FROM Kampanya WHERE IsletmeId = $sablon
                """, ("$i", id), ("$sablon", sablon));

            // Masalar: her kopyanın QR kodu kendine özgü
            var masalar = new List<(string Ad, long Sira)>();
            using (var k = b.CreateCommand())
            {
                k.CommandText = "SELECT Ad, Sira FROM Masa WHERE IsletmeId = $i AND Aktif = 1 ORDER BY Sira, Id";
                k.Parameters.AddWithValue("$i", sablon);
                using var r = k.ExecuteReader();
                while (r.Read()) masalar.Add((r.GetString(0), r.GetInt64(1)));
            }
            foreach (var (ad, sira) in masalar)
                Veritabani.Calistir(b, "INSERT INTO Masa (IsletmeId, Ad, Anahtar, Sira) VALUES ($i, $a, $k, $s)",
                    ("$i", id), ("$a", ad), ("$k", Anahtar.Uret(16)), ("$s", sira));

            // Giriş yapılamayan (şifresi olmayan) demo kullanıcısı; oturum yalnızca /demo'dan açılır
            var damga = Anahtar.Uret(24);
            var eposta = $"{slug}@demo.invalid";
            var kullaniciId = (long)Veritabani.Calistir(b, """
                INSERT INTO Kullanici (IsletmeId, AdSoyad, Eposta, SifreOzet, Damga, Olusturma)
                VALUES ($i, 'Demo kullanıcı', $e, '!', $d, $o) RETURNING Id
                """, ("$i", id), ("$e", eposta), ("$d", damga), ("$o", simdi))!;

            islem.Commit();
            return (new Kullanici(kullaniciId, id, "Demo kullanıcı", eposta, damga), bitis);
        }
    }

    /// <summary>Yalnızca demo işletmeyi siler (gerçek işletmeye dokunmaz).</summary>
    public bool Sil(long isletmeId)
    {
        using var b = db.Ac();
        return Convert.ToInt64(Veritabani.Calistir(b,
            "DELETE FROM Isletme WHERE Id = $i AND DemoBitis IS NOT NULL RETURNING Id", ("$i", isletmeId)) ?? 0L) > 0;
    }

    /// <summary>Süresi dolan demoları siler; silinen sayısını döndürür.</summary>
    public int Temizle()
    {
        using var b = db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = "DELETE FROM Isletme WHERE DemoBitis IS NOT NULL AND DemoBitis <= $s";
        k.Parameters.AddWithValue("$s", Saat.SimdiMs(zaman));
        var n = k.ExecuteNonQuery();
        if (n > 0) log.LogInformation("{Sayi} demo panel süresi dolduğu için silindi.", n);
        return n;
    }

    public static bool DemoMu(string slug) => slug.StartsWith(SlugOneki, StringComparison.Ordinal);

    private static string KucukKod(int n)
    {
        const string harfler = "abcdefghijkmnpqrstuvwxyz23456789";
        return string.Create(n, 0, (s, _) => { for (var i = 0; i < s.Length; i++) s[i] = harfler[RandomNumberGenerator.GetInt32(harfler.Length)]; });
    }
}

/// <summary>Süresi dolan demoları ve hiçbir yerde kullanılmayan fotoğrafları 10 dakikada bir temizler.</summary>
public sealed class DemoTemizleyici(DemoPanel demo, GorselDeposu gorseller, ILogger<DemoTemizleyici> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken iptal)
    {
        using var zamanlayici = new PeriodicTimer(TimeSpan.FromMinutes(10));
        do
        {
            try { demo.Temizle(); gorseller.Temizle(); }
            catch (Exception e) when (e is SqliteException or IOException) { log.LogWarning(e, "Demo temizliği başarısız."); }
        } while (await zamanlayici.WaitForNextTickAsync(iptal));
    }
}
