using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Yonetim;

/// <summary>
/// Otomatik İngilizce çeviri servisleri: Azure (ücretsiz katman), MyMemory (anahtarsız) ve isteğe bağlı Claude (ücretli yedek).
/// Anahtarlar bir daha gösterilmez; yalnızca değiştirilir ya da silinir.
/// </summary>
public class YapayZekaModel(YapayZekaAyari claude, CeviriAyari ayar, CeviriSayaci sayac, CeviriZinciri zincir) : PageModel
{
    public const long AzureAylikSinir = 2_000_000;

    public CeviriAyari.Degerler Degerler => ayar.Oku();
    public bool ClaudeVar => claude.AnahtarVar;
    public long AzureBuAy => sayac.BuAy(AzureCevirmen.Ad);
    public long MyMemoryBugun => sayac.Bugunku(MyMemoryCevirmen.Ad);
    public long MyMemoryGunlukSinir => Degerler.MyMemoryEposta.Length > 0 ? 50_000 : 5_000;
    public string? Durum(string servis) => zincir.Durum(servis);

    public string? Hata { get; private set; }
    public string? Mesaj => TempData["Mesaj"] as string;
    public string? DenemeSonucu { get; private set; }

    public void OnGet() { }

    private IActionResult Sonuc(string? hata, string mesaj)
    {
        if (hata is not null) { Hata = hata; return Page(); }
        TempData["Mesaj"] = mesaj;
        return RedirectToPage();
    }

    public IActionResult OnPostAzure(string? anahtar, string? bolge)
    {
        zincir.Sifirla(AzureCevirmen.Ad);
        return Sonuc(ayar.AzureKaydet(anahtar, bolge), "Azure anahtarı şifrelenip kaydedildi. Yukarıdaki \"Çeviriyi dene\" ile bağlantıyı doğrulayın.");
    }

    public IActionResult OnPostAzureSil()
    {
        ayar.AzureSil();
        return Sonuc(null, "Azure anahtarı silindi; çeviriler MyMemory ile sürer.");
    }

    public IActionResult OnPostMyMemory(bool acik, string? eposta)
    {
        zincir.Sifirla(MyMemoryCevirmen.Ad);
        return Sonuc(ayar.MyMemoryKaydet(acik, eposta), acik ? "MyMemory ayarı kaydedildi." : "MyMemory kapatıldı.");
    }

    public IActionResult OnPostClaude(string? anahtar)
    {
        zincir.Sifirla("claude");
        return Sonuc(claude.Kaydet(anahtar), "Claude anahtarı şifrelenip kaydedildi. Ücretsiz servisler çeviremezse yedek olarak kullanılır.");
    }

    public IActionResult OnPostClaudeSil()
    {
        claude.Sil();
        return Sonuc(null, "Claude anahtarı silindi; çeviri tamamen ücretsiz servislerle yapılır.");
    }

    /// <summary>Örnek bir menü satırını sırayla servislerden geçirir; hangi servisin çevirdiğini gösterir.</summary>
    public async Task<IActionResult> OnPostDeneAsync(CancellationToken iptal)
    {
        try
        {
            var c = await zincir.Cevir([new CeviriOgesi("deneme", "Tavuklu pilav, yanında ayran ile", 100)], iptal);
            DenemeSonucu = c.TryGetValue("deneme", out var m)
                ? $"✓ {Servis(zincir.SonServis)} çevirdi: “Tavuklu pilav, yanında ayran ile” → “{m}”"
                : "Hiçbir servis çeviremedi.";
            if (Degerler.AzureAnahtar.Length > 0 && zincir.SonServis != AzureCevirmen.Ad && Durum(AzureCevirmen.Ad) is { } az)
                Hata = "Azure çalışmadı: " + az;
        }
        catch (CeviriHatasi ex) { Hata = ex.Message; }
        return Page();
    }

    public static string Servis(string? ad) => ad switch
    {
        AzureCevirmen.Ad => "Azure",
        MyMemoryCevirmen.Ad => "MyMemory",
        "claude" => "Claude",
        _ => "Servis",
    };
}
