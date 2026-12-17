using System.Net;
using System.Text;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

public sealed class OtomatikCeviriTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "qrmenu-test-" + Guid.NewGuid().ToString("N"));
    private readonly FakeTimeProvider _zaman = new(new DateTimeOffset(2026, 12, 17, 9, 0, 0, TimeSpan.Zero));
    private readonly CeviriAyari _ayar;
    private readonly CeviriSayaci _sayac;

    public OtomatikCeviriTestleri()
    {
        var yollar = new VeriYollari(_klasor);
        var db = new Veritabani(yollar);
        db.Hazirla();
        _ayar = new CeviriAyari(yollar, new EphemeralDataProtectionProvider());
        _sayac = new CeviriSayaci(db, _zaman);
    }

    private sealed class SahteSunucu(Func<HttpRequestMessage, HttpResponseMessage> yanit) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Istekler { get; } = [];
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage istek, CancellationToken iptal)
        {
            lock (Istekler) Istekler.Add(istek);
            return Task.FromResult(yanit(istek));
        }
    }

    private static HttpResponseMessage Json(string govde, HttpStatusCode kod = HttpStatusCode.OK) =>
        new(kod) { Content = new StringContent(govde, Encoding.UTF8, "application/json") };

    private static string MyMemoryYaniti(string metin, int durum = 200) =>
        $$"""{"responseData":{"translatedText":{{System.Text.Json.JsonSerializer.Serialize(metin)}},"match":0.85},"quotaFinished":false,"responseStatus":{{durum}}}""";

    private static CeviriOgesi Oge(string k, string m) => new(k, m, 300);

    [Fact]
    public async Task MyMemory_cevirir_html_kacislarini_cozer_ve_sayar()
    {
        var sunucu = new SahteSunucu(i =>
        {
            var q = Uri.UnescapeDataString(i.RequestUri!.Query.Split("q=")[1].Split('&')[0]);
            return Json(MyMemoryYaniti(q == "Çay" ? "Tea" : "Chef&#39;s rice"));
        });
        var c = new MyMemoryCevirmen(_ayar, new HttpClient(sunucu), _sayac, NullLogger<MyMemoryCevirmen>.Instance);
        var s = await c.Cevir([Oge("a", "Çay"), Oge("b", "Şefin pilavı")], default);
        Assert.Equal("Tea", s["a"]);
        Assert.Equal("Chef's rice", s["b"]);
        Assert.Contains("langpair=tr%7Cen", sunucu.Istekler[0].RequestUri!.Query);
        Assert.DoesNotContain("de=", sunucu.Istekler[0].RequestUri!.Query); // e-posta girilmedikçe gönderilmez
        Assert.Equal("Çay".Length + "Şefin pilavı".Length, _sayac.Bugunku(MyMemoryCevirmen.Ad));
    }

    [Fact]
    public async Task MyMemory_gunluk_sinir_dolunca_hata_verir_ve_bekletir()
    {
        var sunucu = new SahteSunucu(_ => Json(MyMemoryYaniti("MYMEMORY WARNING: YOU USED ALL AVAILABLE FREE TRANSLATIONS FOR TODAY", 429)));
        var c = new MyMemoryCevirmen(_ayar, new HttpClient(sunucu), _sayac, NullLogger<MyMemoryCevirmen>.Instance);
        var h = await Assert.ThrowsAsync<CeviriHatasi>(() => c.Cevir([Oge("a", "Çay")], default));
        Assert.True(h.Ara > TimeSpan.FromHours(1));
    }

    [Fact]
    public void MyMemory_uzun_metni_500_bayti_asmayan_parcalara_boler()
    {
        var metin = string.Join(' ', Enumerable.Repeat("Közde pişmiş şiş köfte, çoban salatası.", 15));
        var parcalar = MyMemoryCevirmen.Bol(metin).ToList();
        Assert.True(parcalar.Count > 1);
        Assert.All(parcalar, p => Assert.True(Encoding.UTF8.GetByteCount(p) <= MyMemoryCevirmen.ParcaBayt));
        Assert.Equal(metin, string.Join(' ', parcalar));
        Assert.Single(MyMemoryCevirmen.Bol("Kısa metin"));
    }

    [Fact]
    public async Task Azure_toplu_cevirir_anahtar_ve_bolge_basliklariyla()
    {
        Assert.Null(_ayar.AzureKaydet("azure-test-anahtari-0123456789", "WestEurope"));
        var sunucu = new SahteSunucu(_ => Json("""[{"translations":[{"text":"Tea","to":"en"}]},{"translations":[{"text":"Chicken rice","to":"en"}]}]"""));
        var c = new AzureCevirmen(_ayar, new HttpClient(sunucu), _sayac, NullLogger<AzureCevirmen>.Instance);
        var s = await c.Cevir([Oge("a", "Çay"), Oge("b", "Tavuklu pilav")], default);
        Assert.Equal(("Tea", "Chicken rice"), (s["a"], s["b"]));
        var i = Assert.Single(sunucu.Istekler);
        Assert.Equal("azure-test-anahtari-0123456789", i.Headers.GetValues("Ocp-Apim-Subscription-Key").Single());
        Assert.Equal("westeurope", i.Headers.GetValues("Ocp-Apim-Subscription-Region").Single());
        Assert.Contains("from=tr&to=en", i.RequestUri!.Query);
        Assert.Equal(16, _sayac.BuAy(AzureCevirmen.Ad));
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "anahtar")]
    [InlineData(HttpStatusCode.Forbidden, "sınır")]
    public async Task Azure_hatalari_anlasilir_ve_bekletir(HttpStatusCode kod, string beklenen)
    {
        Assert.Null(_ayar.AzureKaydet("azure-test-anahtari-0123456789", ""));
        var c = new AzureCevirmen(_ayar, new HttpClient(new SahteSunucu(_ => Json("{}", kod))), _sayac, NullLogger<AzureCevirmen>.Instance);
        var h = await Assert.ThrowsAsync<CeviriHatasi>(() => c.Cevir([Oge("a", "Çay")], default));
        Assert.Contains(beklenen, h.Message);
        Assert.True(h.Ara > TimeSpan.FromMinutes(5));
    }

    [Fact]
    public void Ayarlar_sifreli_saklanir_ve_dogrulanir()
    {
        Assert.False(_ayar.Oku().AzureAnahtar.Length > 0);
        Assert.True(_ayar.Oku().MyMemoryAcik); // varsayılan: anahtarsız servis açık, kurulum gerekmez
        Assert.NotNull(_ayar.AzureKaydet("kisa", ""));
        Assert.NotNull(_ayar.AzureKaydet("azure-test-anahtari-0123456789", "west europe"));
        Assert.Null(_ayar.AzureKaydet("azure-test-anahtari-0123456789", "global"));
        Assert.Equal("", _ayar.Oku().AzureBolge);
        Assert.NotNull(_ayar.MyMemoryKaydet(true, "gecersiz"));
        Assert.Null(_ayar.MyMemoryKaydet(false, ""));
        Assert.DoesNotContain("azure-test-anahtari", File.ReadAllText(Path.Combine(_klasor, "ceviri-ayari.dat")));
        _ayar.AzureSil();
        Assert.Equal("", _ayar.Oku().AzureAnahtar);
        Assert.False(_ayar.Oku().MyMemoryAcik);
    }

    private sealed class SahteServis(Func<IReadOnlyList<CeviriOgesi>, IReadOnlyDictionary<string, string>> cevir) : ICevirmen
    {
        public bool Hazir { get; set; } = true;
        public int Cagri { get; private set; }
        public Task<IReadOnlyDictionary<string, string>> Cevir(IReadOnlyList<CeviriOgesi> ogeler, CancellationToken iptal)
        {
            Cagri++;
            return Task.FromResult(cevir(ogeler));
        }
    }

    private CeviriZinciri Zincir(params (string, ICevirmen)[] s) => new(s, _zaman, NullLogger<CeviriZinciri>.Instance);

    [Fact]
    public async Task Zincir_sinir_dolan_servisi_atlar_ve_bir_sure_denemez()
    {
        var azure = new SahteServis(_ => throw new CeviriHatasi("sınır doldu", null, TimeSpan.FromHours(6)));
        var my = new SahteServis(o => o.ToDictionary(x => x.Kimlik, x => "MM " + x.Metin));
        var z = Zincir(("azure", azure), ("mymemory", my));

        Assert.Equal("MM Çay", (await z.Cevir([Oge("a", "Çay")], default))["a"]);
        Assert.Equal("mymemory", z.SonServis);
        await z.Cevir([Oge("b", "Su")], default);
        Assert.Equal(1, azure.Cagri); // bekleme süresinde tekrar denenmedi
        Assert.NotNull(z.Durum("azure"));

        _zaman.Advance(TimeSpan.FromHours(7));
        await z.Cevir([Oge("c", "Süt")], default);
        Assert.Equal(2, azure.Cagri);
    }

    [Fact]
    public async Task Zincir_eksik_kalanlari_sonraki_servise_verir_kapali_servisi_atlar()
    {
        var claude = new SahteServis(o => o.ToDictionary(x => x.Kimlik, x => "CL " + x.Metin)) { Hazir = false };
        var azure = new SahteServis(o => o.Where(x => x.Kimlik == "a").ToDictionary(x => x.Kimlik, x => "AZ " + x.Metin));
        var my = new SahteServis(o => o.ToDictionary(x => x.Kimlik, x => "MM " + x.Metin));
        var s = await Zincir(("azure", azure), ("mymemory", my), ("claude", claude)).Cevir([Oge("a", "Çay"), Oge("b", "Su")], default);
        Assert.Equal(("AZ Çay", "MM Su"), (s["a"], s["b"]));
        Assert.Equal(0, claude.Cagri);
    }

    [Fact]
    public async Task Zincir_hicbiri_cevirmezse_anlasilir_hata_verir()
    {
        var z = Zincir(("mymemory", new SahteServis(_ => throw new CeviriHatasi("MyMemory servisine ulaşılamadı.", null, TimeSpan.FromMinutes(2)))));
        var h = await Assert.ThrowsAsync<CeviriHatasi>(() => z.Cevir([Oge("a", "Çay")], default));
        Assert.Contains("kendiliğinden yeniden denenecek", h.Message);
    }

    [Theory]
    [InlineData("Kaşarlı Tost", "Toast with Kasseri Cheese.......", "Toast with Kasseri Cheese")]
    [InlineData("Avokadolu Yumurta", "AVOCADO POACHED EGG", "Avocado Poached Egg")]
    [InlineData("tereyağında yumurta", "EGGS IN BUTTER", "Eggs in butter")]
    [InlineData("Menemen", "Menemen.", "Menemen")]
    [InlineData("Domates, biber.", "Tomatoes,   peppers.", "Tomatoes, peppers.")]
    [InlineData("KOLA", "COLA", "COLA")]
    public void Zincir_ceviriyi_menuye_uygun_duzeltir(string kaynak, string gelen, string beklenen) =>
        Assert.Equal(beklenen, CeviriZinciri.Duzelt(kaynak, gelen));

    [Fact]
    public async Task MyMemory_varsa_makine_cevirisini_tercih_eder()
    {
        const string govde = """{"responseData":{"translatedText":"AVOCADO POACHED EGG"},"responseStatus":200,"matches":[{"translation":"AVOCADO POACHED EGG","created-by":"user1"},{"translation":"Egg with Avocado","created-by":"MT!"}]}""";
        var c = new MyMemoryCevirmen(_ayar, new HttpClient(new SahteSunucu(_ => Json(govde))), _sayac, NullLogger<MyMemoryCevirmen>.Instance);
        Assert.Equal("Egg with Avocado", (await c.Cevir([Oge("a", "Avokadolu Yumurta")], default))["a"]);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_klasor, true); } catch (IOException) { }
    }

    [Fact]
    public async Task Ek_dillerde_servislere_dogru_dil_kodu_gider()
    {
        Assert.Null(_ayar.AzureKaydet("azure-test-anahtari-0123456789", ""));
        var azure = new SahteSunucu(_ => Json("""[{"translations":[{"text":"茶","to":"zh-Hans"}]}]"""));
        var a = await new AzureCevirmen(_ayar, new HttpClient(azure), _sayac, NullLogger<AzureCevirmen>.Instance).Cevir([Oge("a", "Çay")], "zh", default);
        Assert.Equal("茶", a["a"]);
        Assert.Contains("from=tr&to=zh-Hans", azure.Istekler[0].RequestUri!.Query);

        var mm = new SahteSunucu(_ => Json(MyMemoryYaniti("شاي")));
        var m = await new MyMemoryCevirmen(_ayar, new HttpClient(mm), _sayac, NullLogger<MyMemoryCevirmen>.Instance).Cevir([Oge("a", "Çay")], "ar", default);
        Assert.Equal("شاي", m["a"]);
        Assert.Contains("langpair=tr%7Car", mm.Istekler[0].RequestUri!.Query);

        // İngilizce çağrısı eskisi gibi
        var en = new SahteSunucu(_ => Json(MyMemoryYaniti("Tea")));
        await new MyMemoryCevirmen(_ayar, new HttpClient(en), _sayac, NullLogger<MyMemoryCevirmen>.Instance).Cevir([Oge("a", "Çay")], default);
        Assert.Contains("langpair=tr%7Cen", en.Istekler[0].RequestUri!.Query);
    }

    [Fact]
    public async Task Zincir_hedef_dili_iletir_yalnizca_ingilizce_bilen_servisi_atlar()
    {
        var yalnizEn = new SahteServis(o => o.ToDictionary(x => x.Kimlik, x => "EN " + x.Metin));
        var z = Zincir(("en", yalnizEn), ("ek", new DilliServis()));
        var s = await ((ICevirmen)z).Cevir([Oge("a", "Çay")], "de", default);
        Assert.Equal("de:Çay", s["a"]);
        // Arapça gibi büyük/küçük harfi olmayan yazı bozulmaz
        Assert.Equal("شاي بالنعناع", CeviriZinciri.Duzelt("Naneli çay", "شاي بالنعناع"));
        Assert.Equal("Mint Tea", CeviriZinciri.Duzelt("Naneli Çay", "MINT TEA"));
    }

    private sealed class DilliServis : ICevirmen
    {
        public bool Hazir => true;
        public Task<IReadOnlyDictionary<string, string>> Cevir(IReadOnlyList<CeviriOgesi> ogeler, CancellationToken iptal) => Cevir(ogeler, "en", iptal);
        public Task<IReadOnlyDictionary<string, string>> Cevir(IReadOnlyList<CeviriOgesi> ogeler, string hedef, CancellationToken iptal) =>
            Task.FromResult<IReadOnlyDictionary<string, string>>(ogeler.ToDictionary(o => o.Kimlik, o => $"{hedef}:{o.Metin}"));
    }
}
