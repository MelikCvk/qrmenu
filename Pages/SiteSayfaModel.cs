using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages;

/// <summary>
/// Tanıtım sitesinin ortak sayfa modeli (ana sayfa ve rehber sayfaları).
/// Telefondaki canlandırma gerçek Örnek Kafe menüsünü gösterir; yanındaki QR,
/// ziyaretçinin kendi telefonuyla aynı demo masayı denemesi içindir.
/// Demo işletme yoksa (silinmiş / askıda) demo bölümü sessizce gizlenir.
/// </summary>
public abstract class SiteSayfaModel(MenuDeposu menu, SiteDeposu site) : PageModel
{
    public SiteIcerigi Icerik { get; private set; } = null!;
    public List<SiteBolum> Bolumler { get; private set; } = [];
    public string Baslik { get; private set; } = "";
    public string Aciklama { get; private set; } = "";
    /// <summary>Ana sayfada boş; rehber sayfasında "/rehber/..." (kanonik adres ve yapısal veri için).</summary>
    public string Yol { get; private set; } = "/";

    public Isletme? Demo { get; private set; }
    public IReadOnlyList<MenuKategori> Kategoriler { get; private set; } = [];
    public string MasaAdi { get; private set; } = "";
    public string? MasaAdresi { get; private set; }
    public string? MasaQr { get; private set; }

    protected SiteIcerigi Oku() => Icerik = site.Oku();

    protected void Hazirla(List<SiteBolum> bolumler, string baslik, string aciklama, string yol)
    {
        Bolumler = bolumler.Where(b => b.Gorunur).ToList();
        Baslik = baslik.Length > 0 ? baslik : Icerik.MarkaAd;
        Aciklama = aciklama;
        Yol = yol;

        // Canlandırma ya da demo düğmesi yoksa demo menüsünü hiç sorgulama
        if (!Bolumler.Any(b => b.Demo) && !Bolumler.Any(b => b.Dugmeler.Any(d => d.Adres == $"/{DemoVeri.Slug}"))) return;
        Demo = menu.AktifIsletme(DemoVeri.Slug);
        if (Demo is null) return;

        Kategoriler = menu.Menu(Demo.Id);
        var masalar = menu.Masalar(Demo.Id);
        var masa = masalar.FirstOrDefault(m => m.Ad == DemoVeri.VitrinMasasi) ?? masalar.FirstOrDefault();
        if (masa is null) return;

        MasaAdi = masa.Ad;
        MasaAdresi = Gorunum.TamAdres(Request, $"/{Demo.Slug}/m/{masa.Anahtar}");
        MasaQr = QrKod.DataUri(MasaAdresi, 8);
    }

    public string BasHarfler => Demo is null ? "" :
        string.Concat(Demo.Ad.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(s => char.ToUpper(s[0], new System.Globalization.CultureInfo("tr-TR"))));

    /// <summary>
    /// Sayfadaki gerçek adres. "whatsapp" belirteci WhatsApp'a çözülür; Örnek Kafe düğmesi, garson
    /// çağırmanın da denenebilmesi için demo masasına açılır.
    /// </summary>
    public string Adres(string adres)
    {
        adres = Site.Coz(Icerik, adres);
        if (adres.StartsWith('#') && Yol != "/") adres = "/" + adres; // rehber sayfasında ana sayfadaki bölüm
        return adres == $"/{DemoVeri.Slug}" && MasaAdresi is not null ? MasaAdresi : adres;
    }

    public string TamAdres(string yol) => Gorunum.TamAdres(Request, yol);

    /// <summary>Google için yapısal veri (JSON-LD): kuruluş, site, yazılım, SSS ve gezinti yolu.</summary>
    public string YapisalVeri()
    {
        var s = Icerik;
        var kok = TamAdres("/");
        var kurulus = new Dictionary<string, object?>
        {
            ["@type"] = "Organization", ["@id"] = kok + "#kurulus",
            ["name"] = s.MarkaAlt.Length > 0 ? s.MarkaAlt : s.MarkaAd, ["url"] = kok,
            ["logo"] = TamAdres(s.Logo is null ? "/favicon.svg" : "/g/" + s.Logo),
        };
        var iletisim = new Dictionary<string, object?> { ["@type"] = "ContactPoint", ["contactType"] = "customer service", ["areaServed"] = "TR", ["availableLanguage"] = new[] { "Turkish", "English" } };
        if (Site.UluslararasiNumara(s.Telefon.Length > 0 ? s.Telefon : s.Whatsapp) is { } n) iletisim["telephone"] = "+" + n;
        if (s.Eposta.Length > 0) iletisim["email"] = s.Eposta;
        if (iletisim.Count > 4) kurulus["contactPoint"] = iletisim;

        var grafik = new List<object> { kurulus };
        if (Yol == "/")
        {
            grafik.Add(new Dictionary<string, object?> { ["@type"] = "WebSite", ["@id"] = kok + "#site", ["name"] = s.MarkaAd, ["alternateName"] = new[] { "QR Menü", "QRMenü", "qrmenu", "QR Menu ÇevikPos" }, ["url"] = kok, ["inLanguage"] = "tr-TR", ["publisher"] = new Dictionary<string, string> { ["@id"] = kok + "#kurulus" } });
            grafik.Add(new Dictionary<string, object?>
            {
                ["@type"] = "SoftwareApplication", ["name"] = s.MarkaAd + (s.MarkaAlt.Length > 0 ? " · " + s.MarkaAlt : ""),
                ["applicationCategory"] = "BusinessApplication", ["operatingSystem"] = "Web, iOS, Android",
                ["description"] = Aciklama, ["url"] = kok, ["inLanguage"] = "tr-TR", ["publisher"] = new Dictionary<string, string> { ["@id"] = kok + "#kurulus" },
            });
        }
        else
        {
            grafik.Add(new Dictionary<string, object?>
            {
                ["@type"] = "BreadcrumbList",
                ["itemListElement"] = new object[]
                {
                    new Dictionary<string, object?> { ["@type"] = "ListItem", ["position"] = 1, ["name"] = s.MarkaAd, ["item"] = kok },
                    new Dictionary<string, object?> { ["@type"] = "ListItem", ["position"] = 2, ["name"] = Baslik, ["item"] = TamAdres(Yol) },
                },
            });
        }
        var sorular = Bolumler.Where(b => b.Tur == "sss").SelectMany(b => b.Ogeler).Where(o => o.Baslik.Length > 0 && o.Metin.Length > 0).ToList();
        if (sorular.Count > 0)
            grafik.Add(new Dictionary<string, object?>
            {
                ["@type"] = "FAQPage",
                ["mainEntity"] = sorular.Select(o => new Dictionary<string, object?>
                {
                    ["@type"] = "Question", ["name"] = o.Baslik,
                    ["acceptedAnswer"] = new Dictionary<string, object?> { ["@type"] = "Answer", ["text"] = o.Metin },
                }).ToList(),
            });
        // Varsayılan kodlayıcı <, >, & karakterlerini kaçırır: betik etiketinden taşamaz
        return System.Text.Json.JsonSerializer.Serialize(new Dictionary<string, object?> { ["@context"] = "https://schema.org", ["@graph"] = grafik });
    }
}
