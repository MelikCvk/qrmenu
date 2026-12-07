using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Panel;

public class CikisModel(DemoPanel demo) : PageModel
{
    public IActionResult OnGet() => Redirect("/panel");

    public async Task<IActionResult> OnPostAsync()
    {
        // Demo panelden çıkış: kopyayı sil, her şey ilk haline dönsün
        var demoydu = Oturum.DemoBitis(User) is not null;
        if (demoydu) demo.Sil(Oturum.IsletmeId(User));
        await HttpContext.SignOutAsync(Oturum.Panel);
        return Redirect(demoydu ? "/demo?bitti=1" : "/giris");
    }
}
