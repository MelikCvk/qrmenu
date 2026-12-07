using QRCoder;

namespace QrMenu.Services;

/// <summary>Masa QR kodları (PNG). Orta düzey hata düzeltme: hafif çizik/leke olsa da okunur.</summary>
public static class QrKod
{
    public static byte[] Png(string adres, int pikselModul = 12)
    {
        using var uretici = new QRCodeGenerator();
        using var veri = uretici.CreateQrCode(adres, QRCodeGenerator.ECCLevel.M);
        return new PngByteQRCode(veri).GetGraphic(pikselModul);
    }

    public static string DataUri(string adres, int pikselModul = 12) =>
        "data:image/png;base64," + Convert.ToBase64String(Png(adres, pikselModul));

    /// <summary>Dosya adı için güvenli parça: "Bahçe 3" → "bahce-3".</summary>
    public static string DosyaAdi(string metin)
    {
        var harf = new Dictionary<char, char> { ['ç'] = 'c', ['ğ'] = 'g', ['ı'] = 'i', ['ö'] = 'o', ['ş'] = 's', ['ü'] = 'u' };
        var s = new string(metin.ToLower(new System.Globalization.CultureInfo("tr-TR"))
            .Select(c => harf.TryGetValue(c, out var y) ? y : c)
            .Select(c => char.IsAsciiLetterOrDigit(c) ? c : '-').ToArray());
        while (s.Contains("--")) s = s.Replace("--", "-");
        return s.Trim('-') is { Length: > 0 } t ? t : "masa";
    }
}
