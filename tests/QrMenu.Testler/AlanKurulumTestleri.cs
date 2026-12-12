using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

public sealed class AlanKurulumTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "qrmenu-test-" + Guid.NewGuid().ToString("N"));
    private readonly FakeTimeProvider _zaman = new(new DateTimeOffset(2026, 12, 12, 9, 0, 0, TimeSpan.Zero));
    private readonly Veritabani _db;
    private readonly AlanAdlari _alanlar;
    private readonly PleskAyari _ayar;
    private readonly SahtePlesk _plesk = new();
    private readonly SahteDenetci _denetci = new();
    private readonly AlanKurulumu _kurulum;
    private readonly long _a, _b;

    public AlanKurulumTestleri()
    {
        var yollar = new VeriYollari(_klasor);
        _db = new Veritabani(yollar);
        _db.Hazirla();
        var hesap = new HesapDeposu(_db, yollar, _zaman, NullLogger<HesapDeposu>.Instance);
        _a = hesap.IsletmeEkle("Deniz Kafe", "deniz-kafe", out _)!.Value.Id;
        _b = hesap.IsletmeEkle("Liman", "liman", out _)!.Value.Id;
        var ayar = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["QrMenu:AnaAlan"] = "qrmenu.cevikpos.com" }).Build();
        _alanlar = new AlanAdlari(_db, ayar, _zaman);
        _ayar = new PleskAyari(yollar, DataProtectionProvider.Create(new DirectoryInfo(Path.Combine(_klasor, "k"))));
        _kurulum = new AlanKurulumu(_db, _alanlar, _ayar, _plesk, _denetci, _zaman, NullLogger<AlanKurulumu>.Instance);
    }

    private void Bagla() => _ayar.Kaydet(new PleskBilgi("https://127.0.0.1:8443", "anahtar-123", "qrmenu.cevikpos.com", "cevikpos.com", ""));

    private async Task Ilerle(int kez = 1)
    {
        for (var n = 0; n < kez; n++) await _kurulum.Calistir(CancellationToken.None);
    }

    [Fact]
    public async Task Alt_alan_adi_bastan_sona_kendiliginden_yayina_girer()
    {
        Bagla();
        Assert.Equal("deniz-kafe.cevikpos.com", _ayar.AltAlan("deniz-kafe"));
        Assert.Null(_alanlar.Kaydet(_a, "deniz-kafe.cevikpos.com"));
        Assert.True(_kurulum.Baslat(_a));
        _denetci.Yonlenen.Add("deniz-kafe.cevikpos.com");

        await Ilerle(4); // plesk → dns → ssl → kontrol

        var d = _kurulum.Durum(_a)!;
        Assert.True(d.Aktif);
        Assert.Equal(AlanAdimi.Tamam, d.Adim);
        Assert.Equal("deniz-kafe", _alanlar.Slug("deniz-kafe.cevikpos.com"));

        // Önce DNS kaydı (alt alan), sonra takma ad, sonra sitenin tüm adlarıyla Let's Encrypt
        Assert.Equal("dns --add cevikpos.com -cname deniz-kafe -canonical qrmenu.cevikpos.com", _plesk.Komutlar[0]);
        Assert.Equal("domalias --create deniz-kafe.cevikpos.com -domain qrmenu.cevikpos.com", _plesk.Komutlar[1]);
        Assert.Equal("extension --exec letsencrypt cli.php -d qrmenu.cevikpos.com -d deniz-kafe.cevikpos.com", _plesk.Komutlar[2]);
    }

    [Fact]
    public async Task Dns_yonlenene_kadar_bekler_sonra_devam_eder()
    {
        Bagla();
        _alanlar.Kaydet(_a, "denizkafe.com");
        _kurulum.Baslat(_a);
        await Ilerle(2);
        var d = _kurulum.Durum(_a)!;
        Assert.Equal(AlanAdimi.Dns, d.Adim);
        Assert.Contains("nameserver", d.Mesaj);
        Assert.DoesNotContain(_plesk.Komutlar, k => k.StartsWith("dns ")); // ayrı domain: kökte kayıt açılmaz

        await Ilerle(); // süre dolmadan yeniden bakmaz
        Assert.Equal(AlanAdimi.Dns, _kurulum.Durum(_a)!.Adim);

        _denetci.Yonlenen.Add("denizkafe.com");
        _zaman.Advance(TimeSpan.FromMinutes(6));
        await Ilerle(3);
        Assert.True(_kurulum.Durum(_a)!.Aktif);
    }

    [Fact]
    public async Task Dns_uc_gunde_yonlenmezse_durur_ve_tekrar_denenebilir()
    {
        Bagla();
        _alanlar.Kaydet(_a, "denizkafe.com");
        _kurulum.Baslat(_a);
        await Ilerle();
        _zaman.Advance(AlanKurulumu.DnsBekleme + TimeSpan.FromMinutes(1));
        await Ilerle();
        Assert.Equal(AlanAdimi.Hata, _kurulum.Durum(_a)!.Adim);

        _denetci.Yonlenen.Add("denizkafe.com");
        Assert.True(_kurulum.Baslat(_a));
        await Ilerle(4);
        Assert.True(_kurulum.Durum(_a)!.Aktif);
    }

    [Fact]
    public async Task Ssl_yayindaki_adlari_korur_yonlenmeyeni_cikarir()
    {
        Bagla();
        _alanlar.Kaydet(_b, "liman.cevikpos.com");
        _kurulum.Baslat(_b);
        _denetci.Yonlenen.Add("liman.cevikpos.com");
        await Ilerle(4);
        Assert.True(_kurulum.Durum(_b)!.Aktif);

        _alanlar.Kaydet(_a, "denizkafe.com");
        _kurulum.Baslat(_a);
        _denetci.Yonlenen.Add("denizkafe.com");
        await Ilerle(4);
        Assert.Contains("extension --exec letsencrypt cli.php -d qrmenu.cevikpos.com -d liman.cevikpos.com -d denizkafe.com", _plesk.Komutlar);

        // Liman'ın DNS'i başka yere gitti: yeni sertifikaya girerse hepsi başarısız olur, çıkarılır
        _denetci.Yonlenen.Remove("liman.cevikpos.com");
        _alanlar.Kaydet(_a, "menu.denizkafe.com");
        _kurulum.Baslat(_a);
        _denetci.Yonlenen.Add("menu.denizkafe.com");
        await Ilerle(4);
        Assert.Equal("extension --exec letsencrypt cli.php -d qrmenu.cevikpos.com -d menu.denizkafe.com", _plesk.Komutlar[^1]);
    }

    [Fact]
    public async Task Plesk_hatasi_yeniden_denenir_sonunda_durur()
    {
        Bagla();
        _plesk.Hata["domalias"] = "Access denied";
        _alanlar.Kaydet(_a, "denizkafe.com");
        _kurulum.Baslat(_a);
        for (var n = 0; n < 6; n++) { await Ilerle(); _zaman.Advance(TimeSpan.FromMinutes(11)); }
        var d = _kurulum.Durum(_a)!;
        Assert.Equal(AlanAdimi.Hata, d.Adim);
        Assert.Contains("Access denied", d.Mesaj);
        Assert.Equal(6, _plesk.Komutlar.Count(k => k.StartsWith("domalias --create")));
        Assert.False(d.Aktif);
    }

    [Fact]
    public async Task Baska_sitenin_adina_dokunulmaz()
    {
        Bagla();
        // iadego.com sunucuda başka bir sitenin adı: Plesk "zaten var" der
        _plesk.Hata["domalias"] = "Domain alias iadego.com already exists.";
        _alanlar.Kaydet(_a, "iadego.com");
        _kurulum.Baslat(_a);
        await Ilerle();
        var d = _kurulum.Durum(_a)!;
        Assert.Equal(AlanAdimi.Hata, d.Adim);
        Assert.Contains("zaten kullanılıyor", d.Mesaj);
        Assert.False(_kurulum.BizEkledik(_a));

        // Firmanın adresi değiştirilince bizim eklemediğimiz ad Plesk'ten SİLİNMEZ
        _plesk.Hata.Clear();
        Assert.Null(await _kurulum.TakmaAdSil("iadego.com", _kurulum.BizEkledik(_a), CancellationToken.None));
        Assert.DoesNotContain(_plesk.Komutlar, k => k.StartsWith("domalias --delete"));
    }

    [Fact]
    public async Task Kendi_ekledigimiz_ad_yeniden_denemede_hazir_sayilir()
    {
        Bagla();
        _alanlar.Kaydet(_a, "denizkafe.com");
        _kurulum.Baslat(_a);
        await Ilerle();
        Assert.True(_kurulum.BizEkledik(_a));
        _plesk.Hata["domalias"] = "Domain alias denizkafe.com already exists.";
        _kurulum.Baslat(_a);
        await Ilerle();
        Assert.Equal(AlanAdimi.Dns, _kurulum.Durum(_a)!.Adim);
    }

    [Theory]
    [InlineData("www.cevikpos.com")]
    [InlineData("iadego.cevikpos.com")]
    [InlineData("mail.cevikpos.com")]
    [InlineData("a.b.cevikpos.com")]
    public async Task Sunucu_adlari_firmaya_verilmez(string alan)
    {
        Bagla();
        if (_alanlar.Kaydet(_a, alan) is null) // bazıları (www.cevikpos.com) daha kayıtta reddedilir
        {
            _kurulum.Baslat(_a);
            await Ilerle();
            Assert.Equal(AlanAdimi.Hata, _kurulum.Durum(_a)!.Adim);
        }
        Assert.Empty(_plesk.Komutlar); // Plesk'e hiçbir komut gitmedi
    }

    [Fact]
    public async Task Https_acilmazsa_yayina_alinmaz()
    {
        Bagla();
        _denetci.HttpsSorunu = "SSL sertifikası henüz bu adresi kapsamıyor.";
        _alanlar.Kaydet(_a, "denizkafe.com");
        _kurulum.Baslat(_a);
        _denetci.Yonlenen.Add("denizkafe.com");
        await Ilerle(4);
        var d = _kurulum.Durum(_a)!;
        Assert.False(d.Aktif);
        Assert.Equal(AlanAdimi.Kontrol, d.Adim);
        // Adres kontrol edilebilsin diye menü yayından önce de bu adreste açılır; QR'lar ise yayına kadar ana adresle üretilir
        Assert.Equal("deniz-kafe", _alanlar.Slug("denizkafe.com"));
    }

    [Fact]
    public void Plesk_bagli_degilse_baslamaz_elle_kurulum_surer()
    {
        _alanlar.Kaydet(_a, "denizkafe.com");
        Assert.False(_kurulum.Baslat(_a));
        Assert.Null(_ayar.AltAlan("deniz-kafe"));
        Assert.Null(_kurulum.Durum(_a)!.Adim);
    }

    [Fact]
    public async Task Alan_degisince_kurulum_sifirlanir_eski_takma_ad_silinir()
    {
        Bagla();
        _alanlar.Kaydet(_a, "denizkafe.com");
        _kurulum.Baslat(_a);
        await Ilerle();
        Assert.True(_kurulum.BizEkledik(_a));
        _alanlar.Kaydet(_a, "yeni.com");
        Assert.Null(_kurulum.Durum(_a)!.Adim);
        Assert.False(_kurulum.BizEkledik(_a));
        Assert.Null(await _kurulum.TakmaAdSil("denizkafe.com", true, CancellationToken.None));
        Assert.Contains("domalias --delete denizkafe.com", _plesk.Komutlar);
    }

    [Fact]
    public void Ayar_sifreli_saklanir()
    {
        Bagla();
        var ham = File.ReadAllText(Path.Combine(_klasor, "plesk.dat"));
        Assert.DoesNotContain("anahtar-123", ham);
        Assert.Equal("anahtar-123", _ayar.Oku()!.Anahtar);
    }

    [Theory]
    [InlineData("127.0.0.1", "https://127.0.0.1:8443")]
    [InlineData("https://127.0.0.1:8443/", "https://127.0.0.1:8443")]
    [InlineData("panel.ornek.com", "https://panel.ornek.com:8443")]
    [InlineData("https://panel.ornek.com:9443", "https://panel.ornek.com:9443")]
    [InlineData("http://127.0.0.1:8880", "http://127.0.0.1:8880")]
    [InlineData("http://104.247.162.18:8880/", "http://104.247.162.18:8880")]
    [InlineData("ftp://1.2.3.4", null)]
    [InlineData("https://x.com/yol", null)]
    [InlineData("", null)]
    public void Plesk_adresi_normallestirilir(string girilen, string? beklenen) =>
        Assert.Equal(beklenen, PleskIstemcisi.AdresNormalle(girilen));

    [Fact]
    public void Sunucu_ipsi_girilince_once_guvenli_kapi_denenir()
    {
        var l = PleskIstemcisi.DenenecekAdresler("http://104.247.162.18:8880");
        Assert.Equal("https://127.0.0.1:8443", l[0]);
        Assert.Contains("https://104.247.162.18:8443", l);
        Assert.Contains("http://127.0.0.1:8880", l);
        // bu test makinesinin IP'si değil: şifresiz kapı o adreste denenmez
        Assert.DoesNotContain("http://104.247.162.18:8880", l);
        Assert.True(l.IndexOf("http://127.0.0.1:8880") > l.IndexOf("https://104.247.162.18:8443"));

        Assert.Equal(["https://panel.ornek.com:8443"], PleskIstemcisi.DenenecekAdresler("https://panel.ornek.com:8443"));
        Assert.Empty(PleskIstemcisi.DenenecekAdresler("http://panel.ornek.com:8880"));
    }

    [Fact]
    public void Yalnizca_yerel_adreste_sertifika_hatasi_yok_sayilir()
    {
        Assert.True(PleskIstemcisi.YerelMi("127.0.0.1"));
        Assert.True(PleskIstemcisi.YerelMi("localhost"));
        Assert.True(PleskIstemcisi.YerelMi("[::1]"));
        Assert.False(PleskIstemcisi.YerelMi("104.247.162.18"));
        Assert.False(PleskIstemcisi.YerelMi("panel.ornek.com"));
    }

    [Fact]
    public async Task Rest_istemcisi_dogru_istekleri_gonderir()
    {
        Bagla();
        var isleyici = new KayitliIsleyici();
        var istemci = new PleskIstemcisi(_ayar, isleyici);

        var anahtar = await istemci.AnahtarAl("https://127.0.0.1:8443", "admin", "gizli", CancellationToken.None);
        Assert.Equal("yeni-anahtar", anahtar);
        Assert.Equal("POST https://127.0.0.1:8443/api/v2/auth/keys", isleyici.Istekler[0].Satir);
        Assert.Equal("Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("admin:gizli")), isleyici.Istekler[0].Yetki);
        Assert.Contains("\"ip\":\"127.0.0.1\"", isleyici.Istekler[0].Govde); // anahtar yalnızca sunucunun kendisinden çalışır

        Assert.Equal("plesk.sunucu", await istemci.Dene("https://127.0.0.1:8443", "anahtar-123", CancellationToken.None));
        Assert.Equal("anahtar-123", isleyici.Istekler[1].ApiAnahtari);

        var r = await istemci.Komut("domalias", ["--create", "a.com", "-domain", "qrmenu.cevikpos.com"], CancellationToken.None);
        Assert.True(r.Basarili);
        Assert.Equal("POST https://127.0.0.1:8443/api/v2/cli/domalias/call", isleyici.Istekler[2].Satir);
        Assert.Equal("""{"params":["--create","a.com","-domain","qrmenu.cevikpos.com"]}""", isleyici.Istekler[2].Govde);

        isleyici.Kod = HttpStatusCode.Unauthorized;
        var e = await Assert.ThrowsAsync<PleskHatasi>(() => istemci.Komut("domalias", ["--info", "a.com"], CancellationToken.None));
        Assert.Contains("anahtarı", e.Message);
    }

    public void Dispose()
    {
        _kurulum.Dispose();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_klasor, true); } catch (IOException) { }
    }

    private sealed class SahtePlesk : IPlesk
    {
        public List<string> Komutlar { get; } = [];
        public Dictionary<string, string> Hata { get; } = [];
        public Task<string> AnahtarAl(string adres, string kullanici, string sifre, CancellationToken iptal) => Task.FromResult("k");
        public Task<string> Dene(string adres, string anahtar, CancellationToken iptal) => Task.FromResult("plesk");
        public Task<PleskKomutSonucu> Komut(string arac, IReadOnlyList<string> p, CancellationToken iptal)
        {
            Komutlar.Add(arac + " " + string.Join(' ', p));
            return Task.FromResult(Hata.TryGetValue(arac, out var h) ? new PleskKomutSonucu(false, h) : new PleskKomutSonucu(true, ""));
        }
    }

    private sealed class SahteDenetci : IAlanDenetci
    {
        public HashSet<string> Yonlenen { get; } = [];
        public string? HttpsSorunu { get; set; }
        public Task<bool?> Dns(string alan, CancellationToken iptal) => Task.FromResult<bool?>(Yonlenen.Contains(alan));
        public Task<string?> Https(string alan, CancellationToken iptal) => Task.FromResult(HttpsSorunu);
    }

    private sealed class KayitliIsleyici : HttpMessageHandler
    {
        public List<(string Satir, string? Yetki, string? ApiAnahtari, string? Govde)> Istekler { get; } = [];
        public HttpStatusCode Kod { get; set; } = HttpStatusCode.OK;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage istek, CancellationToken iptal)
        {
            var govde = istek.Content is null ? null : await istek.Content.ReadAsStringAsync(iptal);
            Istekler.Add(($"{istek.Method} {istek.RequestUri}", istek.Headers.Authorization?.ToString(),
                istek.Headers.TryGetValues("X-API-Key", out var v) ? v.Single() : null, govde));
            var yol = istek.RequestUri!.AbsolutePath;
            var cevap = yol.EndsWith("/auth/keys") ? new { key = "yeni-anahtar" } as object
                : yol.EndsWith("/server") ? new { hostname = "plesk.sunucu" }
                : new { code = 0, stdout = "SUCCESS", stderr = "" };
            return new HttpResponseMessage(Kod) { Content = new StringContent(JsonSerializer.Serialize(cevap), Encoding.UTF8, "application/json") };
        }
    }
}
