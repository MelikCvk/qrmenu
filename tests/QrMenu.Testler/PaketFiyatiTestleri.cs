using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

/// <summary>Ana sayfadaki paket kartları fiyatı Ödemeler'deki fiyattan alır; elle yazılmış fiyat olduğu gibi kalır.</summary>
public sealed class PaketFiyatiTestleri
{
    private static readonly OdemeBilgisi Bilgi = new(false, 550_00, 5_899_00, "", "", "", "");

    [Fact]
    public void Isaret_ve_eski_hazir_yazilar_odeme_fiyatini_gosterir()
    {
        Assert.Equal("₺550", PaketFiyati.Tutar(new SiteOge { Fiyat = "{aylik}", Donem = "/ ay" }, Bilgi));
        Assert.Equal("₺5.899", PaketFiyati.Tutar(new SiteOge { Fiyat = "{yillik}", Donem = "/ yıl" }, Bilgi));
        Assert.Equal("₺550", PaketFiyati.Tutar(new SiteOge { Fiyat = "₺500", Donem = "/ ay" }, Bilgi));
        Assert.Equal("₺5.899", PaketFiyati.Tutar(new SiteOge { Fiyat = "₺4.990", Donem = "/ yıl" }, Bilgi));
        Assert.Equal("₺999", PaketFiyati.Tutar(new SiteOge { Fiyat = "₺999", Donem = "/ ay" }, Bilgi)); // elle yazılan kalır
    }

    [Fact]
    public void Kazanc_satiri_gercek_fiyattan_hesaplanir_yoksa_gizlenir()
    {
        var o = new SiteOge { Fiyat = "₺4.990", Donem = "/ yıl", Metin = "Aylık paketteki her şey\nYaklaşık 2 ay bedava" };
        Assert.Equal(["Aylık paketteki her şey", "Yaklaşık 1 ay bedava (₺701 kazanç)"], PaketFiyati.Maddeler(o, Bilgi));
        var pahali = Bilgi with { Yillik = 7_000_00 };
        Assert.Equal(["Aylık paketteki her şey"], PaketFiyati.Maddeler(o, pahali));
    }
}
