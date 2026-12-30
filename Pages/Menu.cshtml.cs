using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages;

/// <summary>
/// Misafir menüsü. İki adresi var:
///   /{isletme}             genel menü (çağrı düğmesi yok)
///   /{isletme}/m/{anahtar} masaya özel QR: garson / hesap çağrısı açık
/// </summary>
public class MenuModel(MenuDeposu menu, TimeProvider zaman, Istatistik istatistik, EkCeviriServisi ekCeviri, SiparisServisi siparisler, AltMenuDeposu altMenuler) : PageModel
{
    public Isletme Isletme { get; private set; } = null!;
    public Masa? Masa { get; private set; }
    public IReadOnlyList<MenuKategori> Kategoriler { get; private set; } = [];
    public bool Acik { get; private set; }
    /// <summary>Masa QR'ından açıldı ve işletme masadan siparişi açtı: ürünlerde "Sepete ekle" görünür.</summary>
    public bool Siparis { get; private set; }
    /// <summary>Türkiye saatiyle şu an (saate göre kategoriler için).</summary>
    public TimeOnly Simdi { get; private set; }
    /// <summary>Bugünün tarihi (yyyy-MM-dd): "bugün tükendi" işaretli ürünler için.</summary>
    public string Bugun { get; private set; } = "";
    public string Sablon { get; private set; } = Tema.VarsayilanSablon;
    public string Renk { get; private set; } = Tema.VarsayilanRenk;
    /// <summary>Renk "ozel" iken kullanılan renk (#rrggbb) ve başlık yazı tipi ('' = şablonun).</summary>
    public string OzelRenk { get; private set; } = "";
    public string Yazi { get; private set; } = "";
    /// <summary>Paneldeki "Görünüm" önizlemesi: ?sablon=gece&amp;renk=bordo kaydetmeden gösterir.</summary>
    public bool Onizleme { get; private set; }
    public IReadOnlyList<Kampanya> Kampanyalar { get; private set; } = [];
    /// <summary>"tr", "en" (?dil=en; yalnızca işletme İngilizce menüyü açtıysa) ya da işletmenin seçtiği bir ek dil (?dil=ar).</summary>
    public string Dil { get; private set; } = "tr";
    private EkCeviriSozlugu _ek = EkCeviriSozlugu.Bos;

    /// <summary>Ek dil seçili mi (Türkçe ve İngilizce dışında).</summary>
    public bool EkDil => Dil is not ("tr" or "en");
    public bool Sagdan => MenuDili.SagdanMi(Dil);

    /// <summary>Dil seçicide gösterilecek diller: (kod, kısa etiket, kendi adı). Tek dilse boş.</summary>
    public IReadOnlyList<(string Kod, string Etiket, string Yerel)> Diller
    {
        get
        {
            var l = new List<(string, string, string)> { ("tr", "TR", "Türkçe") };
            if (Isletme.Ingilizce) l.Add(("en", "EN", "English"));
            foreach (var k in Isletme.EkDilListesi) l.Add((k, k.ToUpperInvariant(), MenuDili.Bul(k)!.Yerel));
            return l.Count > 1 ? l : [];
        }
    }

    /// <summary>Bu görüntüleme sayıldıysa misafirin ürün dokunuşları da sayılır (önizleme, sahibi, demo hariç).</summary>
    public bool Sayiliyor { get; private set; }

    /// <summary>Ayrı menü bağlantısıyla açıldıysa (/{slug}/menu/{kod}) o menünün adı; yalnız seçili kategoriler görünür.</summary>
    public string? AltMenuAdi { get; private set; }

    public async Task<IActionResult> OnGetAsync(string isletme, string? anahtar, string? altmenu)
    {
        if (anahtar is not null)
        {
            if (anahtar.Length > 64) return NotFound();
            if (menu.AktifMasa(isletme, anahtar) is not ({ } i, { } m))
                // Kısa adı değişmiş işletmenin basılı QR'ı: yeni adrese
                return menu.GuncelSlug(isletme) is { } yeni ? Redirect($"/{yeni}/m/{Uri.EscapeDataString(anahtar)}{Request.QueryString}") : NotFound();
            (Isletme, Masa) = (i, m);
        }
        else
        {
            if (menu.AktifIsletme(isletme) is not { } i)
                return menu.GuncelSlug(isletme) is { } yeni ? Redirect($"/{yeni}{Request.QueryString}") : NotFound();
            Isletme = i;
        }

        // Süreli (deneme) işletmenin süresi ve ek süresi geçtiyse menü kapanır; süresiz işletmelerde Bitis yoktur
        if (Sure.MenuKapaliMi(Isletme.Bitis, zaman)) return KapaliSayfa();

        Kategoriler = menu.Menu(Isletme.Id);
        if (altmenu is not null && Masa is null)
        {
            if (altMenuler.Bul(Isletme.Id, altmenu) is not { } am) return Redirect($"/{Isletme.Slug}");
            var secili = am.Kategoriler.ToHashSet();
            Kategoriler = Kategoriler.Where(k => secili.Contains(k.Id)).ToList();
            AltMenuAdi = am.Ad;
        }
        Kampanyalar = menu.Kampanyalar(Isletme.Id);
        string? istenen = Request.Query["dil"];
        Dil = Isletme.Ingilizce && istenen == "en" ? "en"
            : istenen is not null && Isletme.EkDilListesi.Contains(istenen) ? istenen : "tr";
        if (EkDil) _ek = ekCeviri.Sozluk(Isletme.Id, Dil);
        string? s = Request.Query["sablon"], r = Request.Query["renk"];
        Onizleme = Tema.SablonVar(s) || Tema.RenkVar(r);
        Sablon = Tema.SablonVar(s) ? s! : Isletme.Sablon;
        Renk = Tema.RenkVar(r) ? r! : Isletme.Renk;
        string? oz = Request.Query["ozel"], yz = Request.Query["yazi"];
        OzelRenk = Tema.OzelRenkTemizle(oz) ?? Isletme.OzelRenk;
        Yazi = yz is not null && (yz == "" || Tema.YaziVar(yz)) ? yz : Isletme.Yazi;
        Onizleme |= oz is not null || yz is not null;
        if (Renk == Tema.OzelRenkKodu && OzelRenk.Length == 0) Renk = Tema.VarsayilanRenk;
        Simdi = Saat.YerelSaat(zaman);
        Bugun = Saat.Bugun(zaman);
        Acik = Saat.AcikMi(Isletme.Acilis, Isletme.Kapanis, Simdi);
        Siparis = Masa is not null && siparisler.AcikMi(Isletme.Id);
        Sayiliyor = !Onizleme && Isletme.Slug != DemoVeri.Slug && !DemoPanel.DemoMu(Isletme.Slug)
            && !HttpMethods.IsHead(Request.Method) && !Istatistik.SayilmazMi(Request) && !await SahibiMi();
        if (Sayiliyor) istatistik.Ziyaret(Isletme.Id, Masa is not null);
        return Page();
    }

    private ContentResult KapaliSayfa()
    {
        var ad = System.Net.WebUtility.HtmlEncode(Isletme.Ad);
        return new ContentResult
        {
            StatusCode = StatusCodes.Status403Forbidden,
            ContentType = "text/html; charset=utf-8",
            Content = $$"""
                <!DOCTYPE html><html lang="tr"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
                <meta name="robots" content="noindex"><title>{{ad}}</title><link rel="stylesheet" href="/css/site.css"></head>
                <body class="panel-sayfasi"><main class="panel-icerik"><div class="kutu dar"><h1>{{ad}}</h1>
                <p class="panel-aciklama">Bu menü şu an kullanıma kapalı. Siparişiniz için lütfen personelden yardım isteyin.</p>
                <p class="panel-aciklama" lang="en">This menu is currently unavailable. Please ask the staff.</p></div></main></body></html>
                """,
        };
    }

    /// <summary>İşletme sahibi (ya da yönetici) kendi menüsüne bakıyorsa sayılmaz.</summary>
    private async Task<bool> SahibiMi()
    {
        var sonuc = await HttpContext.AuthenticateAsync(Oturum.Panel);
        return sonuc.Succeeded && sonuc.Principal.FindFirst("isletme")?.Value == Isletme.Id.ToString();
    }

    public bool KapakVar => Tema.KapakVar(Sablon);

    /// <summary>Kapak fotoğrafı yoksa öne çıkan (rozetli) ya da ilk fotoğraflı ürün kullanılır.</summary>
    public string? KapakGorseli =>
        Isletme.Kapak ?? Kategoriler.SelectMany(k => k.Urunler).Where(u => u.Gorsel is not null)
            .OrderBy(u => u.Rozet.Length > 0 ? 0 : 1).FirstOrDefault()?.Gorsel;

    public static string? KategoriGorseli(MenuKategori k) => k.Urunler.FirstOrDefault(u => u.Gorsel is not null)?.Gorsel;

    public string CalismaSaati =>
        string.IsNullOrEmpty(Isletme.Acilis) || string.IsNullOrEmpty(Isletme.Kapanis)
            ? T(Acik ? "Açık" : "Kapalı")
            : $"{T(Acik ? "Açık" : "Kapalı")} · {Isletme.Acilis} – {Isletme.Kapanis}";

    /// <summary>Sabit metin çevirisi.</summary>
    public string T(string metin) => Ceviri.M(Dil, metin);
    public string Ad(MenuUrun u) => EkDil ? _ek.Ver($"u{u.Id}.a", u.Ad) : Ceviri.Sec(Dil, u.Ad, u.AdEn);
    public string Aciklama(MenuUrun u) => EkDil ? _ek.Ver($"u{u.Id}.d", u.Aciklama) : Ceviri.Sec(Dil, u.Aciklama, u.AciklamaEn);
    public string Ad(MenuKategori k) => EkDil ? _ek.Ver($"k{k.Id}", k.Ad) : Ceviri.Sec(Dil, k.Ad, k.AdEn);
    public string Baslik(Kampanya k) => EkDil ? _ek.Ver($"c{k.Id}.b", k.Baslik) : Ceviri.Sec(Dil, k.Baslik, k.BaslikEn);
    public string Aciklama(Kampanya k) => EkDil ? _ek.Ver($"c{k.Id}.d", k.Aciklama) : Ceviri.Sec(Dil, k.Aciklama, k.AciklamaEn);
    public string Karsilama => EkDil ? _ek.Ver("i.karsilama", Isletme.Karsilama) : Ceviri.Sec(Dil, Isletme.Karsilama, Isletme.KarsilamaEn);
    public string AlerjenAdi(AlerjenBilgisi a) => Dil == "en" ? a.En : EkDil ? Ceviri.M(Dil, a.Tr) : a.Tr;

    /// <summary>Ek dilde menu.js'in çağrı mesajları için sözlük (Türkçe → seçili dil).</summary>
    public IReadOnlyDictionary<string, string> BetikSozlugu => EkDil
        ? BetikMetinleri.ToDictionary(m => m, m => Ceviri.M(Dil, m))
        : new Dictionary<string, string>();

    private static readonly string[] BetikMetinleri =
    [
        "Garson çağır", "Hesap iste", "Çağrınız iletildi", "Garson geliyor", "Hesap isteğiniz iletildi", "Hesabınız geliyor",
        "Çağrı yanıtsız kaldı. Tekrar deneyebilirsiniz.", "Garson bilgilendirildi.", "Hesap isteğiniz iletildi.",
        "Çağrı iletilemedi. Lütfen tekrar deneyin.", "İnternet bağlantınızı kontrol edip tekrar deneyin.",
    ];

    /// <summary>Dil düğmesinin adresi: aynı sayfa, seçilen dil (önizleme parametreleri korunur).</summary>
    public string DilAdresi(string dil)
    {
        var q = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(Request.QueryString.Value)
            .Where(p => p.Key is "sablon" or "renk" or "ozel" or "yazi").ToDictionary(p => p.Key, p => (string?)p.Value.ToString());
        if (dil != "tr") q["dil"] = dil;
        return Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString(Request.Path, q);
    }

    /// <summary>Logo yoksa adın baş harfleri: "Örnek Kafe" → "ÖK".</summary>
    public string BasHarfler =>
        string.Concat(Isletme.Ad.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(s => char.ToUpper(s[0], new System.Globalization.CultureInfo("tr-TR"))));
}
