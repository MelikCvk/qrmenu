using Microsoft.AspNetCore.DataProtection;

namespace QrMenu.Services;

/// <summary>Kampanya/tanıtım e-postasına izin veren işletme kullanıcısı.</summary>
public sealed record IzinliKisi(long Id, string AdSoyad, string Eposta, string IsletmeAdi, long Tarih, string Kaynak);

/// <summary>
/// Ticari elektronik ileti (tanıtım e-postası) izni. Onay kutusu hiçbir zaman önceden işaretli gelmez;
/// her onay ve ret tarih, kaynak ve IP ile <c>IletiIzniKaydi</c> tablosunda kanıt olarak saklanır.
/// Her tanıtım e-postasında tek tıkla ret bağlantısı bulunur.
/// </summary>
public sealed class TanitimIzni(Veritabani db, TimeProvider zaman, IDataProtectionProvider koruma)
{
    private readonly IDataProtector _ret = koruma.CreateProtector("QrMenu.IletiRet.v1");

    public void Ayarla(long kullaniciId, bool onay, string kaynak, string? ip)
    {
        var simdi = Saat.SimdiMs(zaman);
        using var b = db.Ac();
        using var islem = b.BeginTransaction();
        if (Veritabani.Calistir(b, "SELECT Eposta FROM Kullanici WHERE Id = $i", ("$i", kullaniciId)) is not string eposta) return;
        Veritabani.Calistir(b, "UPDATE Kullanici SET Ileti = $o, IletiTarih = $t, IletiKaynak = $k WHERE Id = $i",
            ("$o", onay ? 1 : 0), ("$t", simdi), ("$k", kaynak), ("$i", kullaniciId));
        Veritabani.Calistir(b, "INSERT INTO IletiIzniKaydi (KullaniciId, Eposta, Onay, Kaynak, Ip, Tarih) VALUES ($i, $e, $o, $k, $p, $t)",
            ("$i", kullaniciId), ("$e", eposta), ("$o", onay ? 1 : 0), ("$k", kaynak), ("$p", ip ?? ""), ("$t", simdi));
        islem.Commit();
    }

    public bool IzinVarMi(long kullaniciId)
    {
        using var b = db.Ac();
        return Convert.ToInt64(Veritabani.Calistir(b, "SELECT COALESCE((SELECT Ileti FROM Kullanici WHERE Id = $i), 0)", ("$i", kullaniciId))) == 1;
    }

    /// <summary>İzin veren gerçek kullanıcılar (demo ve kurulmamış işletmeler hariç), en yeni onay başta.</summary>
    public IReadOnlyList<IzinliKisi> Izinliler()
    {
        using var b = db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = """
            SELECT u.Id, u.AdSoyad, u.Eposta, i.Ad, COALESCE(u.IletiTarih, 0), u.IletiKaynak
            FROM Kullanici u JOIN Isletme i ON i.Id = u.IsletmeId
            WHERE u.Ileti = 1 AND i.DemoBitis IS NULL AND i.Durum <> 'kayit-bekliyor'
            ORDER BY u.IletiTarih DESC
            """;
        using var r = k.ExecuteReader();
        var l = new List<IzinliKisi>();
        while (r.Read()) l.Add(new(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetInt64(4), r.GetString(5)));
        return l;
    }

    public int ToplamKullanici()
    {
        using var b = db.Ac();
        return Convert.ToInt32(Veritabani.Calistir(b, """
            SELECT COUNT(*) FROM Kullanici u JOIN Isletme i ON i.Id = u.IsletmeId WHERE i.DemoBitis IS NULL AND i.Durum <> 'kayit-bekliyor'
            """));
    }

    /// <summary>E-postadaki ret bağlantısının kodu: kullanıcıya özel, süresiz, tahmin edilemez.</summary>
    public string RetKodu(long kullaniciId) => _ret.Protect(kullaniciId.ToString(System.Globalization.CultureInfo.InvariantCulture));

    public long? RetCoz(string? kod)
    {
        if (string.IsNullOrWhiteSpace(kod) || kod.Length > 400) return null;
        try { return long.TryParse(_ret.Unprotect(kod), out var id) ? id : null; }
        catch (System.Security.Cryptography.CryptographicException) { return null; }
    }

    public static string TarihYazisi(long ms) =>
        TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeMilliseconds(ms), SistemEpostalari.TurkiyeSaati).ToString("dd.MM.yyyy HH:mm");

    public static string KaynakAdi(string k) => k switch
    {
        "kayit" => "kayıt formu", "deneme" => "deneme formu", "panel" => "panel", "eposta" => "e-posta bağlantısı", _ => k
    };

    /// <summary>CSV (Excel Türkçe için ; ayraçlı, UTF-8 BOM'lu): dış bir e-posta aracına aktarmak için.</summary>
    public byte[] Csv()
    {
        static string H(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";
        var sb = new System.Text.StringBuilder("Ad Soyad;E-posta;İşletme;Onay tarihi;Kaynak\r\n");
        foreach (var x in Izinliler())
            sb.Append($"{H(x.AdSoyad)};{H(x.Eposta)};{H(x.IsletmeAdi)};{TarihYazisi(x.Tarih)};{KaynakAdi(x.Kaynak)}\r\n");
        return [.. System.Text.Encoding.UTF8.GetPreamble(), .. System.Text.Encoding.UTF8.GetBytes(sb.ToString())];
    }
}

/// <summary>Yönetimden toplu tanıtım e-postası: arka planda, saniyede bir, tek seferde bir gönderim.</summary>
public sealed class TanitimGonderimi(TanitimIzni izin, SistemEpostalari eposta, ILogger<TanitimGonderimi> log)
{
    private int _calisiyor;
    public int Toplam { get; private set; }
    public int Gonderilen { get; private set; }
    public int Hatali { get; private set; }
    public string SonKonu { get; private set; } = "";
    public bool Calisiyor => _calisiyor == 1;

    public static string? Denetle(string? konu, string? metin, string? dugmeYazi, string? dugmeAdres)
    {
        if ((konu ?? "").Trim().Length is < 3 or > 120) return "Konu 3–120 karakter olmalı.";
        if ((metin ?? "").Trim().Length is < 10 or > 5000) return "Metin 10–5000 karakter olmalı.";
        var y = (dugmeYazi ?? "").Trim(); var a = (dugmeAdres ?? "").Trim();
        if (y.Length > 0 != a.Length > 0) return "Düğme için hem yazıyı hem adresi yazın (ya da ikisini de boş bırakın).";
        if (a.Length > 0 && !(Uri.TryCreate(a, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps)) return "Düğme adresi https:// ile başlamalı.";
        return null;
    }

    public bool Baslat(string konu, string metin, string? dugmeYazi, string? dugmeAdres)
    {
        if (Interlocked.CompareExchange(ref _calisiyor, 1, 0) != 0) return false;
        var kisiler = izin.Izinliler();
        (Toplam, Gonderilen, Hatali, SonKonu) = (kisiler.Count, 0, 0, konu.Trim());
        _ = Task.Run(async () =>
        {
            try
            {
                foreach (var k in kisiler)
                {
                    if (!izin.IzinVarMi(k.Id)) continue; // bu arada vazgeçtiyse gönderilmez
                    try { await eposta.Tanitim(k.Eposta, k.AdSoyad, konu, metin, dugmeYazi, dugmeAdres, izin.RetKodu(k.Id)); Gonderilen++; }
                    catch (Exception ex) { Hatali++; log.LogWarning(ex, "Tanıtım e-postası gönderilemedi"); }
                    await Task.Delay(1000);
                }
                log.LogInformation("Tanıtım e-postası bitti: {G}/{T}, hatalı {H}", Gonderilen, Toplam, Hatali);
            }
            finally { Interlocked.Exchange(ref _calisiyor, 0); }
        });
        return true;
    }
}
