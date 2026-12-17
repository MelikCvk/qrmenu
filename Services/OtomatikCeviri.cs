using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Microsoft.AspNetCore.DataProtection;

namespace QrMenu.Services;

/// <summary>
/// Ücretsiz çeviri servislerinin ayarları: Microsoft Azure Translator (ücretsiz katman) ve MyMemory (anahtarsız).
/// Diskte şifreli durur; anahtar bir daha ekranda gösterilmez.
/// </summary>
public sealed class CeviriAyari(VeriYollari yollar, IDataProtectionProvider koruma)
{
    public sealed record Degerler(string AzureAnahtar = "", string AzureBolge = "", bool MyMemoryAcik = true, string MyMemoryEposta = "");

    private readonly IDataProtector _koruyucu = koruma.CreateProtector("qrmenu.ceviri-ayari.v1");
    private string Dosya => Path.Combine(yollar.Kok, "ceviri-ayari.dat");
    private Degerler? _onbellek;

    public Degerler Oku()
    {
        if (_onbellek is { } o) return o;
        var d = new Degerler();
        if (File.Exists(Dosya))
        {
            try { d = JsonSerializer.Deserialize<Degerler>(_koruyucu.Unprotect(File.ReadAllText(Dosya))) ?? d; }
            catch (Exception ex) when (ex is System.Security.Cryptography.CryptographicException or JsonException) { /* yeniden girilmeli */ }
        }
        return _onbellek = d;
    }

    private void Yaz(Degerler d)
    {
        File.WriteAllText(Dosya, _koruyucu.Protect(JsonSerializer.Serialize(d)));
        _onbellek = d;
    }

    public string? AzureKaydet(string? anahtar, string? bolge)
    {
        anahtar = (anahtar ?? "").Trim();
        bolge = (bolge ?? "").Trim().ToLowerInvariant();
        if (anahtar.Length is < 20 or > 200 || anahtar.Any(char.IsWhiteSpace)) return "Geçerli bir Azure anahtarı girin.";
        if (bolge.Length > 40 || bolge.Any(c => !char.IsAsciiLetterOrDigit(c))) return "Bölge yalnızca harf ve rakam olabilir (ör. westeurope). Global kaynakta boş bırakın.";
        Yaz(Oku() with { AzureAnahtar = anahtar, AzureBolge = bolge == "global" ? "" : bolge });
        return null;
    }

    public void AzureSil() => Yaz(Oku() with { AzureAnahtar = "", AzureBolge = "" });

    public string? MyMemoryKaydet(bool acik, string? eposta)
    {
        eposta = (eposta ?? "").Trim();
        if (eposta.Length > 0 && (eposta.Length > 100 || !eposta.Contains('@') || eposta.Any(char.IsWhiteSpace)))
            return "Geçerli bir e-posta girin ya da boş bırakın.";
        Yaz(Oku() with { MyMemoryAcik = acik, MyMemoryEposta = eposta });
        return null;
    }
}

/// <summary>Çeviri servislerinin ortak HTTP istemcisi.</summary>
public sealed record CeviriHttp(HttpClient Istemci);

/// <summary>Servis başına günlük karakter sayacı: ücretsiz sınırlara ne kadar yaklaşıldığını gösterir.</summary>
public sealed class CeviriSayaci(Veritabani db, TimeProvider zaman)
{
    private string Bugun => zaman.GetUtcNow().ToString("yyyy-MM-dd");

    public void Ekle(string servis, int karakter)
    {
        if (karakter <= 0) return;
        using var b = db.Ac();
        Veritabani.Calistir(b, """
            INSERT INTO CeviriSayac (Gun, Servis, Karakter) VALUES ($g, $s, $k)
            ON CONFLICT (Gun, Servis) DO UPDATE SET Karakter = Karakter + $k
            """, ("$g", Bugun), ("$s", servis), ("$k", karakter));
    }

    public long Bugunku(string servis) => Topla(servis, Bugun, Bugun);

    public long BuAy(string servis)
    {
        var ay = zaman.GetUtcNow().ToString("yyyy-MM");
        return Topla(servis, ay + "-01", ay + "-31");
    }

    private long Topla(string servis, string ilk, string son)
    {
        using var b = db.Ac();
        return Convert.ToInt64(Veritabani.Calistir(b, "SELECT COALESCE(SUM(Karakter), 0) FROM CeviriSayac WHERE Servis = $s AND Gun BETWEEN $i AND $o",
            ("$s", servis), ("$i", ilk), ("$o", son)));
    }
}

/// <summary>Microsoft Azure Translator (ücretsiz F0 katmanı: ayda 2 milyon karakter).</summary>
public sealed class AzureCevirmen(CeviriAyari ayar, HttpClient http, CeviriSayaci sayac, ILogger<AzureCevirmen> log) : ICevirmen
{
    public const string Ad = "azure";
    public string Adres { get; init; } = "https://api.cognitive.microsofttranslator.com";

    public bool Hazir => ayar.Oku().AzureAnahtar.Length > 0;

    public Task<IReadOnlyDictionary<string, string>> Cevir(IReadOnlyList<CeviriOgesi> ogeler, CancellationToken iptal) =>
        Cevir(ogeler, "en", iptal);

    public async Task<IReadOnlyDictionary<string, string>> Cevir(IReadOnlyList<CeviriOgesi> ogeler, string hedef, CancellationToken iptal)
    {
        var d = ayar.Oku();
        using var istek = new HttpRequestMessage(HttpMethod.Post, Adres + $"/translate?api-version=3.0&from=tr&to={Uri.EscapeDataString(MenuDili.AzureKodu(hedef))}&textType=plain")
        {
            Content = new StringContent(JsonSerializer.Serialize(ogeler.Select(o => new { Text = o.Metin })), Encoding.UTF8, "application/json"),
        };
        istek.Headers.Add("Ocp-Apim-Subscription-Key", d.AzureAnahtar);
        if (d.AzureBolge.Length > 0) istek.Headers.Add("Ocp-Apim-Subscription-Region", d.AzureBolge);

        HttpResponseMessage yanit;
        try { yanit = await http.SendAsync(istek, iptal); }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !iptal.IsCancellationRequested)
        {
            log.LogWarning(ex, "Azure çeviri servisine ulaşılamadı");
            throw new CeviriHatasi("Azure çeviri servisine ulaşılamadı.", ex, TimeSpan.FromMinutes(2));
        }
        using (yanit)
        {
            var govde = await yanit.Content.ReadAsStringAsync(iptal);
            switch (yanit.StatusCode)
            {
                case HttpStatusCode.OK: break;
                case HttpStatusCode.Unauthorized:
                    throw new CeviriHatasi("Azure anahtarı ya da bölgesi hatalı.", null, TimeSpan.FromMinutes(30));
                case HttpStatusCode.Forbidden:
                    throw new CeviriHatasi("Azure ücretsiz aylık çeviri sınırı doldu.", null, TimeSpan.FromHours(6));
                case HttpStatusCode.TooManyRequests:
                    throw new CeviriHatasi("Azure çeviri servisi yoğun.", null, TimeSpan.FromMinutes(1));
                default:
                    log.LogWarning("Azure çeviri hatası {Kod}: {Govde}", (int)yanit.StatusCode, govde.Length > 300 ? govde[..300] : govde);
                    throw new CeviriHatasi("Azure çeviri servisi yanıt vermedi.", null, TimeSpan.FromMinutes(2));
            }

            var sonuc = new Dictionary<string, string>();
            try
            {
                using var belge = JsonDocument.Parse(govde);
                var i = 0;
                foreach (var e in belge.RootElement.EnumerateArray())
                {
                    if (i >= ogeler.Count) break;
                    if (e.GetProperty("translations")[0].GetProperty("text").GetString() is { Length: > 0 } m) sonuc[ogeler[i].Kimlik] = m.Trim();
                    i++;
                }
            }
            catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException)
            {
                log.LogWarning(ex, "Azure çeviri yanıtı okunamadı");
                throw new CeviriHatasi("Azure çeviri yanıtı okunamadı.", ex, TimeSpan.FromMinutes(2));
            }
            sayac.Ekle(Ad, ogeler.Sum(o => o.Metin.Length));
            return sonuc;
        }
    }
}

/// <summary>MyMemory: anahtarsız ücretsiz çeviri (günde ~5.000 karakter; e-postayla ~50.000). Her metin ayrı istekle gider.</summary>
public sealed class MyMemoryCevirmen(CeviriAyari ayar, HttpClient http, CeviriSayaci sayac, ILogger<MyMemoryCevirmen> log) : ICevirmen
{
    public const string Ad = "mymemory";
    /// <summary>Servis tek istekte en çok 500 bayt kabul eder.</summary>
    public const int ParcaBayt = 450;
    public string Adres { get; init; } = "https://api.mymemory.translated.net";

    public bool Hazir => ayar.Oku().MyMemoryAcik;

    public Task<IReadOnlyDictionary<string, string>> Cevir(IReadOnlyList<CeviriOgesi> ogeler, CancellationToken iptal) =>
        Cevir(ogeler, "en", iptal);

    public async Task<IReadOnlyDictionary<string, string>> Cevir(IReadOnlyList<CeviriOgesi> ogeler, string hedef, CancellationToken iptal)
    {
        var sonuc = new ConcurrentDictionary<string, string>();
        CeviriHatasi? hata = null;
        using var kota = new CancellationTokenSource();
        using var ortak = CancellationTokenSource.CreateLinkedTokenSource(iptal, kota.Token);
        try
        {
            await Parallel.ForEachAsync(ogeler, new ParallelOptions { MaxDegreeOfParallelism = 3, CancellationToken = ortak.Token }, async (o, t) =>
            {
                try
                {
                    var parcalar = new List<string>();
                    foreach (var p in Bol(o.Metin)) parcalar.Add(await Tek(p, hedef, t));
                    sonuc[o.Kimlik] = string.Join(' ', parcalar);
                    sayac.Ekle(Ad, o.Metin.Length);
                }
                catch (CeviriHatasi ex)
                {
                    hata ??= ex;
                    if (ex.Ara > TimeSpan.FromMinutes(5)) kota.Cancel(); // günlük sınır doldu: kalanlar boşuna gitmesin
                }
            });
        }
        catch (OperationCanceledException) when (!iptal.IsCancellationRequested) { /* kota doldu */ }

        // Hiçbiri çevrilemediyse zincir sonraki servise geçsin; kısmen çevrildiyse eksikler sonra yeniden denenir
        if (sonuc.IsEmpty && hata is not null) throw hata;
        return sonuc;
    }

    private async Task<string> Tek(string metin, string hedef, CancellationToken iptal)
    {
        var eposta = ayar.Oku().MyMemoryEposta;
        var adres = $"{Adres}/get?q={Uri.EscapeDataString(metin)}&langpair=tr%7C{Uri.EscapeDataString(MenuDili.MyMemoryKodu(hedef))}" + (eposta.Length > 0 ? "&de=" + Uri.EscapeDataString(eposta) : "");
        string govde;
        try
        {
            using var yanit = await http.GetAsync(adres, iptal);
            govde = await yanit.Content.ReadAsStringAsync(iptal);
            if (yanit.StatusCode == HttpStatusCode.TooManyRequests)
                throw new CeviriHatasi("MyMemory günlük ücretsiz sınırı doldu.", null, TimeSpan.FromHours(3));
            if (!yanit.IsSuccessStatusCode)
                throw new CeviriHatasi("MyMemory yanıt vermedi.", null, TimeSpan.FromMinutes(2));
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !iptal.IsCancellationRequested)
        {
            log.LogWarning(ex, "MyMemory servisine ulaşılamadı");
            throw new CeviriHatasi("MyMemory servisine ulaşılamadı.", ex, TimeSpan.FromMinutes(2));
        }

        try
        {
            using var belge = JsonDocument.Parse(govde);
            var kok = belge.RootElement;
            var durum = kok.GetProperty("responseStatus") is { ValueKind: JsonValueKind.Number } n ? n.GetInt32()
                : int.TryParse(kok.GetProperty("responseStatus").GetString(), out var s) ? s : 0;
            var cevrilen = kok.GetProperty("responseData").GetProperty("translatedText").GetString() ?? "";
            // Hafızadaki kullanıcı çevirileri bazen bozuk (BÜYÜK HARF, nokta dizisi); varsa sinirsel makine çevirisi tercih edilir
            if (kok.TryGetProperty("matches", out var eslesmeler) && eslesmeler.ValueKind == JsonValueKind.Array)
                foreach (var e in eslesmeler.EnumerateArray())
                    if (e.TryGetProperty("created-by", out var kim) && kim.GetString() == "MT!"
                        && e.TryGetProperty("translation", out var t) && t.GetString() is { Length: > 0 } mt)
                    { cevrilen = mt; break; }
            var dolu = kok.TryGetProperty("quotaFinished", out var q) && q.ValueKind == JsonValueKind.True;
            if (dolu || durum == 429 || cevrilen.StartsWith("MYMEMORY WARNING", StringComparison.OrdinalIgnoreCase))
                throw new CeviriHatasi("MyMemory günlük ücretsiz sınırı doldu.", null, TimeSpan.FromHours(3));
            if (durum != 200 || cevrilen.Trim().Length == 0)
                throw new CeviriHatasi("MyMemory bu metni çeviremedi.", null, TimeSpan.Zero);
            return WebUtility.HtmlDecode(cevrilen).Trim();
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            log.LogWarning(ex, "MyMemory yanıtı okunamadı");
            throw new CeviriHatasi("MyMemory yanıtı okunamadı.", ex, TimeSpan.FromMinutes(2));
        }
    }

    /// <summary>Uzun metni cümle, olmadı kelime sınırından 450 baytlık parçalara böler.</summary>
    public static IEnumerable<string> Bol(string metin)
    {
        static int Bayt(string s) => Encoding.UTF8.GetByteCount(s);
        if (Bayt(metin) <= ParcaBayt) { yield return metin; yield break; }
        var parca = new StringBuilder();
        foreach (var kelime in metin.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var aday = parca.Length == 0 ? kelime : parca + " " + kelime;
            if (Bayt(aday) > ParcaBayt && parca.Length > 0)
            {
                yield return parca.ToString();
                parca.Clear().Append(kelime);
            }
            else parca.Clear().Append(aday);
            // Cümle bittiyse ve parça yarıyı geçtiyse burada kes: çeviri cümle bütünlüğünü korusun
            if (Bayt(parca.ToString()) > ParcaBayt / 2 && kelime.EndsWith('.'))
            {
                yield return parca.ToString();
                parca.Clear();
            }
        }
        if (parca.Length > 0) yield return parca.ToString();
    }
}

/// <summary>
/// Servisleri sırayla dener: Azure → MyMemory → (anahtarı varsa) Claude.
/// Sınırı dolan ya da hata veren servis bir süre atlanır; bir servisin çeviremediğini sonraki tamamlar.
/// </summary>
public sealed class CeviriZinciri(IReadOnlyList<(string Ad, ICevirmen Cevirmen)> servisler, TimeProvider zaman, ILogger<CeviriZinciri> log) : ICevirmen
{
    private readonly ConcurrentDictionary<string, DateTimeOffset> _ara = new();

    public bool Hazir => servisler.Any(s => s.Cevirmen.Hazir);

    /// <summary>Son başarılı çeviriyi yapan servis (yönetim sayfasındaki deneme için).</summary>
    public string? SonServis { get; private set; }

    private readonly ConcurrentDictionary<string, string> _sonHata = new();

    /// <summary>Servis şu an atlanıyorsa nedeni; çalışıyorsa null.</summary>
    public string? Durum(string servis) =>
        _ara.TryGetValue(servis, out var son) && son > zaman.GetUtcNow()
            ? $"{(_sonHata.TryGetValue(servis, out var h) ? h + " " : "")}Yeniden deneme: {Saat.YerelSaatDegeri(son)}."
            : null;

    /// <summary>Ayar değişti (yeni anahtar): beklemeden yeniden denensin.</summary>
    public void Sifirla(string servis)
    {
        _ara.TryRemove(servis, out _);
        _sonHata.TryRemove(servis, out _);
    }

    /// <summary>
    /// Servis çıktısını menüye yakışır hale getirir: boşlukları toplar, nokta dizilerini atar,
    /// kaynak büyük harf değilken TAMAMI BÜYÜK gelen çeviriyi düzeltir, sonunda nokta olmayan addan noktayı siler.
    /// </summary>
    public static string Duzelt(string kaynak, string ceviri)
    {
        var m = string.Join(' ', ceviri.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        m = System.Text.RegularExpressions.Regex.Replace(m, @"\s*\.{2,}\s*$", "");
        m = System.Text.RegularExpressions.Regex.Replace(m, @"\.{4,}", "…");
        static bool BuyukMu(string x) => x.Any(char.IsUpper) && !x.Any(char.IsLower);
        if (BuyukMu(m) && !BuyukMu(kaynak))
        {
            var kucuk = m.ToLowerInvariant();
            // Kaynak her kelimesi büyük harfle başlıyorsa (ürün adı) aynı biçim, yoksa cümle biçimi
            var basliktir = kaynak.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(k => !char.IsLetter(k[0]) || char.IsUpper(k[0]));
            m = basliktir
                ? string.Join(' ', kucuk.Split(' ').Select(k => k.Length > 0 ? char.ToUpperInvariant(k[0]) + k[1..] : k))
                : kucuk.Length > 0 ? char.ToUpperInvariant(kucuk[0]) + kucuk[1..] : kucuk;
        }
        if (m.EndsWith('.') && !kaynak.TrimEnd().EndsWith('.') && !m.EndsWith("..")) m = m[..^1];
        return m.Trim();
    }

    public Task<IReadOnlyDictionary<string, string>> Cevir(IReadOnlyList<CeviriOgesi> ogeler, CancellationToken iptal) =>
        Cevir(ogeler, "en", iptal);

    public async Task<IReadOnlyDictionary<string, string>> Cevir(IReadOnlyList<CeviriOgesi> ogeler, string hedef, CancellationToken iptal)
    {
        var sonuc = new Dictionary<string, string>();
        var kalan = ogeler;
        CeviriHatasi? sonHata = null;
        foreach (var (ad, cevirmen) in servisler)
        {
            if (kalan.Count == 0) break;
            if (!cevirmen.Hazir || Durum(ad) is not null) continue;
            try
            {
                var c = await cevirmen.Cevir(kalan, hedef, iptal);
                foreach (var (k, m) in c) if (m.Length > 0) sonuc[k] = m;
                if (c.Count > 0) SonServis = ad;
            }
            catch (CeviriHatasi ex)
            {
                sonHata = ex;
                log.LogInformation("Çeviri servisi {Servis} atlandı: {Mesaj}", ad, ex.Message);
                if (ex.Ara is { } ara && ara > TimeSpan.Zero) { _ara[ad] = zaman.GetUtcNow() + ara; _sonHata[ad] = ex.Message; }
            }
            kalan = kalan.Where(o => !sonuc.ContainsKey(o.Kimlik)).ToList();
        }
        foreach (var o in ogeler)
            if (sonuc.TryGetValue(o.Kimlik, out var m)) sonuc[o.Kimlik] = Duzelt(o.Metin, m);
        if (sonuc.Count == 0 && ogeler.Count > 0)
            throw new CeviriHatasi(sonHata is null
                ? "Çeviri servisleri şu an kullanılamıyor. Biraz sonra kendiliğinden yeniden denenecek."
                : $"Şu an çevrilemedi ({sonHata.Message}) Biraz sonra kendiliğinden yeniden denenecek.", sonHata);
        return sonuc;
    }
}

/// <summary>
/// Otomatik çeviri: panelde bir şey kaydedilince o işletmenin eksik İngilizcelerini (ve seçtiği ek dilleri) arka planda doldurur;
/// ayrıca 15 dakikada bir çevirisi açık tüm işletmeleri tarar (servis o an çalışmadıysa yeniden dener).
/// </summary>
public sealed class CeviriKuyrugu(Veritabani db, CeviriServisi ceviri, EkCeviriServisi ekCeviri, IHostEnvironment ortam, ILogger<CeviriKuyrugu> log) : BackgroundService
{
    public static readonly TimeSpan TaramaAraligi = TimeSpan.FromMinutes(15);
    private readonly Channel<long> _kuyruk = Channel.CreateBounded<long>(new BoundedChannelOptions(500) { FullMode = BoundedChannelFullMode.DropOldest });

    /// <summary>İşletmenin menüsü değişti: kısa süre içinde eksik çevirileri doldur.</summary>
    public void Durt(long isletmeId) => _kuyruk.Writer.TryWrite(isletmeId);

    protected override async Task ExecuteAsync(CancellationToken iptal)
    {
        if (ortam.IsEnvironment("Test")) return;
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(20), iptal);
            var sonTarama = DateTimeOffset.MinValue;
            while (!iptal.IsCancellationRequested)
            {
                var bekleyen = new HashSet<long>();
                if (DateTimeOffset.UtcNow - sonTarama >= TaramaAraligi)
                {
                    bekleyen.UnionWith(Acik().Keys);
                    sonTarama = DateTimeOffset.UtcNow;
                }
                else
                {
                    using var sure = CancellationTokenSource.CreateLinkedTokenSource(iptal);
                    sure.CancelAfter(TaramaAraligi - (DateTimeOffset.UtcNow - sonTarama));
                    try
                    {
                        bekleyen.Add(await _kuyruk.Reader.ReadAsync(sure.Token));
                        // Art arda kayıtlar tek seferde çevrilsin
                        await Task.Delay(TimeSpan.FromSeconds(3), iptal);
                    }
                    catch (OperationCanceledException) when (!iptal.IsCancellationRequested) { continue; }
                }
                while (_kuyruk.Reader.TryRead(out var id)) bekleyen.Add(id);

                var acik = Acik();
                foreach (var id in bekleyen)
                {
                    if (!acik.TryGetValue(id, out var d)) continue;
                    if (d.Ingilizce) await Isle(id, iptal);
                    foreach (var dil in d.EkDiller) if (!await EkIsle(id, dil, iptal)) break;
                }
            }
        }
        catch (OperationCanceledException) when (iptal.IsCancellationRequested) { }
    }

    private async Task Isle(long isletmeId, CancellationToken iptal)
    {
        if (!ceviri.Hazir) return;
        var once = int.MaxValue;
        try
        {
            // Büyük menü birkaç turda biter; ilerleme durursa (servis çeviremiyor) bir sonraki taramaya kalır
            for (var tur = 0; tur < 20; tur++)
            {
                var (_, kalan) = await ceviri.ArkaPlandaCevir(isletmeId, iptal);
                if (kalan == 0 || kalan >= once) break;
                once = kalan;
            }
        }
        catch (CeviriHatasi ex) { log.LogInformation("İşletme {Id} otomatik çevirisi ertelendi: {Mesaj}", isletmeId, ex.Message); }
        catch (Exception ex) when (ex is not OperationCanceledException) { log.LogWarning(ex, "İşletme {Id} otomatik çevirisi başarısız", isletmeId); }
    }

    /// <summary>Ek dilin eksiklerini doldurur; servisler kullanılamıyorsa false (sıradaki diller de beklesin).</summary>
    private async Task<bool> EkIsle(long isletmeId, string dil, CancellationToken iptal)
    {
        if (!ekCeviri.Hazir) return false;
        var once = int.MaxValue;
        try
        {
            for (var tur = 0; tur < 20; tur++)
            {
                var kalan = await ekCeviri.Cevir(isletmeId, dil, iptal);
                if (kalan == 0 || kalan >= once) break;
                once = kalan;
            }
            return true;
        }
        catch (CeviriHatasi ex) { log.LogInformation("İşletme {Id} {Dil} çevirisi ertelendi: {Mesaj}", isletmeId, dil, ex.Message); return false; }
        catch (Exception ex) when (ex is not OperationCanceledException) { log.LogWarning(ex, "İşletme {Id} {Dil} çevirisi başarısız", isletmeId, dil); return false; }
    }

    /// <summary>Çevirisi açık (İngilizce ya da ek dil) etkin işletmeler.</summary>
    private Dictionary<long, (bool Ingilizce, IReadOnlyList<string> EkDiller)> Acik()
    {
        using var b = db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = "SELECT Id, Slug, Ingilizce, EkDiller FROM Isletme WHERE (Ingilizce = 1 OR EkDiller <> '') AND Durum = 'aktif'";
        using var r = k.ExecuteReader();
        var l = new Dictionary<long, (bool, IReadOnlyList<string>)>();
        // Demo işletmeler ücretsiz kotayı harcamasın
        while (r.Read())
            if (!DemoPanel.DemoMu(r.GetString(1))) l[r.GetInt64(0)] = (r.GetInt64(2) == 1, MenuDili.Coz(r.GetString(3)));
        return l;
    }
}
