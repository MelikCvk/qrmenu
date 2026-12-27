using Microsoft.AspNetCore.Mvc;
using QrMenu.Services;

namespace QrMenu.Pages;

/// <summary>Kâğıt menü maliyet hesaplayıcısı (/hesapla): Google'dan gelen işletme sahibine somut tasarruf gösterir.</summary>
public class HesaplaModel(MenuDeposu menu, SiteDeposu site, OdemeDeposu odemeler) : SiteSayfaModel(menu, site)
{
    public IActionResult OnGet()
    {
        Oku();
        var yillik = odemeler.Bilgi().Yillik;
        SiteBaglanti B(string m, string a, string st = "ana") => new() { Metin = m, Adres = a, Stil = st };
        List<SiteBolum> bolumler =
        [
            new() { Tur = "hero", Rozet = "Hesaplayıcı", Baslik = "Kâğıt menü size yılda kaça mal oluyor?",
                Aciklama = "Masa sayınızı ve baskı maliyetinizi girin; kâğıt menünün yıllık maliyetini QR menüyle karşılaştıralım. Her zamda yeniden basmak yerine fiyatı panelden değiştirin." },
            new() { Tur = "hesaplayici", Baslik = "Hesaplayın", Rozet = (yillik > 0 ? yillik / 100 : 4990).ToString(System.Globalization.CultureInfo.InvariantCulture),
                Aciklama = "Değerleri değiştirdikçe sonuç güncellenir.",
                Dugmeler = [B("Paneli ücretsiz dene", "/demo"), B("Örnek menüyü aç", "/ornek-kafe", "cizgi")] },
            new() { Tur = "cagri", Baslik = "QR menünüz bugün hazır olsun", Aciklama = "Menünüzü fotoğrafından aktaralım, QR kodlarınızı hazırlayalım.",
                Dugmeler = [B("Bilgi al", Site.WhatsappAdresi, "amber"), B("Fiyatları gör", "/#fiyatlar", "acik")] },
        ];
        Hazirla(bolumler, "Kâğıt Menü Maliyet Hesaplayıcı | QR Menü ile Yıllık Tasarruf",
            "Kâğıt menü baskısının yıllık maliyetini hesaplayın, QR menü ile ne kadar tasarruf edeceğinizi görün.", "/hesapla");
        return Page();
    }
}
