using System.Text.RegularExpressions;

namespace QrMenu.Services;

public sealed record EkipUyesi(long KullaniciId, string AdSoyad, string Eposta, string Rol, long? SonGiris);
public sealed record UyeIsletmesi(long IsletmeId, string Ad, string Slug, string Rol);
public sealed record EkipDaveti(long Id, string Eposta, string Rol, long Son);
public sealed record DavetBilgisi(long Id, long IsletmeId, string IsletmeAdi, string Eposta, string Rol, bool HesapVar);

/// <summary>
/// Ekip ve şubeler. Roller: <b>sahip</b> her şeyi yönetir (ekip, paket ve ödeme dahil); <b>müdür</b> menü, fiyat, masa,
/// sipariş, kampanya ve görünümü yönetir, paket/ödeme ve ekip sayfalarına giremez. Her işletmede en az bir sahip kalır.
/// </summary>
public sealed partial class EkipDeposu(Veritabani db, TimeProvider zaman, ILogger<EkipDeposu> log)
{
    public const string Sahip = "sahip", Mudur = "mudur";
    public const int AzamiUye = 20;
    public static readonly TimeSpan DavetSuresi = TimeSpan.FromDays(7);

    public static string RolAdi(string rol) => rol == Sahip ? "Sahip" : rol == Mudur ? "Müdür" : rol;
    public static bool RolGecerli(string? rol) => rol is Sahip or Mudur;

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EpostaDeseni();

    public string? Rol(long kullaniciId, long isletmeId)
    {
        using var b = db.Ac();
        return Veritabani.Calistir(b, "SELECT Rol FROM IsletmeUye WHERE KullaniciId = $k AND IsletmeId = $i", ("$k", kullaniciId), ("$i", isletmeId)) as string;
    }

    public IReadOnlyList<EkipUyesi> Uyeler(long isletmeId)
    {
        using var b = db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = """
            SELECT u.Id, u.AdSoyad, u.Eposta, m.Rol, u.SonGiris FROM IsletmeUye m JOIN Kullanici u ON u.Id = m.KullaniciId
            WHERE m.IsletmeId = $i AND u.Eposta NOT LIKE '%@sistem.invalid'
            ORDER BY m.Rol = 'sahip' DESC, m.Olusturma, u.Id
            """;
        k.Parameters.AddWithValue("$i", isletmeId);
        using var r = k.ExecuteReader();
        var l = new List<EkipUyesi>();
        while (r.Read()) l.Add(new(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3), r.IsDBNull(4) ? null : r.GetInt64(4)));
        return l;
    }

    /// <summary>Kullanıcının girebildiği (aktif, demo olmayan) işletmeleri.</summary>
    public IReadOnlyList<UyeIsletmesi> Isletmeleri(long kullaniciId)
    {
        using var b = db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = """
            SELECT i.Id, i.Ad, i.Slug, m.Rol FROM IsletmeUye m JOIN Isletme i ON i.Id = m.IsletmeId
            WHERE m.KullaniciId = $k AND i.Durum = 'aktif' AND i.DemoBitis IS NULL ORDER BY i.Ad COLLATE NOCASE
            """;
        k.Parameters.AddWithValue("$k", kullaniciId);
        using var r = k.ExecuteReader();
        var l = new List<UyeIsletmesi>();
        while (r.Read()) l.Add(new(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3)));
        return l;
    }

    /// <summary>İşletme değiştirilince bir sonraki girişte de bu işletme açılsın.</summary>
    public void VarsayilanYap(long kullaniciId, long isletmeId)
    {
        using var b = db.Ac();
        Veritabani.Calistir(b, "UPDATE Kullanici SET IsletmeId = $i WHERE Id = $k AND EXISTS (SELECT 1 FROM IsletmeUye WHERE KullaniciId = $k AND IsletmeId = $i)",
            ("$i", isletmeId), ("$k", kullaniciId));
    }

    public void UyeEkle(Microsoft.Data.Sqlite.SqliteConnection b, long kullaniciId, long isletmeId, string rol) =>
        Veritabani.Calistir(b, """
            INSERT INTO IsletmeUye (KullaniciId, IsletmeId, Rol, Olusturma) VALUES ($k, $i, $r, $o)
            ON CONFLICT (KullaniciId, IsletmeId) DO UPDATE SET Rol = excluded.Rol
            """, ("$k", kullaniciId), ("$i", isletmeId), ("$r", rol), ("$o", Saat.SimdiMs(zaman)));

    private static long SahipSayisi(Microsoft.Data.Sqlite.SqliteConnection b, long isletmeId) =>
        Convert.ToInt64(Veritabani.Calistir(b, "SELECT COUNT(*) FROM IsletmeUye WHERE IsletmeId = $i AND Rol = 'sahip'", ("$i", isletmeId)));

    public string? RolDegistir(long isletmeId, long kullaniciId, string? rol)
    {
        if (!RolGecerli(rol)) return "Geçersiz rol.";
        using var b = db.Ac();
        using var islem = b.BeginTransaction();
        var eski = Veritabani.Calistir(b, "SELECT Rol FROM IsletmeUye WHERE IsletmeId = $i AND KullaniciId = $k", ("$i", isletmeId), ("$k", kullaniciId)) as string;
        if (eski is null) return "Bu kişi ekipte değil.";
        if (eski == Sahip && rol != Sahip && SahipSayisi(b, isletmeId) <= 1) return "İşletmede en az bir sahip kalmalı. Önce başka birini sahip yapın.";
        Veritabani.Calistir(b, "UPDATE IsletmeUye SET Rol = $r WHERE IsletmeId = $i AND KullaniciId = $k", ("$r", rol), ("$i", isletmeId), ("$k", kullaniciId));
        islem.Commit();
        return null;
    }

    /// <summary>
    /// Kişiyi işletmeden çıkarır. Başka işletmesi varsa varsayılanı oraya geçer; hiç işletmesi kalmazsa hesabı silinir
    /// (e-posta yeniden kullanılabilsin). Açık oturumu bir sonraki istekte kapanır.
    /// </summary>
    public string? UyeCikar(long isletmeId, long kullaniciId)
    {
        using var b = db.Ac();
        using var islem = b.BeginTransaction();
        var rol = Veritabani.Calistir(b, "SELECT Rol FROM IsletmeUye WHERE IsletmeId = $i AND KullaniciId = $k", ("$i", isletmeId), ("$k", kullaniciId)) as string;
        if (rol is null) return "Bu kişi ekipte değil.";
        if (rol == Sahip && SahipSayisi(b, isletmeId) <= 1) return "İşletmenin tek sahibi çıkarılamaz.";
        Veritabani.Calistir(b, "DELETE FROM IsletmeUye WHERE IsletmeId = $i AND KullaniciId = $k", ("$i", isletmeId), ("$k", kullaniciId));
        if (Veritabani.Calistir(b, "SELECT IsletmeId FROM IsletmeUye WHERE KullaniciId = $k ORDER BY IsletmeId LIMIT 1", ("$k", kullaniciId)) is long baska)
            Veritabani.Calistir(b, "UPDATE Kullanici SET IsletmeId = $b WHERE Id = $k AND IsletmeId = $i", ("$b", baska), ("$k", kullaniciId), ("$i", isletmeId));
        else
            Veritabani.Calistir(b, "DELETE FROM Kullanici WHERE Id = $k", ("$k", kullaniciId));
        islem.Commit();
        log.LogInformation("Kullanıcı {K} işletme {I} ekibinden çıkarıldı", kullaniciId, isletmeId);
        return null;
    }

    // ---------- Davetler ----------

    /// <summary>Davet bağlantısının kodunu yalnızca bir kez döndürür. Aynı e-postaya önceki davet geçersiz olur.</summary>
    public string? DavetOlustur(long isletmeId, string? eposta, string? rol, out string? kod)
    {
        kod = null;
        var e = (eposta ?? "").Trim();
        if (e.Length > 120 || !EpostaDeseni().IsMatch(e)) return "Geçerli bir e-posta adresi yazın.";
        if (!RolGecerli(rol)) return "Rol seçin.";
        using var b = db.Ac();
        if (Convert.ToInt64(Veritabani.Calistir(b, """
                SELECT COUNT(*) FROM IsletmeUye m JOIN Kullanici u ON u.Id = m.KullaniciId WHERE m.IsletmeId = $i AND lower(u.Eposta) = lower($e)
                """, ("$i", isletmeId), ("$e", e))) > 0)
            return "Bu kişi zaten ekipte.";
        if (Convert.ToInt64(Veritabani.Calistir(b, "SELECT COUNT(*) FROM IsletmeUye WHERE IsletmeId = $i", ("$i", isletmeId))) >= AzamiUye)
            return $"Bir işletmede en çok {AzamiUye} kişi olabilir.";
        var simdi = Saat.SimdiMs(zaman);
        Veritabani.Calistir(b, "DELETE FROM Davet WHERE (IsletmeId = $i AND Eposta = $e) OR Son < $s", ("$i", isletmeId), ("$e", e), ("$s", simdi));
        kod = Anahtar.Uret(32);
        Veritabani.Calistir(b, "INSERT INTO Davet (IsletmeId, Eposta, Rol, KodOzet, Son, Olusturma) VALUES ($i, $e, $r, $k, $s, $o)",
            ("$i", isletmeId), ("$e", e), ("$r", rol), ("$k", Sifre.KodOzeti(kod)), ("$s", simdi + (long)DavetSuresi.TotalMilliseconds), ("$o", simdi));
        return null;
    }

    public IReadOnlyList<EkipDaveti> Davetler(long isletmeId)
    {
        using var b = db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = "SELECT Id, Eposta, Rol, Son FROM Davet WHERE IsletmeId = $i AND Son > $s ORDER BY Id DESC";
        k.Parameters.AddWithValue("$i", isletmeId);
        k.Parameters.AddWithValue("$s", Saat.SimdiMs(zaman));
        using var r = k.ExecuteReader();
        var l = new List<EkipDaveti>();
        while (r.Read()) l.Add(new(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetInt64(3)));
        return l;
    }

    public void DavetSil(long isletmeId, long id)
    {
        using var b = db.Ac();
        Veritabani.Calistir(b, "DELETE FROM Davet WHERE Id = $d AND IsletmeId = $i", ("$d", id), ("$i", isletmeId));
    }

    public DavetBilgisi? DavetBul(string? kod)
    {
        if (string.IsNullOrWhiteSpace(kod) || kod.Length > 80) return null;
        using var b = db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = """
            SELECT d.Id, d.IsletmeId, i.Ad, d.Eposta, d.Rol, EXISTS (SELECT 1 FROM Kullanici u WHERE lower(u.Eposta) = lower(d.Eposta))
            FROM Davet d JOIN Isletme i ON i.Id = d.IsletmeId
            WHERE d.KodOzet = $k AND d.Son > $s AND i.Durum = 'aktif' AND i.DemoBitis IS NULL
            """;
        k.Parameters.AddWithValue("$k", Sifre.KodOzeti(kod));
        k.Parameters.AddWithValue("$s", Saat.SimdiMs(zaman));
        using var r = k.ExecuteReader();
        return r.Read() ? new(r.GetInt64(0), r.GetInt64(1), r.GetString(2), r.GetString(3), r.GetString(4), r.GetInt64(5) == 1) : null;
    }

    /// <summary>Kayıtlı kullanıcı daveti kabul eder (kimliği şifre ya da Google ile doğrulandıktan sonra).</summary>
    public bool DavetKabul(string? kod, long kullaniciId)
    {
        if (DavetBul(kod) is not { } d) return false;
        using var b = db.Ac();
        using var islem = b.BeginTransaction();
        if (!string.Equals(Veritabani.Calistir(b, "SELECT Eposta FROM Kullanici WHERE Id = $k", ("$k", kullaniciId)) as string, d.Eposta, StringComparison.OrdinalIgnoreCase))
            return false;
        UyeEkle(b, kullaniciId, d.IsletmeId, d.Rol);
        Veritabani.Calistir(b, "UPDATE Kullanici SET IsletmeId = $i WHERE Id = $k", ("$i", d.IsletmeId), ("$k", kullaniciId));
        Veritabani.Calistir(b, "DELETE FROM Davet WHERE Id = $d", ("$d", d.Id));
        islem.Commit();
        return true;
    }

    /// <summary>Hesabı olmayan kişi davetle hesap açar (e-posta davetteki adres).</summary>
    public KayitSonucu DavetleHesapAc(string? kod, string? adSoyad, string? sifre)
    {
        if (DavetBul(kod) is not { } d) return new KayitSonucu.Hatali("Davet bağlantısı geçersiz ya da süresi dolmuş. İşletme sahibinden yeni davet isteyin.", true);
        if (d.HesapVar) return new KayitSonucu.Hatali("Bu e-postayla zaten bir hesap var; şifrenizle giriş yaparak daveti kabul edin.", false);
        var ad = (adSoyad ?? "").Trim();
        if (ad.Length is < 3 or > 80) return new KayitSonucu.Hatali("Ad soyad 3–80 karakter olmalı.", false);
        if (Sifre.Kontrol(sifre) is { } h) return new KayitSonucu.Hatali(h, false);
        using var b = db.Ac();
        using var islem = b.BeginTransaction();
        var damga = Anahtar.Uret(24);
        var simdi = Saat.SimdiMs(zaman);
        var id = (long)Veritabani.Calistir(b, """
            INSERT INTO Kullanici (IsletmeId, AdSoyad, Eposta, SifreOzet, Damga, Olusturma, SonGiris)
            VALUES ($i, $a, $e, $s, $d, $o, $o) RETURNING Id
            """, ("$i", d.IsletmeId), ("$a", ad), ("$e", d.Eposta), ("$s", Sifre.Ozetle(sifre!)), ("$d", damga), ("$o", simdi))!;
        UyeEkle(b, id, d.IsletmeId, d.Rol); // tetikleyici "sahip" yazdı; davetteki rol geçerli
        Veritabani.Calistir(b, "DELETE FROM Davet WHERE Id = $d", ("$d", d.Id));
        islem.Commit();
        return new KayitSonucu.Basarili(new Kullanici(id, d.IsletmeId, ad, d.Eposta, damga));
    }
}
