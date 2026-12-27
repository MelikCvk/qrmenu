using Microsoft.AspNetCore.Mvc.RazorPages;
using QrMenu.Services;

namespace QrMenu.Pages.Yonetim;

/// <summary>Bir kez kurulan ayarların tek giriş sayfası: her biri durumu ile.</summary>
public class AyarlarModel(SistemEpostalari eposta, CeviriZinciri ceviri, PleskAyari plesk, HesapDeposu hesap, SistemAyarlari sistem, GoogleGirisi google, SmsAyari sms) : PageModel
{
    public bool GoogleHazir => google.Hazir;
    public bool SmsHazir => sms.Hazir;
    public bool DenemeAcik => sistem.DenemeAcik;
    public int DenemeGunu => sistem.DenemeGunu;
    public bool EpostaHazir { get; private set; }
    public bool CeviriHazir { get; private set; }
    public bool PleskHazir { get; private set; }
    public bool KurtarmaVar { get; private set; }

    public void OnGet()
    {
        EpostaHazir = eposta.Hazir;
        CeviriHazir = ceviri.Hazir;
        PleskHazir = plesk.Hazir;
        KurtarmaVar = hesap.YoneticiEpostasi().Length > 0;
    }
}
