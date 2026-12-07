using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Panel;

public class CikisModel : PageModel
{
    public IActionResult OnGet() => Redirect("/panel");

    public async Task<IActionResult> OnPostAsync()
    {
        await HttpContext.SignOutAsync(Oturum.Panel);
        return Redirect("/giris");
    }
}
