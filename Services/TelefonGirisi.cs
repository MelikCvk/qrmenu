using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.DataProtection;

namespace QrMenu.Services;

/// <summary>SMS sağlayıcı ayarı (Yönetim → SMS). Şifre veri koruma anahtarıyla şifrelenip saklanır, sayfada gösterilmez.</summary>
public sealed class SmsAyari(Veritabani db, IDataProtectionProvider koruma)
{
    private readonly IDataProtector _koruyucu = koruma.CreateProtector("qrmenu.sms-ayari.v1");
    public const int VarsayilanGunlukSinir = 300;

    public string Kullanici => Oku("sms.kullanici");
    public string Baslik => Oku("sms.baslik");
    public int GunlukSinir => int.TryParse(Oku("sms.gunluk"), out var g) && g > 0 ? g : VarsayilanGunlukSinir;
    internal string Sifre
    {
        get
        {
            var s = Oku("sms.sifre");
            if (s.Length == 0) return "";
            try { return _koruyucu.Unprotect(s); } catch (CryptographicException) { return ""; }
        }
    }
    public bool Hazir => Kullanici.Length > 0 && Baslik.Length > 0 && Sifre.Length > 0;

    public string? Kaydet(string? kullanici, string? sifre, string? baslik, int gunluk)
    {
        var k = (kullanici ?? "").Trim(); var s = (sifre ?? "").Trim(); var b = (baslik ?? "").Trim();
        if (k.Length == 0 && s.Length == 0 && b.Length == 0) { foreach (var a in new[] { "sms.kullanici", "sms.sifre", "sms.baslik" }) Yaz(a, ""); return null; }
        if (k.Length is < 3 or > 40) return "Kullanıcı kodu (genelde 850… ile başlayan numara) 3–40 karakter olmalı.";
        if (b.Length is < 2 or > 11) return "Gönderici adı (başlık) 2–11 karakter olmalı, Netgsm'de onaylı başlığınızla aynı yazılmalı.";
        if (s.Length == 0 && Sifre.Length == 0) return "API şifresini girin.";
        if (s.Length > 100) return "Şifre çok uzun.";
        if (gunluk is < 10 or > 100000) return "Günlük sınır 10–100000 arası olmalı.";
        Yaz("sms.kullanici", k); Yaz("sms.baslik", b); Yaz("sms.gunluk", gunluk.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (s.Length > 0) Yaz("sms.sifre", _koruyucu.Protect(s));
        return null;
    }

    private string Oku(string ad)
    {
        using var b = db.Ac();
        return Veritabani.Calistir(b, "SELECT Deger FROM SistemAyari WHERE Ad = $a", ("$a", ad)) as string ?? "";
    }

    private void Yaz(string ad, string deger)
    {
        using var b = db.Ac();
        Veritabani.Calistir(b, "INSERT INTO SistemAyari (Ad, Deger) VALUES ($a, $d) ON CONFLICT (Ad) DO UPDATE SET Deger = excluded.Deger", ("$a", ad), ("$d", deger));
    }
}

/// <summary>SMS gönderen sağlayıcı. Başka bir sağlayıcıya geçmek için yalnızca bu arayüzün yeni bir uygulaması yazılır.</summary>
public interface ISmsGonderici
{
    bool Hazir { get; }
    /// <param name="no">10 haneli cep numarası (5XXXXXXXXX).</param>
    /// <returns>Hata açıklaması ya da başarıda null.</returns>
    Task<string?> Gonder(string no, string metin, CancellationToken iptal = default);
}

/// <summary>Netgsm (api.netgsm.com.tr): kullanıcı kodu + API şifresi + onaylı gönderici adı.</summary>
public sealed class NetgsmGonderici(SmsAyari ayar, ILogger<NetgsmGonderici> log) : ISmsGonderici
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };
    public bool Hazir => ayar.Hazir;

    public async Task<string?> Gonder(string no, string metin, CancellationToken iptal = default)
    {
        if (!Hazir) return "SMS gönderimi kurulu değil.";
        try
        {
            using var yanit = await Http.PostAsync("https://api.netgsm.com.tr/sms/send/get", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["usercode"] = ayar.Kullanici, ["password"] = ayar.Sifre, ["gsmno"] = no, ["message"] = metin,
                ["msgheader"] = ayar.Baslik, ["dil"] = "TR",
            }), iptal);
            var govde = (await yanit.Content.ReadAsStringAsync(iptal)).Trim();
            var kod = govde.Split(' ', 2)[0];
            if (yanit.IsSuccessStatusCode && kod is "00" or "01" or "02") return null;
            log.LogWarning("Netgsm SMS gönderilemedi: {Kod}", kod.Length > 6 ? kod[..6] : kod);
            return NetgsmHatasi(kod);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            log.LogWarning(e, "Netgsm'e ulaşılamadı");
            return "SMS sağlayıcısına ulaşılamadı. Biraz sonra tekrar deneyin.";
        }
    }

    public static string NetgsmHatasi(string kod) => kod switch
    {
        "20" => "Netgsm: mesaj metni ya da uzunluğu hatalı (kod 20).",
        "30" => "Netgsm: kullanıcı kodu/şifre hatalı, API yetkisi yok ya da IP kısıtı var (kod 30). Netgsm panelinde API kullanıcısını ve IP iznini kontrol edin.",
        "40" => "Netgsm: gönderici adı (başlık) tanımlı değil (kod 40). Başlığı Netgsm'deki onaylı hâliyle yazın.",
        "50" => "Netgsm: hesapta İYS kontrollü gönderim sorunu (kod 50).",
        "70" => "Netgsm: hatalı parametre (kod 70).",
        "80" => "Netgsm: gönderim sınırı aşıldı (kod 80).",
        "85" => "Netgsm: aynı numaraya çok kısa sürede çok sayıda mesaj (kod 85).",
        _ => $"Netgsm: SMS gönderilemedi (yanıt: {(kod.Length > 12 ? kod[..12] : kod)})."
    };
}

/// <summary>
/// İşletme sahibinin kayıtlı (doğrulanmış) cep telefonuyla SMS koduyla girişi. Kodlar 6 hane, 5 dk geçerli, en çok 5 deneme;
/// veritabanında yalnız özeti durur. Kötüye kullanıma karşı: numara başına 60 sn bekleme ve saatte 5, IP başına saatte 10,
/// sistem genelinde günlük sınır (SMS pompalama dolandırıcılığı bakiyeyi bitirmesin). Yalnız Türkiye cep numaraları.
/// </summary>
public sealed class TelefonGirisi(Veritabani db, ISmsGonderici sms, SmsAyari ayar, MarkaAyari marka, TimeProvider zaman, ILogger<TelefonGirisi> log)
{
    public const string AmacDogrula = "dogrula", AmacGiris = "giris";
    public static readonly TimeSpan KodSuresi = TimeSpan.FromMinutes(5);
    public const int AzamiDeneme = 5;

    public bool Hazir => sms.Hazir;

    /// <summary>"0532 123 45 67", "+90 532…", "532…" → "5321234567". Cep numarası değilse hata.</summary>
    public static string? Temizle(string? girilen, out string no)
    {
        var r = new string((girilen ?? "").Where(char.IsAsciiDigit).ToArray());
        if (r.StartsWith("90") && r.Length == 12) r = r[2..];
        if (r.StartsWith('0') && r.Length == 11) r = r[1..];
        no = r;
        return r.Length == 10 && r[0] == '5' ? null : "Geçerli bir cep telefonu yazın (ör. 0532 123 45 67).";
    }

    public static string Goster(string no) => no.Length == 10 ? $"0{no[..3]} {no[3..6]} {no[6..8]} {no[8..]}" : no;
    public static string Maskele(string no) => no.Length == 10 ? $"0{no[..3]} *** ** {no[8..]}" : no;

    public string? KayitliTelefon(long kullaniciId)
    {
        using var b = db.Ac();
        return Veritabani.Calistir(b, "SELECT Telefon FROM Kullanici WHERE Id = $i", ("$i", kullaniciId)) as string;
    }

    /// <summary>Kod gönderir. Giriş amacında numara kayıtlı değilse SMS gitmez ama başarılı görünür (numaraların kayıtlı olup olmadığı öğrenilemesin).</summary>
    public async Task<string?> KodGonder(string amac, string no, long? kullaniciId, string ip, CancellationToken iptal = default)
    {
        if (!sms.Hazir) return "SMS ile giriş şu anda kullanılamıyor.";
        var simdi = Saat.SimdiMs(zaman);
        long saat = (long)TimeSpan.FromHours(1).TotalMilliseconds, gun = (long)TimeSpan.FromDays(1).TotalMilliseconds;
        string kod;
        long satir;
        using (var b = db.Ac())
        {
            Veritabani.Calistir(b, "DELETE FROM SmsKod WHERE Olusturma < $s", ("$s", simdi - 2 * gun));
            if (Veritabani.Calistir(b, "SELECT MAX(Olusturma) FROM SmsKod WHERE Telefon = $t", ("$t", no)) is long son && simdi - son < 60_000)
                return $"Az önce kod gönderdik. {(60_000 - (simdi - son)) / 1000 + 1} sn sonra yeniden isteyebilirsiniz.";
            if (Sayi(b, "Telefon = $t", no, simdi - saat) >= 5) return "Bu numaraya çok sayıda kod gönderildi. Bir saat sonra tekrar deneyin.";
            if (Sayi(b, "Ip = $t", ip, simdi - saat) >= 10) return "Çok sayıda kod istendi. Bir saat sonra tekrar deneyin.";
            if (Sayi(b, "$t = $t", "", simdi - gun) >= ayar.GunlukSinir)
            {
                log.LogWarning("Günlük SMS sınırına ulaşıldı ({Sinir})", ayar.GunlukSinir);
                return "SMS ile giriş şu anda yoğun. E-posta ve şifrenizle giriş yapın.";
            }
            if (amac == AmacGiris)
            {
                kullaniciId = Veritabani.Calistir(b, "SELECT Id FROM Kullanici WHERE Telefon = $t", ("$t", no)) as long?;
                if (kullaniciId is null) { log.LogInformation("Kayıtsız numaraya giriş kodu istendi"); return null; }
            }
            kod = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
            satir = (long)Veritabani.Calistir(b, """
                INSERT INTO SmsKod (Amac, Telefon, KullaniciId, KodOzet, Son, Deneme, Kullanildi, Ip, Olusturma)
                VALUES ($a, $t, $k, $o, $s, 0, 0, $i, $n) RETURNING Id
                """, ("$a", amac), ("$t", no), ("$k", kullaniciId), ("$o", Ozet(kod)), ("$s", simdi + (long)KodSuresi.TotalMilliseconds),
                ("$i", ip), ("$n", simdi))!;
        }
        var markaAdi = marka.Oku().MarkaAdi;
        var metin = amac == AmacGiris
            ? $"{markaAdi} giris kodunuz: {kod}. 5 dakika gecerlidir. Bu kodu kimseyle paylasmayin."
            : $"{markaAdi} telefon dogrulama kodunuz: {kod}. 5 dakika gecerlidir.";
        if (await sms.Gonder(no, metin, iptal) is { } hata)
        {
            using var b = db.Ac();
            Veritabani.Calistir(b, "DELETE FROM SmsKod WHERE Id = $i", ("$i", satir)); // gönderilemeyen kod sınıra sayılmasın
            return hata;
        }
        return null;
    }

    private static long Sayi(Microsoft.Data.Sqlite.SqliteConnection b, string kosul, string deger, long sonra) =>
        Convert.ToInt64(Veritabani.Calistir(b, $"SELECT COUNT(*) FROM SmsKod WHERE ({kosul}) AND Olusturma > $s", ("$t", deger), ("$s", sonra)));

    /// <summary>Kodu dener; doğruysa kodun kullanıcısını döndürür ve kodu bir daha kullanılamaz yapar.</summary>
    public long? KodDogrula(string amac, string no, string? kod)
    {
        var k = new string((kod ?? "").Where(char.IsAsciiDigit).ToArray());
        using var b = db.Ac();
        using var c = b.CreateCommand();
        c.CommandText = """
            SELECT Id, KodOzet, KullaniciId FROM SmsKod
            WHERE Amac = $a AND Telefon = $t AND Kullanildi = 0 AND Son > $s AND Deneme < $d
            ORDER BY Id DESC LIMIT 1
            """;
        c.Parameters.AddWithValue("$a", amac); c.Parameters.AddWithValue("$t", no);
        c.Parameters.AddWithValue("$s", Saat.SimdiMs(zaman)); c.Parameters.AddWithValue("$d", AzamiDeneme);
        long id; string ozet; long? kullanici;
        using (var r = c.ExecuteReader())
        {
            if (!r.Read()) return null;
            (id, ozet, kullanici) = (r.GetInt64(0), r.GetString(1), r.IsDBNull(2) ? null : r.GetInt64(2));
        }
        var dogru = k.Length == 6 && CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(ozet), Encoding.ASCII.GetBytes(Ozet(k)));
        Veritabani.Calistir(b, dogru ? "UPDATE SmsKod SET Kullanildi = 1 WHERE Id = $i" : "UPDATE SmsKod SET Deneme = Deneme + 1 WHERE Id = $i", ("$i", id));
        return dogru ? kullanici : null;
    }

    /// <summary>Doğrulanmış numarayı kullanıcıya bağlar. Numara başka bir hesapta kayıtlıysa hata.</summary>
    public string? TelefonBagla(long kullaniciId, string no)
    {
        using var b = db.Ac();
        if (Veritabani.Calistir(b, "SELECT Id FROM Kullanici WHERE Telefon = $t AND Id <> $i", ("$t", no), ("$i", kullaniciId)) is long)
            return "Bu numara başka bir hesapta kayıtlı.";
        Veritabani.Calistir(b, "UPDATE Kullanici SET Telefon = $t WHERE Id = $i", ("$t", no), ("$i", kullaniciId));
        return null;
    }

    public void TelefonKaldir(long kullaniciId)
    {
        using var b = db.Ac();
        Veritabani.Calistir(b, "UPDATE Kullanici SET Telefon = NULL WHERE Id = $i", ("$i", kullaniciId));
    }

    private static string Ozet(string kod) => Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes("qrm-sms:" + kod)));
}
