using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Panel;

/// <summary>İşletme paneli sayfalarının ortak tabanı: oturumdaki işletme ve tek seferlik mesajlar.</summary>
public abstract class PanelSayfasi : PageModel
{
    protected long IsletmeId => Oturum.IsletmeId(User);
    public bool Demo => Oturum.DemoBitis(User) is not null;

    /// <summary>Oturumdaki işletmedeki rol. Yönetici, demo ve Örnek Kafe oturumları sahip sayılır.</summary>
    public string Rol => _rol ??= PanelYetki.Rol(HttpContext);
    private string? _rol;
    public bool Sahip => Rol == EkipDeposu.Sahip;

    public string? Mesaj => TempData["Mesaj"] as string;
    public string? Hata { get; protected set; }

    protected void MesajVer(string mesaj) => TempData["Mesaj"] = mesaj;

    protected void SonucVer(string? hata, string basariMesaji)
    {
        if (hata is null) MesajVer(basariMesaji);
        else TempData["Hata"] = hata;
    }

    public string? TasinanHata => TempData["Hata"] as string;

    /// <summary>[SahipGerekli] sayfalar (ödeme, ekip) müdüre kapalı: özete yönlendirilir.</summary>
    public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        if (GetType().IsDefined(typeof(SahipGerekliAttribute), true) && User.Identity?.IsAuthenticated == true && !Sahip)
        {
            TempData["Hata"] = "Bu sayfayı yalnız işletme sahibi açabilir.";
            context.Result = new RedirectResult("/panel");
            return;
        }
        base.OnPageHandlerExecuting(context);
    }

    /// <summary>Panelde bir şey kaydedildi: eksik İngilizceler arka planda kendiliğinden çevrilsin.</summary>
    public override void OnPageHandlerExecuted(PageHandlerExecutedContext context)
    {
        if (HttpMethods.IsPost(Request.Method) && context.Exception is null && !Demo && User.Identity?.IsAuthenticated == true)
            HttpContext.RequestServices.GetService<CeviriKuyrugu>()?.Durt(IsletmeId);
        base.OnPageHandlerExecuted(context);
    }
}

/// <summary>Yalnız işletme sahibinin açabileceği panel sayfası.</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class SahipGerekliAttribute : Attribute;

public static class PanelYetki
{
    public static string Rol(HttpContext http)
    {
        var u = http.User;
        if (u.Identity?.IsAuthenticated != true || u.FindFirst("isletme") is null) return "";
        if (Oturum.YoneticiMi(u) || Oturum.OrnekMi(u) || Oturum.DemoBitis(u) is not null) return EkipDeposu.Sahip;
        return http.RequestServices.GetRequiredService<EkipDeposu>().Rol(Oturum.KullaniciId(u), Oturum.IsletmeId(u)) ?? "";
    }
}
