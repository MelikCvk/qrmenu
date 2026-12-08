using Microsoft.AspNetCore.Mvc;
using QrMenu.Services;

namespace QrMenu.Pages.Panel;

public class KampanyalarModel(PanelDeposu panel) : PanelSayfasi
{
    public IReadOnlyList<Kampanya> Liste { get; private set; } = [];

    public void OnGet() => Liste = panel.Kampanyalar(IsletmeId);

    public IActionResult OnPostTasi(long id, int yon)
    {
        panel.KampanyaTasi(IsletmeId, id, yon);
        return RedirectToPage();
    }
}
