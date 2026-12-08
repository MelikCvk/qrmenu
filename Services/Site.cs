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
}

public sealed record BolumTuru(string Kod, string Ad, string Aciklama, bool Ogeler, bool Gorsel, string OgeAdi);

public static class Site
{
    public static readonly IReadOnlyList<BolumTuru> Turler =
    [
        new("hero", "Karşılama (büyük başlık)", "Sayfanın en üstü: rozet, büyük başlık, açıklama, düğmeler; istersen canlı demo telefonu.", false, false, ""),
        new("adimlar", "Numaralı adımlar", "1-2-3 diye ilerleyen kartlar.", true, false, "Adım"),
        new("ozellikler", "Özellik kartları", "Başlık + kısa metinli kart ızgarası.", true, false, "Kart"),
        new("gorsel", "Görsel + metin", "Bir yanda fotoğraf, öbür yanda başlık, metin ve düğmeler.", false, true, ""),
        new("sss", "Sıkça sorulan sorular", "Açılır kapanır soru-cevap listesi.", true, false, "Soru"),
        new("metin", "Düz metin", "Başlık ve paragraflar.", false, false, ""),
        new("cagri", "Çağrı bandı (koyu)", "Ortalanmış koyu bant: başlık, kısa metin, düğmeler.", false, false, ""),
    ];

    public static readonly IReadOnlyList<(string Kod, string Ad)> Renkler =
    [
        ("turuncu", "Turuncu"), ("lacivert", "Lacivert"), ("yesil", "Yeşil"), ("bordo", "Bordo"), ("mor", "Mor"), ("siyah", "Siyah"),
    ];

    public static readonly IReadOnlyList<(string Kod, string Ad)> Stiller =
    [
        ("ana", "Dolgulu"), ("cizgi", "Çerçeveli"), ("amber", "Sarı"), ("acik", "Koyu zeminde çerçeveli"), ("metin", "Düz bağlantı"),
    ];

    public const int AzamiBolum = 20, AzamiOge = 12, AzamiDugme = 3, AzamiBaglanti = 6;

    public static BolumTuru Tur(string kod) => Turler.FirstOrDefault(t => t.Kod == kod) ?? Turler.First(t => t.Kod == "metin");

    public static string YeniKimlik() => "b" + Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToLowerInvariant();

    /// <summary>Yönetimde "Bölüm ekle" ile gelen boş ama işe yarar bir bölüm.</summary>
    public static SiteBolum YeniBolum(string tur)
    {
        var t = Tur(tur);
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

        s.Bolumler ??= [];
        if (s.Bolumler.Count > AzamiBolum) { hatalar.Add($"En fazla {AzamiBolum} bölüm olabilir."); s.Bolumler = s.Bolumler.Take(AzamiBolum).ToList(); }
        var capalar = new HashSet<string>();
        var kimlikler = new HashSet<string>();
        for (var i = 0; i < s.Bolumler.Count; i++)
        {
            var b = s.Bolumler[i];
            var t = Tur(b.Tur);
            b.Tur = t.Kod;
            var yer = $"{i + 1}. bölüm";
            if (!Regex.IsMatch(b.Kimlik ?? "", "^b[0-9a-f]{8}$") || !kimlikler.Add(b.Kimlik!)) b.Kimlik = YeniKimlik();
            b.Capa = Kirp(b.Capa, 30, $"{yer}: bağlantı adı").ToLowerInvariant();
            if (b.Capa.Length > 0 && !Regex.IsMatch(b.Capa, "^[a-z0-9-]+$")) hatalar.Add($"{yer}: bağlantı adı yalnızca küçük harf, rakam ve tire içerebilir (ör. nasil-calisir).");
            else if (b.Capa.Length > 0 && !capalar.Add(b.Capa)) hatalar.Add($"{yer}: “#{b.Capa}” başka bir bölümde de kullanılıyor.");
            b.Rozet = Kirp(b.Rozet, 40, $"{yer}: rozet");
            b.Baslik = Kirp(b.Baslik, 120, $"{yer}: başlık");
            b.Aciklama = Kirp(b.Aciklama, 800, $"{yer}: açıklama");
            if (!t.Gorsel || !GorselDeposu.GecerliAd(b.Gorsel)) b.Gorsel = null;
            if (t.Kod != "hero") b.Demo = false;
            if (b.Yon is not ("sag" or "sol")) b.Yon = "sag";
            b.Dugmeler = Baglantilar(b.Dugmeler, AzamiDugme, yer);
            var ogeler = new List<SiteOge>();
            foreach (var o in t.Ogeler ? b.Ogeler ?? [] : [])
            {
                o.Baslik = Kirp(o.Baslik, 100, $"{yer}: {t.OgeAdi.ToLowerInvariant()} başlığı");
                o.Metin = Kirp(o.Metin, 500, $"{yer}: {t.OgeAdi.ToLowerInvariant()} metni");
                if (o.Baslik.Length > 0 || o.Metin.Length > 0) ogeler.Add(o);
            }
            if (ogeler.Count > AzamiOge) { hatalar.Add($"{yer}: en fazla {AzamiOge} öğe olabilir."); ogeler = ogeler.Take(AzamiOge).ToList(); }
            b.Ogeler = ogeler;
        }
        // Canlandırma sayfada yalnızca bir kez çalışabilir
        foreach (var fazla in s.Bolumler.Where(b => b.Demo).Skip(1)) fazla.Demo = false;
        return hatalar.Count == 0 ? null : string.Join(" ", hatalar.Distinct());
    }

    /// <summary>Kurulumda gelen içerik: sitenin elle yazılmış ilk hâli.</summary>
    public static SiteIcerigi Varsayilan()
    {
        SiteBaglanti B(string m, string a, string s = "ana") => new() { Metin = m, Adres = a, Stil = s };
        SiteOge O(string b, string m) => new() { Baslik = b, Metin = m };
        const string iletisim = "https://cevikpos.com/#iletisim";
        return new SiteIcerigi
        {
            MarkaAd = "QR Menü",
            MarkaAlt = "ÇevikPos",
            SeoBaslik = "QR Menü · ÇevikPos",
            SeoAciklama = "Restoran, kafe ve oteller için temassız dijital menü. Misafir QR kodu okutur, menü telefonunda açılır; garson ve hesap çağrısı masadan yapılır.",
            UstBaglantilar = [B("Nasıl çalışır", "#nasil", "metin"), B("Giriş", "/giris", "metin"), B("Bilgi al", iletisim)],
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
                    Kimlik = "b00000004", Tur = "cagri", Baslik = "İşletmenize kuralım",
                    Aciklama = "Menünüzü biz girelim, QR'larınız aynı gün hazır olsun.",
                    Dugmeler = [B("Bilgi al", iletisim, "amber"), B("Paneli dene", "/demo", "acik")],
                },
            ],
            AltMetin = "© ÇevikPos",
            AltBaglantilar = [B("cevikpos.com", "https://cevikpos.com", "metin"), B("İşletme girişi", "/giris", "metin")],
        };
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
                if (JsonSerializer.Deserialize<SiteIcerigi>(json, Json) is { } s) { Site.Denetle(s); return s; }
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
