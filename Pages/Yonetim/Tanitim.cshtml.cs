using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Yonetim;

/// <summary>Tanıtım e-postası: yalnız onay verenlere gider; liste CSV olarak dış araca da aktarılabilir.</summary>
public class TanitimModel(TanitimIzni izin, TanitimGonderimi gonderim, SistemEpostalari eposta) : PageModel
{
    public IReadOnlyList<IzinliKisi> Izinliler { get; private set; } = [];
    public int Toplam { get; private set; }
    public bool EpostaHazir => eposta.Hazir;
    public TanitimGonderimi Gonderim => gonderim;
    [BindProperty] public string Konu { get; set; } = "";
    [BindProperty] public string Metin { get; set; } = "";
    [BindProperty] public string DugmeYazi { get; set; } = "";
    [BindProperty] public string DugmeAdres { get; set; } = "";
    [BindProperty] public string DenemeAdresi { get; set; } = "";
    public string? Hata { get; private set; }
    public string? Mesaj => TempData["Mesaj"] as string;

    public void OnGet() => Doldur();

    private void Doldur() { Izinliler = izin.Izinliler(); Toplam = izin.ToplamKullanici(); }

    public IActionResult OnGetCsv() => File(izin.Csv(), "text/csv; charset=utf-8", $"tanitim-izinli-{DateTime.UtcNow:yyyyMMdd}.csv");

    public async Task<IActionResult> OnPostDeneme()
    {
        Doldur();
        if (!eposta.Hazir) { Hata = "Önce Ayarlar → E-posta gönderimini kurun."; return Page(); }
        if ((Hata = TanitimGonderimi.Denetle(Konu, Metin, DugmeYazi, DugmeAdres)) is not null) return Page();
        if (!System.Net.Mail.MailAddress.TryCreate(DenemeAdresi.Trim(), out _)) { Hata = "Deneme için geçerli bir e-posta yazın."; return Page(); }
        try { await eposta.Tanitim(DenemeAdresi.Trim(), "Deneme Alıcısı", Konu, Metin, DugmeYazi, DugmeAdres, "deneme"); }
        catch (Exception ex) { Hata = "Gönderilemedi: " + ex.Message; return Page(); }
        TempData["Mesaj"] = $"Deneme e-postası {DenemeAdresi.Trim()} adresine gönderildi. Kontrol edip beğendiyseniz hepsine gönderin.";
        TempData["Taslak"] = System.Text.Json.JsonSerializer.Serialize(new[] { Konu, Metin, DugmeYazi, DugmeAdres, DenemeAdresi });
        return RedirectToPage();
    }

    public IActionResult OnPostGonder()
    {
        Doldur();
        if (!eposta.Hazir) { Hata = "Önce Ayarlar → E-posta gönderimini kurun."; return Page(); }
        if ((Hata = TanitimGonderimi.Denetle(Konu, Metin, DugmeYazi, DugmeAdres)) is not null) return Page();
        if (Izinliler.Count == 0) { Hata = "Henüz onay veren işletme yok."; return Page(); }
        if (!gonderim.Baslat(Konu, Metin, DugmeYazi, DugmeAdres)) { Hata = "Bir gönderim zaten sürüyor; bitince tekrar deneyin."; return Page(); }
        TempData["Mesaj"] = $"Gönderim başladı: {Izinliler.Count} kişiye saniyede bir e-posta gidiyor. Sayfayı yenileyerek izleyebilirsiniz.";
        return RedirectToPage();
    }

    /// <summary>Deneme gönderiminden sonra form dolu kalsın.</summary>
    public void TaslakYukle()
    {
        if (TempData.Peek("Taslak") is string t && System.Text.Json.JsonSerializer.Deserialize<string[]>(t) is { Length: 5 } d)
            (Konu, Metin, DugmeYazi, DugmeAdres, DenemeAdresi) = (d[0], d[1], d[2], d[3], d[4]);
    }
}
