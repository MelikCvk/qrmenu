using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Yonetim;

public class CikisModel : PageModel
{
    public IActionResult OnGet() => Redirect("/yonetim");

    public async Task<IActionResult> OnPostAsync()
    {
        await HttpContext.SignOutAsync(Oturum.Yonetim);
        return Redirect("/yonetim/giris");
    }
}
