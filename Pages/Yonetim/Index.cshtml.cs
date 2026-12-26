using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Yonetim;

public class IndexModel(HesapDeposu hesap, PleskAyari plesk, AlanAdlari alanlar, AlanKurulumu kurulum, TimeProvider zaman, OdemeDeposu odemeler) : PageModel
{
    public IReadOnlyList<IsletmeSatiri> Isletmeler { get; private set; } = [];

    /// <summary>Liste grupları: (adres kodu, başlık). "tumu" varsayılandır.</summary>
    public static readonly IReadOnlyList<(string Kod, string Ad)> Gruplar =
    [
        ("tumu", "Tümü"), ("musteri", "Müşteriler"), ("deneme", "Deneme"), ("doldu", "Süresi dolan"),
        ("bekliyor", "Kayıt bekliyor"), ("askida", "Askıda"),
    ];

    [BindProperty(SupportsGet = true)] public string Grup { get; set; } = "tumu";

    /// <summary>İşletmenin grubu: süresi dolan ödeme bekler, deneme ayrı, geri kalan etkin işletmeler müşteridir.</summary>
    public string GrubuNe(IsletmeSatiri i) =>
        i.Slug == DemoVeri.Slug ? "ornek" // demo menüsü: yalnızca "Tümü"nde
        : i.Durum == IsletmeDurumu.KayitBekliyor ? "bekliyor"
        : i.Durum == IsletmeDurumu.Askida ? "askida"
        : Sure.DolduMu(i.Bitis, zaman) ? "doldu"
        : i.Deneme ? "deneme"
        : "musteri";

    public int Sayi(string grup) => grup == "tumu" ? Isletmeler.Count : Isletmeler.Count(i => GrubuNe(i) == grup);

    public IEnumerable<IsletmeSatiri> Gorunen => Grup == "tumu" ? Isletmeler : Isletmeler.Where(i => GrubuNe(i) == Grup);
    [BindProperty] public string Ad { get; set; } = "";
    [BindProperty] public string Slug { get; set; } = "";
    [BindProperty] public bool AltAlanVer { get; set; } = true;
    [BindProperty] public string Domain { get; set; } = "";
    /// <summary>Plesk bağlı ve alt alan açıksa kök (ör. cevikpos.com).</summary>
    public string? AltAlanKoku => plesk.Oku() is { AltAlanKoku.Length: > 0 } b ? b.AltAlanKoku : null;
    public string? Hata { get; private set; }

    public IReadOnlyList<HesapDeposu.SifreTalebi> SifreTalepleri => hesap.SifreTalepleri();
    public int BekleyenOdeme => odemeler.BekleyenSayisi();

    public void OnGet()
    {
        Isletmeler = hesap.Isletmeler();
        if (!Gruplar.Any(g => g.Kod == Grup)) Grup = "tumu";
    }

    public IActionResult OnPost()
    {
        if (hesap.IsletmeEkle(Ad, Slug, out var hata) is not { } yeni)
        {
            Hata = hata;
            Isletmeler = hesap.Isletmeler();
            return Page();
        }
        // Anahtar yalnızca bir kez gösterilir; veritabanında özeti durur
        TempData["YeniAnahtar"] = yeni.Anahtar;
        // Varsayılan: qrmenu.cevikpos.com/kisa-ad. Firmanın kendi domaini yazıldıysa o bağlanır (Plesk → DNS → SSL arka planda).
        var alan = !string.IsNullOrWhiteSpace(Domain) ? Domain : null;
        if (alan is not null)
        {
            if (alanlar.Kaydet(yeni.Id, alan) is { } alanHata) TempData["AlanHata"] = alanHata;
            else kurulum.Baslat(yeni.Id);
        }
        return Redirect($"/yonetim/isletme/{yeni.Id}");
    }

    /// <summary>Örnek Kafe'nin panelini aç: ana sayfadaki telefon ve tüm demolar bu menüden kopyalanır.</summary>
    public async Task<IActionResult> OnPostOrnek()
    {
        if (hesap.OrnekKullanicisi() is not { } k) { Hata = "Örnek Kafe bulunamadı."; OnGet(); return Page(); }
        await Oturum.IsletmeGirisi(HttpContext, k, hatirla: false, ornek: true);
        return Redirect("/panel");
    }
}
