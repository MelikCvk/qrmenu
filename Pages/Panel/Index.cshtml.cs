using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Panel;

/// <summary>İşletme panelinin giriş sayfası. Menü düzenleme, masalar ve QR bir sonraki adımda buraya eklenecek.</summary>
public class IndexModel(MenuDeposu menu, Istatistik istatistik) : PanelSayfasi
{
    public Isletme Isletme { get; private set; } = null!;
    public IReadOnlyList<Masa> Masalar { get; private set; } = [];
    public int UrunSayisi { get; private set; }
    public bool Hosgeldin { get; private set; }
    public IstatistikRaporu Rapor { get; private set; } = null!;

    public IActionResult OnGet()
    {
        if (menu.IsletmeBul(Oturum.IsletmeId(User)) is not { } i) return Redirect("/giris");
        Isletme = i;
        Masalar = menu.Masalar(i.Id);
        UrunSayisi = menu.Menu(i.Id).Sum(k => k.Urunler.Count);
        Hosgeldin = TempData["Hosgeldin"] is true;
        Rapor = istatistik.Rapor(i.Id);
        return Page();
    }
}
