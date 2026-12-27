using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages;

/// <summary>İşletme sahibi, panelde doğruladığı cep telefonuna gelen SMS koduyla girer.</summary>
public class GirisTelefonModel(TelefonGirisi telefon, HesapDeposu hesap, GirisSiniri sinir) : PageModel
{
    [BindProperty] public string Telefon { get; set; } = "";
    [BindProperty] public string Kod { get; set; } = "";
    /// <summary>Kod gönderildi: ikinci adım (kod yazma) gösterilir.</summary>
    public bool KodAdimi { get; private set; }
    public string? Hata { get; private set; }
    public string? Bilgi { get; private set; }

    public IActionResult OnGet() => telefon.Hazir ? Page() : NotFound();

    public async Task<IActionResult> OnPostKod(CancellationToken iptal)
    {
        if (!telefon.Hazir) return NotFound();
        var ip = Oturum.Ip(HttpContext);
        if (sinir.Sinir.KilitliMi(ip)) { Hata = "Çok fazla hatalı deneme. 15 dakika sonra tekrar deneyin."; return Page(); }
        if (TelefonGirisi.Temizle(Telefon, out var no) is { } th) { Hata = th; return Page(); }
        if (await telefon.KodGonder(TelefonGirisi.AmacGiris, no, null, ip, iptal) is { } h) { Hata = h; return Page(); }
        (Telefon, KodAdimi) = (TelefonGirisi.Goster(no), true);
        Bilgi = $"{TelefonGirisi.Maskele(no)} numarası bir hesapta kayıtlıysa 6 haneli kodu SMS ile gönderdik.";
        return Page();
    }

    public async Task<IActionResult> OnPostGiris()
    {
        if (!telefon.Hazir) return NotFound();
        var ip = Oturum.Ip(HttpContext);
        KodAdimi = true;
        if (sinir.Sinir.KilitliMi(ip)) { Hata = "Çok fazla hatalı deneme. 15 dakika sonra tekrar deneyin."; return Page(); }
        if (TelefonGirisi.Temizle(Telefon, out var no) is not null) { KodAdimi = false; Hata = "Telefon numarasını yeniden yazın."; return Page(); }
        if (telefon.KodDogrula(TelefonGirisi.AmacGiris, no, Kod) is not { } id)
        {
            sinir.Sinir.Hata(ip);
            Hata = "Kod hatalı ya da süresi dolmuş. Yeniden kod isteyebilirsiniz.";
            return Page();
        }
        var k = hesap.IdIleBul(id, out var askida);
        if (askida) { Hata = "İşletmenizin hesabı askıya alınmış. Lütfen bizimle iletişime geçin."; return Page(); }
        if (k is null) { Hata = "Hesap bulunamadı."; return Page(); }
        sinir.Sinir.Temizle(ip);
        await Oturum.IsletmeGirisi(HttpContext, k, hatirla: true);
        return Redirect("/panel");
    }
}
