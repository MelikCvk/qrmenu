using Microsoft.Data.Sqlite;

namespace QrMenu.Services;

/// <summary>Otomatik alan adı kurulumunun adımları (Isletme.OzelAlanDurum).</summary>
public static class AlanAdimi
{
    public const string Plesk = "plesk";     // Plesk'e takma ad ekleniyor
    public const string Dns = "dns";         // alan adının sunucuya yönlenmesi bekleniyor
    public const string Ssl = "ssl";         // Let's Encrypt sertifikası alınıyor
    public const string Kontrol = "kontrol"; // https://alan/ açılıyor mu
    public const string Tamam = "tamam";     // yayında
    public const string Hata = "hata";       // durdu; "Tekrar dene" bekliyor
    public static readonly string[] Suren = [Plesk, Dns, Ssl, Kontrol];
}

public sealed record AlanKurulumDurumu(string Alan, bool Aktif, string? Adim, string? Mesaj);

/// <summary>DNS ve HTTPS denetimi (testlerde sahtesi kullanılır).</summary>
public interface IAlanDenetci
{
    /// <summary>true: bizim sunucuya yönleniyor, false: yönlenmiyor, null: bakılamadı.</summary>
    Task<bool?> Dns(string alan, CancellationToken iptal);
    /// <summary>https://alan/ geçerli sertifikayla bizim uygulamayı açıyorsa null; yoksa sebebi.</summary>
    Task<string?> Https(string alan, CancellationToken iptal);
}

public sealed class AlanDenetci(AlanAdlari alanlar) : IAlanDenetci
{
    private static readonly HttpClient Http = new(new SocketsHttpHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(20) };

    public Task<bool?> Dns(string alan, CancellationToken iptal) => alanlar.DnsYonleniyorMu(alan, iptal);

    public async Task<string?> Https(string alan, CancellationToken iptal)
    {
        try
        {
            // robots.txt her alan adında bizim uygulamadan gelir; Plesk'in varsayılan sayfasıyla karışmaz
            var metin = await Http.GetStringAsync($"https://{alan}/robots.txt", iptal);
            return metin.Contains("Disallow: /panel") ? null : "Adres açılıyor ama QR Menü'ye bağlanmamış (Plesk takma adını kontrol edin).";
        }
        catch (HttpRequestException e) when (e.InnerException is System.Security.Authentication.AuthenticationException)
        {
            return "SSL sertifikası henüz bu adresi kapsamıyor.";
        }
        catch (HttpRequestException e)
        {
            return $"Adres açılmadı ({e.StatusCode?.ToString() ?? e.HttpRequestError.ToString()}).";
        }
        catch (TaskCanceledException) when (!iptal.IsCancellationRequested)
        {
            return "Adres zamanında cevap vermedi.";
        }
    }
}

/// <summary>
/// Firmanın alan adını baştan sona kendisi bağlar: Plesk takma adı → DNS → Let's Encrypt → https denetimi → yayına alma.
/// Dosya kopyalanmaz: bütün firmalar aynı uygulamada çalışır, takma ad yalnızca adresi bu siteye yönlendirir.
/// </summary>
public sealed class AlanKurulumu(Veritabani db, AlanAdlari alanlar, PleskAyari ayar, IPlesk plesk, IAlanDenetci denetci,
    TimeProvider zaman, ILogger<AlanKurulumu> log) : BackgroundService
{
    public static readonly TimeSpan DnsBekleme = TimeSpan.FromHours(72);
    private readonly SemaphoreSlim _uyandir = new(0);
    private readonly SemaphoreSlim _tekCalisma = new(1, 1);

    /// <summary>Kaydedilmiş alan adı için kurulumu (yeniden) başlatır. Plesk bağlı değilse elle kurulum sürer.</summary>
    public bool Baslat(long isletmeId)
    {
        if (!ayar.Hazir) return false;
        using var b = db.Ac();
        var d = Veritabani.Calistir(b, """
            UPDATE Isletme SET OzelAlanDurum = $d, OzelAlanMesaj = NULL, OzelAlanSira = $s, OzelAlanDeneme = 0, OzelAlanBaslangic = $s
            WHERE Id = $i AND OzelAlan IS NOT NULL AND OzelAlanAktif = 0 AND DemoBitis IS NULL RETURNING Id
            """, ("$d", AlanAdimi.Plesk), ("$s", Simdi), ("$i", isletmeId));
        if (d is null) return false;
        _uyandir.Release();
        return true;
    }

    public AlanKurulumDurumu? Durum(long isletmeId)
    {
        using var b = db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = "SELECT OzelAlan, OzelAlanAktif, OzelAlanDurum, OzelAlanMesaj FROM Isletme WHERE Id = $i AND OzelAlan IS NOT NULL";
        k.Parameters.AddWithValue("$i", isletmeId);
        using var r = k.ExecuteReader();
        return r.Read() ? new AlanKurulumDurumu(r.GetString(0), r.GetInt64(1) == 1, r.IsDBNull(2) ? null : r.GetString(2), r.IsDBNull(3) ? null : r.GetString(3)) : null;
    }

    /// <summary>Bu işletmenin takma adını bu uygulama mı ekledi (kaldırırken yalnızca öyleyse Plesk'ten silinir).</summary>
    public bool BizEkledik(long isletmeId)
    {
        using var b = db.Ac();
        return Convert.ToInt64(Veritabani.Calistir(b, "SELECT COALESCE(MAX(OzelAlanPlesk), 0) FROM Isletme WHERE Id = $i", ("$i", isletmeId))) == 1;
    }

    /// <summary>
    /// Alan adı değişti ya da kaldırıldı: eski takma adı Plesk'ten siler. Yalnızca bu uygulamanın eklediği ad silinir;
    /// Plesk'te zaten var olan (başka bir siteye ait olabilecek) bir ada asla dokunulmaz.
    /// </summary>
    public async Task<string?> TakmaAdSil(string alan, bool bizEkledik, CancellationToken iptal)
    {
        if (!bizEkledik || !ayar.Hazir) return null;
        try
        {
            var r = await plesk.TakmaAdSil(alan, iptal);
            return r.Basarili || YokDiyor(r.Cikti) ? null : r.Cikti;
        }
        catch (PleskHatasi e) { return e.Message; }
    }

    protected override async Task ExecuteAsync(CancellationToken iptal)
    {
        while (!iptal.IsCancellationRequested)
        {
            try { await Calistir(iptal); }
            catch (Exception e) when (e is not OperationCanceledException) { log.LogError(e, "Alan adı kurulumu çalışırken hata"); }
            try { await _uyandir.WaitAsync(TimeSpan.FromMinutes(1), iptal); }
            catch (OperationCanceledException) { return; }
        }
    }

    /// <summary>Sırası gelen bütün alan adlarını bir adım ilerletir (testler doğrudan çağırır).</summary>
    public async Task Calistir(CancellationToken iptal)
    {
        await _tekCalisma.WaitAsync(iptal);
        try
        {
            foreach (var (id, alan, adim, deneme, baslangic) in SirasiGelenler())
            {
                if (ayar.Oku() is not { } p) { Guncelle(id, AlanAdimi.Hata, "Plesk bağlantısı kaldırılmış. Yönetim → Sunucu'dan bağlanıp tekrar deneyin.", null); continue; }
                try
                {
                    switch (adim)
                    {
                        case AlanAdimi.Plesk: await PleskAdimi(id, alan, deneme, p, iptal); break;
                        case AlanAdimi.Dns: await DnsAdimi(id, alan, baslangic, p, iptal); break;
                        case AlanAdimi.Ssl: await SslAdimi(id, alan, deneme, p, iptal); break;
                        case AlanAdimi.Kontrol: await KontrolAdimi(id, alan, deneme, iptal); break;
                    }
                }
                catch (PleskHatasi e)
                {
                    Basarisiz(id, adim, deneme, e.Message, TimeSpan.FromMinutes(10), 6);
                }
            }
        }
        finally { _tekCalisma.Release(); }
    }

    private async Task PleskAdimi(long id, string alan, int deneme, PleskBilgi p, CancellationToken iptal)
    {
        // Firmaya verilen alt alan adı (deniz-kafe.cevikpos.com): DNS kaydını da biz açarız.
        // Kökün DNS'i Plesk'te değilse komut başarısız olur; o zaman tek seferlik *.kök kaydı gerekir (DNS adımı söyler).
        if (p.AltAlanKoku.Length > 0 && alan.EndsWith("." + p.AltAlanKoku, StringComparison.Ordinal))
        {
            var etiket = alan[..^(p.AltAlanKoku.Length + 1)];
            if (AyrilmisAdlar.Contains(etiket) || etiket.Contains('.'))
            {
                Guncelle(id, AlanAdimi.Hata, $"{alan} sistem/sunucu adı olarak ayrılmış; firmaya başka bir adres verin.", null);
                return;
            }
            var r = await plesk.DnsEkle(etiket, iptal);
            if (!r.Basarili && !VarDiyor(r.Cikti)) log.LogInformation("{Alan} için DNS kaydı açılamadı: {Cikti}", alan, r.Cikti);
        }

        var t = await plesk.TakmaAdEkle(alan, iptal);
        if (t.Basarili)
        {
            using (var b = db.Ac()) Veritabani.Calistir(b, "UPDATE Isletme SET OzelAlanPlesk = 1 WHERE Id = $i", ("$i", id));
            Guncelle(id, AlanAdimi.Dns, "Plesk'e eklendi. DNS'in sunucuya yönlenmesi bekleniyor.", Simdi, denemeSifirla: true);
        }
        else if (VarDiyor(t.Cikti) && BizEkledik(id))
            Guncelle(id, AlanAdimi.Dns, "Plesk'te hazır. DNS'in sunucuya yönlenmesi bekleniyor.", Simdi, denemeSifirla: true);
        else if (VarDiyor(t.Cikti))
            // Bu ad sunucuda başka bir site, alt alan ya da takma ad olarak var: ona dokunmadan dur
            Guncelle(id, AlanAdimi.Hata, $"{alan} sunucuda zaten kullanılıyor (başka bir sitenizin adı olabilir). Diğer siteye dokunulmadı; firmaya başka bir adres verin.", null);
        else if (t.Cikti.Contains("alias for a subdomain", StringComparison.OrdinalIgnoreCase))
            // Plesk alt alan adına (ör. qrmenu.cevikpos.com) takma ad eklemeye hiç izin vermez: tekrar denemenin anlamı yok
            Guncelle(id, AlanAdimi.Hata, $"Plesk'te \"{p.Site}\" bir alt alan adı olduğu için takma ad eklenemiyor. Menü {p.Site}/kısa-ad adresinde çalışmaya devam eder; alan adını boş bırakıp kaydedin.", null);
        else Basarisiz(id, AlanAdimi.Plesk, deneme, "Plesk takma adı eklenemedi: " + t.Cikti, TimeSpan.FromMinutes(10), 6);
    }

    private async Task DnsAdimi(long id, string alan, long baslangic, PleskBilgi p, CancellationToken iptal)
    {
        if (await denetci.Dns(alan, iptal) == true)
        {
            Guncelle(id, AlanAdimi.Ssl, "DNS yönlendi. SSL sertifikası alınıyor.", Simdi, denemeSifirla: true);
            return;
        }
        var altAlan = p.AltAlanKoku.Length > 0 && alan.EndsWith("." + p.AltAlanKoku, StringComparison.Ordinal);
        var tarif = altAlan
            ? $"DNS bekleniyor. {p.AltAlanKoku} DNS'i Plesk'te değilse alan adı firmasında bir kez *.{p.AltAlanKoku} → CNAME → {alanlar.AnaAlan} kaydı açın."
            : alanlar.KayitTarifi(alan, await alanlar.SunucuIp(iptal)) is var t && t.Kok
                ? $"DNS bekleniyor. Firmanın alan adı panelinde A kaydı: ad \"@\", değer {t.Deger}; ayrıca CNAME kaydı: ad \"www\", değer {alan}."
                : $"DNS bekleniyor. Firmanın alan adı panelinde CNAME kaydı: ad \"{t.Ad}\", değer {t.Deger}.";
        if (zaman.GetUtcNow().ToUnixTimeMilliseconds() - baslangic > (long)DnsBekleme.TotalMilliseconds)
            Guncelle(id, AlanAdimi.Hata, "DNS 3 gün içinde yönlenmedi. " + tarif, null);
        else
            Guncelle(id, AlanAdimi.Dns, tarif, Simdi + (long)TimeSpan.FromMinutes(5).TotalMilliseconds);
    }

    private async Task SslAdimi(long id, string alan, int deneme, PleskBilgi p, CancellationToken iptal)
    {
        // Let's Encrypt sertifikası sitenin bütün adlarını tek sertifikada taşır: yayındakiler de listede olmalı,
        // yoksa onların sertifikası düşer. DNS'i artık yönlenmeyen ad listeye girerse hepsi başarısız olur; onlar çıkarılır.
        // Kök alan adlarının www'si de sertifikaya girer, ama yalnızca DNS'i bize yönlendiyse (yoksa hepsi başarısız olur).
        var adlar = new List<string> { p.Site };
        foreach (var a in SertifikadakiAdlar(id))
            if (await denetci.Dns(a, iptal) == true)
            {
                adlar.Add(a);
                if (AlanAdlari.KokMu(a) && await denetci.Dns("www." + a, iptal) == true) adlar.Add("www." + a);
            }
        adlar.Add(alan);
        if (AlanAdlari.KokMu(alan) && await denetci.Dns("www." + alan, iptal) == true) adlar.Add("www." + alan);
        adlar = adlar.Distinct().ToList();
        if (adlar.Count > 100)
        {
            Guncelle(id, AlanAdimi.Hata, "SSL sertifikası en fazla 100 adres taşıyabilir; sınır doldu.", null);
            return;
        }

        var r = await plesk.SslAl(adlar, iptal);
        if (r is null)
        {
            // Bayi/müşteri hesabı: Let's Encrypt'i Plesk'teki "SSL It!" yapar. Adres https ile açılınca kendiliğinden yayına alınır.
            Guncelle(id, AlanAdimi.Kontrol, SslElleTarif(p, alan), Simdi, denemeSifirla: true);
            return;
        }
        if (!r.Basarili)
        {
            // Let's Encrypt saatte sınırlı başarısız deneme kabul eder: aralıklar uzun tutulur
            Basarisiz(id, AlanAdimi.Ssl, deneme, "SSL alınamadı: " + r.Cikti, TimeSpan.FromMinutes(30), 4);
            return;
        }
        // Aynı sertifika, sırada bekleyen diğer alan adlarını da kapsıyor: onlar için yeniden istenmez
        using var b = db.Ac();
        foreach (var a in adlar.Skip(1))
            Veritabani.Calistir(b, "UPDATE Isletme SET OzelAlanDurum = $d, OzelAlanMesaj = $m, OzelAlanSira = $s, OzelAlanDeneme = 0 WHERE OzelAlan = $a AND OzelAlanDurum = $ssl",
                ("$d", AlanAdimi.Kontrol), ("$m", "SSL alındı. Adres kontrol ediliyor."), ("$s", Simdi), ("$a", a), ("$ssl", AlanAdimi.Ssl));
    }

    private async Task KontrolAdimi(long id, string alan, int deneme, CancellationToken iptal)
    {
        if (await denetci.Https(alan, iptal) is not { } sorun)
        {
            using var b = db.Ac();
            Veritabani.Calistir(b, "UPDATE Isletme SET OzelAlanAktif = 1, OzelAlanDurum = $d, OzelAlanMesaj = NULL, OzelAlanSira = NULL, OzelAlanDeneme = 0 WHERE Id = $i",
                ("$d", AlanAdimi.Tamam), ("$i", id));
            alanlar.OnbellegiTemizle();
            log.LogInformation("{Alan} yayına alındı", alan);
            return;
        }
        if (ayar.Oku() is { Xml: true } p)
        {
            // SSL elle (SSL It!) alınacak: 7 gün boyunca 5 dakikada bir bakılır, alınınca kendiliğinden yayına girer
            if (deneme + 1 >= 7 * 24 * 12) Guncelle(id, AlanAdimi.Hata, sorun + " " + SslElleTarif(p, alan), null);
            else Guncelle(id, AlanAdimi.Kontrol, sorun + " " + SslElleTarif(p, alan), Simdi + (long)TimeSpan.FromMinutes(5).TotalMilliseconds, denemeArtir: true);
            return;
        }
        Basarisiz(id, AlanAdimi.Kontrol, deneme, sorun, TimeSpan.FromMinutes(2), 15);
    }

    private static string SslElleTarif(PleskBilgi p, string alan) =>
        p.AltAlanKoku.Length > 0 && alan.EndsWith("." + p.AltAlanKoku, StringComparison.Ordinal)
            ? $"SSL: Plesk → {p.Site} → SSL/TLS Sertifikaları'nda *.{p.AltAlanKoku} sertifikası seçiliyse bu adres zaten kapsanır. Değilse Let's Encrypt ile yenileyip takma adları işaretleyin; adres https ile açılınca kendiliğinden yayına alınır."
            : $"SSL: Plesk → {p.Site} → SSL/TLS Sertifikaları → Let's Encrypt → \"{alan}\" takma adını işaretleyip{(AlanAdlari.KokMu(alan) ? " \"www\" seçeneğini de açın," : "")} Yenile'ye basın; adres https ile açılınca kendiliğinden yayına alınır.";

    private IEnumerable<string> SertifikadakiAdlar(long haric)
    {
        using var b = db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = """
            SELECT OzelAlan FROM Isletme
            WHERE OzelAlan IS NOT NULL AND Id <> $i AND DemoBitis IS NULL
              AND (OzelAlanAktif = 1 OR OzelAlanDurum IN ('ssl', 'kontrol'))
            ORDER BY Id
            """;
        k.Parameters.AddWithValue("$i", haric);
        using var r = k.ExecuteReader();
        var liste = new List<string>();
        while (r.Read()) liste.Add(r.GetString(0));
        return liste;
    }

    private List<(long Id, string Alan, string Adim, int Deneme, long Baslangic)> SirasiGelenler()
    {
        using var b = db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = """
            SELECT Id, OzelAlan, OzelAlanDurum, OzelAlanDeneme, COALESCE(OzelAlanBaslangic, 0) FROM Isletme
            WHERE OzelAlan IS NOT NULL AND DemoBitis IS NULL AND OzelAlanAktif = 0
              AND OzelAlanDurum IN ('plesk', 'dns', 'ssl', 'kontrol') AND COALESCE(OzelAlanSira, 0) <= $s
            ORDER BY Id
            """;
        k.Parameters.AddWithValue("$s", Simdi);
        using var r = k.ExecuteReader();
        var liste = new List<(long, string, string, int, long)>();
        while (r.Read()) liste.Add((r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetInt32(3), r.GetInt64(4)));
        return liste;
    }

    private void Basarisiz(long id, string adim, int deneme, string mesaj, TimeSpan bekle, int enCok)
    {
        log.LogWarning("Alan adı kurulumu ({Adim}, deneme {Deneme}): {Mesaj}", adim, deneme + 1, mesaj);
        if (deneme + 1 >= enCok) Guncelle(id, AlanAdimi.Hata, mesaj, null);
        else Guncelle(id, adim, mesaj + " · Yeniden denenecek.", Simdi + (long)bekle.TotalMilliseconds, denemeArtir: true);
    }

    private void Guncelle(long id, string adim, string? mesaj, long? sira, bool denemeSifirla = false, bool denemeArtir = false)
    {
        using var b = db.Ac();
        Veritabani.Calistir(b, $"""
            UPDATE Isletme SET OzelAlanDurum = $d, OzelAlanMesaj = $m, OzelAlanSira = $s
                {(denemeSifirla ? ", OzelAlanDeneme = 0" : denemeArtir ? ", OzelAlanDeneme = OzelAlanDeneme + 1" : "")}
            WHERE Id = $i
            """, ("$d", adim), ("$m", mesaj), ("$s", sira), ("$i", id));
    }

    /// <summary>Sunucunun kendi işleri için kullanılan, firmaya verilmeyecek alt alan adları.</summary>
    public static readonly HashSet<string> AyrilmisAdlar =
        ["www", "mail", "webmail", "smtp", "imap", "pop", "pop3", "ftp", "ns", "ns1", "ns2", "ns3", "dns", "mx", "autodiscover", "autoconfig",
         "cpanel", "plesk", "panel", "admin", "api", "qrmenu", "iadego", "onlinedavetiye", "localhost", "test", "dev", "staging", "_dmarc", "_domainkey"];

    private long Simdi => zaman.GetUtcNow().ToUnixTimeMilliseconds();

    private static bool VarDiyor(string cikti) =>
        cikti.Contains("already exist", StringComparison.OrdinalIgnoreCase) || cikti.Contains("zaten", StringComparison.OrdinalIgnoreCase);

    private static bool YokDiyor(string cikti) =>
        cikti.Contains("does not exist", StringComparison.OrdinalIgnoreCase) || cikti.Contains("not found", StringComparison.OrdinalIgnoreCase);
}
