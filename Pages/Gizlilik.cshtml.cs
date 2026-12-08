using QrMenu.Services;

namespace QrMenu.Pages;

public class GizlilikModel(MenuDeposu menu, SiteDeposu site) : SiteSayfaModel(menu, site)
{
    public void OnGet()
    {
        var s = Oku();
        Hazirla(YasalMetin.Gizlilik(s), "Gizlilik ve Çerez Politikası | " + (s.MarkaAd.Length > 0 ? s.MarkaAd : "QR Menü"), "Hangi çerezlerin kullanıldığını ve gizliliğinizi nasıl koruduğumuzu açıklıyoruz.", "/gizlilik");
    }
}
