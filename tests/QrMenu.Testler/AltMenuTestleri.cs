using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

/// <summary>Ayrı menü bağlantıları ve hazır görsel havuzu eşleştirmesi.</summary>
public sealed class AltMenuTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "qrmenu-test-" + Guid.NewGuid().ToString("N"));
    private readonly FakeTimeProvider _zaman = new(new DateTimeOffset(2026, 12, 27, 9, 0, 0, TimeSpan.Zero));
    private readonly AltMenuDeposu _alt;
    private readonly PanelDeposu _panel;
    private readonly Isletme _isletme;

    public AltMenuTestleri()
    {
        var yollar = new VeriYollari(_klasor);
        var db = new Veritabani(yollar);
        db.Hazirla();
        DemoVeri.GerekirseOlustur(db, yollar, _zaman, NullLogger.Instance);
        _alt = new AltMenuDeposu(db, _zaman);
        _panel = new PanelDeposu(db);
        _isletme = new MenuDeposu(db).IsletmeBul(DemoVeri.Slug)!;
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_klasor, true); } catch { }
    }

    [Fact]
    public void Alt_menu_kurallari()
    {
        var kat = _panel.Menu(_isletme.Id).Select(k => k.Id).ToList();
        Assert.NotNull(_alt.Kaydet(_isletme.Id, null, "P", [kat[0]], out _));          // kısa ad
        Assert.NotNull(_alt.Kaydet(_isletme.Id, null, "Paket Servis", [], out _));      // kategori yok
        Assert.NotNull(_alt.Kaydet(_isletme.Id, null, "Paket Servis", [999999], out _)); // başkasının kategorisi
        Assert.Null(_alt.Kaydet(_isletme.Id, null, "Paket Servis", [kat[0], kat[0], 999999], out var m));
        Assert.Equal("paket-servis", m!.Kod);
        Assert.Equal([kat[0]], m.Kategoriler);
        Assert.Null(_alt.Kaydet(_isletme.Id, null, "Paket servis", [kat[1]], out var m2));
        Assert.Equal("paket-servis-2", m2!.Kod);
        Assert.Null(_alt.Kaydet(_isletme.Id, m.Id, "Gel Al", [kat[0], kat[1]], out var m3));
        Assert.Equal(("Gel Al", "paket-servis", 2), (m3!.Ad, m3.Kod, m3.Kategoriler.Count)); // adres değişmez, basılı QR çalışır
        Assert.False(_alt.Sil(_isletme.Id + 1, m.Id));
        Assert.True(_alt.Sil(_isletme.Id, m.Id));
        Assert.Single(_alt.Liste(_isletme.Id));
    }

    [Fact]
    public void Havuz_urun_adina_gore_oner()
    {
        var k = Path.Combine(_klasor, "havuz");
        Directory.CreateDirectory(k);
        File.WriteAllText(Path.Combine(k, "havuz.json"), """
            [{"kod":"adana-kebap","ad":"Adana Kebap","etiket":"adana,kebap","yazar":"A","lisans":"CC0","kaynak":"x"},
             {"kod":"latte","ad":"Latte","etiket":"latte,kahve","yazar":"","lisans":"CC BY 4.0","kaynak":"y"},
             {"kod":"yok","ad":"Dosyasız","etiket":"kebap","yazar":"","lisans":"CC0","kaynak":"z"}]
            """);
        File.WriteAllBytes(Path.Combine(k, "adana-kebap.webp"), [1]);
        File.WriteAllBytes(Path.Combine(k, "latte.webp"), [1]);
        var h = new GorselHavuzu(k);
        Assert.Equal(2, h.Tumu.Count);                     // dosyası olmayan atlanır
        Assert.Equal("adana-kebap", h.Oner("Acılı ADANA Kebabı")[0].Kod);
        Assert.Equal("latte", h.Oner("Buzlu Latte")[0].Kod);
        Assert.Empty(h.Oner("Mantı"));
        Assert.Equal("Fotoğraf: Wikimedia Commons · CC BY 4.0", h.Bul("latte")!.KaynakSatiri);
    }

    private static string Jwt(object govde)
    {
        static string B(string x) => Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(x)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        return B("{\"alg\":\"RS256\"}") + "." + B(System.Text.Json.JsonSerializer.Serialize(govde)) + ".imza";
    }

    [Fact]
    public void Google_kimligi_denetlenir()
    {
        const string id = "123-abc.apps.googleusercontent.com";
        var simdi = DateTimeOffset.FromUnixTimeSeconds(1_800_000_000);
        var exp = 1_800_000_600L;
        Assert.Equal("ali@ornek.com", GoogleGirisi.KimliktenEposta(Jwt(new { iss = "https://accounts.google.com", aud = id, exp, email = "Ali@Ornek.com", email_verified = true }), id, simdi));
        Assert.Null(GoogleGirisi.KimliktenEposta(Jwt(new { iss = "https://evil.com", aud = id, exp, email = "a@b.c", email_verified = true }), id, simdi));
        Assert.Null(GoogleGirisi.KimliktenEposta(Jwt(new { iss = "accounts.google.com", aud = "baska", exp, email = "a@b.c", email_verified = true }), id, simdi));
        Assert.Null(GoogleGirisi.KimliktenEposta(Jwt(new { iss = "accounts.google.com", aud = id, exp = 1L, email = "a@b.c", email_verified = true }), id, simdi));
        Assert.Null(GoogleGirisi.KimliktenEposta(Jwt(new { iss = "accounts.google.com", aud = id, exp, email = "a@b.c", email_verified = false }), id, simdi));
        Assert.Null(GoogleGirisi.KimliktenEposta("bozuk", id, simdi));
    }

    [Fact]
    public void Istasyon_ekrani_yalniz_kendi_kategorilerini_gorur()
    {
        var s1 = new Siparis(1, "3", "yeni", "", 300, 0, 0, [new("Kola", "", 1, 100, 10), new("Köfte", "", 1, 200, 20)]);
        var s2 = new Siparis(2, "4", "yeni", "", 200, 0, 0, [new("Köfte", "", 1, 200, 20), new("Silinmiş", "", 1, 0, null)]);
        var bar = SiparisServisi.IstasyonaSuz([s1, s2], new HashSet<long> { 10 });
        var tek = Assert.Single(bar);
        Assert.Equal(1, tek.Id);
        Assert.Equal("Kola", Assert.Single(tek.Kalemler).Ad);
        Assert.Equal(100, tek.Toplam);       // istasyon kendi payının tutarını görür
        Assert.Equal(2, s1.Kalemler.Count); // asıl sipariş değişmez
    }
}
