using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Panel;

/// <summary>İşletme paneli sayfalarının ortak tabanı: oturumdaki işletme ve tek seferlik mesajlar.</summary>
public abstract class PanelSayfasi : PageModel
{
    protected long IsletmeId => Oturum.IsletmeId(User);
    public bool Demo => Oturum.DemoBitis(User) is not null;

    public string? Mesaj => TempData["Mesaj"] as string;
    public string? Hata { get; protected set; }

    protected void MesajVer(string mesaj) => TempData["Mesaj"] = mesaj;

    protected void SonucVer(string? hata, string basariMesaji)
    {
        if (hata is null) MesajVer(basariMesaji);
        else TempData["Hata"] = hata;
    }

    public string? TasinanHata => TempData["Hata"] as string;
}
