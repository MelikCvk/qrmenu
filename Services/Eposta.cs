using System.Text.Json;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.DataProtection;
using MimeKit;

namespace QrMenu.Services;

/// <summary>
/// Gönderen e-posta hesabı (ör. noreply@cevikpos.com). Yönetim panelinden girilir; şifre diskte şifreli durur ve bir daha gösterilmez.
/// </summary>
public sealed class EpostaAyari(VeriYollari yollar, IDataProtectionProvider koruma)
{
    public sealed record Degerler(string Sunucu = "", int Port = 587, string Kullanici = "", string Sifre = "", string GonderenAd = "QR Menü");

    private readonly IDataProtector _koruyucu = koruma.CreateProtector("qrmenu.eposta-ayari.v1");
    private string Dosya => Path.Combine(yollar.Kok, "eposta-ayari.dat");
    private Degerler? _onbellek;

    public bool Hazir => Oku() is { Sunucu.Length: > 0, Kullanici.Length: > 0, Sifre.Length: > 0 };

    public Degerler Oku()
    {
        if (_onbellek is { } o) return o;
        var d = new Degerler();
        if (File.Exists(Dosya))
        {
            try { d = JsonSerializer.Deserialize<Degerler>(_koruyucu.Unprotect(File.ReadAllText(Dosya))) ?? d; }
            catch (Exception ex) when (ex is System.Security.Cryptography.CryptographicException or JsonException) { }
        }
        return _onbellek = d;
    }

    /// <param name="sifre">Boşsa kayıtlı şifre korunur (yalnızca sunucu/port değiştirmek için).</param>
    public string? Kaydet(string? sunucu, int port, string? kullanici, string? sifre, string? gonderenAd)
    {
        sunucu = (sunucu ?? "").Trim().ToLowerInvariant();
        kullanici = (kullanici ?? "").Trim();
        gonderenAd = (gonderenAd ?? "").Trim();
        sifre ??= "";
        if (sunucu.Length is 0 or > 100 || sunucu.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '.' or '-')))
            return "Sunucu adını yazın (ör. mail.cevikpos.com).";
        if (port is not (25 or 465 or 587 or 2525)) return "Port 587, 465, 25 ya da 2525 olabilir.";
        if (kullanici.Length is 0 or > 120 || !kullanici.Contains('@') || kullanici.Any(char.IsWhiteSpace))
            return "Kullanıcı adı olarak e-posta adresinin tamamını yazın (ör. noreply@cevikpos.com).";
        if (gonderenAd.Length is 0 or > 60 || gonderenAd.Any(char.IsControl)) return "Gönderen adını yazın (ör. QR Menü).";
        if (sifre.Length > 200) return "Şifre çok uzun.";
        var eski = Oku();
        if (sifre.Length == 0) sifre = eski.Kullanici == kullanici ? eski.Sifre : "";
        if (sifre.Length == 0) return "E-posta hesabının şifresini girin.";
        var d = new Degerler(sunucu, port, kullanici, sifre, gonderenAd);
        File.WriteAllText(Dosya, _koruyucu.Protect(JsonSerializer.Serialize(d)));
        _onbellek = d;
        return null;
    }

    public void Sil()
    {
        File.Delete(Dosya);
        _onbellek = null;
    }
}

public interface IEpostaGonderici
{
    bool Hazir { get; }
    /// <summary>Gönderemezse kullanıcıya gösterilebilir Türkçe bir mesajla <see cref="EpostaHatasi"/> atar.</summary>
    Task Gonder(string alici, string konu, string metin, string html, CancellationToken iptal = default);
}

public sealed class EpostaHatasi(string mesaj, Exception? ic = null) : Exception(mesaj, ic);

/// <summary>SMTP ile e-posta gönderir (Plesk posta kutusu, Gmail uygulama şifresi vb.).</summary>
public sealed class SmtpGonderici(EpostaAyari ayar, ILogger<SmtpGonderici> log) : IEpostaGonderici
{
    public bool Hazir => ayar.Hazir;

    public async Task Gonder(string alici, string konu, string metin, string html, CancellationToken iptal = default)
    {
        var d = ayar.Oku();
        if (!ayar.Hazir) throw new EpostaHatasi("E-posta gönderimi ayarlanmamış.");

        var ileti = new MimeMessage();
        ileti.From.Add(new MailboxAddress(d.GonderenAd, d.Kullanici));
        ileti.To.Add(MailboxAddress.Parse(alici));
        ileti.Subject = konu;
        ileti.Body = new BodyBuilder { TextBody = metin, HtmlBody = html }.ToMessageBody();

        using var smtp = new SmtpClient { Timeout = 20_000 };
        // Aynı makinedeki posta sunucusu (localhost) kendi sertifikasını kullanabilir; ağdan geçmediği için kabul edilir
        if (d.Sunucu is "localhost" or "127.0.0.1")
            smtp.ServerCertificateValidationCallback = (_, _, _, _) => true;
        try
        {
            var guvenlik = d.Port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTlsWhenAvailable;
            await smtp.ConnectAsync(d.Sunucu, d.Port, guvenlik, iptal);
            await smtp.AuthenticateAsync(d.Kullanici, d.Sifre, iptal);
            await smtp.SendAsync(new MailKit.SendRequest(ileti), iptal);
            await smtp.DisconnectAsync(true, iptal);
        }
        catch (AuthenticationException ex)
        {
            throw new EpostaHatasi("E-posta kullanıcı adı ya da şifresi hatalı.", ex);
        }
        catch (SslHandshakeException ex)
        {
            log.LogWarning(ex, "SMTP sertifika hatası");
            throw new EpostaHatasi("Posta sunucusunun güvenlik sertifikası doğrulanamadı. Sunucu adını Plesk'teki \"Postam İstemci Kurulumu\" sayfasındakiyle aynı yazın.", ex);
        }
        catch (SmtpCommandException ex)
        {
            log.LogWarning(ex, "SMTP komutu reddedildi");
            throw new EpostaHatasi($"Posta sunucusu e-postayı kabul etmedi ({ex.Message}).", ex);
        }
        catch (Exception ex) when (ex is not (EpostaHatasi or OperationCanceledException))
        {
            log.LogWarning(ex, "SMTP bağlantısı başarısız");
            throw new EpostaHatasi($"Posta sunucusuna bağlanılamadı ({d.Sunucu}:{d.Port}).", ex);
        }
    }
}

/// <summary>
/// Tüm sistem e-postalarının ortak görünümü: üstte marka, beyaz kart, turuncu düğme, altta küçük not.
/// E-posta istemcileri için tablo düzeni ve satır içi stil (Gmail, Outlook, iOS Mail).
/// </summary>
public static class EpostaSablonu
{
    private static readonly System.Text.Encodings.Web.HtmlEncoder Kod = System.Text.Encodings.Web.HtmlEncoder.Default;

    /// <param name="logo">PNG/JPEG logonun tam adresi; yoksa marka adı yazıyla.</param>
    /// <param name="paragraflar">Düz metin; HTML'e kaçışlanarak girer. "**kalın**" desteklenir.</param>
    /// <param name="bilgi">Düğmenin altındaki gri bilgi kutusu satırları.</param>
    public static string Html(string marka, string? logo, string baslik, IEnumerable<string> paragraflar,
        (string Yazi, string Adres)? dugme = null, IEnumerable<string>? bilgi = null, string? altNot = null, string? yedekBaglanti = null)
    {
        static string Bicim(string metin) =>
            System.Text.RegularExpressions.Regex.Replace(Kod.Encode(metin), @"\*\*(.+?)\*\*", "<strong>$1</strong>");

        var ust = logo is null
            ? $"""<span style="font-size:20px;font-weight:800;color:#ffffff;letter-spacing:.2px">{Kod.Encode(marka)}</span>"""
            : $"""<img src="{Kod.Encode(logo)}" alt="{Kod.Encode(marka)}" height="40" style="height:40px;border-radius:8px;vertical-align:middle"> <span style="font-size:18px;font-weight:800;color:#ffffff;vertical-align:middle;margin-left:8px">{Kod.Encode(marka)}</span>""";

        var govde = new System.Text.StringBuilder();
        foreach (var p in paragraflar)
            govde.Append($"""<p style="margin:0 0 14px;font-size:15px;line-height:1.6;color:#292524">{Bicim(p)}</p>""");
        if (dugme is { } d)
            govde.Append($"""
                <table role="presentation" cellpadding="0" cellspacing="0" style="margin:22px 0 20px"><tr><td style="border-radius:12px;background:#c2410c">
                  <a href="{Kod.Encode(d.Adres)}" style="display:inline-block;padding:14px 28px;font-size:16px;font-weight:700;color:#ffffff;text-decoration:none;border-radius:12px">{Kod.Encode(d.Yazi)}</a>
                </td></tr></table>
                """);
        if (bilgi?.ToList() is { Count: > 0 } satirlar)
        {
            govde.Append("""<table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="margin:4px 0 18px"><tr><td style="background:#fff7ed;border:1px solid #fed7aa;border-radius:12px;padding:14px 16px">""");
            foreach (var b in satirlar)
                govde.Append($"""<p style="margin:3px 0;font-size:13px;line-height:1.5;color:#7c2d12">• {Bicim(b)}</p>""");
            govde.Append("</td></tr></table>");
        }
        if (altNot is not null)
            govde.Append($"""<p style="margin:0;font-size:13px;line-height:1.55;color:#57534e">{Bicim(altNot)}</p>""");
        if (yedekBaglanti is not null)
            govde.Append($"""<p style="margin:16px 0 0;font-size:12px;line-height:1.5;color:#78716c">Düğme çalışmazsa bu adresi tarayıcınıza yapıştırın:<br><a href="{Kod.Encode(yedekBaglanti)}" style="color:#c2410c;word-break:break-all">{Kod.Encode(yedekBaglanti)}</a></p>""");

        return $"""
            <!DOCTYPE html>
            <html lang="tr"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><meta name="color-scheme" content="light only"><title>{Kod.Encode(baslik)}</title></head>
            <body style="margin:0;padding:0;background:#f5f0ea;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,Arial,sans-serif">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:#f5f0ea"><tr><td align="center" style="padding:28px 14px">
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:520px">
                <tr><td style="background:#1c1917;border-radius:16px 16px 0 0;padding:20px 26px">{ust}</td></tr>
                <tr><td style="background:#ffffff;border-radius:0 0 16px 16px;padding:28px 26px 26px">
                  <h1 style="margin:0 0 16px;font-size:22px;line-height:1.3;color:#1c1917">{Kod.Encode(baslik)}</h1>
                  {govde}
                </td></tr>
                <tr><td align="center" style="padding:18px 10px 0;font-size:12px;line-height:1.5;color:#a8a29e">Bu e-posta {Kod.Encode(marka)} tarafından otomatik gönderildi; lütfen yanıtlamayın.</td></tr>
              </table>
            </td></tr></table>
            </body></html>
            """;
    }
}

/// <summary>Şifre e-postaları: yenileme bağlantısı ve "şifreniz değişti" bildirimi.</summary>
public static class SifreEpostasi
{
    public const string Konu = "Şifrenizi yenileyin";
    public const string DegistiKonu = "Şifreniz değiştirildi";

    public static (string Metin, string Html) Olustur(string adSoyad, string baglanti, string marka, string? logo = null)
    {
        var metin = $"""
            Merhaba {adSoyad},

            {marka} işletme paneliniz için şifre yenileme isteği aldık. Yeni şifrenizi belirlemek için bu bağlantıyı açın:

            {baglanti}

            • Bağlantı 1 saat geçerlidir.
            • Yalnızca bir kez kullanılabilir; şifrenizi değiştirdiğiniz anda geçersiz olur.
            • Yeni bir bağlantı isterseniz bu bağlantı da geçersiz olur.

            Bu isteği siz yapmadıysanız bu e-postayı yok sayın; şifreniz değişmez.
            """;
        var html = EpostaSablonu.Html(marka, logo, "Şifrenizi yenileyin",
            [$"Merhaba **{adSoyad}**,", "İşletme paneliniz için şifre yenileme isteği aldık. Aşağıdaki düğmeyle yeni şifrenizi belirleyebilirsiniz."],
            ("Yeni şifre belirle", baglanti),
            ["Bağlantı **1 saat** geçerlidir.", "**Tek kullanımlıktır:** şifrenizi değiştirdiğiniz anda geçersiz olur.", "Yeni bir bağlantı isterseniz bu bağlantı da geçersiz olur."],
            "Bu isteği siz yapmadıysanız bu e-postayı yok sayabilirsiniz; şifreniz değişmez.",
            baglanti);
        return (metin, html);
    }

    public static (string Metin, string Html) Degisti(string adSoyad, string zaman, string girisAdresi, string sifirlamaAdresi, string marka, string? logo = null)
    {
        var metin = $"""
            Merhaba {adSoyad},

            {marka} işletme panelinizin şifresi {zaman} tarihinde değiştirildi. Diğer cihazlardaki oturumlarınız kapatıldı.

            Bu değişikliği siz yaptıysanız bir şey yapmanıza gerek yok.
            Siz yapmadıysanız hemen yeni şifre belirleyin: {sifirlamaAdresi}
            """;
        var html = EpostaSablonu.Html(marka, logo, "Şifreniz değiştirildi",
            [$"Merhaba **{adSoyad}**,", $"İşletme panelinizin şifresi **{zaman}** tarihinde değiştirildi. Güvenliğiniz için diğer cihazlardaki oturumlarınız kapatıldı."],
            ("Panele giriş yap", girisAdresi),
            ["Bu değişikliği siz yaptıysanız bir şey yapmanıza gerek yok.", $"**Siz yapmadıysanız** hemen “Şifremi unuttum” ile yeni şifre belirleyin."],
            null, null);
        return (metin, html);
    }
}

/// <summary>Sistem e-postalarını hazırlayıp arka planda gönderir (istek beklemez; hata kayda düşer).</summary>
public sealed class SistemEpostalari(IEpostaGonderici gonderici, AlanAdlari alanlar, MarkaAyari marka, TimeProvider zaman, ILogger<SistemEpostalari> log)
{
    public bool Hazir => gonderici.Hazir;

    private string Ana => $"https://{alanlar.AnaAlan}";
    private string MarkaAdi => marka.Oku().MarkaAdi;
    /// <summary>E-posta istemcileri SVG/WebP göstermez: yalnızca PNG/JPEG logo kullanılır.</summary>
    private string? Logo => marka.Logo() is (_, "image/png" or "image/jpeg") ? Ana + "/site-ikonu" : null;

    private void Gonder(string alici, string konu, (string Metin, string Html) icerik) => _ = Task.Run(async () =>
    {
        try { await gonderici.Gonder(alici, konu, icerik.Metin, icerik.Html); }
        catch (Exception ex) { log.LogWarning(ex, "\"{Konu}\" e-postası gönderilemedi", konu); }
    });

    public void SifreBaglantisi(string alici, string adSoyad, string kod) =>
        Gonder(alici, SifreEpostasi.Konu, SifreEpostasi.Olustur(adSoyad, $"{Ana}/sifre-yenile?k={Uri.EscapeDataString(kod)}", MarkaAdi, Logo));

    public void SifreDegisti(string alici, string adSoyad)
    {
        if (!Hazir) return;
        var an = TimeZoneInfo.ConvertTime(zaman.GetUtcNow(), TurkiyeSaati).ToString("dd.MM.yyyy HH:mm");
        Gonder(alici, SifreEpostasi.DegistiKonu, SifreEpostasi.Degisti(adSoyad, an, Ana + "/giris", Ana + "/sifremi-unuttum", MarkaAdi, Logo));
    }

    /// <summary>Ücretsiz deneme: e-posta onayı ve şifre belirleme bağlantısı.</summary>
    public void DenemeOnayi(string alici, string adSoyad, string isletmeAdi, string kod)
    {
        var baglanti = $"{Ana}/kayit/deneme/onay?k={Uri.EscapeDataString(kod)}";
        Gonder(alici, "E-postanızı onaylayın ve hesabınızı açın", (
            $"Merhaba {adSoyad},\n\n{isletmeAdi} için {MarkaAdi} deneme hesabı başvurunuzu aldık. Hesabınızı açmak için bu bağlantıyı açın ve şifrenizi belirleyin:\n\n{baglanti}\n\nBağlantı 24 saat geçerlidir ve bir kez kullanılır. Bu başvuruyu siz yapmadıysanız e-postayı yok sayın; hiçbir hesap açılmaz.",
            EpostaSablonu.Html(MarkaAdi, Logo, "Hesabınızı açın",
                [$"Merhaba **{adSoyad}**,", $"**{isletmeAdi}** için deneme hesabı başvurunuzu aldık. E-postanızı onaylamak ve şifrenizi belirlemek için düğmeye dokunun."],
                ("E-postamı onayla, şifremi belirle", baglanti),
                ["Bağlantı **24 saat** geçerlidir ve bir kez kullanılır.", "Şifrenizi belirlediğiniz anda hesabınız açılır."],
                "Bu başvuruyu siz yapmadıysanız bu e-postayı yok sayabilirsiniz; hiçbir hesap açılmaz.",
                baglanti)));
    }

    /// <summary>Deneme formu kayıtlı bir e-postayla dolduruldu: hesabın varlığı sayfada söylenmez, sahibine e-postayla bildirilir.</summary>
    public void HesapZatenVar(string alici, string adSoyad) => Gonder(alici, "Zaten bir hesabınız var", (
        $"Merhaba {adSoyad},\n\nBu e-posta adresiyle yeni bir deneme hesabı istendi, ancak adresiniz zaten kayıtlı. Giriş: {Ana}/giris\nŞifrenizi hatırlamıyorsanız: {Ana}/sifremi-unuttum\n\nBu isteği siz yapmadıysanız bu e-postayı yok sayın.",
        EpostaSablonu.Html(MarkaAdi, Logo, "Zaten bir hesabınız var",
            [$"Merhaba **{adSoyad}**,", "Bu e-posta adresiyle yeni bir deneme hesabı istendi, ancak adresiniz zaten kayıtlı. Mevcut hesabınızla giriş yapabilirsiniz."],
            ("Giriş yap", Ana + "/giris"),
            [$"Şifrenizi hatırlamıyorsanız: {Ana}/sifremi-unuttum"],
            "Bu isteği siz yapmadıysanız bu e-postayı yok sayabilirsiniz.")));

    public void YoneticiKodu(string alici, string kod) => Gonder(alici, "Yönetici şifre sıfırlama kodu", (
        $"Yönetici şifre sıfırlama kodunuz: {kod}\n\n30 dakika geçerlidir ve bir kez kullanılır. Bu isteği siz yapmadıysanız yok sayın.",
        EpostaSablonu.Html(MarkaAdi, Logo, "Yönetici şifre sıfırlama kodu",
            ["Yönetim panelinin şifre sıfırlama sayfasına bu kodu yazın:", $"**{kod}**"],
            null, ["Kod **30 dakika** geçerlidir ve bir kez kullanılır."], "Bu isteği siz yapmadıysanız bu e-postayı yok sayabilirsiniz.")));

    /// <summary>Yöneticiye: bir işletme "ödemeyi yaptım" dedi.</summary>
    public void OdemeBildirildi(string alici, string isletmeAdi, string paket, string tutar, string gonderen)
    {
        if (!Hazir || alici.Length == 0) return;
        var baglanti = Ana + "/yonetim/odemeler";
        Gonder(alici, $"Ödeme bildirimi: {isletmeAdi}", (
            $"{isletmeAdi} {paket} paket için {tutar} havale yaptığını bildirdi (gönderen: {gonderen}).\n\nHesabınızı kontrol edip onaylayın: {baglanti}",
            EpostaSablonu.Html(MarkaAdi, Logo, "Yeni ödeme bildirimi",
                [$"**{isletmeAdi}**, **{paket}** paket için **{tutar}** havale yaptığını bildirdi.", $"Gönderen: **{gonderen}**"],
                ("Bildirimi aç", baglanti), ["Ödeme hesabınıza geçtiyse onaylayın; süre kendiliğinden uzar."], null, baglanti)));
    }

    /// <summary>İşletmeye: ödemesi onaylandı, yeni bitiş tarihi.</summary>
    public void OdemeOnaylandi(string alici, string adSoyad, string paket, string bitis)
    {
        if (!Hazir) return;
        Gonder(alici, "Ödemeniz onaylandı", (
            $"Merhaba {adSoyad},\n\n{paket} paket ödemeniz onaylandı. Menünüz {bitis} tarihine kadar açık. Teşekkür ederiz!\n\nPanel: {Ana}/panel",
            EpostaSablonu.Html(MarkaAdi, Logo, "Ödemeniz onaylandı ✓",
                [$"Merhaba **{adSoyad}**,", $"**{paket}** paket ödemeniz onaylandı. Menünüz **{bitis}** tarihine kadar açık."],
                ("Panele git", Ana + "/panel"), ["Teşekkür ederiz!"], null)));
    }

    /// <summary>Ekip daveti: işletme sahibi birini müdür ya da sahip olarak çağırdı.</summary>
    public void EkipDaveti(string alici, string isletmeAdi, string davetEden, string rolAdi, string kod)
    {
        var baglanti = $"{Ana}/davet?k={Uri.EscapeDataString(kod)}";
        Gonder(alici, $"{isletmeAdi} sizi ekibine davet etti", (
            $"Merhaba,\n\n{davetEden}, sizi {MarkaAdi} panelinde {isletmeAdi} işletmesine {rolAdi} olarak davet etti. Daveti kabul etmek için:\n\n{baglanti}\n\nBağlantı 7 gün geçerlidir. Bu daveti beklemiyorsanız e-postayı yok sayın.",
            EpostaSablonu.Html(MarkaAdi, Logo, "Ekibe davet edildiniz",
                [$"**{davetEden}**, sizi **{isletmeAdi}** işletmesinin paneline **{rolAdi}** olarak davet etti."],
                ("Daveti kabul et", baglanti),
                ["Bağlantı **7 gün** geçerlidir ve bir kez kullanılır.", "Hesabınız yoksa birkaç saniyede açılır; varsa şifrenizle girip kabul edersiniz."],
                "Bu daveti beklemiyorsanız bu e-postayı yok sayabilirsiniz.", baglanti)));
    }

    /// <summary>Tanıtım/kampanya e-postası (ticari ileti): gönderen kimliği ve tek tıkla ret bağlantısı her zaman eklenir.</summary>
    public async Task Tanitim(string alici, string adSoyad, string konu, string metin, string? dugmeYazi, string? dugmeAdres, string retKodu)
    {
        var ret = $"{Ana}/ileti/ret?k={Uri.EscapeDataString(retKodu)}";
        var paragraflar = metin.Replace("\r\n", "\n").Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        paragraflar.Insert(0, $"Merhaba **{adSoyad}**,");
        (string, string)? dugme = string.IsNullOrWhiteSpace(dugmeYazi) || string.IsNullOrWhiteSpace(dugmeAdres) ? null : (dugmeYazi.Trim(), dugmeAdres.Trim());
        var alt = $"Bu e-postayı {MarkaAdi} kampanya ve yenilik bildirimlerine onay verdiğiniz için aldınız. Almak istemiyorsanız tek tıkla ayrılabilirsiniz: {ret}";
        var duz = $"Merhaba {adSoyad},\n\n{metin.Trim()}\n\n{(dugme is { } d ? $"{d.Item1}: {d.Item2}\n\n" : "")}—\n{alt}";
        await gonderici.Gonder(alici, konu.Trim(), duz, EpostaSablonu.Html(MarkaAdi, Logo, konu.Trim(), paragraflar, dugme, altNot: alt));
    }

    public async Task Deneme(string alici, CancellationToken iptal) => await gonderici.Gonder(alici, "Deneme e-postası",
        "E-posta gönderimi çalışıyor. Müşterileriniz \"Şifremi unuttum\" ile kendi şifrelerini yenileyebilir.",
        EpostaSablonu.Html(MarkaAdi, Logo, "E-posta gönderimi çalışıyor ✓",
            ["Müşterileriniz giriş sayfasındaki **“Şifremi unuttum”** ile şifrelerini artık kendileri yenileyebilir."]), iptal);

    internal static readonly TimeZoneInfo TurkiyeSaati =
        TimeZoneInfo.TryFindSystemTimeZoneById("Europe/Istanbul", out var tz) ? tz
        : TimeZoneInfo.TryFindSystemTimeZoneById("Turkey Standard Time", out tz) ? tz
        : TimeZoneInfo.CreateCustomTimeZone("TRT", TimeSpan.FromHours(3), "TRT", "TRT");
}
