using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages;

/// <summary>
/// Misafir menüsü. İki adresi var:
///   /{isletme}             genel menü (çağrı düğmesi yok)
///   /{isletme}/m/{anahtar} masaya özel QR: garson / hesap çağrısı açık
/// </summary>
public class MenuModel(MenuDeposu menu, TimeProvider zaman) : PageModel
{
    public Isletme Isletme { get; private set; } = null!;
    public Masa? Masa { get; private set; }
    public IReadOnlyList<MenuKategori> Kategoriler { get; private set; } = [];
    public bool Acik { get; private set; }
    public string Sablon { get; private set; } = Tema.VarsayilanSablon;
    public string Renk { get; private set; } = Tema.VarsayilanRenk;
    /// <summary>Paneldeki "Görünüm" önizlemesi: ?sablon=gece&amp;renk=bordo kaydetmeden gösterir.</summary>
    public bool Onizleme { get; private set; }

    public IActionResult OnGet(string isletme, string? anahtar)
    {
        if (anahtar is not null)
        {
            if (anahtar.Length > 64 || menu.AktifMasa(isletme, anahtar) is not ({ } i, { } m)) return NotFound();
            (Isletme, Masa) = (i, m);
        }
        else
        {
            if (menu.AktifIsletme(isletme) is not { } i) return NotFound();
            Isletme = i;
        }

        Kategoriler = menu.Menu(Isletme.Id);
        string? s = Request.Query["sablon"], r = Request.Query["renk"];
        Onizleme = Tema.SablonVar(s) || Tema.RenkVar(r);
        Sablon = Tema.SablonVar(s) ? s! : Isletme.Sablon;
        Renk = Tema.RenkVar(r) ? r! : Isletme.Renk;
        Acik = Saat.AcikMi(Isletme.Acilis, Isletme.Kapanis, Saat.YerelSaat(zaman));
        return Page();
    }

    public bool KapakVar => Tema.KapakVar(Sablon);

    /// <summary>Kapak fotoğrafı yoksa öne çıkan (rozetli) ya da ilk fotoğraflı ürün kullanılır.</summary>
    public string? KapakGorseli =>
        Isletme.Kapak ?? Kategoriler.SelectMany(k => k.Urunler).Where(u => u.Gorsel is not null)
            .OrderBy(u => u.Rozet.Length > 0 ? 0 : 1).FirstOrDefault()?.Gorsel;

    public static string? KategoriGorseli(MenuKategori k) => k.Urunler.FirstOrDefault(u => u.Gorsel is not null)?.Gorsel;

    public string CalismaSaati =>
        string.IsNullOrEmpty(Isletme.Acilis) || string.IsNullOrEmpty(Isletme.Kapanis)
            ? (Acik ? "Açık" : "Kapalı")
            : $"{(Acik ? "Açık" : "Kapalı")} · {Isletme.Acilis} – {Isletme.Kapanis}";

    /// <summary>Logo yoksa adın baş harfleri: "Örnek Kafe" → "ÖK".</summary>
    public string BasHarfler =>
        string.Concat(Isletme.Ad.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(s => char.ToUpper(s[0], new System.Globalization.CultureInfo("tr-TR"))));
}
