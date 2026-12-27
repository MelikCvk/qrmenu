using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace QrMenu.Services;

public static class IsletmeDurumu
{
    public const string KayitBekliyor = "kayit-bekliyor";
    public const string Aktif = "aktif";
    public const string Askida = "askida";
}

public sealed record IsletmeSatiri(long Id, string Slug, string Ad, string Durum, string? Eposta, string? AdSoyad, long Olusturma, long? AnahtarSonu, long? SonGiris,
    long? Bitis = null, bool Deneme = false, string Telefon = "");
public sealed record Kullanici(long Id, long IsletmeId, string AdSoyad, string Eposta, string Damga);

public abstract record KayitSonucu
{
    public sealed record Basarili(Kullanici Kullanici) : KayitSonucu;
    public sealed record Hatali(string Mesaj, bool AnahtarHatasi) : KayitSonucu;
}

/// <summary>
/// Hesaplar: tek yönetici (sen) ve işletme kullanıcıları.
/// Akış: yönetici işletmeyi açar → sistem tek kullanımlık kayıt anahtarı üretir (14 gün geçerli) →
/// işletme sahibi anahtarla /kayit sayfasında hesabını açar → işletme "aktif" olur, anahtar silinir.
/// </summary>
public sealed partial class HesapDeposu
{
    public static readonly TimeSpan AnahtarSuresi = TimeSpan.FromDays(14);
    private const string KodHarfleri = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    /// <summary>Adreslerde başka sayfalarla çakışan kısa adlar.</summary>
    private static readonly HashSet<string> AyrilmisAdlar =
    [
        "api", "garson", "hata", "yonetim", "panel", "kayit", "giris", "cikis", "demo", "m",
        "admin", "www", "qrmenu", "cevikpos", "robots.txt", "favicon.svg", "css", "js", "img",
        "rehber", "kvkk", "gizlilik", "sitemap.xml", "favicon.ico", "og.png", "site-ikonu", "g", "sifre-yenile", "sifremi-unuttum", "deneme"
    ];

    private readonly Veritabani _db;
    private readonly VeriYollari _yollar;
    private readonly TimeProvider _zaman;
    private readonly ILogger<HesapDeposu> _log;
    private readonly Lock _kilit = new();

    public HesapDeposu(Veritabani db, VeriYollari yollar, TimeProvider zaman, ILogger<HesapDeposu> log)
    {
        (_db, _yollar, _zaman, _log) = (db, yollar, zaman, log);
        if (!YoneticiKurulduMu) KurulumKoduHazirla();
    }

    // ================= Yönetici =================

    public bool YoneticiKurulduMu
    {
        get { using var b = _db.Ac(); return Convert.ToInt64(Veritabani.Calistir(b, "SELECT COUNT(*) FROM Yonetici")) > 0; }
    }

    public string? YoneticiKur(string? kod, string? kullaniciAdi, string? sifre)
    {
        lock (_kilit)
        {
            if (YoneticiKurulduMu) return "Kurulum zaten yapılmış.";
            var beklenen = File.Exists(_yollar.KurulumKoduDosyasi) ? File.ReadAllText(_yollar.KurulumKoduDosyasi).Trim() : "";
            if (beklenen.Length == 0 || !Anahtar.EsitMi(Sifre.KodNormalle(beklenen), Sifre.KodNormalle(kod ?? "")))
                return "Kurulum kodu hatalı.";
            var ad = (kullaniciAdi ?? "").Trim();
            if (ad.Length is < 3 or > 40) return "Kullanıcı adı 3–40 karakter olmalı.";
            if (Sifre.Kontrol(sifre) is { } hata) return hata;

            using var b = _db.Ac();
            Veritabani.Calistir(b, "INSERT INTO Yonetici (Id, KullaniciAdi, SifreOzet, Damga) VALUES (1, $a, $s, $d)",
                ("$a", ad), ("$s", Sifre.Ozetle(sifre!)), ("$d", YeniDamga()));
            File.Delete(_yollar.KurulumKoduDosyasi);
            return null;
        }
    }

    /// <summary>Doğruysa oturum damgasını döndürür.</summary>
    public string? YoneticiDogrula(string? kullaniciAdi, string? sifre)
    {
        using var b = _db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = "SELECT KullaniciAdi, SifreOzet, Damga FROM Yonetici WHERE Id = 1";
        using var r = k.ExecuteReader();
        if (!r.Read()) return null;
        var adDogru = string.Equals(r.GetString(0), kullaniciAdi?.Trim(), StringComparison.OrdinalIgnoreCase);
        var sifreDogru = Sifre.DogruMu(r.GetString(1), sifre ?? ""); // ad yanlış olsa da hesapla: süre ipucu vermesin
        return adDogru && sifreDogru ? r.GetString(2) : null;
    }

    public string? YoneticiDamgasi()
    {
        using var b = _db.Ac();
        return Veritabani.Calistir(b, "SELECT Damga FROM Yonetici WHERE Id = 1") as string;
    }

    public string? YoneticiSifreDegistir(string? mevcut, string? yeni)
    {
        using var b = _db.Ac();
        var ozet = Veritabani.Calistir(b, "SELECT SifreOzet FROM Yonetici WHERE Id = 1") as string;
        if (ozet is null || !Sifre.DogruMu(ozet, mevcut ?? "")) return "Mevcut şifre hatalı.";
        if (Sifre.Kontrol(yeni) is { } hata) return hata;
        Veritabani.Calistir(b, "UPDATE Yonetici SET SifreOzet = $s, Damga = $d WHERE Id = 1",
            ("$s", Sifre.Ozetle(yeni!)), ("$d", YeniDamga()));
        return null;
    }

    // ================= Şifre sıfırlama =================

    public static readonly TimeSpan YoneticiSifirlamaSuresi = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan KullaniciSifirlamaSuresi = TimeSpan.FromHours(24);

    /// <summary>
    /// Yönetici şifresini unuttuysa: App_Data/sifre-sifirlama-kodu.txt dosyasına 30 dk geçerli kod yazar
    /// (yalnızca sunucuya, Plesk Dosya Yöneticisi ile erişen okuyabilir). Geçerli kod varsa yenisini üretmez.
    /// </summary>
    /// <returns>Yeni kod üretildiyse kodun kendisi (kurtarma e-postasına gönderilmek için); geçerli kod zaten varsa null.</returns>
    public string? YoneticiSifirlamaKoduHazirla()
    {
        lock (_kilit)
        {
            if (!YoneticiKurulduMu || SifirlamaKodu() is not null) return null;
            var son = _zaman.GetUtcNow() + YoneticiSifirlamaSuresi;
            var kod = RandomNumberGenerator.GetString(KodHarfleri, 12);
            File.WriteAllText(_yollar.SifirlamaKoduDosyasi, kod + "\n" + son.ToUnixTimeMilliseconds() + "\n");
            _log.LogWarning("Yönetici şifre sıfırlama kodu oluşturuldu: App_Data/sifre-sifirlama-kodu.txt (30 dakika geçerli).");
            return kod;
        }
    }

    /// <summary>Yönetici kurtarma e-postası (boş: yok).</summary>
    public string YoneticiEpostasi()
    {
        if (!YoneticiKurulduMu) return "";
        using var b = _db.Ac();
        return Veritabani.Calistir(b, "SELECT Eposta FROM Yonetici WHERE Id = 1") as string ?? "";
    }

    public string? YoneticiEpostasiKaydet(string? eposta)
    {
        var e = (eposta ?? "").Trim();
        if (e.Length > 0 && (e.Length > 120 || !EpostaDeseni().IsMatch(e))) return "Geçerli bir e-posta adresi yazın.";
        using var b = _db.Ac();
        Veritabani.Calistir(b, "UPDATE Yonetici SET Eposta = $e WHERE Id = 1", ("$e", e));
        return null;
    }

    /// <summary>Süresi dolmamış sıfırlama kodu (yoksa null; süresi dolan dosya silinir).</summary>
    private string? SifirlamaKodu()
    {
        var f = _yollar.SifirlamaKoduDosyasi;
        if (!File.Exists(f)) return null;
        var satir = File.ReadAllLines(f);
        if (satir.Length >= 2 && long.TryParse(satir[1].Trim(), out var son) && son > Saat.SimdiMs(_zaman) && satir[0].Trim().Length > 0)
            return satir[0].Trim();
        File.Delete(f);
        return null;
    }

    /// <summary>Kod doğruysa yönetici şifresini (ve istenirse kullanıcı adını) değiştirir; tüm oturumlar kapanır.</summary>
    public string? YoneticiSifirla(string? kod, string? yeniAd, string? sifre, out string? kullaniciAdi)
    {
        kullaniciAdi = null;
        lock (_kilit)
        {
            var beklenen = SifirlamaKodu();
            if (beklenen is null || !Anahtar.EsitMi(Sifre.KodNormalle(beklenen), Sifre.KodNormalle(kod ?? "")))
                return "Kod hatalı ya da süresi dolmuş.";
            using var b = _db.Ac();
            var ad = (yeniAd ?? "").Trim();
            if (ad.Length == 0) ad = Veritabani.Calistir(b, "SELECT KullaniciAdi FROM Yonetici WHERE Id = 1") as string ?? "";
            if (ad.Length is < 3 or > 40) return "Kullanıcı adı 3–40 karakter olmalı.";
            if (Sifre.Kontrol(sifre) is { } hata) return hata;
            Veritabani.Calistir(b, "UPDATE Yonetici SET KullaniciAdi = $a, SifreOzet = $s, Damga = $d WHERE Id = 1",
                ("$a", ad), ("$s", Sifre.Ozetle(sifre!)), ("$d", YeniDamga()));
            File.Delete(_yollar.SifirlamaKoduDosyasi);
            kullaniciAdi = ad;
            _log.LogWarning("Yönetici şifresi sıfırlama koduyla değiştirildi.");
            return null;
        }
    }

    public static readonly TimeSpan EpostaSifirlamaSuresi = TimeSpan.FromHours(1);

    /// <summary>
    /// "Şifremi unuttum": e-posta kayıtlı ve işletme aktifse 1 saatlik kod üretir; değilse null (çağıran yine aynı mesajı gösterir).
    /// </summary>
    public (string Kod, string AdSoyad, string Eposta)? EpostaIleSifirlamaKoduUret(string? eposta)
    {
        var e = (eposta ?? "").Trim();
        if (e.Length is < 3 or > 120 || !e.Contains('@') || e.EndsWith("@sistem.invalid", StringComparison.OrdinalIgnoreCase)) return null;
        var kod = Anahtar.Uret(32);
        using var b = _db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = """
            UPDATE Kullanici SET SifirlamaOzet = $k, SifirlamaSonu = $s
            WHERE Eposta = $e AND IsletmeId IN (SELECT Id FROM Isletme WHERE Durum = 'aktif' AND DemoBitis IS NULL)
            RETURNING AdSoyad, Eposta
            """;
        k.Parameters.AddWithValue("$k", Sifre.KodOzeti(kod));
        k.Parameters.AddWithValue("$s", Saat.SimdiMs(_zaman) + (long)EpostaSifirlamaSuresi.TotalMilliseconds);
        k.Parameters.AddWithValue("$e", e);
        using var r = k.ExecuteReader();
        return r.Read() ? (kod, r.GetString(0), r.GetString(1)) : null;
    }

    public sealed record SifreTalebi(long IsletmeId, string IsletmeAd, string Eposta, long Zaman);

    /// <summary>E-posta gönderilemiyorken: talep yönetim panelinde görünsün. Kayıtlı değilse sessizce hiçbir şey yapmaz.</summary>
    public void SifreTalebiKaydet(string? eposta)
    {
        var e = (eposta ?? "").Trim();
        if (e.Length is < 3 or > 120 || !e.Contains('@')) return;
        using var b = _db.Ac();
        Veritabani.Calistir(b, """
            UPDATE Kullanici SET SifreTalebi = $z
            WHERE Eposta = $e AND IsletmeId IN (SELECT Id FROM Isletme WHERE Durum = 'aktif' AND DemoBitis IS NULL)
            """, ("$z", Saat.SimdiMs(_zaman)), ("$e", e));
    }

    public IReadOnlyList<SifreTalebi> SifreTalepleri()
    {
        using var b = _db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = """
            SELECT i.Id, i.Ad, u.Eposta, u.SifreTalebi FROM Kullanici u JOIN Isletme i ON i.Id = u.IsletmeId
            WHERE u.SifreTalebi IS NOT NULL ORDER BY u.SifreTalebi DESC
            """;
        using var r = k.ExecuteReader();
        var l = new List<SifreTalebi>();
        while (r.Read()) l.Add(new(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetInt64(3)));
        return l;
    }

    /// <summary>İşletme kullanıcısı için 24 saat geçerli, tek kullanımlık şifre yenileme kodu üretir (öncekini geçersiz kılar).</summary>
    public string? KullaniciSifirlamaKoduUret(long isletmeId)
    {
        var kod = Anahtar.Uret(32);
        using var b = _db.Ac();
        return Veritabani.Calistir(b, """
            UPDATE Kullanici SET SifirlamaOzet = $k, SifirlamaSonu = $s, SifreTalebi = NULL
            WHERE Id = (SELECT u.Id FROM IsletmeUye m JOIN Kullanici u ON u.Id = m.KullaniciId
                        WHERE m.IsletmeId = $i AND u.Eposta NOT LIKE '%@sistem.invalid' ORDER BY m.Rol = 'sahip' DESC, u.Id LIMIT 1)
            RETURNING Id
            """, ("$k", Sifre.KodOzeti(kod)), ("$s", Saat.SimdiMs(_zaman) + (long)KullaniciSifirlamaSuresi.TotalMilliseconds), ("$i", isletmeId)) is long ? kod : null;
    }

    /// <summary>Kod geçerliyse sahibinin e-postası (sayfada "… için yeni şifre" yazmak için).</summary>
    public string? SifirlamaEpostasi(string? kod)
    {
        if (string.IsNullOrWhiteSpace(kod) || kod.Length > 64) return null;
        using var b = _db.Ac();
        return Veritabani.Calistir(b, "SELECT Eposta FROM Kullanici WHERE SifirlamaOzet = $k AND SifirlamaSonu > $s",
            ("$k", Sifre.KodOzeti(kod)), ("$s", Saat.SimdiMs(_zaman))) as string;
    }

    /// <summary>Kodu tek adımda harcayıp yeni şifreyi yazar; diğer cihazlardaki oturumlar kapanır.</summary>
    public string? KullaniciSifirla(string? kod, string? sifre, out Kullanici? kullanici)
    {
        kullanici = null;
        if (Sifre.Kontrol(sifre) is { } hata) return hata;
        if (string.IsNullOrWhiteSpace(kod) || kod.Length > 64) return "Bağlantı geçersiz ya da süresi dolmuş.";
        var damga = YeniDamga();
        using var b = _db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = """
            UPDATE Kullanici SET SifreOzet = $o, Damga = $d, SifirlamaOzet = NULL, SifirlamaSonu = NULL, SifreTalebi = NULL
            WHERE SifirlamaOzet = $k AND SifirlamaSonu > $s
            RETURNING Id, IsletmeId, AdSoyad, Eposta
            """;
        k.Parameters.AddWithValue("$o", Sifre.Ozetle(sifre!));
        k.Parameters.AddWithValue("$d", damga);
        k.Parameters.AddWithValue("$k", Sifre.KodOzeti(kod));
        k.Parameters.AddWithValue("$s", Saat.SimdiMs(_zaman));
        using var r = k.ExecuteReader();
        if (!r.Read()) return "Bağlantı geçersiz ya da süresi dolmuş.";
        kullanici = new Kullanici(r.GetInt64(0), r.GetInt64(1), r.GetString(2), r.GetString(3), damga);
        return null;
    }

    private void KurulumKoduHazirla()
    {
        if (!File.Exists(_yollar.KurulumKoduDosyasi))
            File.WriteAllText(_yollar.KurulumKoduDosyasi, Convert.ToHexString(RandomNumberGenerator.GetBytes(8)));
        _log.LogWarning("Yönetici hesabı yok. /yonetim/kurulum sayfasında App_Data/kurulum-kodu.txt içindeki kodla hesap oluşturun.");
    }

    // ================= İşletmeler (yönetici tarafı) =================

    public IReadOnlyList<IsletmeSatiri> Isletmeler()
    {
        using var b = _db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = """
            SELECT i.Id, i.Slug, i.Ad, i.Durum, u.Eposta, u.AdSoyad, i.Olusturma, i.KayitAnahtariSonu, u.SonGiris, i.Bitis, i.Deneme, i.Telefon
            FROM Isletme i LEFT JOIN Kullanici u ON u.Id = (
                SELECT m.KullaniciId FROM IsletmeUye m WHERE m.IsletmeId = i.Id ORDER BY m.Rol = 'sahip' DESC, m.KullaniciId LIMIT 1)
            WHERE i.DemoBitis IS NULL
            ORDER BY i.Olusturma DESC
            """;
        using var r = k.ExecuteReader();
        var l = new List<IsletmeSatiri>();
        while (r.Read())
            l.Add(new IsletmeSatiri(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3),
                r.IsDBNull(4) ? null : r.GetString(4), r.IsDBNull(5) ? null : r.GetString(5), r.GetInt64(6),
                r.IsDBNull(7) ? null : r.GetInt64(7), r.IsDBNull(8) ? null : r.GetInt64(8),
                r.IsDBNull(9) ? null : r.GetInt64(9), r.GetInt64(10) == 1, r.GetString(11)));
        return l;
    }

    public IsletmeSatiri? IsletmeSatiri(long id) => Isletmeler().FirstOrDefault(i => i.Id == id);

    /// <summary>Yeni işletme açar; kayıt anahtarını DÜZ METİN olarak yalnızca bir kez döndürür.</summary>
    public (long Id, string Anahtar)? IsletmeEkle(string? ad, string? slug, out string? hata)
    {
        ad = (ad ?? "").Trim();
        slug = (slug ?? "").Trim().ToLowerInvariant();
        hata = ad.Length is < 2 or > 60 ? "İşletme adı 2–60 karakter olmalı."
            : !SlugDeseni().IsMatch(slug) ? "Kısa ad 3–40 karakter olmalı; yalnızca küçük harf (Türkçe karakter olmadan), rakam ve tire."
            : AyrilmisAdlar.Contains(slug) || DemoPanel.DemoMu(slug) ? "Bu kısa ad sistemde kullanılıyor, başka bir ad seçin."
            : null;
        if (hata is not null) return null;

        lock (_kilit)
        {
            using var b = _db.Ac();
            if (Convert.ToInt64(Veritabani.Calistir(b, "SELECT COUNT(*) FROM Isletme WHERE Slug = $s", ("$s", slug))) > 0)
            {
                hata = "Bu kısa adla bir işletme zaten var.";
                return null;
            }
            if (Convert.ToInt64(Veritabani.Calistir(b, "SELECT COUNT(*) FROM EskiSlug WHERE Slug = $s", ("$s", slug))) > 0)
            {
                hata = "Bu kısa ad daha önce başka bir işletmede kullanıldı; eski QR'ları oraya yönlendiği için verilemez.";
                return null;
            }
            var anahtar = YeniKayitAnahtari();
            var simdi = Saat.SimdiMs(_zaman);
            var id = (long)Veritabani.Calistir(b, """
                INSERT INTO Isletme (Slug, Ad, GarsonAnahtari, Durum, KayitAnahtariOzet, KayitAnahtariSonu, Olusturma)
                VALUES ($s, $a, $g, 'kayit-bekliyor', $k, $son, $o) RETURNING Id
                """, ("$s", slug), ("$a", ad), ("$g", Anahtar.Uret(24)), ("$k", Sifre.KodOzeti(anahtar)),
                ("$son", simdi + (long)AnahtarSuresi.TotalMilliseconds), ("$o", simdi))!;
            return (id, anahtar);
        }
    }

    /// <summary>
    /// Kısa adı (menü adresi) değiştirir. Eski ad bu işletmeye kalıcı olarak ayrılır ve yeni adrese yönlenir:
    /// basılı QR'lar, garson ekranı ve paylaşılan bağlantılar çalışmaya devam eder.
    /// </summary>
    public string? SlugDegistir(long isletmeId, string? yeni)
    {
        var slug = (yeni ?? "").Trim().ToLowerInvariant();
        if (!SlugDeseni().IsMatch(slug)) return "Kısa ad 3–40 karakter olmalı; yalnızca küçük harf (Türkçe karakter olmadan), rakam ve tire.";
        if (AyrilmisAdlar.Contains(slug) || DemoPanel.DemoMu(slug)) return "Bu kısa ad sistemde kullanılıyor, başka bir ad seçin.";
        lock (_kilit)
        {
            using var b = _db.Ac();
            using var islem = b.BeginTransaction();
            if (Veritabani.Calistir(b, "SELECT Slug FROM Isletme WHERE Id = $i AND DemoBitis IS NULL", ("$i", isletmeId)) is not string eski)
                return "İşletme bulunamadı.";
            if (eski == slug) return null;
            if (eski == DemoVeri.Slug) return "Örnek Kafe'nin kısa adı değiştirilemez (demo paneller ona bağlı).";
            if (Convert.ToInt64(Veritabani.Calistir(b, "SELECT COUNT(*) FROM Isletme WHERE Slug = $s", ("$s", slug))) > 0)
                return "Bu kısa adla bir işletme zaten var.";
            if (Veritabani.Calistir(b, "SELECT IsletmeId FROM EskiSlug WHERE Slug = $s", ("$s", slug)) is long sahibi && sahibi != isletmeId)
                return "Bu kısa ad daha önce başka bir işletmede kullanıldı; eski QR'ları oraya yönlendiği için verilemez.";
            Veritabani.Calistir(b, "DELETE FROM EskiSlug WHERE Slug = $s", ("$s", slug)); // kendi eski adına geri dönüyor
            Veritabani.Calistir(b, "INSERT OR REPLACE INTO EskiSlug (Slug, IsletmeId, Tarih) VALUES ($e, $i, $t)",
                ("$e", eski), ("$i", isletmeId), ("$t", Saat.SimdiMs(_zaman)));
            Veritabani.Calistir(b, "UPDATE Isletme SET Slug = $s WHERE Id = $i", ("$s", slug), ("$i", isletmeId));
            islem.Commit();
            _log.LogInformation("İşletme {Id} kısa adı değişti: {Eski} → {Yeni}", isletmeId, eski, slug);
            return null;
        }
    }

    // ================= Kendi kendine kayıt (deneme) =================

    /// <summary>İşletme adından boş bir kısa ad üretir: "Çağlayan Döner" → "caglayan-doner", doluysa "caglayan-doner-2".</summary>
    public string BosSlug(string ad)
    {
        var temel = Slugla(ad);
        using var b = _db.Ac();
        bool Bos(string s) => !AyrilmisAdlar.Contains(s) && !DemoPanel.DemoMu(s)
            && Convert.ToInt64(Veritabani.Calistir(b, "SELECT (SELECT COUNT(*) FROM Isletme WHERE Slug = $s) + (SELECT COUNT(*) FROM EskiSlug WHERE Slug = $s)", ("$s", s))) == 0;
        if (Bos(temel)) return temel;
        for (var n = 2; n < 100; n++)
        {
            var aday = $"{temel[..Math.Min(temel.Length, 36)].TrimEnd('-')}-{n}";
            if (Bos(aday)) return aday;
        }
        return $"isletme-{RandomNumberGenerator.GetHexString(6).ToLowerInvariant()}";
    }

    public static string Slugla(string ad)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var c in ad.Trim().ToLower(new System.Globalization.CultureInfo("tr-TR")))
        {
            var d = c switch { 'ç' => 'c', 'ğ' => 'g', 'ı' => 'i', 'ö' => 'o', 'ş' => 's', 'ü' => 'u', 'â' => 'a', 'î' => 'i', 'û' => 'u', 'é' => 'e', _ => c };
            sb.Append(d is >= 'a' and <= 'z' or >= '0' and <= '9' ? d : '-');
        }
        var s = Regex.Replace(sb.ToString(), "-{2,}", "-").Trim('-');
        if (s.Length > 40) s = s[..40].TrimEnd('-');
        return s.Length >= 3 && SlugDeseni().IsMatch(s) ? s : (s.Length > 0 ? $"{s}-menu" : "isletme");
    }

    public static string? TelefonHatasi(string? girilen, out string temiz)
    {
        temiz = (girilen ?? "").Trim();
        var rakam = temiz.Count(char.IsAsciiDigit);
        if (temiz.Length > 25 || rakam is < 10 or > 15 || temiz.Any(c => !char.IsAsciiDigit(c) && c is not (' ' or '+' or '(' or ')' or '-')))
            return "Geçerli bir telefon numarası yazın (ör. 0532 123 45 67).";
        return null;
    }

    /// <summary>
    /// Ziyaretçinin kendi işletmesini açması: işletme + kullanıcı tek seferde, süre <paramref name="gun"/> gün.
    /// Kullanıcı kaydı tutmazsa (ör. e-posta kayıtlı) açılan işletme geri silinir.
    /// </summary>
    public KayitSonucu DenemeAc(string? isletmeAdi, string? adSoyad, string? eposta, string? telefon, string? sifre, int gun)
    {
        if (TelefonHatasi(telefon, out var tel) is { } th) return new KayitSonucu.Hatali(th, false);
        if (IsletmeEpostasiMi(eposta)) return new KayitSonucu.Hatali("Bu e-posta ile kayıtlı bir hesap var. Giriş yapın ya da şifrenizi sıfırlayın.", false);
        if (Sifre.Kontrol(sifre) is { } sh) return new KayitSonucu.Hatali(sh, false);
        var ad = (isletmeAdi ?? "").Trim();
        if (IsletmeEkle(ad, BosSlug(ad), out var hata) is not var (id, anahtar))
            return new KayitSonucu.Hatali(hata ?? "İşletme açılamadı.", false);

        var sonuc = KayitOl(anahtar, adSoyad, eposta, sifre);
        using var b = _db.Ac();
        if (sonuc is KayitSonucu.Basarili)
        {
            Veritabani.Calistir(b, "UPDATE Isletme SET Deneme = 1, Bitis = $b, Telefon = $t WHERE Id = $i",
                ("$b", Saat.SimdiMs(_zaman) + (long)TimeSpan.FromDays(gun).TotalMilliseconds), ("$t", tel), ("$i", id));
            _log.LogInformation("Deneme işletmesi açıldı: {Id}", id);
        }
        else Veritabani.Calistir(b, "DELETE FROM Isletme WHERE Id = $i AND Durum = 'kayit-bekliyor'", ("$i", id));
        return sonuc;
    }

    /// <summary>Tek kullanımlık (geçici) e-posta servisleri: bunlarla deneme açılmaz.</summary>
    private static readonly HashSet<string> GeciciAlanlar = new(StringComparer.OrdinalIgnoreCase)
    {
        "mailinator.com", "guerrillamail.com", "guerrillamail.net", "guerrillamail.org", "sharklasers.com", "grr.la", "10minutemail.com",
        "10minutemail.net", "temp-mail.org", "tempmail.com", "tempmail.net", "tempmail.dev", "tempmailo.com", "temp-mail.io", "yopmail.com",
        "yopmail.fr", "yopmail.net", "getnada.com", "nada.email", "dispostable.com", "maildrop.cc", "throwawaymail.com", "fakeinbox.com",
        "trashmail.com", "trashmail.de", "mohmal.com", "emailondeck.com", "mintemail.com", "tempr.email", "discard.email", "mailnesia.com",
        "moakt.com", "1secmail.com", "1secmail.org", "1secmail.net", "burnermail.io", "spamgourmet.com", "mytemp.email", "tempail.com",
        "emailfake.com", "crazymailing.com", "inboxkitten.com", "mail.tm", "mailpoof.com", "dropmail.me", "minuteinbox.com", "tmpmail.org",
        "tmpmail.net", "spambox.us", "mailcatch.com", "33mail.com", "harakirimail.com", "luxusmail.org", "emltmp.com", "linshiyouxiang.net",
    };

    public static bool GeciciEpostaMi(string eposta)
    {
        var at = eposta.LastIndexOf('@');
        if (at < 0) return false;
        var alan = eposta[(at + 1)..].Trim().TrimEnd('.');
        return GeciciAlanlar.Contains(alan) || GeciciAlanlar.Any(g => alan.EndsWith("." + g, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Telefonun son 10 hanesi: "+90 532 123 45 67" ile "0532 123 45 67" aynı numaradır.</summary>
    public static string TelefonAnahtari(string tel)
    {
        var r = new string(tel.Where(char.IsAsciiDigit).ToArray());
        return r.Length > 10 ? r[^10..] : r;
    }

    /// <summary>Bu telefonla daha önce bir işletme açılmış mı (deneme bitmiş ya da silinmemiş olsa bile)?</summary>
    public bool TelefonKullanildi(string tel)
    {
        var anahtar = TelefonAnahtari(tel);
        if (anahtar.Length < 10) return false;
        using var b = _db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = "SELECT Telefon FROM Isletme WHERE Telefon IS NOT NULL AND Telefon <> '' AND DemoBitis IS NULL";
        using var r = k.ExecuteReader();
        while (r.Read()) if (TelefonAnahtari(r.GetString(0)) == anahtar) return true;
        return false;
    }

    public const string TelefonKullanildiMesaji = "Bu telefon numarasıyla daha önce bir hesap açılmış; ücretsiz deneme her işletmeye bir kez verilir. Giriş yapın ya da paket almak için bize yazın.";

    public static readonly TimeSpan BasvuruSuresi = TimeSpan.FromHours(24);
    /// <summary>Aynı e-postaya saatte en çok bu kadar onay e-postası gider (başkasının adresine e-posta yağdırılamasın).</summary>
    public const int SaatlikBasvuruSiniri = 3;

    public sealed record DenemeBasvurusu(string IsletmeAdi, string AdSoyad, string Eposta, string Telefon, bool Ileti = false);

    /// <summary>Başvuru sonucu: e-posta kayıtlıysa Kod null, KayitliHesap true (sayfa yine "e-postanızı kontrol edin" der).</summary>
    public sealed record BasvuruSonucu(string? Hata, string? Kod, bool KayitliHesap, string Eposta, string AdSoyad);

    /// <summary>
    /// Deneme başvurusunu kaydeder; işletme AÇILMAZ. Onay bağlantısının kodunu yalnızca bir kez döndürür
    /// (veritabanında özeti durur). İşletme, bağlantı açılıp şifre belirlenince <see cref="DenemeOnayla"/> ile açılır.
    /// </summary>
    public BasvuruSonucu DenemeBasvur(string? isletmeAdi, string? adSoyad, string? eposta, string? telefon) => DenemeBasvur(isletmeAdi, adSoyad, eposta, telefon, false);

    /// <param name="ileti">Tanıtım e-postası onayı; hesap açılınca kullanıcıya işlenir.</param>
    public BasvuruSonucu DenemeBasvur(string? isletmeAdi, string? adSoyad, string? eposta, string? telefon, bool ileti)
    {
        var ad = (isletmeAdi ?? "").Trim();
        var kisi = (adSoyad ?? "").Trim();
        var e = (eposta ?? "").Trim();
        BasvuruSonucu Hata(string h) => new(h, null, false, e, kisi);
        if (ad.Length is < 2 or > 60) return Hata("İşletme adı 2–60 karakter olmalı.");
        if (kisi.Length is < 3 or > 80) return Hata("Ad soyad 3–80 karakter olmalı.");
        if (e.Length > 120 || !EpostaDeseni().IsMatch(e)) return Hata("Geçerli bir e-posta adresi yazın.");
        if (TelefonHatasi(telefon, out var tel) is { } th) return Hata(th);
        if (GeciciEpostaMi(e)) return Hata("Geçici (tek kullanımlık) e-posta adresleri kabul edilmiyor. Kendi e-posta adresinizi yazın; onay bağlantısı oraya gidecek.");
        if (TelefonKullanildi(tel)) return Hata(TelefonKullanildiMesaji);

        var simdi = Saat.SimdiMs(_zaman);
        using var b = _db.Ac();
        Veritabani.Calistir(b, "DELETE FROM DenemeBasvuru WHERE Son < $s", ("$s", simdi));
        if (Convert.ToInt64(Veritabani.Calistir(b, "SELECT COUNT(*) FROM DenemeBasvuru WHERE Eposta = $e AND Olusturma > $s",
                ("$e", e), ("$s", simdi - (long)TimeSpan.FromHours(1).TotalMilliseconds))) >= SaatlikBasvuruSiniri)
            return Hata("Bu adrese az önce onay e-postası gönderdik. Gelen kutunuzu (ve gereksiz klasörünü) kontrol edin ya da bir saat sonra tekrar deneyin.");
        if (IsletmeEpostasiMi(e)) return new(null, null, true, e, kisi);

        var kod = Anahtar.Uret(32);
        Veritabani.Calistir(b, """
            INSERT INTO DenemeBasvuru (KodOzet, IsletmeAdi, AdSoyad, Eposta, Telefon, Olusturma, Son, Ileti)
            VALUES ($k, $a, $p, $e, $t, $o, $s, $il)
            """, ("$il", ileti ? 1 : 0), ("$k", Sifre.KodOzeti(kod)), ("$a", ad), ("$p", kisi), ("$e", e), ("$t", tel), ("$o", simdi),
            ("$s", simdi + (long)BasvuruSuresi.TotalMilliseconds));
        _log.LogInformation("Deneme başvurusu alındı, onay bekliyor");
        return new(null, kod, false, e, kisi);
    }

    /// <summary>Onay bağlantısı geçerliyse başvurunun bilgileri.</summary>
    public DenemeBasvurusu? Basvuru(string? kod)
    {
        if (string.IsNullOrWhiteSpace(kod) || kod.Length > 80) return null;
        using var b = _db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = "SELECT IsletmeAdi, AdSoyad, Eposta, Telefon, Ileti FROM DenemeBasvuru WHERE KodOzet = $k AND Son > $s";
        k.Parameters.AddWithValue("$k", Sifre.KodOzeti(kod));
        k.Parameters.AddWithValue("$s", Saat.SimdiMs(_zaman));
        using var r = k.ExecuteReader();
        return r.Read() ? new(r.GetString(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetInt64(4) == 1) : null;
    }

    /// <summary>E-posta onaylandı ve şifre belirlendi: işletme ve hesap şimdi açılır; bu e-postanın tüm başvuruları silinir.</summary>
    public KayitSonucu DenemeOnayla(string? kod, string? sifre, int gun)
    {
        if (Basvuru(kod) is not { } bv) return new KayitSonucu.Hatali("Onay bağlantısı geçersiz, kullanılmış ya da süresi dolmuş. Kayıt formunu yeniden doldurun.", true);
        if (TelefonKullanildi(bv.Telefon)) return new KayitSonucu.Hatali(TelefonKullanildiMesaji, false); // aynı numarayla iki başvuru birden yapılmışsa
        var sonuc = DenemeAc(bv.IsletmeAdi, bv.AdSoyad, bv.Eposta, bv.Telefon, sifre, gun);
        if (sonuc is KayitSonucu.Basarili)
        {
            using var b = _db.Ac();
            Veritabani.Calistir(b, "DELETE FROM DenemeBasvuru WHERE Eposta = $e", ("$e", bv.Eposta));
        }
        return sonuc;
    }

    /// <summary>Kullanım süresi: <paramref name="ekle"/> null ise süresiz; yoksa bugünden ya da mevcut bitişten (hangisi ileriyse) uzatır.</summary>
    public bool SureVer(long isletmeId, TimeSpan? ekle)
    {
        using var b = _db.Ac();
        if (ekle is not { } e)
            return Veritabani.Calistir(b, "UPDATE Isletme SET Bitis = NULL, Deneme = 0 WHERE Id = $i AND DemoBitis IS NULL RETURNING Id", ("$i", isletmeId)) is not null;
        return Veritabani.Calistir(b, """
            UPDATE Isletme SET Bitis = MAX(COALESCE(Bitis, 0), $s) + $e, Deneme = 0 WHERE Id = $i AND DemoBitis IS NULL RETURNING Id
            """, ("$s", Saat.SimdiMs(_zaman)), ("$e", (long)e.TotalMilliseconds), ("$i", isletmeId)) is not null;
    }

    /// <summary>Kayıt olmamış işletmeye yeni anahtar verir (eskisi geçersiz olur).</summary>
    public string? AnahtarYenile(long isletmeId)
    {
        var anahtar = YeniKayitAnahtari();
        using var b = _db.Ac();
        var degisen = Veritabani.Calistir(b, """
            UPDATE Isletme SET KayitAnahtariOzet = $k, KayitAnahtariSonu = $son
            WHERE Id = $i AND Durum = 'kayit-bekliyor' RETURNING Id
            """, ("$k", Sifre.KodOzeti(anahtar)), ("$son", Saat.SimdiMs(_zaman) + (long)AnahtarSuresi.TotalMilliseconds), ("$i", isletmeId));
        return degisen is null ? null : anahtar;
    }

    /// <summary>Aktif ↔ askıda. Askıdaki işletmenin menüsü ve paneli kapanır.</summary>
    public bool DurumDegistir(long isletmeId, bool askiya)
    {
        using var b = _db.Ac();
        return Veritabani.Calistir(b, """
            UPDATE Isletme SET Durum = $d WHERE Id = $i AND Durum IN ('aktif','askida') RETURNING Id
            """, ("$d", askiya ? IsletmeDurumu.Askida : IsletmeDurumu.Aktif), ("$i", isletmeId)) is not null;
    }

    private static string YeniKayitAnahtari()
    {
        var k = RandomNumberGenerator.GetString(KodHarfleri, 12);
        return $"QRM-{k[..4]}-{k[4..8]}-{k[8..]}";
    }

    [GeneratedRegex("^[a-z0-9](?:[a-z0-9-]{1,38}[a-z0-9])$")]
    private static partial Regex SlugDeseni();

    // ================= İşletme kullanıcıları =================

    /// <summary>Anahtar geçerliyse işletmenin adını döndürür (kayıt sayfasında "Örnek Kafe için kayıt" yazmak için).</summary>
    public string? AnahtarIsletmesi(string? kod)
    {
        if (string.IsNullOrWhiteSpace(kod) || kod.Length > 40) return null;
        using var b = _db.Ac();
        return Veritabani.Calistir(b, """
            SELECT Ad FROM Isletme
            WHERE KayitAnahtariOzet = $k AND Durum = 'kayit-bekliyor' AND KayitAnahtariSonu > $s
            """, ("$k", Sifre.KodOzeti(kod)), ("$s", Saat.SimdiMs(_zaman))) as string;
    }

    public KayitSonucu KayitOl(string? kod, string? adSoyad, string? eposta, string? sifre)
    {
        adSoyad = (adSoyad ?? "").Trim();
        eposta = (eposta ?? "").Trim();
        if (adSoyad.Length is < 3 or > 80) return new KayitSonucu.Hatali("Ad soyad 3–80 karakter olmalı.", false);
        if (eposta.Length > 120 || !EpostaDeseni().IsMatch(eposta)) return new KayitSonucu.Hatali("Geçerli bir e-posta adresi yazın.", false);
        if (Sifre.Kontrol(sifre) is { } h) return new KayitSonucu.Hatali(h, false);
        if (string.IsNullOrWhiteSpace(kod) || kod.Length > 40) return new KayitSonucu.Hatali("Kayıt anahtarı hatalı ya da süresi dolmuş.", true);

        lock (_kilit)
        {
            using var b = _db.Ac();
            using var islem = b.BeginTransaction();
            var simdi = Saat.SimdiMs(_zaman);
            // Anahtarı tek adımda "harca": aynı anda iki kayıt denemesinden yalnız biri kazanır
            if (Veritabani.Calistir(b, """
                    UPDATE Isletme SET Durum = 'aktif', KayitAnahtariOzet = NULL, KayitAnahtariSonu = NULL
                    WHERE KayitAnahtariOzet = $k AND Durum = 'kayit-bekliyor' AND KayitAnahtariSonu > $s
                    RETURNING Id
                    """, ("$k", Sifre.KodOzeti(kod)), ("$s", simdi)) is not long isletmeId)
                return new KayitSonucu.Hatali("Kayıt anahtarı hatalı ya da süresi dolmuş.", true);

            using (var m = b.CreateCommand())
            {
                m.CommandText = "SELECT Id, AdSoyad, Eposta, SifreOzet, Damga FROM Kullanici WHERE Eposta = $e";
                m.Parameters.AddWithValue("$e", eposta);
                using var r = m.ExecuteReader();
                if (r.Read())
                {
                    // Kayıtlı kullanıcı yeni bir işletme (şube) açıyor: şifresi doğruysa işletme hesabına eklenir
                    if (!Sifre.DogruMu(r.GetString(3), sifre!))
                        return new KayitSonucu.Hatali("Bu e-postayla kayıtlı bir hesabınız var. Bu işletmeyi hesabınıza eklemek için mevcut şifrenizi yazın.", false); // işlem geri alınır, anahtar harcanmaz
                    var mevcut = new Kullanici(r.GetInt64(0), isletmeId, r.GetString(1), r.GetString(2), r.GetString(4));
                    r.Close();
                    Veritabani.Calistir(b, "INSERT OR REPLACE INTO IsletmeUye (KullaniciId, IsletmeId, Rol, Olusturma) VALUES ($k, $i, 'sahip', $o)",
                        ("$k", mevcut.Id), ("$i", isletmeId), ("$o", simdi));
                    Veritabani.Calistir(b, "UPDATE Kullanici SET IsletmeId = $i, SonGiris = $o WHERE Id = $k", ("$i", isletmeId), ("$o", simdi), ("$k", mevcut.Id));
                    islem.Commit();
                    _log.LogInformation("Kullanıcı {K} yeni işletme {I} ekledi", mevcut.Id, isletmeId);
                    return new KayitSonucu.Basarili(mevcut);
                }
            }

            var damga = YeniDamga();
            var id = (long)Veritabani.Calistir(b, """
                INSERT INTO Kullanici (IsletmeId, AdSoyad, Eposta, SifreOzet, Damga, Olusturma, SonGiris)
                VALUES ($i, $a, $e, $s, $d, $o, $o) RETURNING Id
                """, ("$i", isletmeId), ("$a", adSoyad), ("$e", eposta), ("$s", Sifre.Ozetle(sifre!)), ("$d", damga), ("$o", simdi))!;
            islem.Commit();
            return new KayitSonucu.Basarili(new Kullanici(id, isletmeId, adSoyad, eposta, damga));
        }
    }

    /// <summary>Bu e-postayla kayıtlı bir işletme kullanıcısı var mı (yönetim girişine yanlışlıkla yazılınca yol göstermek için).</summary>
    public bool IsletmeEpostasiMi(string? eposta)
    {
        var e = (eposta ?? "").Trim();
        if (!e.Contains('@')) return false;
        using var b = _db.Ac();
        return Convert.ToInt64(Veritabani.Calistir(b, "SELECT COUNT(*) FROM Kullanici WHERE Eposta = $e", ("$e", e))) > 0;
    }

    /// <summary>E-posta + şifre doğru ve işletme askıda değilse kullanıcıyı döndürür.</summary>
    /// <summary>Google ile giriş: e-postası doğrulanmış kullanıcı (şifre sorulmaz). Yoksa null.</summary>
    public Kullanici? EpostaIleBul(string eposta, out bool askida)
    {
        askida = false;
        using var b = _db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = """
            SELECT u.Id, u.IsletmeId, u.AdSoyad, u.Eposta, u.Damga, i.Durum
            FROM Kullanici u JOIN Isletme i ON i.Id = u.IsletmeId
            WHERE lower(u.Eposta) = $e AND i.DemoBitis IS NULL
            """;
        k.Parameters.AddWithValue("$e", eposta.Trim().ToLowerInvariant());
        using var r = k.ExecuteReader();
        if (!r.Read()) return null;
        var u = new Kullanici(r.GetInt64(0), r.GetInt64(1), r.GetString(2), r.GetString(3), r.GetString(4));
        r.Close();
        return GirisTamamla(b, u, out askida);
    }

    public long? KullaniciIdBul(string eposta)
    {
        using var b = _db.Ac();
        return Veritabani.Calistir(b, "SELECT Id FROM Kullanici WHERE Eposta = $e", ("$e", eposta.Trim())) as long?;
    }

    /// <summary>SMS koduyla giriş: kullanıcı (demo hariç); işletme askıdaysa null ve askida = true.</summary>
    public Kullanici? IdIleBul(long kullaniciId, out bool askida)
    {
        askida = false;
        using var b = _db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = """
            SELECT u.Id, u.IsletmeId, u.AdSoyad, u.Eposta, u.Damga, i.Durum
            FROM Kullanici u JOIN Isletme i ON i.Id = u.IsletmeId
            WHERE u.Id = $i AND i.DemoBitis IS NULL
            """;
        k.Parameters.AddWithValue("$i", kullaniciId);
        using var r = k.ExecuteReader();
        if (!r.Read()) return null;
        var u = new Kullanici(r.GetInt64(0), r.GetInt64(1), r.GetString(2), r.GetString(3), r.GetString(4));
        r.Close();
        return GirisTamamla(b, u, out askida);
    }

    public Kullanici? KullaniciDogrula(string? eposta, string? sifre, out bool askida)
    {
        askida = false;
        using var b = _db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = """
            SELECT u.Id, u.IsletmeId, u.AdSoyad, u.Eposta, u.SifreOzet, u.Damga, i.Durum
            FROM Kullanici u JOIN Isletme i ON i.Id = u.IsletmeId
            WHERE u.Eposta = $e
            """;
        k.Parameters.AddWithValue("$e", (eposta ?? "").Trim());
        using var r = k.ExecuteReader();
        if (!r.Read())
        {
            Sifre.DogruMu(SahteOzet, sifre ?? ""); // kayıtlı olmayan e-posta, süreden anlaşılmasın
            return null;
        }
        if (!Sifre.DogruMu(r.GetString(4), sifre ?? "")) return null;
        var u = new Kullanici(r.GetInt64(0), r.GetInt64(1), r.GetString(2), r.GetString(3), r.GetString(5));
        r.Close();
        return GirisTamamla(b, u, out askida);
    }

    /// <summary>
    /// Girişte açılacak işletmeyi seçer: varsayılan (son açılan) aktifse o, değilse aktif başka bir üyeliği.
    /// Hiç aktif işletmesi yoksa askıda sayılır.
    /// </summary>
    private Kullanici? GirisTamamla(Microsoft.Data.Sqlite.SqliteConnection b, Kullanici u, out bool askida)
    {
        askida = false;
        if (Veritabani.Calistir(b, """
                SELECT m.IsletmeId FROM IsletmeUye m JOIN Isletme i ON i.Id = m.IsletmeId
                WHERE m.KullaniciId = $k AND i.Durum = 'aktif' ORDER BY m.IsletmeId = $v DESC, m.IsletmeId LIMIT 1
                """, ("$k", u.Id), ("$v", u.IsletmeId)) is not long acilacak)
        { askida = true; return null; }
        Veritabani.Calistir(b, "UPDATE Kullanici SET SonGiris = $s, IsletmeId = $a WHERE Id = $i", ("$s", Saat.SimdiMs(_zaman)), ("$a", acilacak), ("$i", u.Id));
        return u with { IsletmeId = acilacak };
    }

    /// <summary>Oturum hâlâ geçerli mi: kullanıcı var, damgası aynı, işletme aktif.</summary>
    /// <summary>
    /// Örnek Kafe'yi (ana sayfa ve demoların şablonu) yönetimden düzenlemek için sistem kullanıcısı.
    /// Şifresi yok; yalnızca yönetici oturumundan açılır.
    /// </summary>
    /// <summary>Yöneticinin müşterinin paneline girmesi için işletmenin hesap sahibi (kayıt olmadıysa null).</summary>
    public Kullanici? IsletmeKullanicisi(long isletmeId)
    {
        using var b = _db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = """
            SELECT u.Id, u.AdSoyad, u.Eposta, u.Damga FROM IsletmeUye m JOIN Kullanici u ON u.Id = m.KullaniciId JOIN Isletme i ON i.Id = m.IsletmeId
            WHERE m.IsletmeId = $i AND i.DemoBitis IS NULL ORDER BY m.Rol = 'sahip' DESC, u.Id LIMIT 1
            """;
        k.Parameters.AddWithValue("$i", isletmeId);
        using var r = k.ExecuteReader();
        return r.Read() ? new Kullanici(r.GetInt64(0), isletmeId, r.GetString(1), r.GetString(2), r.GetString(3)) : null;
    }

    public Kullanici? OrnekKullanicisi()
    {
        lock (_kilit)
        {
            using var b = _db.Ac();
            if (Veritabani.Calistir(b, "SELECT Id FROM Isletme WHERE Slug = $s AND DemoBitis IS NULL", ("$s", DemoVeri.Slug)) is not long id) return null;
            using (var k = b.CreateCommand())
            {
                k.CommandText = "SELECT Id, AdSoyad, Eposta, Damga FROM Kullanici WHERE IsletmeId = $i ORDER BY Id LIMIT 1";
                k.Parameters.AddWithValue("$i", id);
                using var r = k.ExecuteReader();
                if (r.Read()) return new Kullanici(r.GetInt64(0), id, r.GetString(1), r.GetString(2), r.GetString(3));
            }
            var damga = Anahtar.Uret(24);
            const string eposta = "ornek-kafe@sistem.invalid";
            var yeni = (long)Veritabani.Calistir(b, """
                INSERT INTO Kullanici (IsletmeId, AdSoyad, Eposta, SifreOzet, Damga, Olusturma)
                VALUES ($i, 'Örnek Kafe (yönetici)', $e, '!', $d, $o) RETURNING Id
                """, ("$i", id), ("$e", eposta), ("$d", damga), ("$o", Saat.SimdiMs(_zaman)))!;
            return new Kullanici(yeni, id, "Örnek Kafe (yönetici)", eposta, damga);
        }
    }

    /// <summary>Oturum geçerli mi: kullanıcı var, damgası aynı, oturumdaki işletmenin hâlâ üyesi ve işletme aktif.</summary>
    public bool OturumGecerliMi(long kullaniciId, long isletmeId, string damga)
    {
        using var b = _db.Ac();
        var d = Veritabani.Calistir(b, """
            SELECT u.Damga FROM Kullanici u JOIN IsletmeUye m ON m.KullaniciId = u.Id JOIN Isletme i ON i.Id = m.IsletmeId
            WHERE u.Id = $i AND m.IsletmeId = $s AND i.Durum = 'aktif'
            """, ("$i", kullaniciId), ("$s", isletmeId)) as string;
        return d is not null && Anahtar.EsitMi(d, damga);
    }

    /// <summary>Şifre değişince damga yenilenir: diğer cihazlardaki oturumlar kapanır.</summary>
    public string? KullaniciSifreDegistir(long kullaniciId, string? mevcut, string? yeni, out Kullanici? guncel)
    {
        guncel = null;
        using var b = _db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = "SELECT IsletmeId, AdSoyad, Eposta, SifreOzet FROM Kullanici WHERE Id = $i";
        k.Parameters.AddWithValue("$i", kullaniciId);
        using var r = k.ExecuteReader();
        if (!r.Read() || !Sifre.DogruMu(r.GetString(3), mevcut ?? "")) return "Mevcut şifre hatalı.";
        if (Sifre.Kontrol(yeni) is { } hata) return hata;
        var (isletmeId, ad, eposta) = (r.GetInt64(0), r.GetString(1), r.GetString(2));
        r.Close();
        var damga = YeniDamga();
        Veritabani.Calistir(b, "UPDATE Kullanici SET SifreOzet = $s, Damga = $d WHERE Id = $i",
            ("$s", Sifre.Ozetle(yeni!)), ("$d", damga), ("$i", kullaniciId));
        guncel = new Kullanici(kullaniciId, isletmeId, ad, eposta, damga);
        return null;
    }

    private static readonly string SahteOzet = Sifre.Ozetle(Guid.NewGuid().ToString());
    private static string YeniDamga() => Guid.NewGuid().ToString("N");

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EpostaDeseni();
}
