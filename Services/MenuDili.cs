namespace QrMenu.Services;

/// <param name="Kod">ISO 639-1 kodu; adreste ?dil= ile gelir ve çeviri servislerine gider.</param>
/// <param name="Ad">Panelde görünen Türkçe adı.</param>
/// <param name="Yerel">Misafirin dil seçicisinde gördüğü kendi adı.</param>
/// <param name="Sag">Sağdan sola yazılır.</param>
public sealed record DilBilgisi(string Kod, string Ad, string Yerel, bool Sag = false);

/// <summary>
/// Menünün ek dilleri. İngilizce eskisi gibi ayrı açılır (Isletme.Ingilizce, *En sütunları, elle düzeltilebilir);
/// buradaki diller işletmenin seçimine bağlıdır (Isletme.EkDiller: "ar,ru") ve otomatik çevrilir.
/// </summary>
public static class MenuDili
{
    public static readonly IReadOnlyList<DilBilgisi> Liste =
    [
        new("ar", "Arapça", "العربية", true),
        new("ru", "Rusça", "Русский"),
        new("de", "Almanca", "Deutsch"),
        new("fr", "Fransızca", "Français"),
        new("es", "İspanyolca", "Español"),
        new("it", "İtalyanca", "Italiano"),
        new("fa", "Farsça", "فارسی", true),
        new("zh", "Çince", "中文"),
        new("uk", "Ukraynaca", "Українська"),
        new("pl", "Lehçe", "Polski"),
        new("nl", "Felemenkçe", "Nederlands"),
        new("pt", "Portekizce", "Português"),
        new("el", "Yunanca", "Ελληνικά"),
        new("bg", "Bulgarca", "Български"),
        new("ro", "Rumence", "Română"),
        new("az", "Azerice", "Azərbaycan"),
        new("ja", "Japonca", "日本語"),
        new("ko", "Korece", "한국어"),
    ];

    public static DilBilgisi? Bul(string? kod) => Liste.FirstOrDefault(d => d.Kod == kod);

    /// <summary>Kayıttaki dilleri listedeki sırayla döndürür; bilinmeyen kodu atar.</summary>
    public static IReadOnlyList<string> Coz(string? kayit)
    {
        if (string.IsNullOrWhiteSpace(kayit)) return [];
        var kume = kayit.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet();
        return Liste.Where(d => kume.Contains(d.Kod)).Select(d => d.Kod).ToList();
    }

    public static string Temizle(IEnumerable<string?>? kodlar) =>
        string.Join(",", Coz(string.Join(",", (kodlar ?? []).Where(k => k is not null))));

    public static bool SagdanMi(string dil) => Bul(dil)?.Sag == true;

    /// <summary>Azure Translator dil kodu (Çince yalnızca basitleştirilmiş yazıyla).</summary>
    public static string AzureKodu(string dil) => dil == "zh" ? "zh-Hans" : dil;

    /// <summary>MyMemory dil kodu.</summary>
    public static string MyMemoryKodu(string dil) => dil == "zh" ? "zh-CN" : dil;

    /// <summary>Claude talimatındaki dil adı.</summary>
    public static string IngilizceAdi(string dil) => dil switch
    {
        "en" => "English", "ar" => "Arabic (Modern Standard)", "ru" => "Russian", "de" => "German", "fr" => "French",
        "es" => "Spanish", "it" => "Italian", "fa" => "Persian (Farsi)", "zh" => "Simplified Chinese",
        "uk" => "Ukrainian", "pl" => "Polish", "nl" => "Dutch", "pt" => "Portuguese", "el" => "Greek", "bg" => "Bulgarian",
        "ro" => "Romanian", "az" => "Azerbaijani", "ja" => "Japanese", "ko" => "Korean", _ => dil,
    };
}
