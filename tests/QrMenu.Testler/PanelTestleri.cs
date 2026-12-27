using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

public sealed class PanelTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "qrmenu-test-" + Guid.NewGuid().ToString("N"));
    private readonly PanelDeposu _panel;
    private readonly MenuDeposu _menu;
    private readonly long _a, _b; // iki ayrı işletme

    public PanelTestleri()
    {
        var zaman = new FakeTimeProvider(new DateTimeOffset(2026, 12, 7, 9, 0, 0, TimeSpan.Zero));
        var yollar = new VeriYollari(_klasor);
        var db = new Veritabani(yollar);
        db.Hazirla();
        var hesap = new HesapDeposu(db, yollar, zaman, NullLogger<HesapDeposu>.Instance);
        _panel = new PanelDeposu(db);
        _menu = new MenuDeposu(db);
        long Kur(string slug, string eposta)
        {
            var (id, anahtar) = hesap.IsletmeEkle(slug, slug, out _)!.Value;
            hesap.KayitOl(anahtar, "Ad Soyad", eposta, "guclu-sifre-123");
            return id;
        }
        _a = Kur("a-kafe", "a@example.com");
        _b = Kur("b-kafe", "b@example.com");
    }

    private long KategoriVeUrun(long isletme, string kategori, params (string Ad, long Kurus)[] urunler)
    {
        Assert.Null(_panel.KategoriEkle(isletme, kategori));
        var k = _panel.Menu(isletme).Last().Id;
        foreach (var (ad, kurus) in urunler)
            Assert.Null(_panel.UrunKaydet(isletme, null, new UrunBilgisi(ad, "", kurus, "", "", true, k)));
        return k;
    }

    [Theory]
    [InlineData("125", 12500)]
    [InlineData("125,50", 12550)]
    [InlineData("125.5", 12550)]
    [InlineData("99.90", 9990)]
    [InlineData("1.250", 125000)]
    [InlineData("1.250,75", 125075)]
    [InlineData("₺ 2.500", 250000)]
    [InlineData("0", 0)]
    public void Fiyat_okuma(string metin, long kurus) => Assert.Equal(kurus, PanelDeposu.FiyatOku(metin));

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("1,2,3")]
    [InlineData("99999999")]
    [InlineData("-5")]
    [InlineData("-125,50")]
    public void Gecersiz_fiyat(string metin) => Assert.Null(PanelDeposu.FiyatOku(metin));

    [Fact]
    public void Toplu_ekle_kategori_acar_urun_ekler_ayni_adliyi_gunceller_hata_varsa_hicbirini_eklemez()
    {
        KategoriVeUrun(_a, "Tatlılar", ("Sütlaç", 10000));
        var (h, eklenen, guncellenen, yeni) = _panel.TopluEkle(_a, "# Pilavlar\nSade Pilav | Yarım 100 | 1 Porsiyon 130\n# tatlılar\nSütlaç 120\nKazandibi 130");
        Assert.Empty(h);
        Assert.Equal((2, 1, 1), (eklenen, guncellenen, yeni));
        var menu = _panel.Menu(_a);
        Assert.Equal(["Tatlılar", "Pilavlar"], menu.Select(k => k.Ad));
        Assert.Equal(12000, menu[0].Urunler.Single(u => u.Ad == "Sütlaç").Fiyat);
        var pilav = _panel.Urun(_a, menu[1].Urunler.Single().Id)!;
        Assert.Equal(10000, pilav.Fiyat);
        Assert.Equal(2, Secenekler.Coz(pilav.Secenek).Count);
        Assert.Empty(_panel.Menu(_b)); // başka işletmeye dokunmaz

        var (h2, e2, _, _) = _panel.TopluEkle(_a, "# Yeni Kategori\nAyran 30\nFiyatsız Ürün");
        Assert.Single(h2);
        Assert.Equal(0, e2);
        Assert.Equal(2, _panel.Menu(_a).Count);
    }

    [Fact]
    public void Isletme_baska_isletmenin_verisine_dokunamaz()
    {
        var kA = KategoriVeUrun(_a, "Tatlılar", ("Künefe", 20000));
        var urunA = _panel.Menu(_a)[0].Urunler[0].Id;

        // B, A'nın kimlikleriyle her işlemi dener
        Assert.Null(_panel.Urun(_b, urunA));
        Assert.Contains("bulunamadı", _panel.UrunKaydet(_b, urunA, new UrunBilgisi("Ele geçirildi", "", 1, "", "", true, kA)));
        Assert.False(_panel.UrunSil(_b, urunA));
        Assert.False(_panel.UrunGorunurluk(_b, urunA));
        Assert.Null(_panel.FiyatlariKaydet(_b, new Dictionary<long, string> { [urunA] = "1" })); // sessizce yok sayılır
        Assert.NotNull(_panel.KategoriAdDegistir(_b, kA, "Ele geçirildi"));
        Assert.False(_panel.KategoriSil(_b, kA));
        _panel.UrunTasi(_b, urunA, 1);

        // B kendi ürününü A'nın kategorisine taşıyamaz
        var kB = KategoriVeUrun(_b, "İçecekler", ("Çay", 3000));
        var urunB = _panel.Menu(_b)[0].Urunler[0].Id;
        Assert.Equal("Kategori bulunamadı.", _panel.UrunKaydet(_b, urunB, new UrunBilgisi("Çay", "", 3000, "", "", true, kA)));

        var a = _panel.Menu(_a).Single();
        Assert.Equal("Tatlılar", a.Ad);
        Assert.Equal(("Künefe", 20000L, true), (a.Urunler.Single().Ad, a.Urunler.Single().Fiyat, a.Urunler.Single().Gorunur));
        Assert.Equal(kB, _panel.Menu(_b).Single().Id);
    }

    [Fact]
    public void Masalar_baska_isletmeden_degistirilemez()
    {
        Assert.Null(_panel.MasaEkle(_a, 2));
        var masa = _panel.Masalar(_a)[0];
        Assert.NotNull(_panel.MasaAdDegistir(_b, masa.Id, "X"));
        Assert.False(_panel.MasaQrYenile(_b, masa.Id));
        Assert.False(_panel.MasaSil(_b, masa.Id));
        Assert.Equal(masa, _panel.Masalar(_a)[0]);
    }

    [Fact]
    public void Masalar_numarayla_devam_eder_ve_QR_yenilenince_eskisi_calismaz()
    {
        Assert.Null(_panel.MasaEkle(_a, 3));
        Assert.Null(_panel.MasaAdDegistir(_a, _panel.Masalar(_a)[2].Id, "Bahçe 1"));
        Assert.Null(_panel.MasaEkle(_a, 2));
        Assert.Equal(["1", "2", "Bahçe 1", "3", "4"], _panel.Masalar(_a).Select(m => m.Ad));

        var eski = _panel.Masalar(_a)[0];
        Assert.True(_panel.MasaQrYenile(_a, eski.Id));
        Assert.Null(_menu.AktifMasa("a-kafe", eski.Anahtar));
        Assert.NotNull(_menu.AktifMasa("a-kafe", _panel.Masalar(_a)[0].Anahtar));
        Assert.NotNull(_panel.MasaEkle(_a, 51));
    }

    [Fact]
    public void Gizli_urun_misafir_menusunde_gorunmez_ve_siralama_calisir()
    {
        KategoriVeUrun(_a, "Kahvaltı", ("Menemen", 18000), ("Tost", 14000), ("Omlet", 16000));
        var u = _panel.Menu(_a)[0].Urunler;
        _panel.UrunTasi(_a, u[2].Id, -1);          // Omlet yukarı
        _panel.UrunTasi(_a, u[0].Id, -1);          // ilk satır daha yukarı çıkamaz
        Assert.Equal(["Menemen", "Omlet", "Tost"], _panel.Menu(_a)[0].Urunler.Select(x => x.Ad));

        Assert.True(_panel.UrunGorunurluk(_a, u[1].Id)); // Tost gizli
        Assert.Equal(["Menemen", "Omlet"], _menu.Menu(_a)[0].Urunler.Select(x => x.Ad));
    }

    [Fact]
    public void Calisma_saati_dogrulanir()
    {
        Assert.Null(_panel.BilgileriKaydet(_a, "A Kafe", "18:00", "02:00"));
        Assert.Null(_panel.BilgileriKaydet(_a, "A Kafe", "", ""));
        Assert.NotNull(_panel.BilgileriKaydet(_a, "A Kafe", "18:00", ""));
        Assert.NotNull(_panel.BilgileriKaydet(_a, "A Kafe", "25:00", "02:00"));
        Assert.NotNull(_panel.BilgileriKaydet(_a, "A", "", ""));
    }

    [Fact]
    public void Garson_cagrisi_isletmeye_ozel_acilip_kapanir()
    {
        Assert.True(_menu.IsletmeBul(_a)!.CagriAcik);
        _panel.CagriKaydet(_a, false);
        Assert.False(_menu.IsletmeBul(_a)!.CagriAcik);
        Assert.True(_menu.IsletmeBul(_b)!.CagriAcik);
        _panel.CagriKaydet(_a, true);
        Assert.True(_menu.IsletmeBul(_a)!.CagriAcik);
    }

    [Fact]
    public void Masa_etiketi() =>
        Assert.Equal(["Masa 7", "Bahçe 3", "Teras"], new[] { "7", "Bahçe 3", "Teras" }.Select(Gorunum.MasaEtiketi));

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_klasor, true); } catch (IOException) { }
    }

    [Fact]
    public void Gorunum_varsayilanla_baslar_ve_yalniz_kendi_isletmesini_degistirir()
    {
        Assert.Equal(("sade", "turuncu"), (_menu.IsletmeBul(_a)!.Sablon, _menu.IsletmeBul(_a)!.Renk));
        Assert.Null(_panel.GorunumKaydet(_a, "gece", "bordo"));
        Assert.Equal(("gece", "bordo"), (_menu.IsletmeBul(_a)!.Sablon, _menu.IsletmeBul(_a)!.Renk));
        Assert.Equal(("sade", "turuncu"), (_menu.IsletmeBul(_b)!.Sablon, _menu.IsletmeBul(_b)!.Renk));
    }

    [Fact]
    public void Ozel_renk_ve_yazi_tipi_kaydedilir()
    {
        Assert.NotNull(_panel.GorunumKaydet(_a, "gece", "ozel", "", ""));           // renk seçilmedi
        Assert.NotNull(_panel.GorunumKaydet(_a, "gece", "ozel", "#12345", ""));     // bozuk hex
        Assert.NotNull(_panel.GorunumKaydet(_a, "gece", "bordo", "", "comic"));     // bilinmeyen yazı
        Assert.NotNull(_panel.GorunumKaydet(_a, "gece", "ozel"));                   // eski imza özel rengi kabul etmez
        Assert.Null(_panel.GorunumKaydet(_a, "gece", "ozel", "#1A7F5A", "playfair"));
        var i = _menu.IsletmeBul(_a)!;
        Assert.Equal(("ozel", "#1a7f5a", "playfair"), (i.Renk, i.OzelRenk, i.Yazi));
        Assert.Null(_panel.GorunumKaydet(_a, "sade", "zeytin", null, ""));
        i = _menu.IsletmeBul(_a)!;
        Assert.Equal(("zeytin", ""), (i.Renk, i.Yazi));
    }

    [Theory]
    [InlineData("#fde047")] // çok açık sarı
    [InlineData("#ffffff")]
    [InlineData("#000000")]
    [InlineData("#1a7f5a")]
    public void Ozel_renk_her_zeminde_okunur(string hex)
    {
        var css = Tema.OzelRenkCss(hex);
        var m = System.Text.RegularExpressions.Regex.Matches(css, "--(v|v-gece): (#[0-9a-f]{6})");
        Assert.True(Tema.Kontrast(m[0].Groups[2].Value, "#ffffff") >= 4.5, css);
        Assert.True(Tema.Kontrast(m[1].Groups[2].Value, "#12100e") >= 4.5, css);
        Assert.Null(Tema.OzelRenkTemizle("red"));
        Assert.Null(Tema.OzelRenkTemizle("#12g456"));
    }

    [Theory]
    [InlineData("yok", "turuncu")]
    [InlineData("kart", "pembe")]
    [InlineData(null, null)]
    [InlineData("kart\" onload=\"x", "turuncu")]
    public void Gecersiz_gorunum_reddedilir(string? sablon, string? renk)
    {
        Assert.NotNull(_panel.GorunumKaydet(_a, sablon, renk));
        Assert.Equal("sade", _menu.IsletmeBul(_a)!.Sablon);
    }

    [Fact]
    public void Tema_bilinmeyen_degerde_varsayilana_doner()
    {
        Assert.Equal("sade", Tema.Sablon("bilinmeyen"));
        Assert.Equal("turuncu", Tema.Renk(null));
        Assert.Equal("#12100e", Tema.TarayiciRengi("gece", "zeytin"));
    }

    [Fact]
    public void Karsilama_ve_kapak_kaydedilir_sinir_asilinca_reddedilir()
    {
        Assert.Null(_panel.KarsilamaKaydet(_a, "  Közden sofraya.  "));
        _panel.KapakKaydet(_a, "abcdefghijklmnopqrstuvwx.jpg");
        var a = _menu.IsletmeBul(_a)!;
        Assert.Equal(("Közden sofraya.", "abcdefghijklmnopqrstuvwx.jpg"), (a.Karsilama, a.Kapak));
        Assert.NotNull(_panel.KarsilamaKaydet(_a, new string('x', PanelDeposu.KarsilamaSiniri + 1)));
        Assert.Equal("", _menu.IsletmeBul(_b)!.Karsilama);
        Assert.True(Tema.KapakVar("vitrin"));
        Assert.False(Tema.KapakVar("sade"));
    }

    [Fact]
    public void Kampanya_eklenir_siralanir_baska_isletme_dokunamaz()
    {
        Assert.Null(_panel.KampanyaKaydet(_a, null, new KampanyaBilgisi("Çay sınırsız", "Sabah", true), out var k1));
        Assert.Null(_panel.KampanyaKaydet(_a, null, new KampanyaBilgisi("Gizli", "", false), out var k2));
        Assert.Null(_panel.KampanyaKaydet(_a, null, new KampanyaBilgisi("Tatlı", "", true, "Dessert"), out var k3));
        Assert.Equal(["Çay sınırsız", "Tatlı"], _menu.Kampanyalar(_a).Select(k => k.Baslik));
        _panel.KampanyaTasi(_a, k3, -1); _panel.KampanyaTasi(_a, k3, -1);
        Assert.Equal("Tatlı", _panel.Kampanyalar(_a)[0].Baslik);

        Assert.NotNull(_panel.KampanyaKaydet(_b, k1, new KampanyaBilgisi("Ele geçirildi", "", true), out _));
        Assert.False(_panel.KampanyaSil(_b, k1));
        Assert.False(_panel.KampanyaGorseli(_b, k1, "abcdefghijklmnopqrstuvwx.jpg"));
        Assert.Equal("Çay sınırsız", _panel.Kampanya(_a, k1)!.Baslik);
        Assert.NotNull(_panel.KampanyaKaydet(_a, null, new KampanyaBilgisi("", "", true), out _));
        Assert.True(_panel.KampanyaSil(_a, k2));
    }

    [Fact]
    public void Kampanya_siniri_uygulanir()
    {
        for (var i = 0; i < PanelDeposu.AzamiKampanya; i++)
            Assert.Null(_panel.KampanyaKaydet(_a, null, new KampanyaBilgisi($"K{i}", "", true), out _));
        Assert.NotNull(_panel.KampanyaKaydet(_a, null, new KampanyaBilgisi("Fazla", "", true), out _));
    }

    [Fact]
    public void Alerjen_secenek_ve_ingilizce_kaydedilir_gecersizler_temizlenir()
    {
        var k = KategoriVeUrun(_a, "Sıcak");
        var bilgi = new UrunBilgisi("Latte", "Sütlü", 12000, "", "", true, k,
            "sut,uydurma,vegan,sut", "Küçük\t12000\nBüyük\t15000", "Latte EN", "Milky");
        Assert.Null(_panel.UrunKaydet(_a, null, bilgi, out var id));
        var u = _panel.Urun(_a, id)!;
        Assert.Equal("sut,vegan", u.Alerjen);
        Assert.Equal([new Secenek("Küçük", 12000), new Secenek("Büyük", 15000)], Secenekler.Coz(u.Secenek));
        Assert.Equal(("Latte EN", "Milky"), (u.AdEn, u.AciklamaEn));
        var m = _menu.Menu(_a).Single().Urunler.Single();
        Assert.Equal("sut,vegan", m.Alerjen);

        var cok = string.Join("\n", Enumerable.Range(1, Secenekler.Azami + 1).Select(i => $"S{i}\t100"));
        Assert.NotNull(_panel.UrunKaydet(_a, id, bilgi with { Secenek = cok }));
        Assert.NotNull(_panel.UrunKaydet(_a, id, bilgi with { Secenek = "Dev\t999999999999" }));
    }

    [Fact]
    public void Dil_ayari_ve_ceviri_yedegi()
    {
        Assert.Null(_panel.DilKaydet(_a, true, "Welcome!"));
        var a = _menu.IsletmeBul(_a)!;
        Assert.True(a.Ingilizce);
        Assert.Equal("Welcome!", a.KarsilamaEn);
        Assert.False(_menu.IsletmeBul(_b)!.Ingilizce);
        Assert.Equal("Menemen", Ceviri.Sec("en", "Menemen", ""));
        Assert.Equal("Call waiter", Ceviri.M("en", "Garson çağır"));
        Assert.Equal("Garson çağır", Ceviri.M("tr", "Garson çağır"));
        Assert.Equal("Özel rozet", Ceviri.M("en", "Özel rozet"));
    }
}

public class TopluMenuTestleri
{
    [Fact]
    public void ListeCozulur_KategoriUrunSecenekAciklama()
    {
        var (u, h) = TopluMenu.Coz("""
            # Pilavlar
            Sade Pilav | Yarım 100 | 1 Porsiyon 130 | 1,5 Porsiyon 160 | Duble 200
            Bol Tavuklu Pilav: 200 ₺
            Tatlılar:
            Sütlaç - 120 TL
            • Ayran | 30 | 300 ml
            Kola 1 Lt 120
            """);
        Assert.Empty(h);
        Assert.Equal(5, u.Count);
        Assert.Equal(("Pilavlar", "Sade Pilav", 10000L), (u[0].Kategori, u[0].Ad, u[0].Fiyat));
        Assert.Equal(["Yarım", "1 Porsiyon", "1,5 Porsiyon", "Duble"], u[0].Secenekler.Select(s => s.Ad));
        Assert.Equal(16000, u[0].Secenekler[2].Fiyat);
        Assert.Equal(("Bol Tavuklu Pilav", 20000L), (u[1].Ad, u[1].Fiyat));
        Assert.Equal(("Tatlılar", "Sütlaç", 12000L), (u[2].Kategori, u[2].Ad, u[2].Fiyat));
        Assert.Equal(("Ayran", 3000L, "300 ml"), (u[3].Ad, u[3].Fiyat, u[3].Aciklama));
        Assert.Equal(("Kola 1 Lt", 12000L), (u[4].Ad, u[4].Fiyat));
    }

    [Fact]
    public void HataliSatirlar_NumarasiylaBildirilir()
    {
        var (_, h) = TopluMenu.Coz("Çorba 50\n# Yemek\nKavurma\nA | 1 10 | 2 20 | 3 30 | 4 40 | 5 50 | 6 60 | 7 70");
        Assert.Equal(3, h.Count);
        Assert.StartsWith("1. satır", h[0]);
        Assert.StartsWith("3. satır", h[1]);
        Assert.StartsWith("4. satır", h[2]);
    }
}

public sealed class IcerikPaketiTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "qrmenu-test-" + Guid.NewGuid().ToString("N"));
    public void Dispose() { try { Directory.Delete(_klasor, true); } catch (IOException) { } }

    [Fact]
    public void Paket_bir_kez_uygulanir_fotografli_urune_dokunmaz()
    {
        var zaman = new FakeTimeProvider(new DateTimeOffset(2026, 12, 7, 9, 0, 0, TimeSpan.Zero));
        var yollar = new VeriYollari(Path.Combine(_klasor, "veri"));
        var db = new Veritabani(yollar); db.Hazirla();
        var hesap = new HesapDeposu(db, yollar, zaman, NullLogger<HesapDeposu>.Instance);
        var panel = new PanelDeposu(db);
        var gorsel = new GorselDeposu(yollar, db, zaman, NullLogger<GorselDeposu>.Instance);
        var (id, anahtar) = hesap.IsletmeEkle("Mardizon", "mardizonmenu", out _)!.Value;
        hesap.KayitOl(anahtar, "Ad Soyad", "m@example.com", "guclu-sifre-123");
        Assert.Empty(panel.TopluEkle(id, "# Pilavlar\nSade Pilav 130\nTavuklu Pilav 170").Hatalar);
        var sade = panel.Menu(id)[0].Urunler[0].Id;
        Assert.True(panel.UrunGorseli(id, sade, "eski.jpg"));

        var kok = Path.Combine(_klasor, "paketler", "mardizon");
        Directory.CreateDirectory(kok);
        var jpg = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, 0x4A, 0x46, 0x49, 0x46, 0, 1, 1, 0, 0, 1 };
        File.WriteAllBytes(Path.Combine(kok, "a.jpg"), jpg);
        File.WriteAllText(Path.Combine(kok, "menu.txt"), "# Pilavlar\nSade Pilav | 130 | Nohutlu\nTavuklu Pilav | 170 | Tavuklu");
        File.WriteAllText(Path.Combine(kok, "paket.json"), """{"slug":"mardizonmenu","liste":"menu.txt","kapak":"a.jpg","gorseller":{"Sade Pilav":"a.jpg","Tavuklu Pilav":"a.jpg"},"kategorilerEn":{"Pilavlar":"Rice Dishes"},"urunlerEn":{"Sade Pilav":["Plain Rice","With chickpeas"]}}""");

        IcerikPaketi.Uygula(db, yollar, panel, gorsel, Path.Combine(_klasor, "paketler"), NullLogger.Instance);
        var urunler = panel.Menu(id)[0].Urunler;
        Assert.Equal(["Nohutlu", "Tavuklu"], urunler.Select(u => u.Aciklama));
        Assert.Equal("eski.jpg", panel.Urun(id, sade)!.Gorsel);
        Assert.NotNull(panel.Urun(id, urunler[1].Id)!.Gorsel);
        Assert.Equal(("Plain Rice", "With chickpeas"), (panel.Urun(id, sade)!.AdEn, panel.Urun(id, sade)!.AciklamaEn));
        Assert.Equal("Rice Dishes", panel.Menu(id)[0].AdEn);
        Assert.NotNull(new MenuDeposu(db).AktifIsletme("mardizonmenu")!.Kapak);

        // ikinci açılışta tekrar uygulanmaz
        panel.UrunKaydet(id, sade, new UrunBilgisi("Sade Pilav", "Değişti", 13000, "", "", true, panel.Menu(id)[0].Id));
        IcerikPaketi.Uygula(db, yollar, panel, gorsel, Path.Combine(_klasor, "paketler"), NullLogger.Instance);
        Assert.Equal("Değişti", panel.Urun(id, sade)!.Aciklama);
    }

    [Fact]
    public void Sil_listesi_yalnizca_adi_gecen_urunleri_o_kategoride_kaldirir()
    {
        var zaman = new FakeTimeProvider(new DateTimeOffset(2026, 12, 13, 9, 0, 0, TimeSpan.Zero));
        var yollar = new VeriYollari(Path.Combine(_klasor, "veri"));
        var db = new Veritabani(yollar); db.Hazirla();
        var hesap = new HesapDeposu(db, yollar, zaman, NullLogger<HesapDeposu>.Instance);
        var panel = new PanelDeposu(db);
        var gorsel = new GorselDeposu(yollar, db, zaman, NullLogger<GorselDeposu>.Instance);
        var (id, anahtar) = hesap.IsletmeEkle("Mardizon", "mardizonmenu", out _)!.Value;
        hesap.KayitOl(anahtar, "Ad Soyad", "m@example.com", "guclu-sifre-123");
        Assert.Empty(panel.TopluEkle(id, "# Pilavlar\nSu Böreği 90\n# İçecekler\nKutu Kola 80\nSu 20\nŞalgam 50").Hatalar);

        var kok = Path.Combine(_klasor, "paketler", "icecek");
        Directory.CreateDirectory(kok);
        File.WriteAllText(Path.Combine(kok, "menu.txt"), "# İçecekler\nŞalgam | Acılı 60 | Acısız 60\nKutu İçecekler | Coca-Cola 80 | Fanta 80");
        File.WriteAllText(Path.Combine(kok, "paket.json"), """{"slug":"mardizonmenu","sil":{"İçecekler":["Kutu Kola","Şalgam","Olmayan Ürün"],"Pilavlar":["Kutu Kola"]},"liste":"menu.txt"}""");

        IcerikPaketi.Uygula(db, yollar, panel, gorsel, Path.Combine(_klasor, "paketler"), NullLogger.Instance);
        var menu = panel.Menu(id);
        Assert.Equal(["Su Böreği"], menu.Single(k => k.Ad == "Pilavlar").Urunler.Select(u => u.Ad));
        var icecek = menu.Single(k => k.Ad == "İçecekler").Urunler;
        Assert.Equal(["Su", "Şalgam", "Kutu İçecekler"], icecek.Select(u => u.Ad));
        Assert.Equal(6000, icecek.Single(u => u.Ad == "Şalgam").Fiyat);
    }
}

public class SecenekCeviriTestleri
{
    [Theory]
    [InlineData("Yarım", "Half")]
    [InlineData("1 Porsiyon", "1 Portion")]
    [InlineData("1,5 Porsiyon", "1.5 Portions")]
    [InlineData("Duble", "Double")]
    [InlineData("330 ml", "330 ml")]
    [InlineData("Acısız", "Mild")]
    [InlineData("Naneli", "With mint")]
    [InlineData("Coca-Cola", "Coca-Cola")]
    public void Ingilizce(string tr, string en) => Assert.Equal(en, Ceviri.Secenek("en", tr));

    [Fact]
    public void Turkcede_aynen() => Assert.Equal("1,5 Porsiyon", Ceviri.Secenek("tr", "1,5 Porsiyon"));
}
