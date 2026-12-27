using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

public sealed class SiteTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "qrmenu-test-" + Guid.NewGuid().ToString("N"));
    private readonly Veritabani _db;
    private readonly SiteDeposu _site;

    public SiteTestleri()
    {
        _db = new Veritabani(new VeriYollari(_klasor));
        _db.Hazirla();
        _site = new SiteDeposu(_db);
    }

    [Fact]
    public void Kayit_yoksa_varsayilan_icerik_gelir_ve_gecerlidir()
    {
        var s = _site.Oku();
        Assert.Equal("QR Menü", s.MarkaAd);
        Assert.Equal(14, s.Bolumler.Count); // sürüm 6: beş görselli bölüm
        Assert.True(s.Bolumler[0].Demo);
        Assert.Null(Site.Denetle(Site.Varsayilan()));
    }

    [Fact]
    public void Kampanya_ve_fiyat_bolumleri_pasif_eklenir_ve_eski_icerige_bir_kez_gelir()
    {
        var s = Site.Varsayilan();
        var kampanya = s.Bolumler.Single(b => b.Tur == "kampanya");
        var fiyat = s.Bolumler.Single(b => b.Tur == "fiyatlar");
        Assert.False(kampanya.Gorunur);
        Assert.True(fiyat.Gorunur); // sürüm 4: gerçek paket fiyatlarıyla açık gelir
        Assert.DoesNotContain(fiyat.Ogeler, o => o.Fiyat == "₺000");
        Assert.True(fiyat.Ogeler.Count >= 2);

        // Eski sürüm içerik: bölümler bir kez eklenir, ikinci yükseltmede çoğalmaz
        s.Bolumler.RemoveAll(b => b.Tur is "kampanya" or "fiyatlar");
        s.SayfaSurumu = 2;
        Site.Yukselt(s);
        Site.Yukselt(s);
        Assert.Single(s.Bolumler, b => b.Tur == "kampanya");
        Assert.Single(s.Bolumler, b => b.Tur == "fiyatlar");
        Assert.Null(Site.Denetle(s));

        // Kullanıcı silerse geri gelmez
        s.Bolumler.RemoveAll(b => b.Tur == "kampanya");
        Site.Yukselt(s);
        Assert.DoesNotContain(s.Bolumler, b => b.Tur == "kampanya");
    }

    [Fact]
    public void Veri_sorumlusu_bos_kaydedilirse_varsayilan_kullanilir()
    {
        Assert.Equal(SiteIcerigi.VarsayilanVeriSorumlusu, _site.Oku().VeriSorumlusu);
        var s = _site.Kopya();
        s.VeriSorumlusu = "  ";
        Assert.Null(_site.Kaydet(s));
        Assert.Equal("Melik Çevik", _site.Oku().VeriSorumlusu);
        s = _site.Kopya();
        s.VeriSorumlusu = "Ayşe Yılmaz";
        Assert.Null(_site.Kaydet(s));
        Assert.Equal("Ayşe Yılmaz", _site.Oku().VeriSorumlusu);
    }

    [Fact]
    public void Kaydedilen_icerik_okunur_kopya_bagimsizdir_sifirla_doner()
    {
        var s = _site.Kopya();
        s.MarkaAd = "Yeni Marka";
        s.Bolumler.Add(Site.YeniBolum("sss"));
        Assert.Equal("QR Menü", _site.Oku().MarkaAd); // kopya önbelleği değiştirmez
        Assert.Null(_site.Kaydet(s));
        Assert.Equal("Yeni Marka", _site.Oku().MarkaAd);
        Assert.Equal("Yeni Marka", new SiteDeposu(_db).Oku().MarkaAd); // veritabanından da okunur
        Assert.Equal("sss", _site.Oku().Bolumler[^1].Tur);
        _site.Sifirla();
        Assert.Equal("QR Menü", _site.Oku().MarkaAd);
    }

    [Theory]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("JaVaScRiPt:alert(1)", false)]
    [InlineData("data:text/html,x", false)]
    [InlineData("//kotu.com", false)]
    [InlineData("/\\kotu.com", false)]
    [InlineData("vbscript:x", false)]
    [InlineData("", false)]
    [InlineData("/demo", true)]
    [InlineData("#nasil", true)]
    [InlineData("https://cevikpos.com/#iletisim", true)]
    [InlineData("mailto:bilgi@example.com", true)]
    [InlineData("tel:+90 555 000 00 00", true)]
    public void Yalnizca_guvenli_adresler_kabul_edilir(string adres, bool beklenen) =>
        Assert.Equal(beklenen, Site.GuvenliAdres(adres));

    [Fact]
    public void Kotu_adresli_icerik_kaydedilmez()
    {
        var s = _site.Kopya();
        s.UstBaglantilar.Add(new SiteBaglanti { Metin = "Tıkla", Adres = "javascript:alert(1)" });
        Assert.Contains("geçerli bir adres değil", _site.Kaydet(s));
        Assert.DoesNotContain(_site.Oku().UstBaglantilar, b => b.Adres.StartsWith("javascript"));
    }

    [Fact]
    public void Denetim_bos_satirlari_atar_sinirlari_ve_kurallari_uygular()
    {
        var s = Site.Varsayilan();
        s.UstBaglantilar.Add(new SiteBaglanti()); // boş satır
        var hero2 = Site.YeniBolum("hero");
        hero2.Demo = true; // ikinci canlandırma olmaz
        s.Bolumler.Add(hero2);
        var metin = Site.YeniBolum("metin");
        metin.Ogeler.Add(new SiteOge { Baslik = "x" }); // düz metinde öğe olmaz
        metin.Gorsel = "aaaaaaaaaaaaaaaaaaaaaaaa.jpg"; // düz metinde görsel olmaz
        metin.Kimlik = s.Bolumler[0].Kimlik; // çakışan kimlik yenilenir
        s.Bolumler.Add(metin);
        s.Renk = "pembe";
        s.Logo = "../../web.config";
        Assert.Null(Site.Denetle(s));
        Assert.Equal(6, s.UstBaglantilar.Count); // sürüm 6: "Tasarımlar" bağlantısı
        Assert.False(hero2.Demo);
        Assert.Empty(metin.Ogeler);
        Assert.Null(metin.Gorsel);
        Assert.NotEqual(s.Bolumler[0].Kimlik, metin.Kimlik);
        Assert.Equal("turuncu", s.Renk);
        Assert.Null(s.Logo);
    }

    [Fact]
    public void Ayni_capa_ve_gecersiz_capa_hata_verir()
    {
        var s = Site.Varsayilan();
        s.Bolumler[1].Capa = "nasil";
        s.Bolumler[2].Capa = "nasil";
        Assert.Contains("başka bir bölümde", Site.Denetle(s));
        s.Bolumler[2].Capa = "Boşluk var";
        Assert.Contains("yalnızca küçük harf", Site.Denetle(s));
    }

    [Fact]
    public void Uzun_metin_kirpilir_ve_hata_soylenir()
    {
        var s = Site.Varsayilan();
        s.MarkaAd = new string('a', 100);
        s.Bolumler.AddRange(Enumerable.Range(0, 30).Select(_ => Site.YeniBolum("metin")));
        var hata = Site.Denetle(s);
        Assert.Contains("Marka adı en fazla 40", hata);
        Assert.Contains($"En fazla {Site.AzamiBolum} bölüm", hata);
        Assert.Equal(40, s.MarkaAd.Length);
        Assert.Equal(Site.AzamiBolum, s.Bolumler.Count);
    }

    [Fact]
    public void Site_gorselleri_temizlikte_korunur()
    {
        var s = _site.Kopya();
        s.Logo = "abcdefghijklmnopqrstuvwx.png";
        Assert.Null(_site.Kaydet(s));
        Assert.Contains("abcdefghijklmnopqrstuvwx.png", SiteDeposu.Gorseller(_db));
    }

    [Theory]
    [InlineData("0532 123 45 67", "905321234567")]
    [InlineData("+90 (532) 123-45-67", "905321234567")]
    [InlineData("5321234567", "905321234567")]
    [InlineData("0090 532 123 45 67", "905321234567")]
    [InlineData("12345", null)]
    [InlineData("", null)]
    public void Numara_uluslararasi_bicime_cevrilir(string girdi, string? beklenen) =>
        Assert.Equal(beklenen, Site.UluslararasiNumara(girdi));

    [Fact]
    public void Whatsapp_belireci_numaraya_ya_da_iletisim_bolumune_gider()
    {
        var s = Site.Varsayilan();
        s.Whatsapp = "0532 123 45 67";
        s.WhatsappMesaji = "Merhaba & bilgi";
        Assert.Equal("https://wa.me/905321234567?text=Merhaba%20%26%20bilgi", Site.Coz(s, "whatsapp"));
        Assert.Equal("/giris", Site.Coz(s, "/giris"));
        s.Whatsapp = "";
        Assert.Equal("/#iletisim", Site.Coz(s, "whatsapp"));
        Assert.True(Site.GuvenliAdres("whatsapp"));
    }

    [Fact]
    public void Iletisim_ve_google_alanlari_denetlenir()
    {
        var s = Site.Varsayilan();
        s.GoogleDogrulama = "<meta name=\"google-site-verification\" content=\"AbC-12_x\" />";
        Assert.Null(Site.Denetle(s));
        Assert.Equal("AbC-12_x", s.GoogleDogrulama); // etiketin tamamı yapıştırılsa da kod alınır

        s.GoogleDogrulama = "\"><script>";
        s.Whatsapp = "abc";
        s.Eposta = "posta-degil";
        var hata = Site.Denetle(s);
        Assert.Contains("Google doğrulama", hata);
        Assert.Contains("WhatsApp numarası geçerli değil", hata);
        Assert.Contains("E-posta", hata);
    }

    [Fact]
    public void Varsayilan_rehber_sayfalari_gecerli_ve_cevikpos_baglantisi_yok()
    {
        var s = Site.Varsayilan();
        Assert.Null(Site.Denetle(s));
        Assert.Contains(s.Sayfalar!, x => x.Adres == "restoran-qr-menu");
        Assert.Contains(s.Bolumler, b => b.Tur == "iletisim" && b.Capa == "iletisim");
        Assert.Contains(s.Bolumler, b => b.Tur == "sss");
        var json = System.Text.Json.JsonSerializer.Serialize(s);
        Assert.DoesNotContain("cevikpos.com/#", json);
        Assert.DoesNotContain("https://cevikpos.com", json);
        // Bölüm kimlikleri sayfa içinde tekil kalmalı (yenilenmeden)
        foreach (var sf in s.Sayfalar!) Assert.Equal(sf.Bolumler.Count, sf.Bolumler.Select(b => b.Kimlik).Distinct().Count());
    }

    [Fact]
    public void Rehber_sayfasi_adresi_denetlenir()
    {
        var s = Site.Varsayilan();
        s.Sayfalar!.Add(new SiteSayfasi { Adres = "restoran-qr-menu", Ad = "Kopya" });
        Assert.Contains("iki sayfada", Site.Denetle(s));
        s.Sayfalar[^1].Adres = "../gizli";
        Assert.Contains("yalnızca küçük harf", Site.Denetle(s));
        s.Sayfalar[^1].Adres = "Yeni-Sayfa";
        Assert.Null(Site.Denetle(s));
        Assert.Equal("yeni-sayfa", s.Sayfalar[^1].Adres);
    }

    [Fact]
    public void Eski_kayit_yukseltilir_cevikpos_iletisimi_kendi_bolumune_doner()
    {
        var eski = Site.Varsayilan();
        eski.Sayfalar = null;
        eski.Whatsapp = eski.Telefon = "";
        eski.Bolumler.RemoveAll(b => b.Tur is "iletisim" or "sss");
        eski.UstBaglantilar[^1].Adres = "https://cevikpos.com/#iletisim";
        eski.AltBaglantilar = [new() { Metin = "cevikpos.com", Adres = "https://cevikpos.com", Stil = "metin" }];
        using (var b = _db.Ac())
        using (var k = b.CreateCommand())
        {
            k.CommandText = "INSERT INTO SiteIcerik (Ad, Json) VALUES ('tanitim', $j)";
            k.Parameters.AddWithValue("$j", System.Text.Json.JsonSerializer.Serialize(eski));
            k.ExecuteNonQuery();
        }

        var s = new SiteDeposu(_db).Oku();
        Assert.NotNull(s.Sayfalar);
        Assert.Equal("whatsapp", s.UstBaglantilar[^1].Adres);
        Assert.DoesNotContain(s.AltBaglantilar, x => x.Adres.Contains("cevikpos.com"));
        Assert.Contains(s.AltBaglantilar, x => x.Adres == "/#iletisim");
        var iletisim = s.Bolumler.FindIndex(x => x.Tur == "iletisim");
        Assert.True(iletisim >= 0 && iletisim < s.Bolumler.FindLastIndex(x => x.Tur == "cagri")); // çağrı bandından önce
        Assert.NotEmpty(s.Whatsapp);
        Assert.Null(Site.Denetle(s));
    }

    [Fact]
    public void Yeni_hazir_sayfalar_bir_kez_eklenir_silinen_geri_gelmez()
    {
        var s = Site.Varsayilan();
        s.SayfaSurumu = 1;
        s.Sayfalar!.RemoveAll(x => x.Adres is "dijital-menu" or "otel-qr-menu");
        Site.Yukselt(s);
        Assert.Contains(s.Sayfalar, x => x.Adres == "dijital-menu");
        Assert.Contains(s.Sayfalar, x => x.Adres == "otel-qr-menu");
        Assert.Equal(1, s.Sayfalar.Count(x => x.Adres == "qr-kod-menu-olusturma"));
        Assert.Equal(Site.GuncelSayfaSurumu, s.SayfaSurumu);
        Assert.Null(Site.Denetle(s));

        s.Sayfalar.RemoveAll(x => x.Adres == "dijital-menu"); // yönetici sildi
        Site.Yukselt(s);
        Assert.DoesNotContain(s.Sayfalar, x => x.Adres == "dijital-menu");
    }

    [Fact]
    public void Surum5_yirmi_dil_yeni_kartlar_ve_yazilar_bir_kez()
    {
        var s = Site.Varsayilan();
        // Sürüm 6 bu bölümü gizler; burada yalnız Sürüm 5'in kartları sınanıyor
        s.Bolumler.Single(b => b.Tur == "vitrin").Capa = "";
        var oz = s.Bolumler.Single(b => b.Tur == "ozellikler" && b.Ogeler.Any(o => o.Baslik == "🌍 20 dilde menü"));
        oz.Capa = "ozellikler";
        Assert.Equal(12, oz.Ogeler.Count);
        Assert.Contains(s.Sayfalar!, x => x.Adres == "kagit-menu-maliyeti");
        Assert.Contains(s.AltBaglantilar, b => b.Adres == "/hesapla");
        // Sürüm 4'teki kayıt: yönetici dil kartını kendi yazmışsa dokunulmaz
        oz.Ogeler.RemoveAll(o => o.Baslik.StartsWith("🖼️") || o.Baslik.StartsWith("🔗") || o.Baslik.StartsWith("🎨 Kendi") || o.Baslik.StartsWith("🔐"));
        oz.Ogeler.First(o => o.Baslik.StartsWith("🌍")).Metin = "Benim dil metnim";
        s.Sayfalar!.RemoveAll(x => x.Adres is "kagit-menu-maliyeti" or "cok-dilli-menu" or "menu-fiyat-guncelleme");
        s.SayfaSurumu = 4;
        Site.Yukselt(s);
        Site.Yukselt(s);
        Assert.Equal("Benim dil metnim", oz.Ogeler.First(o => o.Baslik.StartsWith("🌍")).Metin);
        Assert.Equal(12, oz.Ogeler.Count);
        Assert.Single(s.Sayfalar!, x => x.Adres == "cok-dilli-menu");
        Assert.Single(s.AltBaglantilar, b => b.Adres == "/hesapla");
        Assert.Null(Site.Denetle(s));
    }

    [Fact]
    public void Surum4_bir_kez_uygulanir_yoneticinin_metnine_dokunmaz()
    {
        // Sürüm 3 içerik: yönetici fiyatları kendi yazmış, hero'yu değiştirmiş
        var s = Site.Varsayilan();
        s.Bolumler.RemoveAll(b => b.Capa == "ozellikler");
        s.UstBaglantilar.RemoveAll(b => b.Adres == "#fiyatlar");
        s.Sayfalar!.RemoveAll(x => x.Adres is "qr-menu-siparis" or "bar-meyhane-qr-menu");
        var fiyat = s.Bolumler.Single(b => b.Tur == "fiyatlar");
        fiyat.Ogeler[0].Fiyat = "₺750";
        fiyat.Gorunur = false;
        s.Bolumler[0].Aciklama = "Benim metnim";
        var sss = s.Bolumler.Single(b => b.Capa == "sss");
        var sssSayisi = sss.Ogeler.Count;
        s.SayfaSurumu = 3;

        Site.Yukselt(s);
        Site.Yukselt(s);
        Assert.Single(s.Bolumler, b => b.Capa == "ozellikler");
        Assert.Equal("₺750", fiyat.Ogeler[0].Fiyat);   // yöneticinin fiyatı korunur
        Assert.False(fiyat.Gorunur);                   // kapalı bıraktıysa kapalı kalır
        Assert.DoesNotContain(s.UstBaglantilar, b => b.Adres == "#fiyatlar"); // fiyat bölümü gizliyken menüye eklenmez
        Assert.Equal("Benim metnim", s.Bolumler[0].Aciklama);
        Assert.Equal(sssSayisi, sss.Ogeler.Count);     // sorular zaten var: çoğalmaz
        Assert.Contains(s.Sayfalar, x => x.Adres == "qr-menu-siparis");
        Assert.Null(Site.Denetle(s));

        s.Bolumler.RemoveAll(b => b.Capa == "ozellikler"); // yönetici sildi
        Site.Yukselt(s);
        Assert.DoesNotContain(s.Bolumler, b => b.Capa == "ozellikler");
    }

    [Fact]
    public void Surum6_gorselli_bolumler_bir_kez_eklenir_eski_yazi_bolumleri_gizlenir()
    {
        var s = Site.Varsayilan();
        Assert.Equal(["hero", "rakamlar", "akis", "ekranlar", "tasarimlar", "vitrin", "fiyatlar", "sss", "iletisim", "cagri"],
            s.Bolumler.Where(b => b.Gorunur).Select(b => b.Tur));
        Assert.Equal(3, s.Bolumler.Count(b => !b.Gorunur && b.Tur is "adimlar" or "ozellikler"));
        Assert.Null(Site.Denetle(s));
        Assert.All(s.Bolumler.Single(b => b.Tur == "akis").Ogeler, o => Assert.NotEqual("", o.Simge)); // Denetle geçerli görseli silmez
        var tumu = System.Text.Json.JsonSerializer.Serialize(s, new System.Text.Json.JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
        Assert.DoesNotContain("33 tasarım", tumu);
        Assert.Contains($"{Tema.Sablonlar.Count} hazır tasarım", tumu); // yazılan sayı gerçek tasarım sayısı

        s.Bolumler.RemoveAll(b => b.Tur == "vitrin"); // yönetici sildi: geri gelmez
        Site.Yukselt(s);
        Assert.DoesNotContain(s.Bolumler, b => b.Tur == "vitrin");
    }

    [Fact]
    public void Surum6_yoneticinin_duzenledigi_bolume_ve_metne_dokunmaz()
    {
        var s = Site.Varsayilan();
        // Sürüm 5 hâline dön
        s.Bolumler.RemoveAll(b => b.Tur is "rakamlar" or "akis" or "ekranlar" or "tasarimlar" or "vitrin");
        foreach (var b in s.Bolumler) b.Gorunur = true;
        var adim = s.Bolumler.Single(b => b.Tur == "adimlar");
        (adim.Capa, adim.Ogeler[0].Metin) = ("nasil", "Benim adımım");
        var hero = s.Bolumler[0];
        hero.Baslik = "Benim başlığım";
        s.SayfaSurumu = 5;
        Site.Yukselt(s);
        Assert.True(adim.Gorunur);
        Assert.Equal("nasil", adim.Capa);
        Assert.Equal("Benim adımım", adim.Ogeler[0].Metin);
        Assert.Equal("Benim başlığım", hero.Baslik);
        Assert.Equal("", s.Bolumler.Single(b => b.Tur == "akis").Capa); // çapa çakışmaz
        Assert.Null(Site.Denetle(s));
    }

    [Fact]
    public void Vitrindeki_her_tasarimin_ve_kartin_goruntusu_var()
    {
        var kok = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(kok, "QrMenu.csproj"))) kok = Path.GetDirectoryName(kok)!;
        foreach (var t in SiteVitrini.Tasarimlar)
            foreach (var ek in new[] { "kapak", "menu", "k" })
                Assert.True(File.Exists(Path.Combine(kok, "wwwroot", "img", "ana", $"t-{t.Kod}-{ek}.webp")), t.Kod + "-" + ek);
        var cizimler = File.ReadAllText(Path.Combine(kok, "Pages", "Shared", "_SiteGorsel.cshtml"));
        Assert.All(Site.OgeGorselleri, g => Assert.Contains($"case \"{g.Kod}\":", cizimler));
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_klasor, true); } catch (IOException) { }
    }
}
