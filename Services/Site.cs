using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace QrMenu.Services;

// ============================================================================
// Tanıtım sitesi (ana sayfa) içeriği. Her şey yönetimden düzenlenir:
// marka/logo, üst menü, bölümler (ekle, çıkar, gizle, sırala), alt bilgi, SEO, renk.
// Tek bir JSON belgesi olarak SiteIcerik tablosunda durur.
// ============================================================================

public sealed class SiteBaglanti
{
    public string Metin { get; set; } = "";
    public string Adres { get; set; } = "";
    /// <summary>metin, ana, cizgi, amber, acik</summary>
    public string Stil { get; set; } = "ana";
}

public sealed class SiteOge
{
    public string Baslik { get; set; } = "";
    public string Metin { get; set; } = "";
    /// <summary>Fiyat paketlerinde: "₺499" gibi tutar ve "/ ay" gibi dönem; öne çıkan paket vurgulanır.</summary>
    public string Fiyat { get; set; } = "";
    public string Donem { get; set; } = "";
    public bool OneCikan { get; set; }
    /// <summary>Görselli bölümlerde kartın hazır çizimi (bkz. <see cref="Site.OgeGorselleri"/>); boşsa görselsiz.</summary>
    public string Simge { get; set; } = "";
}

public sealed class SiteBolum
{
    public string Kimlik { get; set; } = "";
    public string Tur { get; set; } = "metin";
    public bool Gorunur { get; set; } = true;
    /// <summary>Menüden bağlantı vermek için: #nasil</summary>
    public string Capa { get; set; } = "";
    public string Rozet { get; set; } = "";
    public string Baslik { get; set; } = "";
    public string Aciklama { get; set; } = "";
    public string? Gorsel { get; set; }
    /// <summary>Kahraman bölümünde canlı telefon ve garson ekranı canlandırması.</summary>
    public bool Demo { get; set; }
    /// <summary>Görsel + metin bölümünde görselin yeri: sag / sol</summary>
    public string Yon { get; set; } = "sag";
    public List<SiteBaglanti> Dugmeler { get; set; } = [];
    public List<SiteOge> Ogeler { get; set; } = [];
}

public sealed class SiteIcerigi
{
    public string MarkaAd { get; set; } = "";
    public string MarkaAlt { get; set; } = "";
    public string? Logo { get; set; }
    public string Renk { get; set; } = "turuncu";
    public string SeoBaslik { get; set; } = "";
    public string SeoAciklama { get; set; } = "";
    public List<SiteBaglanti> UstBaglantilar { get; set; } = [];
    public List<SiteBolum> Bolumler { get; set; } = [];
    public string AltMetin { get; set; } = "";
    public List<SiteBaglanti> AltBaglantilar { get; set; } = [];

    // İletişim: "Bilgi al" düğmeleri ve İletişim bölümü bunları kullanır (adres olarak "whatsapp" yazılabilir)
    public string Whatsapp { get; set; } = "";
    public string WhatsappMesaji { get; set; } = "Merhaba, QR Menü hakkında bilgi almak istiyorum.";
    public bool WhatsappDugmesi { get; set; } = true;
    public string Telefon { get; set; } = "";
    public string Eposta { get; set; } = "";
    public string Adres { get; set; } = "";
    /// <summary>KVKK metinlerindeki veri sorumlusu (şirket yoksa işletme sahibinin adı soyadı).</summary>
    public string VeriSorumlusu { get; set; } = VarsayilanVeriSorumlusu;
    /// <summary>Panelde boş bırakılırsa kullanılan veri sorumlusu.</summary>
    public const string VarsayilanVeriSorumlusu = "Melik Çevik";
    public string KvkkEposta { get; set; } = "";
    public string KvkkAdres { get; set; } = "";

    /// <summary>Google Search Console "HTML etiketi" doğrulama kodu (yalnızca content değeri).</summary>
    public string GoogleDogrulama { get; set; } = "";

    /// <summary>Rehber sayfaları: /rehber/{adres}. Eski kayıtlarda yoktur (null): varsayılanlar eklenir.</summary>
    public List<SiteSayfasi>? Sayfalar { get; set; }

    /// <summary>Hangi sürümün hazır rehber sayfalarının eklendiği (sonradan gelen hazır sayfalar bir kez eklenir; silineni geri getirmez).</summary>
    public int SayfaSurumu { get; set; }
}

/// <summary>Arama motorları için ayrı sayfa (ör. /rehber/restoran-qr-menu). Üst menü ve alt bilgi ana sayfadan gelir.</summary>
public sealed class SiteSayfasi
{
    public string Adres { get; set; } = "";
    public bool Gorunur { get; set; } = true;
    /// <summary>Alt bilgideki bağlantı yazısı.</summary>
    public string Ad { get; set; } = "";
    public string SeoBaslik { get; set; } = "";
    public string SeoAciklama { get; set; } = "";
    public List<SiteBolum> Bolumler { get; set; } = [];
}

public sealed record BolumTuru(string Kod, string Ad, string Aciklama, bool Ogeler, bool Gorsel, string OgeAdi);

public static class Site
{
    public static readonly IReadOnlyList<BolumTuru> Turler =
    [
        new("hero", "Karşılama (büyük başlık)", "Sayfanın en üstü: rozet, büyük başlık, açıklama, düğmeler; istersen canlı demo telefonu.", false, false, ""),
        new("adimlar", "Numaralı adımlar", "1-2-3 diye ilerleyen kartlar.", true, false, "Adım"),
        new("ozellikler", "Özellik kartları", "Başlık + kısa metinli kart ızgarası.", true, false, "Kart"),
        new("rakamlar", "Rakam şeridi", "Yan yana kısa rakamlar: “27 / hazır tasarım” gibi.", true, false, "Rakam"),
        new("akis", "Görselli adımlar", "Her adımın üstünde küçük bir çizim olan 1-2-3-4 akışı.", true, false, "Adım"),
        new("ekranlar", "Sipariş yolculuğu (koyu)", "Misafir, mutfak, bar ve garson ekranlarının gerçek görüntüleri.", true, false, "Ekran"),
        new("tasarimlar", "Tasarım vitrini", "Ziyaretçi tasarım seçer, telefonlardaki menü değişir.", false, false, ""),
        new("vitrin", "Görselli özellikler", "Her özelliğin küçük bir çizimle anlatıldığı kartlar; görselsiz öğeler altta kısa liste olur.", true, false, "Özellik"),
        new("gorsel", "Görsel + metin", "Bir yanda fotoğraf, öbür yanda başlık, metin ve düğmeler.", false, true, ""),
        new("sss", "Sıkça sorulan sorular", "Açılır kapanır soru-cevap listesi.", true, false, "Soru"),
        new("metin", "Düz metin", "Başlık ve paragraflar.", false, false, ""),
        new("kampanya", "Kampanya / duyuru", "Dikkat çeken renkli bant: indirim rozeti, başlık, metin, düğmeler; istersen yanında fotoğraf.", false, true, ""),
        new("fiyatlar", "Fiyat paketleri", "Paket kartları: ad, fiyat, dönem ve madde madde özellikler; bir paketi öne çıkarabilirsin. Fiyata {aylik} ya da {yillik} yazarsan Ödemeler'deki fiyat otomatik gelir; {yillik-kazanc} satırı yıllık avantajı hesaplar.", true, false, "Paket"),
        new("cagri", "Çağrı bandı (koyu)", "Ortalanmış koyu bant: başlık, kısa metin, düğmeler.", false, false, ""),
        new("iletisim", "İletişim", "WhatsApp, telefon, e-posta ve adres kartları (bilgiler “İletişim bilgileri”nden gelir).", false, false, ""),
    ];

    /// <summary>Görselli kartlarda seçilebilen hazır çizim ve ekran görüntüleri (Pages/Shared/_SiteGorsel.cshtml).</summary>
    public static readonly IReadOnlyList<(string Kod, string Ad)> OgeGorselleri =
    [
        ("foto", "Basılı menüyü okutma"), ("liste", "Menü listesi"), ("tasarim", "Tasarım seçimi"), ("qr", "Masa kartı ve QR"),
        ("ekran-misafir", "Ekran: misafir sepeti"), ("ekran-mutfak", "Ekran: mutfak"), ("ekran-bar", "Ekran: bar"), ("ekran-garson", "Ekran: garson"),
        ("fiyat", "Fiyat değişikliği"), ("gizle", "Ürünü gizleme"), ("dil", "Diller"), ("alerjen", "Kalori ve alerjen"),
        ("oneri", "Yanında iyi gider"), ("saat", "Saatli menü"), ("istatistik", "İstatistik grafiği"), ("kampanya", "Kampanya kartı"),
    ];
    public static bool GorselliTur(string tur) => tur is "akis" or "ekranlar" or "vitrin";

    public const int AzamiSayfa = 20;
    /// <summary>Düğme adresi olarak yazılınca WhatsApp'a (numara yoksa İletişim bölümüne) gider.</summary>
    public const string WhatsappAdresi = "whatsapp";

    /// <summary>"0532 123 45 67" → "905321234567"; geçersizse null.</summary>
    public static string? UluslararasiNumara(string? numara)
    {
        var r = new string((numara ?? "").Where(char.IsDigit).ToArray());
        if (r.StartsWith("00")) r = r[2..];
        if (r.Length == 11 && r[0] == '0') r = "9" + r;
        else if (r.Length == 10 && r[0] == '5') r = "90" + r;
        return r.Length is >= 10 and <= 15 ? r : null;
    }

    public static string? WhatsappLinki(SiteIcerigi s) =>
        UluslararasiNumara(s.Whatsapp) is { } n
            ? $"https://wa.me/{n}" + (s.WhatsappMesaji.Length > 0 ? "?text=" + Uri.EscapeDataString(s.WhatsappMesaji) : "")
            : null;

    /// <summary>Sayfadaki gerçek adres: "whatsapp" belirtecini çözer.</summary>
    public static string Coz(SiteIcerigi s, string adres) =>
        adres == WhatsappAdresi ? WhatsappLinki(s) ?? "/#iletisim" : adres;

    public static readonly IReadOnlyList<(string Kod, string Ad)> Renkler =
    [
        ("turuncu", "Turuncu"), ("lacivert", "Lacivert"), ("yesil", "Yeşil"), ("bordo", "Bordo"), ("mor", "Mor"), ("siyah", "Siyah"),
    ];

    public static readonly IReadOnlyList<(string Kod, string Ad)> Stiller =
    [
        ("ana", "Dolgulu"), ("cizgi", "Çerçeveli"), ("amber", "Sarı"), ("acik", "Koyu zeminde çerçeveli"), ("metin", "Düz bağlantı"),
    ];

    /// <summary>Düz metin bölümü rehber yazıları için uzun olabilir; diğer bölümlerin açıklaması kısa kalır.</summary>
    public static int AciklamaSiniri(string tur) => tur == "metin" ? 2000 : 800;

    public const int AzamiBolum = 20, AzamiOge = 12, AzamiDugme = 3, AzamiBaglanti = 6;

    public static BolumTuru Tur(string kod) => Turler.FirstOrDefault(t => t.Kod == kod) ?? Turler.First(t => t.Kod == "metin");

    public static string YeniKimlik() => "b" + Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToLowerInvariant();

    /// <summary>Yönetimde "Bölüm ekle" ile gelen boş ama işe yarar bir bölüm.</summary>
    public static SiteBolum YeniBolum(string tur)
    {
        var t = Tur(tur);
        if (t.Kod is "kampanya" or "fiyatlar")
        {
            var hazir = t.Kod == "kampanya" ? KampanyaBolumu() : FiyatBolumu();
            (hazir.Gorunur, hazir.Capa) = (true, "");
            return hazir;
        }
        var b = new SiteBolum { Kimlik = YeniKimlik(), Tur = t.Kod, Baslik = "Yeni bölüm" };
        if (t.Ogeler) b.Ogeler = [new SiteOge { Baslik = t.OgeAdi + " başlığı", Metin = "Kısa açıklama" }];
        if (t.Kod is "hero" or "cagri" or "gorsel") b.Dugmeler = [new SiteBaglanti { Metin = "Bilgi al", Adres = "/", Stil = t.Kod == "cagri" ? "amber" : "ana" }];
        return b;
    }

    /// <summary>Paragraflara böler (boş satırlar ya da satır sonları).</summary>
    public static IEnumerable<string> Paragraflar(string metin) =>
        metin.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>Düğme/bağlantı adresi güvenli mi: site içi yol, çapa, http(s), e-posta, telefon.</summary>
    public static bool GuvenliAdres(string adres) =>
        (adres.StartsWith('/') && !adres.StartsWith("//") && !adres.StartsWith("/\\"))
        || adres.StartsWith('#')
        || adres == WhatsappAdresi
        || Regex.IsMatch(adres, @"^(https?://[^\s/]+|mailto:[^\s]+|tel:\+?[0-9 ()-]+$)", RegexOptions.IgnoreCase);

    /// <summary>Metinleri kırpar, sınırları ve adresleri denetler. Hata varsa açıklaması döner, içerik yine de düzeltilmiş kalır.</summary>
    public static string? Denetle(SiteIcerigi s)
    {
        var hatalar = new List<string>();
        string Kirp(string? m, int enCok, string alan)
        {
            m = (m ?? "").Replace("\r", "").Trim();
            if (m.Length > enCok) { hatalar.Add($"{alan} en fazla {enCok} karakter olabilir."); m = m[..enCok]; }
            return m;
        }
        List<SiteBaglanti> Baglantilar(List<SiteBaglanti>? liste, int azami, string yer)
        {
            var sonuc = new List<SiteBaglanti>();
            foreach (var b in liste ?? [])
            {
                b.Metin = Kirp(b.Metin, 40, $"{yer}: bağlantı yazısı");
                b.Adres = Kirp(b.Adres, 300, $"{yer}: adres");
                if (b.Metin.Length == 0 && b.Adres.Length == 0) continue; // boş satır silinmiş sayılır
                if (b.Metin.Length == 0) hatalar.Add($"{yer}: bağlantı yazısı boş olamaz.");
                if (!GuvenliAdres(b.Adres)) hatalar.Add($"{yer}: “{b.Adres}” geçerli bir adres değil (/sayfa, #bolum, https://…, mailto:, tel: olabilir).");
                if (Stiller.All(x => x.Kod != b.Stil)) b.Stil = "ana";
                sonuc.Add(b);
            }
            if (sonuc.Count > azami) { hatalar.Add($"{yer}: en fazla {azami} bağlantı olabilir."); sonuc = sonuc.Take(azami).ToList(); }
            return sonuc;
        }

        s.MarkaAd = Kirp(s.MarkaAd, 40, "Marka adı");
        if (s.MarkaAd.Length == 0) hatalar.Add("Marka adı boş olamaz.");
        s.MarkaAlt = Kirp(s.MarkaAlt, 30, "Marka alt yazısı");
        if (s.Logo is not null && !GorselDeposu.GecerliAd(s.Logo)) s.Logo = null;
        if (Renkler.All(r => r.Kod != s.Renk)) s.Renk = "turuncu";
        s.SeoBaslik = Kirp(s.SeoBaslik, 70, "Sayfa başlığı");
        s.SeoAciklama = Kirp(s.SeoAciklama, 160, "Arama motoru açıklaması");
        s.UstBaglantilar = Baglantilar(s.UstBaglantilar, AzamiBaglanti, "Üst menü");
        s.AltMetin = Kirp(s.AltMetin, 80, "Alt bilgi yazısı");
        s.AltBaglantilar = Baglantilar(s.AltBaglantilar, AzamiBaglanti, "Alt bilgi");

        s.Whatsapp = Kirp(s.Whatsapp, 25, "WhatsApp numarası");
        if (s.Whatsapp.Length > 0 && UluslararasiNumara(s.Whatsapp) is null) hatalar.Add("WhatsApp numarası geçerli değil (ör. 0532 123 45 67).");
        s.WhatsappMesaji = Kirp(s.WhatsappMesaji, 200, "WhatsApp hazır mesajı");
        s.Telefon = Kirp(s.Telefon, 25, "Telefon");
        if (s.Telefon.Length > 0 && UluslararasiNumara(s.Telefon) is null) hatalar.Add("Telefon numarası geçerli değil.");
        s.Eposta = Kirp(s.Eposta, 100, "E-posta");
        if (s.Eposta.Length > 0 && !Regex.IsMatch(s.Eposta, @"^[^@\s]+@[^@\s]+\.[^@\s]+$")) hatalar.Add("E-posta adresi geçerli değil.");
        s.Adres = Kirp(s.Adres, 200, "Adres");
        s.VeriSorumlusu = Kirp(s.VeriSorumlusu, 120, "Veri sorumlusu");
        if (s.VeriSorumlusu.Length == 0) s.VeriSorumlusu = SiteIcerigi.VarsayilanVeriSorumlusu; // KVKK metni sahipsiz kalmasın
        s.KvkkEposta = Kirp(s.KvkkEposta, 100, "KVKK e-postası");
        if (s.KvkkEposta.Length > 0 && !Regex.IsMatch(s.KvkkEposta, @"^[^@\s]+@[^@\s]+\.[^@\s]+$")) hatalar.Add("KVKK e-posta adresi geçerli değil.");
        s.KvkkAdres = Kirp(s.KvkkAdres, 250, "KVKK başvuru adresi");
        s.GoogleDogrulama = Kirp(s.GoogleDogrulama, 100, "Google doğrulama kodu");
        // Kullanıcı bütün etiketi yapıştırırsa yalnızca content değerini al
        if (Regex.Match(s.GoogleDogrulama, "content=\"([^\"]+)\"") is { Success: true } m) s.GoogleDogrulama = m.Groups[1].Value;
        if (s.GoogleDogrulama.Length > 0 && !Regex.IsMatch(s.GoogleDogrulama, "^[A-Za-z0-9_-]+$")) hatalar.Add("Google doğrulama kodu yalnızca harf, rakam, - ve _ içerebilir.");

        if (s.Sayfalar is { } sayfalar)
        {
            var adresler = new HashSet<string>();
            if (sayfalar.Count > AzamiSayfa) { hatalar.Add($"En fazla {AzamiSayfa} rehber sayfası olabilir."); s.Sayfalar = sayfalar = sayfalar.Take(AzamiSayfa).ToList(); }
            foreach (var sf in sayfalar)
            {
                sf.Adres = Kirp(sf.Adres, 60, "Sayfa adresi").ToLowerInvariant();
                if (!Regex.IsMatch(sf.Adres, "^[a-z0-9]+(-[a-z0-9]+)*$")) hatalar.Add($"Sayfa adresi “{sf.Adres}” yalnızca küçük harf, rakam ve tire içerebilir (ör. restoran-qr-menu).");
                else if (!adresler.Add(sf.Adres)) hatalar.Add($"“{sf.Adres}” adresi iki sayfada kullanılıyor.");
                sf.Ad = Kirp(sf.Ad, 40, $"“{sf.Adres}”: bağlantı adı");
                sf.SeoBaslik = Kirp(sf.SeoBaslik, 70, $"“{sf.Adres}”: sayfa başlığı");
                sf.SeoAciklama = Kirp(sf.SeoAciklama, 160, $"“{sf.Adres}”: açıklama");
                hatalar.AddRange(BolumleriDenetle(sf.Bolumler ??= [], Kirp, Baglantilar));
            }
        }
        hatalar.AddRange(BolumleriDenetle(s.Bolumler ??= [], Kirp, Baglantilar));
        return hatalar.Count == 0 ? null : string.Join(" ", hatalar.Distinct());
    }

    private static List<string> BolumleriDenetle(List<SiteBolum> bolumler, Func<string?, int, string, string> Kirp,
        Func<List<SiteBaglanti>?, int, string, List<SiteBaglanti>> Baglantilar)
    {
        var hatalar = new List<string>();
        if (bolumler.Count > AzamiBolum) { hatalar.Add($"En fazla {AzamiBolum} bölüm olabilir."); bolumler.RemoveRange(AzamiBolum, bolumler.Count - AzamiBolum); }
        var capalar = new HashSet<string>();
        var kimlikler = new HashSet<string>();
        for (var i = 0; i < bolumler.Count; i++)
        {
            var b = bolumler[i];
            var t = Tur(b.Tur);
            b.Tur = t.Kod;
            var yer = $"{i + 1}. bölüm";
            if (!Regex.IsMatch(b.Kimlik ?? "", "^b[0-9a-f]{8}$") || !kimlikler.Add(b.Kimlik!)) b.Kimlik = YeniKimlik();
            b.Capa = Kirp(b.Capa, 30, $"{yer}: bağlantı adı").ToLowerInvariant();
            if (b.Capa.Length > 0 && !Regex.IsMatch(b.Capa, "^[a-z0-9-]+$")) hatalar.Add($"{yer}: bağlantı adı yalnızca küçük harf, rakam ve tire içerebilir (ör. nasil-calisir).");
            else if (b.Capa.Length > 0 && !capalar.Add(b.Capa)) hatalar.Add($"{yer}: “#{b.Capa}” başka bir bölümde de kullanılıyor.");
            b.Rozet = Kirp(b.Rozet, 40, $"{yer}: rozet");
            b.Baslik = Kirp(b.Baslik, 120, $"{yer}: başlık");
            b.Aciklama = Kirp(b.Aciklama, AciklamaSiniri(t.Kod), $"{yer}: açıklama");
            if (!t.Gorsel || !GorselDeposu.GecerliAd(b.Gorsel)) b.Gorsel = null;
            if (t.Kod != "hero") b.Demo = false;
            if (b.Yon is not ("sag" or "sol")) b.Yon = "sag";
            b.Dugmeler = Baglantilar(b.Dugmeler, AzamiDugme, yer);
            var ogeler = new List<SiteOge>();
            foreach (var o in t.Ogeler ? b.Ogeler ?? [] : [])
            {
                o.Baslik = Kirp(o.Baslik, 100, $"{yer}: {t.OgeAdi.ToLowerInvariant()} başlığı");
                o.Metin = Kirp(o.Metin, 500, $"{yer}: {t.OgeAdi.ToLowerInvariant()} metni");
                if (t.Kod == "fiyatlar") { o.Fiyat = Kirp(o.Fiyat, 30, $"{yer}: paket fiyatı"); o.Donem = Kirp(o.Donem, 30, $"{yer}: paket dönemi"); }
                else (o.Fiyat, o.Donem, o.OneCikan) = ("", "", false);
                if (!GorselliTur(t.Kod) || OgeGorselleri.All(g => g.Kod != o.Simge)) o.Simge = "";
                if (o.Baslik.Length > 0 || o.Metin.Length > 0) ogeler.Add(o);
            }
            if (ogeler.Count > AzamiOge) { hatalar.Add($"{yer}: en fazla {AzamiOge} öğe olabilir."); ogeler = ogeler.Take(AzamiOge).ToList(); }
            b.Ogeler = ogeler;
        }
        // Canlandırma sayfada yalnızca bir kez çalışabilir
        foreach (var fazla in bolumler.Where(b => b.Demo).Skip(1)) fazla.Demo = false;
        return hatalar;
    }

    /// <summary>Kurulumda gelen içerik: sitenin elle yazılmış ilk hâli.</summary>
    public static SiteIcerigi Varsayilan()
    {
        var s = Surum5Varsayilani();
        Surum6(s);
        SiteRehber.Surum7(s);
        return s;
    }

    private static SiteIcerigi VarsayilanHam()
    {
        SiteBaglanti B(string m, string a, string s = "ana") => new() { Metin = m, Adres = a, Stil = s };
        SiteOge O(string b, string m) => new() { Baslik = b, Metin = m };
        const string iletisim = WhatsappAdresi;
        return new SiteIcerigi
        {
            MarkaAd = "QR Menü",
            MarkaAlt = "ÇevikPos",
            SeoBaslik = "QR Menü | Restoran ve Kafe için QR Kod Dijital Menü · ÇevikPos",
            SeoAciklama = "QR menü ile misafir masadaki QR kodu okutur, dijital menünüz telefonda açılır. Restoran, kafe ve oteller için; fiyatı anında güncelleyin, garson çağrısı alın.",
            UstBaglantilar = [B("Nasıl çalışır", "#nasil", "metin"), B("SSS", "#sss", "metin"), B("Giriş", "/giris", "metin"), B("Bilgi al", iletisim)],
            Bolumler =
            [
                new()
                {
                    Kimlik = "b00000001", Tur = "hero", Demo = true, Rozet = "Restoran · Kafe · Otel",
                    Baslik = "Menünüz masada, garsonunuz bir dokunuş uzakta.",
                    Aciklama = "Misafir masadaki QR kodu okutur, menünüz uygulama indirmeden telefonunda açılır. Fiyatı panelden değiştirin, anında yansısın. Garson ve hesap çağrısı masadan doğrudan garsonun ekranına düşer.",
                    Dugmeler = [B("Demo menüyü aç", "/ornek-kafe"), B("Paneli dene", "/demo", "cizgi")],
                },
                new()
                {
                    Kimlik = "b00000002", Tur = "adimlar", Capa = "nasil", Baslik = "Üç adımda çalışır",
                    Ogeler =
                    [
                        O("QR'ı masaya koyun", "Panelden her masaya ayrı QR üretilir; A4'e toplu yazdırıp masalara yerleştirirsiniz."),
                        O("Misafir okutur", "Uygulama yok, üyelik yok. Menü telefonda açılır; kategori ve arama ile aradığını hemen bulur."),
                        O("Çağrı garsona düşer", "Garson ve hesap çağrısı, hangi masadan geldiğiyle birlikte garsonun telefon ya da tabletine sesli düşer."),
                    ],
                },
                new()
                {
                    Kimlik = "b00000003", Tur = "ozellikler", Baslik = "Paneliniz sizin elinizde",
                    Aciklama = "Giriş gerekmez. Size özel bir kopya açılır; çıkınca her şey sıfırlanır.",
                    Dugmeler = [B("Demo paneli şimdi dene", "/demo")],
                    Ogeler =
                    [
                        O("Fiyatlar tek ekranda", "Bütün fiyatları tek sayfada düzenleyip bir kez kaydedin; menüye anında yansır."),
                        O("Tükendi mi? Gizleyin", "Ürünü silmeden menüden kaldırın, geri geldiğinde tek dokunuşla açın."),
                        O("Çalışma saatleri", "Kapalıyken menü açık kalır, çağrı düğmeleri kendiliğinden kapanır."),
                        O("Masalar ve QR", "Masa ekleyin, adlandırın; kaybolan QR'ı yenileyince eskisi geçersiz olur."),
                        O("Rozet ve notlar", "\"Yeni\", \"Acı\", \"250 gr\" gibi etiketlerle misafirin gözünü doğru ürüne çekin."),
                        O("Her cihazda garson ekranı", "Kurulum yok; garson ekranı bir bağlantıyla telefon ya da tablette açılır."),
                    ],
                },
                new()
                {
                    Kimlik = "b00000005", Tur = "sss", Capa = "sss", Baslik = "QR menü hakkında sık sorulanlar",
                    Ogeler =
                    [
                        O("QR menü nedir?", "QR menü, restoran ve kafelerde basılı menünün yerini alan dijital menüdür. Misafir masadaki QR kodu telefon kamerasıyla okutur, menü tarayıcıda açılır."),
                        O("Misafirin uygulama indirmesi gerekir mi?", "Hayır. QR kod okutulunca menü doğrudan tarayıcıda açılır; uygulama ya da üyelik gerekmez."),
                        O("Fiyatları nasıl güncellerim?", "Panelden fiyatı değiştirip kaydettiğiniz an menüde görünür. Yeniden baskı yaptırmanız gerekmez."),
                        O("Menü İngilizce de gösterilebilir mi?", "Evet. Ürün adları ve açıklamaları İngilizce girilebilir; misafir menüde dili kendisi seçer."),
                        O("Garson ve hesap çağrısı nasıl çalışır?", "Misafir menüdeki düğmeye dokunur, çağrı masa numarasıyla birlikte garson ekranına düşer."),
                        O("Kafe, otel ve pastaneler için de uygun mu?", "Evet. Kategori, ürün, görsel ve çalışma saatleri her işletme türüne göre düzenlenebilir."),
                    ],
                },
                new()
                {
                    Kimlik = "b00000006", Tur = "iletisim", Capa = "iletisim", Rozet = "İletişim",
                    Baslik = "Bize ulaşın",
                    Aciklama = "QR menünüzü birlikte kuralım. WhatsApp'tan yazın, en kısa sürede dönelim.",
                },
                new()
                {
                    Kimlik = "b00000004", Tur = "cagri", Baslik = "İşletmenize kuralım",
                    Aciklama = "Menünüzü biz girelim, QR'larınız aynı gün hazır olsun.",
                    Dugmeler = [B("Bilgi al", iletisim, "amber"), B("Paneli dene", "/demo", "acik")],
                },
            ],
            // cevikpos.com'da yayımlanan işletme hattı; yönetimden değiştirilebilir
            Whatsapp = "0538 556 47 69",
            Telefon = "0538 556 47 69",
            AltMetin = "© ÇevikPos",
            AltBaglantilar = [B("İletişim", "/#iletisim", "metin"), B("İşletme girişi", "/giris", "metin")],
            Sayfalar = VarsayilanSayfalar(),
            SayfaSurumu = GuncelSayfaSurumu,
        };
    }

    /// <summary>Aramalarda bulunmak için anahtar kelimeli rehber sayfaları.</summary>
    public static List<SiteSayfasi> VarsayilanSayfalar()
    {
        SiteBaglanti B(string m, string a, string s = "ana") => new() { Metin = m, Adres = a, Stil = s };
        SiteOge O(string b, string m) => new() { Baslik = b, Metin = m };
        var no = 0x10;
        SiteBolum Bolum(string tur, string baslik, string aciklama = "", SiteOge[]? ogeler = null, SiteBaglanti[]? dugmeler = null, string rozet = "") =>
            new() { Kimlik = $"b{no++:x8}", Tur = tur, Rozet = rozet, Baslik = baslik, Aciklama = aciklama, Ogeler = [.. ogeler ?? []], Dugmeler = [.. dugmeler ?? []] };
        SiteBolum Cagri() => Bolum("cagri", "QR menünüz bugün hazır olsun", "Demo menüyü inceleyin ya da bize yazın, menünüzü birlikte girelim.",
            dugmeler: [B("Bilgi al", WhatsappAdresi, "amber"), B("Demo menüyü aç", "/ornek-kafe", "acik")]);

        return
        [
            new()
            {
                Adres = "qr-menu-nedir", Ad = "QR menü nedir?",
                SeoBaslik = "QR Menü Nedir? Nasıl Çalışır, Avantajları Neler?",
                SeoAciklama = "QR menü nedir, nasıl çalışır? Restoran ve kafeler için QR kod menünün avantajları, kurulumu ve sık sorulan sorular.",
                Bolumler =
                [
                    Bolum("hero", "QR menü nedir?", "QR menü, basılı menünün yerini alan dijital menüdür. Masadaki QR kod telefon kamerasıyla okutulur ve menü uygulama indirmeden tarayıcıda açılır.",
                        dugmeler: [B("Örnek QR menüyü aç", "/ornek-kafe"), B("Bilgi al", WhatsappAdresi, "cizgi")], rozet: "Rehber"),
                    Bolum("adimlar", "QR menü nasıl çalışır?", ogeler:
                    [
                        O("Menü panele girilir", "Kategoriler, ürünler, fiyatlar ve görseller yönetim panelinden eklenir."),
                        O("Masalara QR kod konur", "Her masaya ayrı QR kod yazdırılır; kod o masanın menüsünü açar."),
                        O("Misafir okutur, sipariş verir", "Misafir menüye bakar, gerekirse garsonu ya da hesabı masadan çağırır."),
                    ]),
                    Bolum("ozellikler", "QR menünün avantajları", ogeler:
                    [
                        O("Baskı masrafı yok", "Fiyat değişince menüyü yeniden bastırmazsınız; panelden güncellersiniz."),
                        O("Her zaman güncel", "Tükenen ürünü gizleyin, yeni ürünü dakikalar içinde ekleyin."),
                        O("Hijyenik ve temassız", "Elden ele dolaşan menü kartları yerine misafirin kendi telefonu."),
                        O("Çok dilli", "Yabancı misafirler menüyü İngilizce görebilir."),
                    ]),
                    Bolum("sss", "Sık sorulan sorular", ogeler:
                    [
                        O("QR menü için internet gerekir mi?", "Misafirin telefonunda mobil veri ya da Wi-Fi olması yeterlidir."),
                        O("QR kod bozulursa ne olur?", "Panelden yeni QR üretip yazdırabilirsiniz; eski kod geçersiz olur."),
                    ]),
                    Cagri(),
                ],
            },
            new()
            {
                Adres = "restoran-qr-menu", Ad = "Restoran QR menü",
                SeoBaslik = "Restoran QR Menü | Restoranlar için Dijital Menü",
                SeoAciklama = "Restoranınız için QR kod menü: masadan garson ve hesap çağrısı, anında fiyat güncelleme, görselli ve çok dilli dijital menü.",
                Bolumler =
                [
                    Bolum("hero", "Restoranlar için QR menü", "Masadaki QR kodla menünüz misafirin telefonunda. Garson ve hesap çağrısı masadan doğrudan garson ekranına düşer.",
                        dugmeler: [B("Demo menüyü aç", "/ornek-kafe"), B("Paneli dene", "/demo", "cizgi")], rozet: "Restoran"),
                    Bolum("ozellikler", "Restoranınıza ne kazandırır?", ogeler:
                    [
                        O("Masadan garson çağrısı", "Misafir el kaldırıp beklemez; çağrı masa numarasıyla gelir."),
                        O("Hesap isteme", "Hesap talebi garsona anında iletilir, masa devri hızlanır."),
                        O("Görselli menü", "Yemek fotoğraflarıyla misafir ne sipariş edeceğine daha kolay karar verir."),
                        O("Anında fiyat güncelleme", "Fiyat değişikliği tek ekrandan bütün masalara yansır."),
                    ]),
                    Cagri(),
                ],
            },
            new()
            {
                Adres = "kafe-qr-menu", Ad = "Kafe QR menü",
                SeoBaslik = "Kafe QR Menü | Kafeler için QR Kod Menü",
                SeoAciklama = "Kafeniz için QR kod menü: kahve ve tatlı menünüzü telefonda açın, fiyatları anında güncelleyin, çalışma saatlerini gösterin.",
                Bolumler =
                [
                    Bolum("hero", "Kafeler için QR menü", "Kahve, tatlı ve atıştırmalık menünüz masadaki QR kodla açılır. Kampanya ve yeni ürünleri dakikalar içinde ekleyin.",
                        dugmeler: [B("Örnek kafe menüsü", "/ornek-kafe"), B("Bilgi al", WhatsappAdresi, "cizgi")], rozet: "Kafe"),
                    Bolum("ozellikler", "Kafeniz için neden QR menü?", ogeler:
                    [
                        O("Sezon menüsü kolay", "Yaz ve kış içeceklerini tek dokunuşla açıp kapatın."),
                        O("Rozetler", "\"Yeni\", \"Vegan\", \"Şekersiz\" gibi etiketlerle ürünleri öne çıkarın."),
                        O("Çalışma saatleri", "Kapalıyken menü açık kalır, çağrılar kendiliğinden kapanır."),
                    ]),
                    Cagri(),
                ],
            },
            // ---- Sürüm 2 ----
            new()
            {
                Adres = "dijital-menu", Ad = "Dijital menü",
                SeoBaslik = "Dijital Menü | Restoran ve Kafeler için Online Menü",
                SeoAciklama = "Dijital menü ile menünüz telefonda açılır: QR kodla erişim, anında fiyat güncelleme, fotoğraflı ve çok dilli online menü.",
                Bolumler =
                [
                    Bolum("hero", "Dijital menü: menünüz her zaman güncel", "Dijital menü, basılı menü kartının yerine misafirin telefonunda açılan online menüdür. Masadaki QR kodla açılır, uygulama gerektirmez.",
                        dugmeler: [B("Örnek dijital menü", "/ornek-kafe"), B("Bilgi al", WhatsappAdresi, "cizgi")], rozet: "Rehber"),
                    Bolum("ozellikler", "Basılı menü yerine dijital menü", ogeler:
                    [
                        O("Fiyat değişince baskı yok", "Zam ya da kampanyada menüyü yeniden bastırmazsınız; panelden değiştirirsiniz."),
                        O("Fotoğraflı ürünler", "Yemek ve içecek fotoğrafları misafirin karar vermesini kolaylaştırır."),
                        O("Türkçe ve İngilizce", "Yabancı misafirler menüyü kendi dilinde okur."),
                        O("Tükenen ürünü gizleme", "Biten ürünü silmeden menüden kaldırın, gelince geri açın."),
                    ]),
                    Bolum("sss", "Dijital menü hakkında sorular", ogeler:
                    [
                        O("Dijital menü ile QR menü aynı şey mi?", "Evet. QR menü, dijital menünün masadaki QR kodla açılan hâlidir."),
                        O("Dijital menüyü kim günceller?", "İşletme kendi panelinden günceller; değişiklik kaydedildiği an menüde görünür."),
                    ]),
                    Cagri(),
                ],
            },
            new()
            {
                Adres = "qr-kod-menu-olusturma", Ad = "QR kod menü oluşturma",
                SeoBaslik = "QR Kod Menü Oluşturma | Adım Adım QR Menü Hazırlama",
                SeoAciklama = "QR kod menü nasıl oluşturulur? Menüyü girin, masa QR kodlarını yazdırın, misafir okutsun. Restoran ve kafeler için adım adım rehber.",
                Bolumler =
                [
                    Bolum("hero", "QR kod menü nasıl oluşturulur?", "Menünüzü panele girin, her masa için QR kod üretin ve yazdırın. Misafir okuttuğunda menünüz telefonunda açılır.",
                        dugmeler: [B("Paneli ücretsiz dene", "/demo"), B("Bilgi al", WhatsappAdresi, "cizgi")], rozet: "Rehber"),
                    Bolum("adimlar", "4 adımda QR menü", ogeler:
                    [
                        O("Kategorileri ekleyin", "Başlangıçlar, ana yemekler, tatlılar, içecekler gibi bölümleri oluşturun."),
                        O("Ürün ve fiyatları girin", "Ad, açıklama, fiyat ve isterseniz fotoğraf ekleyin."),
                        O("Masa QR kodlarını yazdırın", "Panel her masaya ayrı QR üretir; A4'e toplu yazdırırsınız."),
                        O("Masalara yerleştirin", "Misafir kodu okutur; garson ve hesap çağrısı da masadan gelir."),
                    ]),
                    Bolum("sss", "Sık sorulanlar", ogeler:
                    [
                        O("Menüyü kendim girebilir miyim?", "Evet, panel bunun için tasarlandı. İsterseniz menünüzü biz de girebiliriz."),
                        O("QR kodu değiştirmem gerekirse?", "Panelden masanın QR kodunu yenileyebilirsiniz; eskisi geçersiz olur."),
                    ]),
                    Cagri(),
                ],
            },
            new()
            {
                Adres = "otel-qr-menu", Ad = "Otel QR menü",
                SeoBaslik = "Otel QR Menü | Oteller için Dijital Oda ve Restoran Menüsü",
                SeoAciklama = "Oteller için QR menü: restoran, bar, havuz başı ve oda servisi menüleri telefonda. Türkçe ve İngilizce, anında güncellenir.",
                Bolumler =
                [
                    Bolum("hero", "Oteller için QR menü", "Restoran, bar, havuz başı ve oda servisi menüleriniz QR kodla misafirin telefonunda. Yabancı misafirler menüyü İngilizce görür.",
                        dugmeler: [B("Örnek menüyü aç", "/ornek-kafe"), B("Bilgi al", WhatsappAdresi, "cizgi")], rozet: "Otel"),
                    Bolum("ozellikler", "Otelinize ne kazandırır?", ogeler:
                    [
                        O("Her nokta için ayrı QR", "Masa, şezlong ya da oda için ayrı QR üretip konumu bilin."),
                        O("Çok dilli menü", "Türkçe ve İngilizce menü; misafir dili kendisi seçer."),
                        O("Garson çağrısı", "Havuz başındaki misafir garsonu telefonundan çağırır."),
                        O("Saatli menü", "Kapalı saatlerde menü açık kalır, çağrılar kendiliğinden kapanır."),
                    ]),
                    Cagri(),
                ],
            },
        ];
    }

    public const int GuncelSayfaSurumu = 7;
    private static readonly string[] Surum2Sayfalari = ["dijital-menu", "qr-kod-menu-olusturma", "otel-qr-menu"];

    /// <summary>Eski kayıtları yeni alanlara taşır (rehber sayfaları, kendi iletişim bölümü).</summary>
    public static void Yukselt(SiteIcerigi s)
    {
        if (s.Sayfalar is null) IlkYukseltme(s);
        else if (s.SayfaSurumu < 2)
            foreach (var yeni in VarsayilanSayfalar().Where(x => Surum2Sayfalari.Contains(x.Adres)))
                if (s.Sayfalar.Count < AzamiSayfa && s.Sayfalar.All(x => x.Adres != yeni.Adres)) s.Sayfalar.Add(yeni);
        if (s.SayfaSurumu < 3) YeniBolumleriEkle(s);
        if (s.SayfaSurumu < 4) Surum4(s);
        if (s.SayfaSurumu < 5) Surum5(s);
        if (s.SayfaSurumu < 6) Surum6(s);
        if (s.SayfaSurumu < 7) SiteRehber.Surum7(s);
        s.SayfaSurumu = GuncelSayfaSurumu;
    }

    /// <summary>Kampanya ve fiyat bölümleri: yoksa kapalı (sitede gizli) olarak çağrı bandının önüne eklenir; yönetici açar.</summary>
    public static void YeniBolumleriEkle(SiteIcerigi s)
    {
        foreach (var yeni in new[] { KampanyaBolumu(), FiyatBolumu() })
        {
            if (s.Bolumler.Any(b => b.Tur == yeni.Tur) || s.Bolumler.Count >= AzamiBolum) continue;
            if (s.Bolumler.Any(b => b.Capa == yeni.Capa)) yeni.Capa = "";
            var cagri = s.Bolumler.FindLastIndex(b => b.Tur is "cagri" or "iletisim");
            s.Bolumler.Insert(cagri < 0 ? s.Bolumler.Count : cagri, yeni);
        }
    }

    /// <summary>Hero'nun ilk sürümdeki açıklaması: yönetici değiştirmediyse yenisiyle değişir.</summary>
    private const string EskiHeroAciklamasi = "Misafir masadaki QR kodu okutur, menünüz uygulama indirmeden telefonunda açılır. Fiyatı panelden değiştirin, anında yansısın. Garson ve hesap çağrısı masadan doğrudan garsonun ekranına düşer.";

    /// <summary>
    /// Sürüm 4 (bir kez): yeni özellikler bölümü, gerçek fiyatlı paket bölümü, yeni SSS maddeleri, "Fiyatlar" menü bağlantısı,
    /// iki yeni rehber sayfası. Yöneticinin yazdığı metinlere dokunulmaz: yalnızca hiç değiştirilmemiş varsayılanlar güncellenir.
    /// </summary>
    public static void Surum4(SiteIcerigi s)
    {
        SiteOge O(string b, string m) => new() { Baslik = b, Metin = m };

        // Hero: değiştirilmediyse yeni açıklama
        if (s.Bolumler.FirstOrDefault(b => b.Tur == "hero") is { } hero && hero.Aciklama == EskiHeroAciklamasi)
            hero.Aciklama = "Misafir masadaki QR kodu okutur, menünüz uygulama indirmeden telefonunda açılır. İsterse sepetine ekleyip siparişini masadan verir; sipariş, garson ve hesap çağrısı mutfak ekranına sesli düşer. Fiyatı panelden değiştirin, anında yansısın.";

        // Yeni özellikler: ilk özellik kartlarının hemen ardına
        if (s.Bolumler.Count < AzamiBolum && s.Bolumler.All(b => b.Capa != "ozellikler"))
        {
            var yeni = new SiteBolum
            {
                Kimlik = YeniKimlik(), Tur = "ozellikler", Capa = "ozellikler", Rozet = "Yeni",
                Baslik = "Rakiplerde olan her şey, fazlasıyla",
                Aciklama = "Menünüzü dakikalar içinde kurun, misafiriniz siparişini masadan versin. Hepsi tek panelde, kurulum gerektirmeden.",
                Ogeler =
                [
                    O("🛒 Masadan sipariş", "Misafir ürünü sepete ekler, porsiyonunu seçer, notunu yazar. Sipariş mutfak ekranına sesli düşer; “Hazırlanıyor → Hazır” durumunu telefonundan izler."),
                    O("📷 Fotoğraftan menü aktarma", "Basılı menünüzün fotoğrafını ya da PDF'ini yükleyin; yapay zekâ kategorileri, ürünleri ve fiyatları okuyup sizin için doldursun."),
                    O("📋 Hazır sektör menüleri", "Kafe, kahvaltı, restoran, kebap, burger, pastane, bar ve meyhane için hazır menülerle tek dokunuşla başlayın."),
                    O("🌍 10 dilde menü", "Türkçe ve İngilizcenin yanında Arapça, Rusça, Almanca, Fransızca, İspanyolca, İtalyanca, Farsça ve Çince. Çeviri kendiliğinden yapılır."),
                    O("🥗 Kalori ve 14 alerjen", "Her ürüne kalori ve yasal 14 alerjeni ekleyin; misafir ne yediğini bilsin."),
                    O("🤝 “Yanında iyi gider”", "Ürüne öneri bağlayın; burgerin yanında patates, kahvenin yanında tatlı. Sepet tutarı kendiliğinden büyür."),
                    O("🕒 Saatli menü", "Kahvaltı menüsü sabah, akşam menüsü akşam öne çıksın; saati dışındaki kategori soluk görünür."),
                    O("🎨 27 tasarım, videolu kapak", "Lokantadan lüks restorana 27 hazır tasarım. Menünüz videolu bir karşılama ekranıyla açılsın, Wi-Fi şifresi tek dokunuşla kopyalansın."),
                ],
            };
            var ilk = s.Bolumler.FindIndex(b => b.Tur == "ozellikler");
            var yer = ilk >= 0 ? ilk + 1 : Math.Min(2, s.Bolumler.Count);
            s.Bolumler.Insert(yer, yeni);
        }

        // Fiyat bölümü: hâlâ "₺000" yer tutucusuyla duruyorsa gerçek paketlerle doldur ve aç
        if (s.Bolumler.FirstOrDefault(b => b.Tur == "fiyatlar") is { } fiyat && fiyat.Ogeler.All(o => o.Fiyat is "₺000" or ""))
        {
            fiyat.Gorunur = true;
            fiyat.Baslik = "Basit fiyat, sürpriz yok";
            fiyat.Aciklama = "Tüm özellikler her pakette. Kurulum ve menü girişi ücretsiz; istediğiniz zaman bırakın.";
            fiyat.Ogeler =
            [
                new() { Baslik = "Aylık", Fiyat = PaketFiyati.AylikIsareti, Donem = "/ ay", Metin = "Sınırsız ürün, kategori ve masa\nMasadan sipariş ve mutfak ekranı\nGarson ve hesap çağrısı\n10 dilde menü, otomatik çeviri\nFotoğraftan menü aktarma, 27 tasarım" },
                new() { Baslik = "Yıllık", Fiyat = PaketFiyati.YillikIsareti, Donem = "/ yıl", OneCikan = true, Metin = "Aylık paketteki her şey\n" + PaketFiyati.KazancIsareti + "\n12 ay fiyat sabit, zam yok\nÖncelikli WhatsApp desteği" },
            ];
            fiyat.Dugmeler = [new() { Metin = "Paneli ücretsiz dene", Adres = "/demo", Stil = "ana" }, new() { Metin = "Bilgi al", Adres = WhatsappAdresi, Stil = "cizgi" }];
        }

        // SSS: yeni sorular (aynısı yoksa)
        if (s.Bolumler.FirstOrDefault(b => b.Tur == "sss" && b.Capa == "sss") is { } sss)
            foreach (var o in new[]
            {
                O("Misafir siparişini masadan verebilir mi?", "Evet. Panelden “Masadan sipariş”i açarsanız misafir ürünleri sepete ekleyip siparişini gönderir. Sipariş masa numarasıyla mutfak/garson ekranına sesli düşer; ödeme masada alınır."),
                O("Menümü tek tek girmem mi gerekiyor?", "Hayır. Basılı menünüzün fotoğrafını ya da PDF'ini yükleyin, yapay zekâ okuyup doldursun; ya da sektörünüze uygun hazır menüyle başlayıp fiyatları düzeltin."),
                O("Kalori ve alerjen bilgisi gösterebilir miyim?", "Evet. Her ürüne kalori ve yasal 14 alerjeni ekleyebilirsiniz; misafir ürün ayrıntısında görür."),
                O("Aboneliği nasıl yenilerim?", "Panelinizdeki “Paketim” sayfasından aylık ya da yıllık paketi seçip havale/EFT ile ödeyin, “Ödemeyi yaptım” deyin. Onaylanınca süreniz kendiliğinden uzar."),
            })
                if (sss.Ogeler.Count < AzamiOge && sss.Ogeler.All(x => x.Baslik != o.Baslik)) sss.Ogeler.Add(o);

        // Üst menüye "Fiyatlar"
        if (s.Bolumler.Any(b => b.Capa == "fiyatlar" && b.Gorunur) && s.UstBaglantilar.All(b => b.Adres != "#fiyatlar") && s.UstBaglantilar.Count < AzamiBaglanti)
        {
            var giris = s.UstBaglantilar.FindIndex(b => b.Adres == "/giris");
            s.UstBaglantilar.Insert(giris < 0 ? Math.Max(0, s.UstBaglantilar.Count - 1) : giris, new SiteBaglanti { Metin = "Fiyatlar", Adres = "#fiyatlar", Stil = "metin" });
        }

        // Yeni rehber sayfaları
        if (s.Sayfalar is { } sayfalar)
            foreach (var yeni in Surum4Sayfalari())
                if (sayfalar.Count < AzamiSayfa && sayfalar.All(x => x.Adres != yeni.Adres)) sayfalar.Add(yeni);
    }

    private const string EskiDilKarti = "Türkçe ve İngilizcenin yanında Arapça, Rusça, Almanca, Fransızca, İspanyolca, İtalyanca, Farsça ve Çince. Çeviri kendiliğinden yapılır.";

    /// <summary>
    /// Sürüm 5 (bir kez): 20 dil, yeni özellik kartları (görsel havuzu, ayrı menü QR'ları, marka rengi, Google ile giriş),
    /// maliyet hesaplayıcısı bağlantısı ve üç yeni rehber yazısı. Değiştirilmiş metinlere dokunulmaz.
    /// </summary>
    public static void Surum5(SiteIcerigi s)
    {
        SiteOge O(string b, string m) => new() { Baslik = b, Metin = m };
        if (s.Bolumler.FirstOrDefault(b => b.Capa == "ozellikler") is { } oz)
        {
            if (oz.Ogeler.FirstOrDefault(o => o.Baslik == "🌍 10 dilde menü" && o.Metin == EskiDilKarti) is { } dil)
                (dil.Baslik, dil.Metin) = ("🌍 20 dilde menü", "Arapça, Rusça, Almanca, Ukraynaca, Japonca, Korece ve 14 dil daha. Misafir kendi dilini seçer, çeviri kendiliğinden yapılır.");
            foreach (var o in new[]
            {
                O("🖼️ Hazır görsel havuzu", "Fotoğrafı olmayan ürüne tek dokunuşla lisanslı yemek fotoğrafı; ürün adına uyanlar başta gelir."),
                O("🔗 Ayrı menü QR'ları", "Paket servis, bar ya da kahvaltı için yalnız seçtiğiniz kategorileri gösteren ayrı QR'lar."),
                O("🎨 Kendi renginiz ve yazınız", "Markanızın rengini seçin, 13 başlık yazı tipinden birini kullanın; okunurluk kendiliğinden korunur."),
                O("🔐 Google ile giriş", "Panele şifre yazmadan Google hesabınızla girin; ekibiniz için de pratik."),
            })
                if (oz.Ogeler.Count < AzamiOge && oz.Ogeler.All(x => x.Baslik != o.Baslik)) oz.Ogeler.Add(o);
        }
        if (s.Bolumler.FirstOrDefault(b => b.Tur == "fiyatlar") is { } fiyat)
            foreach (var o in fiyat.Ogeler) o.Metin = o.Metin.Replace("10 dilde menü, otomatik çeviri", "20 dilde menü, otomatik çeviri");
        if (s.Sayfalar is { } sayfalar)
        {
            foreach (var o in sayfalar.SelectMany(x => x.Bolumler).SelectMany(b => b.Ogeler).Where(o => o.Metin == "Menü 10 dilde; yabancı misafir kendi dilinde okur."))
                o.Metin = "Menü 20 dilde; yabancı misafir kendi dilinde okur.";
            foreach (var yeni in Surum5Sayfalari())
                if (sayfalar.Count < AzamiSayfa && sayfalar.All(x => x.Adres != yeni.Adres)) sayfalar.Add(yeni);
        }
        if (s.AltBaglantilar.All(b => b.Adres != "/hesapla") && s.AltBaglantilar.Count < AzamiBaglanti)
            s.AltBaglantilar.Add(new SiteBaglanti { Metin = "Maliyet hesapla", Adres = "/hesapla", Stil = "metin" });
    }

    /// <summary>Sürüm 5'teki hazır içerik: Sürüm 6 "yönetici değiştirmiş mi?" sorusunu bununla karşılaştırarak yanıtlar.</summary>
    private static SiteIcerigi Surum5Varsayilani()
    {
        var s = VarsayilanHam();
        YeniBolumleriEkle(s);
        Surum4(s);
        Surum5(s);
        return s;
    }

    /// <summary>
    /// Sürüm 6 (bir kez): görselli ana sayfa. Yalnız yazıdan oluşan üç hazır bölüm hiç değiştirilmediyse gizlenir (silinmez,
    /// yönetimden geri açılır); yöneticinin düzenlediği bölüm olduğu gibi görünür kalır. "33 tasarım" yanlışı düzeltilir (27).
    /// </summary>
    public static void Surum6(SiteIcerigi s)
    {
        SiteBaglanti B(string m, string a, string st = "ana") => new() { Metin = m, Adres = a, Stil = st };
        SiteOge O(string b, string m, string simge = "") => new() { Baslik = b, Metin = m, Simge = simge };
        static string Duzelt(string m) => m.Replace("33 tasarım", "27 tasarım").Replace("33 hazır tasarım", "27 hazır tasarım");
        foreach (var b in s.Bolumler.Concat((s.Sayfalar ?? []).SelectMany(x => x.Bolumler)))
        {
            (b.Baslik, b.Aciklama) = (Duzelt(b.Baslik), Duzelt(b.Aciklama));
            foreach (var o in b.Ogeler) (o.Baslik, o.Metin) = (Duzelt(o.Baslik), Duzelt(o.Metin));
        }

        var hazir = Surum5Varsayilani();
        if (s.Bolumler.FirstOrDefault(b => b.Tur == "hero") is { } hero)
        {
            var eski = hazir.Bolumler.First(b => b.Tur == "hero");
            if (hero.Baslik == eski.Baslik) hero.Baslik = "QR menünüz masada, sipariş anında mutfakta.";
            if (hero.Aciklama == eski.Aciklama)
                hero.Aciklama = "Misafir QR'ı okutur, menünüz uygulama indirmeden açılır. Siparişini masadan verir: yemek mutfağa, içecek bara, çağrı garsona düşer. Fiyatı değiştirdiğiniz an her masada güncellenir.";
            if (hero.Dugmeler.Select(d => (d.Metin, d.Adres, d.Stil)).SequenceEqual(eski.Dugmeler.Select(d => (d.Metin, d.Adres, d.Stil))))
                hero.Dugmeler = [B("Paneli ücretsiz dene", "/demo"), B("Örnek menüyü gör", "/ornek-kafe", "cizgi")];
        }

        foreach (var eski in hazir.Bolumler.Where(b => b.Tur is "adimlar" or "ozellikler"))
            if (s.Bolumler.FirstOrDefault(b => b.Tur == eski.Tur && AyniMetin(b, eski)) is { } b)
                (b.Gorunur, b.Capa) = (false, "");

        var yeniler = new List<SiteBolum>
        {
            new()
            {
                Tur = "rakamlar",
                Ogeler = [O("27", "hazır tasarım"), O("20", "dilde menü"), O("4", "ekran: misafir, mutfak, bar, garson"), O("₺0", "kurulum ve menü girişi")],
            },
            new()
            {
                Tur = "akis", Capa = "nasil", Rozet = "Nasıl çalışır", Baslik = "Menünüz elinizde\u00a0mi? Gerisi dört adım",
                Aciklama = "Ürünleri tek tek yazmakla uğraşmayın. Dilerseniz bütün kurulumu biz yapalım, ücretsiz.",
                Ogeler =
                [
                    O("Elinizdeki menüyü yükleyin", "Telefonla çekilmiş bir fotoğraf ya da matbaadan kalan PDF yeter.", "foto"),
                    O("Ürünler kendiliğinden dizilsin", "Yapay zekâ adları ve fiyatları yerine koyar, son sözü siz söylersiniz.", "liste"),
                    O("Mekânınızın havasını verin", "Meyhane, pastane, burgerci… Size yakışan tasarımı seçin, logonuzu ekleyin.", "tasarim"),
                    O("Masalara dağıtın, siparişi alın", "Her masanın kendi QR'ı vardır; sipariş hangi masadan geldi, hep bilirsiniz.", "qr"),
                ],
            },
            new()
            {
                Tur = "ekranlar", Capa = "siparis", Rozet = "Masadan sipariş", Baslik = "Bir sipariş, doğru ekranda, aynı anda",
                Aciklama = "Garson not almaz, mutfak kâğıt beklemez. Ek cihaz da gerekmez: elinizdeki telefon, tablet ya da bilgisayar yeter.",
                Dugmeler = [B("Örnek menüyü gör", "/ornek-kafe", "amber"), B("Bilgi al", WhatsappAdresi, "acik")],
                Ogeler =
                [
                    O("Misafir siparişini gönderir", "Porsiyonunu seçer, notunu yazar, durumunu telefonundan izler.", "ekran-misafir"),
                    O("Mutfak hemen görür", "Masa numarası, ürünler ve not tek kartta, sesli uyarıyla.", "ekran-mutfak"),
                    O("Bar yalnız kendi işini görür", "Kahve ve içecekler bara ayrılır, yemekler karışmaz.", "ekran-bar"),
                    O("Garson hazır olanı götürür", "Hazır siparişler, garson ve hesap çağrıları cebindeki ekranda.", "ekran-garson"),
                ],
            },
            new()
            {
                Tur = "tasarimlar", Capa = "tasarimlar", Rozet = "Tasarımlar", Baslik = "Menünüz mekânınıza benzesin",
                Aciklama = "27 hazır tasarımdan onu burada. Birine dokunun, telefonlardaki menü değişsin. Renk, yazı tipi ve videolu kapak da sizin seçiminiz.",
            },
            new()
            {
                Tur = "vitrin", Capa = "ozellikler", Rozet = "Özellikler", Baslik = "Günlük işinizi kolaylaştıran ayrıntılar",
                Aciklama = "Hepsi her pakette var, telefonunuzdan yönetirsiniz.",
                Dugmeler = [B("Paneli ücretsiz dene", "/demo")],
                Ogeler =
                [
                    O("Zam mı geldi? Bir dakikada güncelleyin", "Yeni fiyatı yazıp kaydedin, bütün masalarda değişsin. QR aynı kalır, yeniden baskı yok.", "fiyat"),
                    O("Biten ürünü tek dokunuşla gizleyin", "Garson “kalmadı” demek zorunda kalmaz. Gelince yeniden açın.", "gizle"),
                    O("Turist garsona sormadan anlar", "Aynı menü, misafirin seçtiği dilde. 20 dil, çevirisi kendiliğinden.", "dil"),
                    O("Kalori ve 14 alerjen", "Misafir ne yediğini bilir, siz tek tek anlatmazsınız.", "alerjen"),
                    O("Kahvenin yanına tatlı önerin", "“Yanında iyi gider” önerisiyle sepet büyür.", "oneri"),
                    O("Kahvaltı sabah, akşam menüsü akşam", "Kategorilere saat verin, zamanı gelen öne çıksın.", "saat"),
                    O("En çok neye bakıyorlar?", "Yoğun günü ve ilgi gören ürünü panelde görün, menünüzü ona göre düzenleyin.", "istatistik"),
                    O("Kampanyanız menünün en üstünde", "İndirimi ve günün önerisini fotoğrafla öne çıkarın.", "kampanya"),
                    O("Fotoğrafınız yoksa hazır görsel havuzu", ""),
                    O("Paket servis ve bar için ayrı QR'lar", ""),
                    O("Kendi marka renginiz ve yazı tipiniz", ""),
                    O("Wi-Fi şifresi menüde, tek dokunuşla", ""),
                ],
            },
        };
        var yer = s.Bolumler.FindIndex(b => b.Tur == "hero") + 1;
        foreach (var y in yeniler)
        {
            if (s.Bolumler.Count >= AzamiBolum || s.Bolumler.Any(b => b.Tur == y.Tur)) continue;
            y.Kimlik = YeniKimlik();
            if (s.Bolumler.Any(b => b.Capa == y.Capa)) y.Capa = "";
            s.Bolumler.Insert(yer++, y);
        }

        // Fiyatlar soruların önüne: önce ne olduğu, sonra kaça olduğu, en son sorular
        var sss = s.Bolumler.FindIndex(b => b.Tur == "sss");
        var fiyat = s.Bolumler.FindIndex(b => b.Tur == "fiyatlar");
        if (sss >= 0 && fiyat > sss)
        {
            var f = s.Bolumler[fiyat];
            s.Bolumler.RemoveAt(fiyat);
            s.Bolumler.Insert(sss, f);
        }
        if (s.Bolumler.Any(b => b.Capa == "tasarimlar") && s.UstBaglantilar.All(b => b.Adres != "#tasarimlar") && s.UstBaglantilar.Count < AzamiBaglanti)
            s.UstBaglantilar.Insert(Math.Min(1, s.UstBaglantilar.Count), B("Tasarımlar", "#tasarimlar", "metin"));
        // Üst menü de sayfadaki sırayı izlesin: Fiyatlar, SSS
        var ustSss = s.UstBaglantilar.FindIndex(b => b.Adres == "#sss");
        if (ustSss >= 0 && ustSss + 1 < s.UstBaglantilar.Count && s.UstBaglantilar[ustSss + 1].Adres == "#fiyatlar")
            s.UstBaglantilar.Reverse(ustSss, 2);
    }

    private static bool AyniMetin(SiteBolum a, SiteBolum b) =>
        a.Baslik == b.Baslik && a.Aciklama == b.Aciklama && a.Gorsel is null
        && a.Ogeler.Select(o => (o.Baslik, o.Metin)).SequenceEqual(b.Ogeler.Select(o => (o.Baslik, o.Metin)));

    private static List<SiteSayfasi> Surum5Sayfalari()
    {
        SiteBaglanti B(string m, string a, string st = "ana") => new() { Metin = m, Adres = a, Stil = st };
        SiteOge O(string b, string m) => new() { Baslik = b, Metin = m };
        SiteBolum Bolum(string tur, string baslik, string aciklama = "", SiteOge[]? ogeler = null, SiteBaglanti[]? dugmeler = null, string rozet = "") =>
            new() { Kimlik = YeniKimlik(), Tur = tur, Rozet = rozet, Baslik = baslik, Aciklama = aciklama, Ogeler = [.. ogeler ?? []], Dugmeler = [.. dugmeler ?? []] };
        SiteBolum Cagri() => Bolum("cagri", "QR menünüz bugün hazır olsun", "Demo menüyü inceleyin ya da bize yazın, menünüzü birlikte girelim.",
            dugmeler: [B("Bilgi al", WhatsappAdresi, "amber"), B("Demo menüyü aç", "/ornek-kafe", "acik")]);
        return
        [
            new()
            {
                Adres = "kagit-menu-maliyeti", Ad = "Kâğıt menü maliyeti",
                SeoBaslik = "Kâğıt Menü Maliyeti 2027 | Baskı mı, QR Menü mü?",
                SeoAciklama = "Kâğıt menü baskısı yılda ne kadar tutar? Masa sayısına göre maliyet, zam dönemlerinde yeniden basım ve QR menü ile tasarruf.",
                Bolumler =
                [
                    Bolum("hero", "Kâğıt menü yılda ne kadar tutar?", "15 masalı bir kafe, masa başına iki menüyle her basımda 30 menü bastırır. Yılda dört kez fiyat değişirse yalnız baskıya ₺30.000 civarı gider.",
                        dugmeler: [B("Kendi maliyetini hesapla", "/hesapla"), B("Bilgi al", WhatsappAdresi, "cizgi")], rozet: "Maliyet"),
                    Bolum("ozellikler", "Kâğıt menünün gizli maliyetleri", ogeler:
                    [
                        O("Her zamda yeniden baskı", "Fiyat değiştikçe menüyü baştan bastırmak ya da üstüne etiket yapıştırmak gerekir."),
                        O("Yıpranma ve hijyen", "Lamine menüler çizilir, lekelenir; birkaç ayda bir yenilenir."),
                        O("Tükenen ürün", "Biten ürün menüde kalır, misafir sipariş edip hayal kırıklığı yaşar."),
                        O("Tek dil", "Turist misafir için ayrı menü bastırmak ayrı maliyettir."),
                    ]),
                    Bolum("metin", "QR menüyle ne değişir?", "Fiyatı panelden değiştirirsiniz, anında bütün masalara yansır. Biten ürünü tek dokunuşla gizlersiniz. Menü 20 dilde açılır, fotoğraflı ürünler daha çok satar. Yıllık paket, çoğu işletmede tek bir baskı turundan ucuzdur."),
                    Cagri(),
                ],
            },
            new()
            {
                Adres = "cok-dilli-menu", Ad = "Çok dilli menü",
                SeoBaslik = "Çok Dilli QR Menü | 20 Dilde Otomatik Çeviri",
                SeoAciklama = "Turist misafirler için 20 dilde QR menü: Arapça, Rusça, Almanca, Ukraynaca, Japonca ve daha fazlası. Çeviri otomatik, düzeltmesi kolay.",
                Bolumler =
                [
                    Bolum("hero", "Turist misafire kendi dilinde menü", "Misafir QR'ı okutur, kendi dilini seçer. Ürün adları ve açıklamaları kendiliğinden çevrilir; beğenmediğiniz çeviriyi düzeltirsiniz.",
                        dugmeler: [B("Demo menüde dene", "/ornek-kafe"), B("Bilgi al", WhatsappAdresi, "cizgi")], rozet: "20 dil"),
                    Bolum("ozellikler", "Neden önemli?", ogeler:
                    [
                        O("Daha az soru, daha hızlı sipariş", "Garson her masada ürünü tek tek anlatmak zorunda kalmaz."),
                        O("Alerjen bilgisi kendi dilinde", "14 alerjen ve porsiyon adları da misafirin dilinde görünür."),
                        O("Sağdan sola diller", "Arapça ve Farsça menü doğru yönde açılır."),
                        O("Siz seçersiniz", "Yalnız ihtiyacınız olan dilleri açın; menüde o dillerin düğmesi çıkar."),
                    ]),
                    Cagri(),
                ],
            },
            new()
            {
                Adres = "menu-fiyat-guncelleme", Ad = "Menü fiyat güncelleme",
                SeoBaslik = "Menü Fiyatı Nasıl Güncellenir? | Zam Döneminde QR Menü",
                SeoAciklama = "Zam döneminde menü fiyatlarını yeniden baskı yapmadan saniyeler içinde güncelleyin. Toplu fiyat değişikliği ve anında yansıyan QR menü.",
                Bolumler =
                [
                    Bolum("hero", "Zam geldi: menüyü yeniden bastırmayın", "Fiyatı panelden değiştirin, masadaki QR'lar aynı kalır ve yeni fiyat anında görünür.",
                        dugmeler: [B("Paneli ücretsiz dene", "/demo"), B("Bilgi al", WhatsappAdresi, "cizgi")], rozet: "Fiyat"),
                    Bolum("adimlar", "Üç adımda", ogeler:
                    [
                        O("Panele girin", "Telefondan ya da bilgisayardan; uygulama indirmeniz gerekmez."),
                        O("Fiyatı yazın", "Ürünün fiyatını değiştirip kaydedin; porsiyonlu ürünlerde her boyun fiyatı ayrı."),
                        O("Bitti", "Misafir menüyü yeniden açtığında yeni fiyatı görür. Masadan siparişte de yeni fiyat kullanılır."),
                    ]),
                    Cagri(),
                ],
            },
        ];
    }

    private static List<SiteSayfasi> Surum4Sayfalari()
    {
        SiteBaglanti B(string m, string a, string st = "ana") => new() { Metin = m, Adres = a, Stil = st };
        SiteOge O(string b, string m) => new() { Baslik = b, Metin = m };
        SiteBolum Bolum(string tur, string baslik, string aciklama = "", SiteOge[]? ogeler = null, SiteBaglanti[]? dugmeler = null, string rozet = "") =>
            new() { Kimlik = YeniKimlik(), Tur = tur, Rozet = rozet, Baslik = baslik, Aciklama = aciklama, Ogeler = [.. ogeler ?? []], Dugmeler = [.. dugmeler ?? []] };
        SiteBolum Cagri() => Bolum("cagri", "QR menünüz bugün hazır olsun", "Demo menüyü inceleyin ya da bize yazın, menünüzü birlikte girelim.",
            dugmeler: [B("Bilgi al", WhatsappAdresi, "amber"), B("Demo menüyü aç", "/ornek-kafe", "acik")]);
        return
        [
            new()
            {
                Adres = "qr-menu-siparis", Ad = "QR menü ile sipariş",
                SeoBaslik = "QR Menü ile Masadan Sipariş | Mutfak Ekranı ve Garson Çağrısı",
                SeoAciklama = "QR menü ile masadan sipariş: misafir sepete ekler, sipariş mutfak ekranına sesli düşer. Restoran ve kafeler için uygulamasız sipariş sistemi.",
                Bolumler =
                [
                    Bolum("hero", "Masadan sipariş: QR okut, sepete ekle, gönder", "Misafir garsonu beklemeden siparişini telefonundan verir. Sipariş masa numarasıyla mutfak ekranına sesli düşer, durumunu misafir telefonundan izler.",
                        dugmeler: [B("Demo menüde dene", "/ornek-kafe"), B("Bilgi al", WhatsappAdresi, "cizgi")], rozet: "Sipariş"),
                    Bolum("adimlar", "Nasıl çalışır?", ogeler:
                    [
                        O("Misafir sepete ekler", "Ürüne dokunur, porsiyonu ve adedi seçer, isterse not yazar (ör. az acılı)."),
                        O("Sipariş mutfağa düşer", "Tablet ya da telefondaki mutfak ekranı sesli uyarır; masa, ürünler ve not tek kartta görünür."),
                        O("Durum misafire gider", "“Hazırlanıyor → Hazır → Teslim edildi” diye ilerletirsiniz; misafir telefonundan izler."),
                    ]),
                    Bolum("ozellikler", "Neden masadan sipariş?", ogeler:
                    [
                        O("Daha hızlı servis", "Garson sipariş almaya değil servise koşar; yoğun saatlerde masa daha hızlı döner."),
                        O("Yanlış sipariş yok", "Ürün, porsiyon ve not misafirin kendi elinden gelir."),
                        O("Fiyatlar her zaman doğru", "Sipariş her zaman menüdeki güncel fiyatla alınır."),
                        O("Ek donanım yok", "Mevcut telefon ya da tabletiniz mutfak ekranı olur."),
                    ]),
                    Cagri(),
                ],
            },
            new()
            {
                Adres = "bar-meyhane-qr-menu", Ad = "Bar ve meyhane QR menü",
                SeoBaslik = "Bar ve Meyhane QR Menü | Meze, Kokteyl ve İçki Menüsü",
                SeoAciklama = "Bar ve meyhaneler için QR menü: meze ve kokteyl menünüz telefonda, saatli menü, çok dilli ve masadan sipariş.",
                Bolumler =
                [
                    Bolum("hero", "Bar ve meyhaneler için QR menü", "Meze, ara sıcak, kokteyl ve içki menünüz QR kodla telefonda. Akşam menüsünü saatine göre öne çıkarın, siparişi masadan alın.",
                        dugmeler: [B("Örnek menüyü aç", "/ornek-kafe"), B("Bilgi al", WhatsappAdresi, "cizgi")], rozet: "Bar · Meyhane"),
                    Bolum("ozellikler", "Gece için tasarlandı", ogeler:
                    [
                        O("Koyu ve şık tasarımlar", "Meyhane, bar ve lüks şablonlarıyla menünüz mekânınıza yakışsın."),
                        O("Saatli kategoriler", "Happy hour ya da akşam menüsü saati gelince öne çıksın."),
                        O("Hazır meyhane menüsü", "Meze ve rakı menüsüyle hazır başlayın, fiyatları düzeltin."),
                        O("Turist dostu", "Menü 10 dilde; yabancı misafir kendi dilinde okur."),
                    ]),
                    Cagri(),
                ],
            },
        ];
    }

    public static SiteBolum KampanyaBolumu() => new()
    {
        Kimlik = YeniKimlik(), Tur = "kampanya", Gorunur = false, Capa = "kampanya", Rozet = "İlk ay ücretsiz",
        Baslik = "Şimdi başlayın, ilk ay bizden",
        Aciklama = "Menünüzü birlikte girelim, QR kodlarınızı hazırlayalım. Bu ay kayıt olan işletmelere ilk ay ücretsiz.",
        Dugmeler = [new() { Metin = "Hemen yazın", Adres = WhatsappAdresi, Stil = "ana" }, new() { Metin = "Demo menüyü gör", Adres = "/demo", Stil = "acik" }],
    };

    public static SiteBolum FiyatBolumu() => new()
    {
        Kimlik = YeniKimlik(), Tur = "fiyatlar", Gorunur = false, Capa = "fiyatlar", Rozet = "Fiyatlar",
        Baslik = "Size uygun paketi seçin", Aciklama = "Fiyatlara KDV dahildir. Kurulum ve menü girişi ücretsiz.",
        Ogeler =
        [
            new() { Baslik = "Aylık", Fiyat = "₺000", Donem = "/ ay", Metin = "Sınırsız ürün ve kategori\nMasa QR kodları\nGarson ve hesap çağrısı" },
            new() { Baslik = "Yıllık", Fiyat = "₺000", Donem = "/ yıl", OneCikan = true, Metin = "Aylık paketteki her şey\nİngilizce menü ve otomatik çeviri\n2 ay bedava" },
        ],
        Dugmeler = [new() { Metin = "Bilgi al", Adres = WhatsappAdresi, Stil = "ana" }],
    };

    private static void IlkYukseltme(SiteIcerigi s)
    {
        s.Sayfalar = VarsayilanSayfalar();
        var v = Varsayilan();
        if (s.Whatsapp.Length == 0 && s.Telefon.Length == 0) (s.Whatsapp, s.Telefon) = (v.Whatsapp, v.Telefon);
        foreach (var b in s.UstBaglantilar.Concat(s.AltBaglantilar).Concat(s.Bolumler.SelectMany(x => x.Dugmeler)))
            if (b.Adres.StartsWith("https://cevikpos.com/#iletisim")) b.Adres = WhatsappAdresi;
        s.AltBaglantilar.RemoveAll(b => b.Adres.TrimEnd('/') == "https://cevikpos.com");
        if (s.AltBaglantilar.All(b => b.Adres != "/#iletisim")) s.AltBaglantilar.Insert(0, new SiteBaglanti { Metin = "İletişim", Adres = "/#iletisim", Stil = "metin" });
        if (s.Bolumler.All(b => b.Tur != "iletisim") && s.Bolumler.Count < AzamiBolum)
        {
            var yeni = new SiteBolum { Kimlik = YeniKimlik(), Tur = "iletisim", Capa = s.Bolumler.Any(b => b.Capa == "iletisim") ? "" : "iletisim", Rozet = "İletişim", Baslik = "Bize ulaşın", Aciklama = "WhatsApp'tan yazın, en kısa sürede dönelim." };
            var cagri = s.Bolumler.FindLastIndex(b => b.Tur == "cagri");
            s.Bolumler.Insert(cagri < 0 ? s.Bolumler.Count : cagri, yeni);
        }
    }
}

/// <summary>Site içeriğini okur/yazar. Okuma bellekten gelir; her kayıtta yenilenir.</summary>
public sealed class SiteDeposu(Veritabani db)
{
    private const string Ad = "tanitim";
    private static readonly JsonSerializerOptions Json = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private volatile SiteIcerigi? _onbellek;
    private readonly Lock _kilit = new();

    /// <summary>Sayfayı çizmek için (değiştirmeyin).</summary>
    public SiteIcerigi Oku() => _onbellek ??= Yukle();

    /// <summary>Düzenleme için bağımsız bir kopya.</summary>
    public SiteIcerigi Kopya() => JsonSerializer.Deserialize<SiteIcerigi>(JsonSerializer.Serialize(Oku(), Json), Json)!;

    public string? Kaydet(SiteIcerigi icerik)
    {
        if (Site.Denetle(icerik) is { } hata) return hata;
        var json = JsonSerializer.Serialize(icerik, Json);
        lock (_kilit)
        {
            using var b = db.Ac();
            Veritabani.Calistir(b, "INSERT INTO SiteIcerik (Ad, Json) VALUES ($a, $j) ON CONFLICT(Ad) DO UPDATE SET Json = excluded.Json", ("$a", Ad), ("$j", json));
            _onbellek = JsonSerializer.Deserialize<SiteIcerigi>(json, Json);
        }
        return null;
    }

    public void Sifirla()
    {
        lock (_kilit)
        {
            using var b = db.Ac();
            Veritabani.Calistir(b, "DELETE FROM SiteIcerik WHERE Ad = $a", ("$a", Ad));
            _onbellek = null;
        }
    }

    private SiteIcerigi Yukle()
    {
        using var b = db.Ac();
        if (Veritabani.Calistir(b, "SELECT Json FROM SiteIcerik WHERE Ad = $a", ("$a", Ad)) is string json)
        {
            try
            {
                if (JsonSerializer.Deserialize<SiteIcerigi>(json, Json) is { } s) { Site.Yukselt(s); Site.Denetle(s); return s; }
            }
            catch (JsonException) { /* bozuk kayıt: varsayılana düş */ }
        }
        return Site.Varsayilan();
    }

    /// <summary>Görsel temizliği için: site içeriğinde kullanılan dosya adları.</summary>
    public static IEnumerable<string> Gorseller(Veritabani db)
    {
        using var b = db.Ac();
        if (Veritabani.Calistir(b, "SELECT Json FROM SiteIcerik") is not string json) return [];
        return Regex.Matches(json, "[a-z0-9]{24}\\.(?:jpg|png|webp)").Select(m => m.Value).ToList();
    }
}

/// <summary>
/// Ana sayfadaki paket kartlarının fiyatı Yönetim → Ödemeler'deki fiyattan gelir; orada değişince sitede de değişir.
/// Kartta {aylik} / {yillik} yazılırsa o fiyat, {yillik-kazanc} satırı yıllık ödemenin avantajı olur.
/// Eski kurulumların hazır yazıları (₺500 / ₺4.990 / "Yaklaşık 2 ay bedava") da otomatik sayılır; elle yazılmış başka fiyat olduğu gibi kalır.
/// </summary>
public static class PaketFiyati
{
    public const string AylikIsareti = "{aylik}", YillikIsareti = "{yillik}", KazancIsareti = "{yillik-kazanc}";
    private const string EskiAylik = "₺500", EskiYillik = "₺4.990", YerTutucu = "₺000";
    private static readonly string[] EskiKazanc = ["Yaklaşık 2 ay bedava", "2 ay bedava"];

    public static string Tutar(SiteOge o, OdemeBilgisi b)
    {
        var f = o.Fiyat.Trim();
        if (f == AylikIsareti || (f is EskiAylik or YerTutucu && o.Donem.Contains("ay") && !o.Donem.Contains("yıl"))) return Saat.Fiyat(b.Aylik);
        if (f == YillikIsareti || (f is EskiYillik or YerTutucu && o.Donem.Contains("yıl"))) return Saat.Fiyat(b.Yillik);
        return f.Replace(AylikIsareti, Saat.Fiyat(b.Aylik)).Replace(YillikIsareti, Saat.Fiyat(b.Yillik));
    }

    /// <summary>Kart maddeleri; kazanç satırı gerçek fiyatlardan hesaplanır (kazanç yoksa satır gösterilmez).</summary>
    public static IEnumerable<string> Maddeler(SiteOge o, OdemeBilgisi b)
    {
        var otomatik = o.Fiyat.Trim() is YillikIsareti or EskiYillik || (o.Fiyat.Trim() == YerTutucu && o.Donem.Contains("yıl"));
        foreach (var m in Site.Paragraflar(o.Metin))
        {
            if (m.Trim() == KazancIsareti || (otomatik && EskiKazanc.Contains(m.Trim())))
            {
                if (Kazanc(b) is { } k) yield return k;
                continue;
            }
            yield return m.Replace(AylikIsareti, Saat.Fiyat(b.Aylik)).Replace(YillikIsareti, Saat.Fiyat(b.Yillik));
        }
    }

    public static string? Kazanc(OdemeBilgisi b)
    {
        if (b.Aylik <= 0 || b.Yillik <= 0) return null;
        var fark = b.Aylik * 12 - b.Yillik;
        if (fark <= 0) return null;
        var ay = (int)Math.Round((double)fark / b.Aylik);
        return ay >= 1 ? $"Yaklaşık {ay} ay bedava ({Saat.Fiyat(fark)} kazanç)" : $"Aylığa göre {Saat.Fiyat(fark)} kazanç";
    }
}

