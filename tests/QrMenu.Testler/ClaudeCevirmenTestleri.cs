using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging.Abstractions;
using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

/// <summary>Gerçek SDK ile, Claude API yerine yerel sahte sunucuya giden uçtan uca testler.</summary>
public sealed class ClaudeCevirmenTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "qrmenu-test-" + Guid.NewGuid().ToString("N"));
    private readonly HttpListener _sunucu = new();
    private readonly string _adres;
    private readonly YapayZekaAyari _ayar;
    private int _durum = 200;
    private string _yanit = "";
    private string? _gelenGovde;
    private readonly Dictionary<string, string> _gelenBasliklar = new(StringComparer.OrdinalIgnoreCase);

    public ClaudeCevirmenTestleri()
    {
        Directory.CreateDirectory(_klasor);
        var l = new TcpListener(IPAddress.Loopback, 0); l.Start();
        var port = ((IPEndPoint)l.LocalEndpoint).Port; l.Stop();
        _adres = $"http://127.0.0.1:{port}";
        _sunucu.Prefixes.Add(_adres + "/");
        _sunucu.Start();
        _ = Task.Run(Dinle);
        _ayar = new YapayZekaAyari(new VeriYollari(_klasor), new EphemeralDataProtectionProvider());
        Assert.Null(_ayar.Kaydet("sk-ant-api03-test-0123456789abcdef"));
    }

    private async Task Dinle()
    {
        while (_sunucu.IsListening)
        {
            HttpListenerContext c;
            try { c = await _sunucu.GetContextAsync(); } catch { return; }
            using (var r = new StreamReader(c.Request.InputStream)) _gelenGovde = await r.ReadToEndAsync();
            foreach (var k in c.Request.Headers.AllKeys) if (k is not null) _gelenBasliklar[k] = c.Request.Headers[k]!;
            c.Response.StatusCode = _durum;
            c.Response.ContentType = "application/json";
            var b = Encoding.UTF8.GetBytes(_yanit);
            await c.Response.OutputStream.WriteAsync(b);
            c.Response.Close();
        }
    }

    private static string Mesaj(string metin, string durdurma = "end_turn") => JsonSerializer.Serialize(new
    {
        id = "msg_test", type = "message", role = "assistant", model = "claude-opus-5-5",
        content = new object[] { new { type = "text", text = metin } },
        stop_reason = durdurma, stop_sequence = (string?)null,
        usage = new { input_tokens = 10, output_tokens = 10 },
    });

    private ClaudeCevirmen Cevirmen() => new(_ayar, NullLogger<ClaudeCevirmen>.Instance) { Adres = _adres };
    private static readonly CeviriOgesi[] Ogeler = [new("u1.a", "Mercimek Çorbası", 60), new("k2", "Tatlılar", 40)];

    [Fact]
    public async Task Basarili_yanit_okunur_ve_istek_dogru_bicimdedir()
    {
        _yanit = Mesaj("""{"ceviriler":[{"kimlik":"u1.a","metin":"Lentil Soup"},{"kimlik":"k2","metin":"Desserts"}]}""");
        var sonuc = await Cevirmen().Cevir(Ogeler, default);
        Assert.Equal("Lentil Soup", sonuc["u1.a"]);
        Assert.Equal("Desserts", sonuc["k2"]);

        Assert.Equal("Bearer sk-ant-api03-test-0123456789abcdef", _gelenBasliklar["Authorization"]); // SDK anahtarı bu başlıkla yollar
        Assert.Contains("server-side-fallback-2026-07-01", _gelenBasliklar["anthropic-beta"]);
        using var g = JsonDocument.Parse(_gelenGovde!);
        var k = g.RootElement;
        Assert.Equal("claude-opus-5-5", k.GetProperty("model").GetString());
        Assert.Equal("default", k.GetProperty("fallbacks").GetString());
        Assert.Equal("low", k.GetProperty("output_config").GetProperty("effort").GetString());
        var format = k.GetProperty("output_config").GetProperty("format");
        Assert.Equal("json_schema", format.GetProperty("type").GetString());
        Assert.False(format.GetProperty("schema").GetProperty("additionalProperties").GetBoolean());
        Assert.Contains("Mercimek Çorbası", k.GetProperty("messages")[0].GetProperty("content").ToString());
    }

    [Theory]
    [InlineData(401, "anahtarı geçersiz")]
    [InlineData(429, "yoğun")]
    [InlineData(500, "yanıt vermedi")]
    [InlineData(400, "yanıt vermedi")]
    public async Task Api_hatalari_anlasilir_mesaja_doner(int durum, string beklenen)
    {
        _durum = durum;
        _yanit = """{"type":"error","error":{"type":"api_error","message":"x"}}""";
        var h = await Assert.ThrowsAsync<CeviriHatasi>(() => Cevirmen().Cevir(Ogeler, default));
        Assert.Contains(beklenen, h.Message);
    }

    [Fact]
    public async Task Ret_ve_bozuk_yanit_hata_olarak_doner()
    {
        _yanit = Mesaj("", "refusal");
        Assert.Contains("çevrilemedi", (await Assert.ThrowsAsync<CeviriHatasi>(() => Cevirmen().Cevir(Ogeler, default))).Message);
        _yanit = Mesaj("bu json değil");
        Assert.Contains("okunamadı", (await Assert.ThrowsAsync<CeviriHatasi>(() => Cevirmen().Cevir(Ogeler, default))).Message);
        _yanit = Mesaj("""{"ceviri":[]}""");
        Assert.Contains("okunamadı", (await Assert.ThrowsAsync<CeviriHatasi>(() => Cevirmen().Cevir(Ogeler, default))).Message);
    }

    [Fact]
    public async Task Sunucuya_ulasilamazsa_cokmeden_mesaj_verir()
    {
        _sunucu.Stop();
        var h = await Assert.ThrowsAsync<CeviriHatasi>(() => Cevirmen().Cevir(Ogeler, default));
        Assert.Contains("ulaşılamadı", h.Message);
    }

    [Fact]
    public async Task Anahtar_yoksa_istek_gitmez()
    {
        _ayar.Sil();
        await Assert.ThrowsAsync<CeviriHatasi>(() => Cevirmen().Cevir(Ogeler, default));
        Assert.Null(_gelenGovde);
    }

    public void Dispose()
    {
        try { _sunucu.Close(); } catch (ObjectDisposedException) { }
        try { Directory.Delete(_klasor, true); } catch (IOException) { }
    }
}
