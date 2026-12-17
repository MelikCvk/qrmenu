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

/// <summary>Şifre yenileme e-postası: metni ve HTML'i tek yerde.</summary>
public static class SifreEpostasi
{
    public const string Konu = "Şifre yenileme bağlantınız";

    public static (string Metin, string Html) Olustur(string adSoyad, string baglanti, string marka)
    {
        var enc = System.Text.Encodings.Web.HtmlEncoder.Default;
        var metin = $"""
            Merhaba {adSoyad},

            {marka} işletme paneli için şifre yenileme isteği aldık. Yeni şifrenizi belirlemek için bağlantıyı açın:

            {baglanti}

            Bağlantı 1 saat geçerlidir ve yalnızca bir kez kullanılabilir.
            Bu isteği siz yapmadıysanız bu e-postayı yok sayın; şifreniz değişmez.
            """;
        var html = $"""
            <div style="font-family:Arial,Helvetica,sans-serif;max-width:480px;margin:0 auto;color:#1c1917;line-height:1.5">
              <p style="font-size:18px;font-weight:bold;margin:0 0 16px">{enc.Encode(marka)}</p>
              <p>Merhaba {enc.Encode(adSoyad)},</p>
              <p>İşletme paneliniz için şifre yenileme isteği aldık. Yeni şifrenizi belirlemek için düğmeye basın:</p>
              <p style="margin:24px 0"><a href="{enc.Encode(baglanti)}" style="background:#c2410c;color:#fff;text-decoration:none;padding:12px 22px;border-radius:10px;font-weight:bold;display:inline-block">Yeni şifre belirle</a></p>
              <p style="font-size:13px;color:#57534e">Bağlantı 1 saat geçerlidir ve yalnızca bir kez kullanılabilir. Bu isteği siz yapmadıysanız bu e-postayı yok sayın; şifreniz değişmez.</p>
              <p style="font-size:12px;color:#78716c;word-break:break-all">Düğme çalışmazsa: {enc.Encode(baglanti)}</p>
            </div>
            """;
        return (metin, html);
    }
}
