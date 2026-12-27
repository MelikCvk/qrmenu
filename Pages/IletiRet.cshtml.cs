using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages;

/// <summary>Tanıtım e-postasındaki "abonelikten çık" bağlantısı. Bağlantı tarayıcıları GET ile açabildiği için ret POST ile yapılır.</summary>
[IgnoreAntiforgeryToken] // kod kendisi kanıttır; e-posta istemcilerinin tek tıkla ret isteği de çalışsın
public class IletiRetModel(TanitimIzni tanitim) : PageModel
{
    [BindProperty(SupportsGet = true, Name = "k")] public string Kod { get; set; } = "";
    public bool Gecerli { get; private set; }
    public bool Tamam { get; private set; }

    public void OnGet() => Gecerli = tanitim.RetCoz(Kod) is not null;

    public IActionResult OnPost()
    {
        if (tanitim.RetCoz(Kod) is not { } id) return Page();
        tanitim.Ayarla(id, false, "eposta", Oturum.Ip(HttpContext));
        Gecerli = Tamam = true;
        return Page();
    }
}
