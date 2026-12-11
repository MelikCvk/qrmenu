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
        logo ??= VarsayilanLogo();
        return BakimSayfasiUret(m, logo);
    }

    /// <summary>Logo yüklenmemişse sitedeki işaret (wwwroot/favicon.svg), ana sayfadaki /site-ikonu gibi.</summary>
    private string? VarsayilanLogo()
    {
        var kok = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(_yollar.Kok));
        if (kok is null) return null;
        var yol = Path.Combine(kok, "wwwroot", "favicon.svg");
        try { return File.Exists(yol) ? $"data:image/svg+xml;base64,{Convert.ToBase64String(File.ReadAllBytes(yol))}" : null; }
        catch (IOException) { return null; }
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
        var isaret = logo is null ? VarsayilanIsaret : $"<img src=\"{logo}\" alt=\"\">";
        return $$$"""
<!DOCTYPE html>
<html lang="tr">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1, viewport-fit=cover">
<meta name="robots" content="noindex">
<meta name="theme-color" content="#fffbf5">
<meta http-equiv="refresh" content="30">
<title>{{{baslik}}} · {{{marka}}}</title>
<style>
*,*::before,*::after{box-sizing:border-box}
:root{--krem:#fffbf5;--murekkep:#1c1917;--gri:#57534e;--gri-2:#78716c;--cizgi:#f0eae2;--cizgi-2:#e7e5e4;--amber:#fbbf24;--amber-acik:#fde68a;--turuncu:#ea580c;--turuncu-koyu:#c2410c;--yesil:#16a34a;
--yazi:Manrope,-apple-system,BlinkMacSystemFont,"Segoe UI",Roboto,"Helvetica Neue",Arial,sans-serif}
html,body{min-height:100%;margin:0;background:var(--krem)}
body{position:relative;display:flex;flex-direction:column;align-items:center;justify-content:center;min-height:100vh;min-height:100dvh;
padding:max(28px,env(safe-area-inset-top)) 20px max(24px,env(safe-area-inset-bottom));overflow-x:hidden;text-align:center;
color:var(--murekkep);font-family:var(--yazi);line-height:1.5;-webkit-font-smoothing:antialiased}
.arka{position:fixed;inset:0;z-index:-1;pointer-events:none;overflow:hidden}
.arka i{position:absolute;border-radius:50%;filter:blur(70px);opacity:.55}
.arka i:nth-child(1){width:420px;height:420px;left:-140px;top:-160px;background:#fde68a}
.arka i:nth-child(2){width:380px;height:380px;right:-150px;bottom:-140px;background:#fed7aa}
main{width:100%;max-width:32rem}
.marka{display:inline-flex;align-items:center;gap:10px;font-weight:800;font-size:20px;letter-spacing:-.02em;text-align:left}
.marka img,.marka svg{width:40px;height:40px;flex:none;border-radius:11px;object-fit:contain}
.marka small{display:block;font-size:12px;font-weight:700;color:var(--gri-2);letter-spacing:0}
.rozet{display:inline-flex;align-items:center;gap:8px;margin-top:26px;padding:6px 13px 6px 10px;border-radius:999px;background:#fff;border:1px solid var(--cizgi-2);
font-size:12.5px;font-weight:800;color:var(--turuncu-koyu);text-transform:uppercase;letter-spacing:.08em}
.rozet i{width:8px;height:8px;border-radius:50%;background:var(--turuncu);animation:nabiz 2s infinite}
@keyframes nabiz{0%{box-shadow:0 0 0 0 rgba(234,88,12,.45)}70%,100%{box-shadow:0 0 0 8px rgba(234,88,12,0)}}
.sahne{position:relative;width:250px;margin:30px auto 0}
.kart{position:relative;padding:18px 18px 16px;border-radius:22px;background:#fff;border:1px solid var(--cizgi);box-shadow:0 30px 60px -28px rgba(120,53,15,.35);text-align:left}
.kart-ust{display:flex;align-items:center;gap:10px;padding:0 44px 12px 0;border-bottom:1px dashed var(--cizgi-2)}
.kart-ust b{font-size:15px;font-weight:800}
.kart-ust span{margin-left:auto;padding:3px 9px;border-radius:999px;background:#fdf0e7;color:var(--turuncu-koyu);font-size:11px;font-weight:800}
.urun{display:flex;align-items:center;gap:10px;margin-top:12px}
.urun em{width:34px;height:34px;flex:none;border-radius:10px;background:linear-gradient(135deg,#fde68a,#fdba74)}
.urun div{flex:1}
.cizgi{display:block;height:9px;border-radius:5px;background:linear-gradient(90deg,#f5f0ea 0%,#ece5dc 40%,#f5f0ea 80%);background-size:200% 100%;animation:parla 1.6s linear infinite}
.cizgi+.cizgi{margin-top:6px;width:60%;height:7px}
.fiyat{flex:none;font-size:12.5px;font-weight:800;color:var(--turuncu-koyu)}
.urun:nth-of-type(3) .cizgi{animation-delay:.2s}.urun:nth-of-type(4) .cizgi{animation-delay:.4s}
@keyframes parla{from{background-position:100% 0}to{background-position:-100% 0}}
.qr{position:absolute;right:-26px;top:-24px;width:68px;height:68px;padding:8px;border-radius:16px;background:var(--murekkep);box-shadow:0 14px 30px -12px rgba(28,25,23,.5);overflow:hidden;transform:rotate(8deg)}
.qr svg{display:block;width:100%;height:100%}
.qr::after{content:"";position:absolute;left:6px;right:6px;top:8px;height:2px;border-radius:2px;background:var(--amber);box-shadow:0 0 10px 2px rgba(251,191,36,.7);animation:tara 1.8s ease-in-out infinite alternate}
@keyframes tara{to{top:58px}}
h1{margin:34px 0 0;font-size:clamp(1.75rem,1.2rem + 2.4vw,2.6rem);line-height:1.12;letter-spacing:-.03em;font-weight:800;text-wrap:balance}
.alt{margin:12px auto 0;max-width:26rem;color:var(--gri);font-size:1.05rem;line-height:1.6}
.cubuk{position:relative;width:180px;height:4px;margin:26px auto 0;border-radius:4px;background:var(--cizgi);overflow:hidden}
.cubuk i{position:absolute;inset:0 auto 0 0;width:40%;border-radius:4px;background:linear-gradient(90deg,var(--amber),var(--turuncu));animation:kay 1.5s ease-in-out infinite}
@keyframes kay{from{transform:translateX(-100%)}to{transform:translateX(260%)}}
footer{margin-top:34px;font-size:12.5px;font-weight:600;color:var(--gri-2)}
footer b{color:var(--murekkep);font-weight:800}
@media (prefers-reduced-motion:reduce){.rozet i,.cizgi,.qr::after{animation:none}.cubuk i{animation:none;width:100%}}
</style>
</head>
<body>
<div class="arka" aria-hidden="true"><i></i><i></i></div>
<main>
<div class="marka">{{{isaret}}}<span>{{{marka}}}<small>ÇevikPos</small></span></div>
<div><span class="rozet"><i></i>Güncelleniyor</span></div>
<div class="sahne" aria-hidden="true">
<div class="kart">
<div class="kart-ust"><b>Menü</b><span>Yenileniyor</span></div>
<div class="urun"><em></em><div><i class="cizgi"></i><i class="cizgi"></i></div><span class="fiyat">₺</span></div>
<div class="urun"><em></em><div><i class="cizgi"></i><i class="cizgi"></i></div><span class="fiyat">₺</span></div>
<div class="urun"><em></em><div><i class="cizgi"></i><i class="cizgi"></i></div><span class="fiyat">₺</span></div>
</div>
<div class="qr"><svg viewBox="0 0 21 21" shape-rendering="crispEdges"><path fill="#fff" d="M0 0h7v7H0zM14 0h7v7h-7zM0 14h7v7H0z"/><path fill="#1c1917" d="M1 1h5v5H1zM15 1h5v5h-5zM1 15h5v5H1z"/><path fill="#fff" d="M2 2h3v3H2zM16 2h3v3h-3zM2 16h3v3H2zM8 0h2v2H8zM11 1h2v3h-2zM8 3h2v3H8zM9 8h3v2H9zM0 8h2v2H0zM3 9h3v2H3zM14 8h2v3h-2zM17 9h4v2h-4zM8 11h2v3H8zM12 12h3v2h-3zM16 13h2v2h-2zM19 12h2v4h-2zM8 15h3v2H8zM12 16h2v3h-2zM15 17h3v2h-3zM9 19h2v2H9zM19 18h2v3h-2z"/></svg></div>
</div>
<h1>{{{baslik}}}</h1>
<p class="alt">{{{metin}}}</p>
<div class="cubuk" aria-hidden="true"><i></i></div>
</main>
<footer>Geliştiren <b>ÇevikPos</b></footer>
<script>
(function(){var n=0;function d(){fetch(location.pathname+(location.search?location.search+"&":"?")+"_b="+Date.now(),{method:"HEAD",cache:"no-store"}).then(function(r){if(r.status!==503){location.reload()}else{t()}}).catch(t)}function t(){n++;setTimeout(d,n<10?3000:6000)}t()})();
</script>
</body>
</html>
""";
    }
}
