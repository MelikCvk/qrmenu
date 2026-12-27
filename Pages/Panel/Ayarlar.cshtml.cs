using Microsoft.AspNetCore.Mvc;
using QrMenu.Services;

namespace QrMenu.Pages.Panel;

public class AyarlarModel(PanelDeposu panel, MenuDeposu menu, HesapDeposu hesap, GorselDeposu gorseller, SistemEpostalari eposta, SiparisServisi siparisler, TanitimIzni tanitim, TelefonGirisi telefonGirisi) : PanelSayfasi
{
    public bool SiparisAcik => siparisler.AcikMi(IsletmeId);
    public bool TelefonHazir => !Demo && telefonGirisi.Hazir;
    public string? KayitliTelefon => Demo ? null : telefonGirisi.KayitliTelefon(Oturum.KullaniciId(User));
    /// <summary>Doğrulama kodu gönderilen, onay bekleyen numara.</summary>
    public string? BekleyenTelefon => TempData.Peek("TelBekleyen") as string;
    public string? TelefonHata { get; private set; }
    public bool IletiIzni => !Demo && tanitim.IzinVarMi(Oturum.KullaniciId(User));
    public Isletme Isletme { get; private set; } = null!;
    [BindProperty] public string Ad { get; set; } = "";
    [BindProperty] public string Acilis { get; set; } = "";
    [BindProperty] public string Kapanis { get; set; } = "";
    public string? SifreHata { get; private set; }
    public string? IletisimHata { get; private set; }

    /// <summary>İletişim formunda görünen değerler (hatalı kayıtta yazılan hâliyle geri gelir).</summary>
    public (string Instagram, string Whatsapp, string Telefon, string Harita, string WifiAd, string WifiSifre, bool Rezervasyon) Iletisim { get; private set; }

    public void OnGet()
    {
        Isletme = menu.IsletmeBul(IsletmeId)!;
        (Ad, Acilis, Kapanis) = (Isletme.Ad, Isletme.Acilis ?? "", Isletme.Kapanis ?? "");
        IletisimDoldur();
    }

    private void IletisimDoldur()
    {
        var b = Isletme.Baglantilar;
        Iletisim = (b.Instagram.Length > 0 ? "@" + b.Instagram : "", b.Whatsapp.Length > 0 ? IletisimBilgisi.NumaraGoster(b.Whatsapp) : "",
            b.Telefon.Length > 0 ? IletisimBilgisi.NumaraGoster(b.Telefon) : "", b.Harita, b.WifiAd, b.WifiSifre, b.Rezervasyon);
    }

    public IActionResult OnPostIletisim(string? instagram, string? whatsapp, string? telefon, string? harita, string? wifiAd, string? wifiSifre, bool rezervasyon)
    {
        var (bilgi, hata) = IletisimBilgisi.Temizle(instagram, whatsapp, telefon, harita, wifiAd, wifiSifre, rezervasyon);
        if (bilgi is null)
        {
            OnGet();
            IletisimHata = hata;
            Iletisim = (instagram ?? "", whatsapp ?? "", telefon ?? "", harita ?? "", wifiAd ?? "", wifiSifre ?? "", rezervasyon);
            return Page();
        }
        panel.IletisimKaydet(IsletmeId, bilgi);
        MesajVer(bilgi.Dolu
            ? "İletişim bilgileri kaydedildi: menünüzün kapağında ve sonunda düğmeler olarak görünüyor."
            : "İletişim düğmeleri kaldırıldı.");
        return RedirectToPage(null, null, "iletisim");
    }

    public IActionResult OnPostBilgiler()
    {
        Isletme = menu.IsletmeBul(IsletmeId)!;
        IletisimDoldur();
        Hata = panel.BilgileriKaydet(IsletmeId, Ad, Acilis, Kapanis);
        if (Hata is not null) return Page();
        MesajVer("İşletme bilgileri kaydedildi.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostLogoAsync(IFormFile? logo, bool kaldir)
    {
        if (Demo) { TempData["Hata"] = "Demoda logo yükleme kapalı."; return RedirectToPage(); }
        if (kaldir)
        {
            panel.LogoKaydet(IsletmeId, null);
            MesajVer("Logo kaldırıldı; menüde işletme adının baş harfleri görünür.");
            return RedirectToPage();
        }
        if (logo is not { Length: > 0 }) { TempData["Hata"] = "Bir logo dosyası seçin."; return RedirectToPage(); }
        var (ad, hata) = await gorseller.Kaydet(IsletmeId, logo);
        if (hata is not null) { TempData["Hata"] = hata; return RedirectToPage(); }
        panel.LogoKaydet(IsletmeId, ad);
        MesajVer("Logo kaydedildi.");
        return RedirectToPage();
    }

    public IActionResult OnPostGarsonYenile()
    {
        panel.GarsonAnahtariYenile(IsletmeId);
        MesajVer("Garson bağlantısı yenilendi. Eski bağlantıyla açık ekranlar çalışmayı bıraktı; yeni bağlantıyı personelinizle paylaşın.");
        return Redirect("/panel");
    }

    public async Task<IActionResult> OnPostTelKod(string? telefon, CancellationToken iptal)
    {
        if (!TelefonHazir) return RedirectToPage();
        if (TelefonGirisi.Temizle(telefon, out var no) is { } th) return TelefonHatasi(th);
        if (await telefonGirisi.KodGonder(TelefonGirisi.AmacDogrula, no, Oturum.KullaniciId(User), Oturum.Ip(HttpContext), iptal) is { } h) return TelefonHatasi(h);
        TempData["TelBekleyen"] = no;
        MesajVer($"{TelefonGirisi.Goster(no)} numarasına 6 haneli kod gönderdik. Aşağıya yazın.");
        return Redirect("/panel/ayarlar#telefon-giris");
    }

    public IActionResult OnPostTelOnay(string? kod)
    {
        if (!TelefonHazir || TempData.Peek("TelBekleyen") is not string no) return RedirectToPage();
        var kullanici = Oturum.KullaniciId(User);
        if (telefonGirisi.KodDogrula(TelefonGirisi.AmacDogrula, no, kod) != kullanici) return TelefonHatasi("Kod hatalı ya da süresi dolmuş. Yeniden kod isteyin.");
        TempData.Remove("TelBekleyen");
        if (telefonGirisi.TelefonBagla(kullanici, no) is { } h) return TelefonHatasi(h);
        MesajVer($"Telefon doğrulandı. Artık giriş sayfasında “Telefonla giriş” ile {TelefonGirisi.Goster(no)} numarasına gelen kodla girebilirsiniz.");
        return Redirect("/panel/ayarlar#telefon-giris");
    }

    public IActionResult OnPostTelKaldir()
    {
        if (Demo) return RedirectToPage();
        telefonGirisi.TelefonKaldir(Oturum.KullaniciId(User));
        TempData.Remove("TelBekleyen");
        MesajVer("Telefonla giriş kapatıldı. E-posta ve şifrenizle giriş yapmaya devam edebilirsiniz.");
        return Redirect("/panel/ayarlar#telefon-giris");
    }

    private IActionResult TelefonHatasi(string h)
    {
        TempData["Hata"] = h;
        return Redirect("/panel/ayarlar#telefon-giris");
    }

    public IActionResult OnPostIleti(bool acik)
    {
        if (Demo) return RedirectToPage();
        tanitim.Ayarla(Oturum.KullaniciId(User), acik, "panel", Oturum.Ip(HttpContext));
        MesajVer(acik ? "Teşekkürler! Kampanya ve yenilikleri e-postayla göndereceğiz." : "Tamam, artık kampanya e-postası göndermeyeceğiz. Hesabınızla ilgili zorunlu e-postalar (şifre, ödeme) gelmeye devam eder.");
        return RedirectToPage();
    }

    public IActionResult OnPostCagri(bool acik)
    {
        panel.CagriKaydet(IsletmeId, acik);
        MesajVer(acik ? "Garson çağrısı açıldı: masadaki QR menüde \"Garson çağır\" ve \"Hesap iste\" düğmeleri görünür."
                      : "Garson çağrısı kapatıldı: QR menü yalnızca menüyü gösterir.");
        return RedirectToPage();
    }

    public IActionResult OnPostSiparis(bool acik)
    {
        if (acik && !menu.IsletmeBul(IsletmeId)!.CagriAcik) panel.CagriKaydet(IsletmeId, true); // siparişler garson ekranına düşer
        siparisler.Ayarla(IsletmeId, acik);
        MesajVer(acik ? "Masadan sipariş açıldı: masa QR'ını okutan misafir ürünleri sepete ekleyip sipariş verir; siparişler garson ekranına sesli düşer."
                      : "Masadan sipariş kapatıldı. Menü ve garson çağrısı aynen çalışır.");
        return RedirectToPage();
    }

    public IActionResult OnPostYorum(string? adres)
    {
        var hata = panel.GoogleYorumKaydet(IsletmeId, adres);
        SonucVer(hata, string.IsNullOrWhiteSpace(adres)
            ? "Google yorum düğmesi kaldırıldı."
            : "Kaydedildi: menünüzün sonunda \"Google'da değerlendir\" düğmesi görünüyor.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSifre(string? mevcut, string? yeni, string? yeniTekrar)
    {
        OnGet();
        if (Demo) return Page();
        if (yeni != yeniTekrar) { SifreHata = "Yeni şifreler aynı değil."; return Page(); }
        SifreHata = hesap.KullaniciSifreDegistir(Oturum.KullaniciId(User), mevcut, yeni, out var guncel);
        if (SifreHata is not null) return Page();
        eposta.SifreDegisti(guncel!.Eposta, guncel.AdSoyad);
        // Bu cihaz açık kalsın; diğer cihazlar damga değiştiği için çıkış yapar
        await Oturum.IsletmeGirisi(HttpContext, guncel!, hatirla: true);
        MesajVer("Şifreniz değişti. Diğer cihazlardaki oturumlar kapatıldı.");
        return RedirectToPage();
    }
}
