using Microsoft.AspNetCore.Mvc;
using QrMenu.Services;

namespace QrMenu.Pages.Panel;

/// <summary>Birden çok işletmesi (şube) olan kullanıcı burada işletmeler arasında geçer.</summary>
public class IsletmelerModel(EkipDeposu ekip, HesapDeposu hesap) : PanelSayfasi
{
    public IReadOnlyList<UyeIsletmesi> Liste { get; private set; } = [];
    public long Secili => IsletmeId;

    public void OnGet() => Liste = Demo ? [] : ekip.Isletmeleri(Oturum.KullaniciId(User));

    public async Task<IActionResult> OnPostAsync(long isletme)
    {
        if (Demo || Oturum.YoneticiMi(User)) return Redirect("/panel");
        var kid = Oturum.KullaniciId(User);
        if (ekip.Isletmeleri(kid).All(x => x.IsletmeId != isletme)) return RedirectToPage();
        if (hesap.IdIleBul(kid, out _) is not { } k) return Redirect("/giris");
        ekip.VarsayilanYap(kid, isletme);
        await Oturum.IsletmeGirisi(HttpContext, k with { IsletmeId = isletme }, hatirla: true);
        return Redirect("/panel");
    }
}
