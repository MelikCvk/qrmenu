namespace QrMenu.Services;

/// <summary>Panellerde ortak metin biçimleri.</summary>
public static class Gorunum
{
    private static readonly TimeZoneInfo Turkiye =
        TimeZoneInfo.TryFindSystemTimeZoneById("Europe/Istanbul", out var tz) ? tz
        : TimeZoneInfo.TryFindSystemTimeZoneById("Turkey Standard Time", out tz) ? tz
        : TimeZoneInfo.CreateCustomTimeZone("TRT", TimeSpan.FromHours(3), "TRT", "TRT");

    public static string Tarih(long? ms) => ms is null ? "—"
        : TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeMilliseconds(ms.Value), Turkiye).ToString("d MMM yyyy HH:mm", new System.Globalization.CultureInfo("tr-TR"));

    public static string DurumAdi(string durum) => durum switch
    {
        IsletmeDurumu.Aktif => "Aktif",
        IsletmeDurumu.KayitBekliyor => "Kayıt bekliyor",
        IsletmeDurumu.Askida => "Askıda",
        _ => durum
    };

    /// <summary>"7" → "Masa 7"; "Bahçe 3" olduğu gibi kalır.</summary>
    public static string MasaEtiketi(string ad) => ad.Length > 0 && ad.All(char.IsDigit) ? $"Masa {ad}" : ad;

    /// <summary>İsteğin geldiği adresle tam bağlantı: https://qrmenu.cevikpos.com/kayit?...</summary>
    public static string TamAdres(HttpRequest r, string yol) => $"{r.Scheme}://{r.Host.ToUriComponent()}{yol}";

    // Yayındaki özel alan adı varsa onunla, yoksa ana adresle (basılı QR'lar bunlardan üretilir)
    public static string MenuAdresi(HttpRequest r, Isletme i) =>
        i.OzelAlan is { } a ? $"https://{a}/" : TamAdres(r, "/" + i.Slug);

    public static string MasaAdresi(HttpRequest r, Isletme i, string masaAnahtari) =>
        i.OzelAlan is { } a ? $"https://{a}/m/{masaAnahtari}" : TamAdres(r, $"/{i.Slug}/m/{masaAnahtari}");

    public static string GarsonAdresi(HttpRequest r, Isletme i) =>
        i.OzelAlan is { } a ? $"https://{a}/garson#{i.GarsonAnahtari}" : TamAdres(r, $"/garson/{i.Slug}#{i.GarsonAnahtari}");
}
