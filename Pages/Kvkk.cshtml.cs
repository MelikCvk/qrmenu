using QrMenu.Services;

namespace QrMenu.Pages;

public class KvkkModel(MenuDeposu menu, SiteDeposu site) : SiteSayfaModel(menu, site)
{
    public void OnGet()
    {
        var s = Oku();
        Hazirla(YasalMetin.Kvkk(s), "KVKK Aydınlatma Metni | " + (s.MarkaAd.Length > 0 ? s.MarkaAd : "QR Menü"), "6698 sayılı KVKK kapsamında kişisel verilerinizin nasıl işlendiğini açıklıyoruz.", "/kvkk");
    }
}
