using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Yonetim;

public class IsletmeModel(HesapDeposu hesap, AlanAdlari alanlar, AlanKurulumu kurulum, PleskAyari plesk, ILogger<IsletmeModel> logger, TimeProvider zaman) : PageModel
{
    public TimeProvider Zaman => zaman;

    public IsletmeSatiri Isletme { get; private set; } = null!;
    /// <summary>Yalnızca oluşturma / yenileme sonrası ilk açılışta dolu.</summary>
    public string? YeniAnahtar { get; private set; }
    /// <summary>Yalnızca üretildikten sonraki ilk açılışta dolu.</summary>
    public string? SifirlamaKodu { get; private set; }
    public string? Mesaj { get; private set; }
    public string? AlanHata { get; private set; }
    public OzelAlanBilgisi? Alan { get; private set; }
    public string AnaAlan => alanlar.AnaAlan;
    /// <summary>true: bize yönleniyor, false: yönlenmiyor, null: kontrol edilemedi.</summary>
    public bool? DnsDogru { get; private set; }
    public AlanKurulumDurumu? Kurulum { get; private set; }
    public bool PleskBagli { get; private set; }
    /// <summary>Plesk bağlı ve alt alan açıksa önerilen adres (kisa-ad.kök).</summary>
    public string? OnerilenAltAlan { get; private set; }
    /// <summary>Firmanın alan adı firmasında açacağı DNS kaydı.</summary>
    public AlanAdlari.DnsKaydi? Kayit { get; private set; }

    /// <summary>Firmaya WhatsApp'tan gönderilecek hazır mesaj.</summary>
    public string FirmaMesaji(string alan, AlanAdlari.DnsKaydi k) =>
        $"Merhaba, QR menünüzü {alan} adresine bağlıyoruz. Alan adınızı aldığınız firmanın (hosting/domain) panelinde DNS ayarlarına şu kaydı ekleyin:\n\n" +
        $"Tür: {k.Tur}\nAd / Host: {k.Ad}\nDeğer / Hedef: {k.Deger}\nTTL: varsayılan (3600)\n\n" +
        (AlanAdlari.WwwKaydi(alan) is { } w ? $"www ile yazanlar için ikinci kayıt:\nTür: {w.Tur}\nAd / Host: {w.Ad}\nDeğer / Hedef: {w.Deger}\n\n" : "") +
        (k.Kok ? $"\"@\" ya da \"www\" için başka bir kayıt varsa onu silin ya da bu değerle değiştirin. Not: Alan adınızda çalışan bir web siteniz varsa bunu yapmayın, bize yazın; menüyü menu.{alan} gibi bir adrese bağlayalım.\n\n" : "") +
        "Kayıt eklendikten sonra 5 dakika ile birkaç saat içinde menünüz bu adreste açılır; güvenlik sertifikası (https) kendiliğinden kurulur.";

    public async Task<IActionResult> OnGetAsync(long id, CancellationToken iptal)
    {
        if (hesap.IsletmeSatiri(id) is not { } i) return NotFound();
        Isletme = i;
        YeniAnahtar = TempData["YeniAnahtar"] as string;
        SifirlamaKodu = TempData["SifirlamaKodu"] as string;
        Mesaj = TempData["Mesaj"] as string;
        AlanHata = TempData["AlanHata"] as string;
        Alan = alanlar.Bilgi(id);
        Kurulum = kurulum.Durum(id);
        PleskBagli = plesk.Hazir;
        OnerilenAltAlan = plesk.AltAlan(i.Slug);
        if (Alan is not null)
        {
            DnsDogru = await alanlar.DnsYonleniyorMu(Alan.Alan, iptal);
            Kayit = alanlar.KayitTarifi(Alan.Alan, await alanlar.SunucuIp(iptal));
        }
        return Page();
    }

    public async Task<IActionResult> OnPostAlanAsync(long id, string? alan, CancellationToken iptal)
    {
        if (hesap.IsletmeSatiri(id) is null) return NotFound();
        var eski = alanlar.Bilgi(id)?.Alan;
        var bizEkledik = kurulum.BizEkledik(id);
        if (alanlar.Kaydet(id, alan) is { } hata)
        {
            TempData["AlanHata"] = hata;
            return Redirect($"/yonetim/isletme/{id}");
        }
        var yeni = alanlar.Bilgi(id)?.Alan;
        // Eski adres Plesk'ten kaldırılır (dosya yok, yalnızca takma ad)
        string? silmeHatasi = eski is not null && eski != yeni ? await kurulum.TakmaAdSil(eski, bizEkledik, iptal) : null;
        if (yeni is null) TempData["Mesaj"] = "Özel alan adı kaldırıldı; QR'lar ana adresle üretilir.";
        else if (kurulum.Baslat(id)) TempData["Mesaj"] = "Alan adı kaydedildi. Plesk, DNS ve SSL kendiliğinden kuruluyor; hazır olunca yayına alınır.";
        else TempData["Mesaj"] = "Alan adı kaydedildi. Plesk bağlı olmadığı için aşağıdaki adımları elle yapıp yayına alın.";
        if (silmeHatasi is not null) TempData["AlanHata"] = $"Eski adres ({eski}) Plesk'ten silinemedi, Plesk'te elle kaldırın: {silmeHatasi}";
        return Redirect($"/yonetim/isletme/{id}");
    }

    public IActionResult OnPostAlanTekrar(long id)
    {
        TempData["Mesaj"] = kurulum.Baslat(id) ? "Kurulum yeniden başlatıldı." : "Kurulum başlatılamadı (Plesk bağlı mı?).";
        return Redirect($"/yonetim/isletme/{id}");
    }

    public IActionResult OnPostAlanYayin(long id, bool aktif)
    {
        if (hesap.IsletmeSatiri(id) is null) return NotFound();
        TempData["Mesaj"] = alanlar.YayinDurumu(id, aktif)
            ? (aktif ? "Alan adı yayında. Müşterinin paneli ve QR'ları artık bu adresi kullanıyor." : "Alan adı yayından alındı; QR'lar ana adresle üretilir.")
            : "Önce alan adı tanımlayın.";
        return Redirect($"/yonetim/isletme/{id}");
    }

    public IActionResult OnPostSlug(long id, string? slug)
    {
        if (hesap.SlugDegistir(id, slug) is { } hata) TempData["Mesaj"] = hata;
        else
        {
            alanlar.OnbellekTemizle();
            TempData["Mesaj"] = $"Menü adresi değişti: {alanlar.AnaAlan}/{(slug ?? "").Trim().ToLowerInvariant()}. Eski adres ve basılı QR'lar yeni adrese yönlenir.";
        }
        return Redirect($"/yonetim/isletme/{id}");
    }

    /// <summary>Yönetici müşterinin paneline girer (menüyü onun yerine düzenlemek için).</summary>
    public async Task<IActionResult> OnPostPanelAsync(long id)
    {
        if (hesap.IsletmeKullanicisi(id) is not { } k)
        {
            TempData["Mesaj"] = "Bu işletme henüz kayıt olmadı; menüsü müşteri kayıt olduktan sonra düzenlenebilir.";
            return Redirect($"/yonetim/isletme/{id}");
        }
        await Oturum.IsletmeGirisi(HttpContext, k, hatirla: false, yonetici: true);
        logger.LogInformation("Yönetici {Yonetici} işletme {Id} paneline girdi", User.Identity?.Name, id);
        return Redirect("/panel/menu");
    }

    public IActionResult OnPostAnahtarYenile(long id)
    {
        if (hesap.AnahtarYenile(id) is { } a) TempData["YeniAnahtar"] = a;
        else TempData["Mesaj"] = "Bu işletme kayıt olmuş; anahtar yenilenemez.";
        return Redirect($"/yonetim/isletme/{id}");
    }

    public IActionResult OnPostSifirlama(long id)
    {
        if (hesap.KullaniciSifirlamaKoduUret(id) is { } k) TempData["SifirlamaKodu"] = k;
        else TempData["Mesaj"] = "Bu işletmenin kayıtlı kullanıcısı yok.";
        return Redirect($"/yonetim/isletme/{id}");
    }

    /// <summary>Kullanım süresini uzatır ya da kaldırır (ödeme alındığında).</summary>
    public IActionResult OnPostSure(long id, string? islem)
    {
        TimeSpan? ekle = islem switch { "ay" => TimeSpan.FromDays(30), "yil" => TimeSpan.FromDays(365), _ => null };
        if (islem is not ("ay" or "yil" or "suresiz")) return BadRequest();
        TempData["Mesaj"] = hesap.SureVer(id, ekle)
            ? islem == "suresiz" ? "İşletme süresiz yapıldı." : $"Süre {(islem == "ay" ? "30 gün" : "1 yıl")} uzatıldı."
            : "Süre değiştirilemedi.";
        logger.LogInformation("Yönetici {Yonetici} işletme {Id} süresini değiştirdi: {Islem}", User.Identity?.Name, id, islem);
        return Redirect($"/yonetim/isletme/{id}");
    }

    public IActionResult OnPostDurum(long id, bool askiya)
    {
        TempData["Mesaj"] = hesap.DurumDegistir(id, askiya)
            ? (askiya ? "İşletme askıya alındı: menüsü ve paneli kapandı." : "İşletme yeniden açıldı.")
            : "Durum değiştirilemedi.";
        return Redirect($"/yonetim/isletme/{id}");
    }
}
