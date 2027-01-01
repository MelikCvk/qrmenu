namespace QrMenu.Pages;

// Menü kapağındaki iletişim simgeleri (çizgi; rengi bulunduğu yerin yazı rengini alır).
// Gerçek menü ve ana sayfadaki telefon canlandırması aynı simgeleri kullanır.
public static class MenuIkonlari
{
    public static readonly IReadOnlyDictionary<string, string> Yollar = new Dictionary<string, string>
    {
        ["instagram"] = "<rect x=\"3\" y=\"3\" width=\"18\" height=\"18\" rx=\"5\"/><circle cx=\"12\" cy=\"12\" r=\"4\"/><path d=\"M17.5 6.5h.01\"/>",
        ["whatsapp"] = "<path d=\"M3.5 20.5l1.3-4.3A8.5 8.5 0 1 1 8 19.4z\"/><path d=\"M9 8.6c0 3.2 3.2 6.4 6.4 6.4l1.1-1.3-1.8-.9-.9.8c-1.2-.5-2.3-1.6-2.8-2.8l.8-.9-.9-1.8z\"/>",
        ["telefon"] = "<path d=\"M5 4h4l2 5-2.5 1.5a11 11 0 0 0 5 5L15 13l5 2v4a2 2 0 0 1-2 2A16 16 0 0 1 3 6a2 2 0 0 1 2-2\"/>",
        ["konum"] = "<path d=\"M12 21s-7-6.2-7-11.5a7 7 0 0 1 14 0C19 14.8 12 21 12 21z\"/><circle cx=\"12\" cy=\"9.5\" r=\"2.5\"/>",
        ["wifi"] = "<path d=\"M2 8.8a15 15 0 0 1 20 0M5 12.6a10 10 0 0 1 14 0M8.5 16.3a5 5 0 0 1 7 0\"/><path d=\"M12 20h.01\"/>",
        ["rezervasyon"] = "<rect x=\"3\" y=\"5\" width=\"18\" height=\"16\" rx=\"2\"/><path d=\"M16 3v4M8 3v4M3 10h18M9 15l2 2 4-4\"/>",
    };

    // Kapakta gösterilecek düğmelerin sırası, menüdeki Baglantilar() ile aynı.
    public static IEnumerable<string> Kapakta(Services.IletisimBilgisi b)
    {
        if (b.Instagram.Length > 0) yield return "instagram";
        if (b.Whatsapp.Length > 0) yield return "whatsapp";
        if (b.Telefon.Length > 0) yield return "telefon";
        if (b.Harita.Length > 0) yield return "konum";
        if (b.WifiAd.Length > 0) yield return "wifi";
    }
}
