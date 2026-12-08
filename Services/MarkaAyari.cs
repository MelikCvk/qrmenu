using System.Net;
using System.Text.Json;

namespace QrMenu.Services;

/// <summary>Platformun marka ayarları: logo, marka adı ve güncelleme (bakım) sayfası metinleri.</summary>
public sealed class Marka
{
    public string MarkaAdi { get; set; } = VarsayilanMarka;
    public string BakimBaslik { get; set; } = VarsayilanBakimBaslik;
    public string BakimMetin { get; set; } = VarsayilanBakimMetin;

    public const string VarsayilanMarka = "QR Menü";
    public const string VarsayilanBakimBaslik = "Menü birkaç saniyeliğine güncelleniyor";
    public const string VarsayilanBakimMetin = "Sayfa kendiliğinden yenilenecek. Lütfen bekleyin.";
}

/// <summary>
/// Platform yöneticisinin panelden yönettiği marka. Logo App_Data/marka-logo.* olarak saklanır
/// (işletme görsellerinden ayrı, temizlik silmez). Her kayıtta App_Data/bakim.htm yeniden üretilir;
/// yayın iş akışı bu dosyayı app_offline.htm olarak kullanır. O sırada uygulama kapalı olduğu için
/// logo sayfanın içine gömülür.
/// </summary>
public sealed class MarkaAyari
{
    public const long AzamiLogo = 1024 * 1024;
    private static readonly string[] Uzantilar = [".png", ".jpg", ".webp"];
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    private readonly VeriYollari _yollar;
    private readonly ILogger<MarkaAyari> _log;
    private readonly Lock _kilit = new();
    private Marka? _marka;

    public MarkaAyari(VeriYollari yollar, ILogger<MarkaAyari> log)
    {
        (_yollar, _log) = (yollar, log);
        BakimSayfasiniYaz();
    }

    private string Dosya => Path.Combine(_yollar.Kok, "marka.json");

    public Marka Oku()
    {
        lock (_kilit)
        {
            if (_marka is not null) return _marka;
            try { _marka = File.Exists(Dosya) ? JsonSerializer.Deserialize<Marka>(File.ReadAllText(Dosya)) : null; }
            catch (JsonException ex) { _log.LogError(ex, "marka.json okunamadı; varsayılanlar kullanılıyor."); }
            return _marka ??= new Marka();
        }
    }

    /// <summary>Metinleri doğrulayıp kaydeder; hata varsa açıklamasını döndürür.</summary>
    public string? Kaydet(string? markaAdi, string? baslik, string? metin)
    {
        var m = new Marka { MarkaAdi = (markaAdi ?? "").Trim(), BakimBaslik = (baslik ?? "").Trim(), BakimMetin = (metin ?? "").Trim() };
        if (m.MarkaAdi.Length is 0 or > 40) return "Marka adı 1–40 karakter olmalı.";
        if (m.BakimBaslik.Length is 0 or > 80) return "Güncelleme sayfası başlığı 1–80 karakter olmalı.";
        if (m.BakimMetin.Length is 0 or > 240) return "Güncelleme sayfası açıklaması 1–240 karakter olmalı.";
        lock (_kilit)
        {
            File.WriteAllText(Dosya + ".tmp", JsonSerializer.Serialize(m, Json));
            File.Move(Dosya + ".tmp", Dosya, overwrite: true);
            _marka = m;
        }
        BakimSayfasiniYaz();
        return null;
    }

    /// <summary>Yüklü logonun yolu ve türü; yoksa null.</summary>
    public (string Yol, string Tur)? Logo()
    {
        foreach (var u in Uzantilar)
        {
            var yol = Path.Combine(_yollar.Kok, "marka-logo" + u);
            if (File.Exists(yol)) return (yol, u switch { ".png" => "image/png", ".webp" => "image/webp", _ => "image/jpeg" });
        }
        return null;
    }

    /// <summary>Logoyu içerik baytlarına bakarak doğrular ve kaydeder; eskisini siler.</summary>
    public async Task<string?> LogoKaydet(IFormFile dosya)
    {
        if (dosya.Length == 0) return "Dosya boş.";
        if (dosya.Length > AzamiLogo) return "Logo en fazla 1 MB olabilir.";
        using var bellek = new MemoryStream((int)dosya.Length);
        await dosya.CopyToAsync(bellek);
        var veri = bellek.ToArray();
        if (GorselDeposu.Uzanti(veri) is not { } uzanti) return "Yalnızca PNG, JPG ya da WebP logo yüklenebilir.";
        uzanti = uzanti is ".jpeg" ? ".jpg" : uzanti;

        LogoSilDosyalar();
        var yol = Path.Combine(_yollar.Kok, "marka-logo" + uzanti);
        await File.WriteAllBytesAsync(yol + ".tmp", veri);
        File.Move(yol + ".tmp", yol, overwrite: true);
        BakimSayfasiniYaz();
        return null;
    }

    public void LogoSil()
    {
        LogoSilDosyalar();
        BakimSayfasiniYaz();
    }

    private void LogoSilDosyalar()
    {
        foreach (var u in Uzantilar) File.Delete(Path.Combine(_yollar.Kok, "marka-logo" + u));
    }

    /// <summary>Kayıtlı ayarlarla güncelleme sayfası (önizleme ve bakim.htm için).</summary>
    public string BakimSayfasi()
    {
        var m = Oku();
        string? logo = null;
        if (Logo() is { } l) logo = $"data:{l.Tur};base64,{Convert.ToBase64String(File.ReadAllBytes(l.Yol))}";
        return BakimSayfasiUret(m, logo);
    }

    public void BakimSayfasiniYaz()
    {
        try
        {
            var hedef = Path.Combine(_yollar.Kok, "bakim.htm");
            File.WriteAllText(hedef + ".tmp", BakimSayfasi());
            File.Move(hedef + ".tmp", hedef, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { _log.LogWarning(ex, "bakim.htm yazılamadı."); }
    }

    private const string VarsayilanIsaret = "<svg viewBox=\"0 0 48 48\" aria-hidden=\"true\"><rect width=\"48\" height=\"48\" rx=\"13\" fill=\"#fbbf24\"/><g fill=\"none\" stroke=\"#1c1917\" stroke-width=\"3.2\" stroke-linejoin=\"round\"><rect x=\"11\" y=\"11\" width=\"10\" height=\"10\" rx=\"1.5\"/><rect x=\"27\" y=\"11\" width=\"10\" height=\"10\" rx=\"1.5\"/><rect x=\"11\" y=\"27\" width=\"10\" height=\"10\" rx=\"1.5\"/><path d=\"M27 27h4v4M37 27v10H27\"/></g></svg>";

    public static string BakimSayfasiUret(Marka m, string? logo)
    {
        var marka = WebUtility.HtmlEncode(m.MarkaAdi);
        var baslik = WebUtility.HtmlEncode(m.BakimBaslik);
        var metin = WebUtility.HtmlEncode(m.BakimMetin);
        var isaret = logo is null ? VarsayilanIsaret : $"<img src=\"{logo}\" alt=\"{marka}\">";
        return $$"""
<!DOCTYPE html>
<html lang="tr">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<meta name="robots" content="noindex">
<meta name="theme-color" content="#1c1917">
<meta http-equiv="refresh" content="10">
<title>{{baslik}} · {{marka}}</title>
<style>
html,body{height:100%;margin:0}
body{display:grid;place-items:center;padding:24px;box-sizing:border-box;text-align:center;color:#1c1917;background:#fffbf5;
font-family:-apple-system,BlinkMacSystemFont,"Segoe UI",Roboto,Arial,sans-serif;-webkit-font-smoothing:antialiased}
main{max-width:30rem}
svg{width:56px;height:56px;margin-bottom:24px}
img{max-height:64px;max-width:240px;width:auto;height:auto;object-fit:contain;margin-bottom:24px}
h1{margin:0;font-size:clamp(1.6rem,1.1rem + 2.4vw,2.4rem);line-height:1.2;letter-spacing:-.02em}
p{margin:12px 0 0;color:#57534e;font-size:1.05rem;line-height:1.6}
</style>
</head>
<body>
<main>
{{isaret}}
<h1>{{baslik}}</h1>
<p>{{metin}}</p>
</main>
</body>
</html>
""";
    }
}
