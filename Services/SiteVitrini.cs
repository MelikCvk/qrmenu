namespace QrMenu.Services;

/// <summary>Ana sayfadaki tasarım vitrininde gösterilen şablonlar; görüntüler wwwroot/img/ana/t-{kod}-*.webp.</summary>
public static class SiteVitrini
{
    public sealed record Tasarim(string Kod, string Ad, string Kime);

    private static readonly (string Kod, string Kime)[] Secilenler =
    [
        ("vitrin", "Sade ve şık. Fotoğrafına güvenen her mekâna."),
        ("gece", "Dergi kapağı gibi. Fine dining, steakhouse ve bar için."),
        ("kart", "Canlı ve iri yazılı. Burger, döner ve pide için."),
        ("pastane", "Pudra pembe, el yazısı başlıklar. Pastane ve tatlıcı için."),
        ("tahta", "Tebeşir yazılı kara tahta. Köfteci ve esnaf lokantası için."),
        ("akdeniz", "Kartpostal havası. Balık, meze ve Ege mutfağı için."),
        ("neon", "Işıklı tabela gibi. Kokteyl bar ve gece mekânları için."),
        ("trattoria", "Kareli örtü ve fesleğen yeşili. Pizza ve makarna için."),
        ("meyhane", "Şişe etiketi gibi kapak. Meyhane ve balıkçı için."),
        ("kahvalti", "Uygulama gibi, bol fotoğraflı. Kahvaltı salonu ve kafe için."),
    ];

    public static readonly IReadOnlyList<Tasarim> Tasarimlar =
        [.. Secilenler.Select(x => new Tasarim(x.Kod, Tema.Sablonlar.First(s => s.Kod == x.Kod).Ad, x.Kime))];
}
