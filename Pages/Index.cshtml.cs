using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages;

/// <summary>
/// Tanıtım sayfası. Telefondaki canlandırma gerçek Örnek Kafe menüsünü gösterir;
/// yanındaki QR, ziyaretçinin kendi telefonuyla aynı demo masayı denemesi içindir.
/// Demo işletme yoksa (silinmiş / askıda) demo bölümü sessizce gizlenir.
/// </summary>
public class IndexModel(MenuDeposu menu, SiteDeposu site) : PageModel
{
    public SiteIcerigi Icerik { get; private set; } = null!;

    public Isletme? Demo { get; private set; }
    public IReadOnlyList<MenuKategori> Kategoriler { get; private set; } = [];
    public string MasaAdi { get; private set; } = "";
    public string? MasaAdresi { get; private set; }
    public string? MasaQr { get; private set; }

    public void OnGet()
    {
        Icerik = site.Oku();
        // Canlandırma yoksa demo menüsünü hiç sorgulama
        if (!Icerik.Bolumler.Any(b => b.Gorunur && b.Demo) && !Icerik.Bolumler.Any(b => b.Dugmeler.Any(d => d.Adres == $"/{DemoVeri.Slug}"))) return;
        Demo = menu.AktifIsletme(DemoVeri.Slug);
        if (Demo is null) return;

        Kategoriler = menu.Menu(Demo.Id);
        var masalar = menu.Masalar(Demo.Id);
        var masa = masalar.FirstOrDefault(m => m.Ad == "7") ?? masalar.FirstOrDefault();
        if (masa is null) return;

        MasaAdi = masa.Ad;
        MasaAdresi = Gorunum.TamAdres(Request, $"/{Demo.Slug}/m/{masa.Anahtar}");
        MasaQr = QrKod.DataUri(MasaAdresi, 8);
    }

    public string BasHarfler => Demo is null ? "" :
        string.Concat(Demo.Ad.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(s => char.ToUpper(s[0], new System.Globalization.CultureInfo("tr-TR"))));

    /// <summary>Örnek Kafe'ye giden düğme, garson çağırmanın da denenebilmesi için demo masasına açılır.</summary>
    public string Adres(string adres) => adres == $"/{DemoVeri.Slug}" && MasaAdresi is not null ? MasaAdresi : adres;
}
