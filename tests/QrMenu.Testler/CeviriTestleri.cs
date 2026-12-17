using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

public sealed class CeviriTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "qrmenu-test-" + Guid.NewGuid().ToString("N"));
    private readonly VeriYollari _yollar;
    private readonly PanelDeposu _panel;
    private readonly MenuDeposu _menu;
    private readonly FakeTimeProvider _zaman = new(new DateTimeOffset(2026, 12, 8, 9, 0, 0, TimeSpan.Zero));
    private readonly SahteCevirmen _cevirmen = new();
    private readonly CeviriServisi _ceviri;
    private readonly long _a, _b;

    private sealed class SahteCevirmen : ICevirmen
    {
        public bool Hazir => true;
        public List<IReadOnlyList<CeviriOgesi>> Cagrilar { get; } = [];
        public Func<CeviriOgesi, string>? Cevir_ { get; set; }
        public Task<IReadOnlyDictionary<string, string>> Cevir(IReadOnlyList<CeviriOgesi> ogeler, CancellationToken iptal)
        {
            Cagrilar.Add(ogeler);
            IReadOnlyDictionary<string, string> s = ogeler.ToDictionary(o => o.Kimlik, o => Cevir_?.Invoke(o) ?? "EN " + o.Metin);
            return Task.FromResult(s);
        }
    }

    public CeviriTestleri()
    {
        _yollar = new VeriYollari(_klasor);
        var db = new Veritabani(_yollar);
        db.Hazirla();
        var hesap = new HesapDeposu(db, _yollar, _zaman, NullLogger<HesapDeposu>.Instance);
        _panel = new PanelDeposu(db);
        _menu = new MenuDeposu(db);
        _ceviri = new CeviriServisi(db, _cevirmen, _zaman);
        long Kur(string slug)
        {
            var (id, anahtar) = hesap.IsletmeEkle(slug, slug, out _)!.Value;
            hesap.KayitOl(anahtar, "Ad Soyad", slug + "@example.com", "guclu-sifre-123");
            return id;
        }
        _a = Kur("a-kafe");
        _b = Kur("b-kafe");
    }

    private long Kategori(long isletme, string ad)
    {
        Assert.Null(_panel.KategoriEkle(isletme, ad));
        return _panel.Menu(isletme).Last().Id;
    }

    [Fact]
    public async Task Yalnizca_bos_alanlar_cevrilir_elle_girilen_korunur()
    {
        var k = Kategori(_a, "Sıcak İçecekler");
        Assert.Null(_panel.UrunKaydet(_a, null, new UrunBilgisi("Çay", "İnce belli bardakta", 3000, "", "", true, k)));
        Assert.Null(_panel.UrunKaydet(_a, null, new UrunBilgisi("Türk Kahvesi", "Lokumla", 9000, "", "", true, k, AdEn: "Turkish Coffee")));
        Assert.Null(_panel.KampanyaKaydet(_a, null, new KampanyaBilgisi("Happy hour", "", true), out _));
        Assert.Null(_panel.KarsilamaKaydet(_a, "Hoş geldiniz"));

        var eksik = _ceviri.Eksikler(_a);
        Assert.Equal(new EksikCeviri(2, 1, 1, true), eksik);

        var sonuc = await _ceviri.HepsiniCevir(_a);
        Assert.Equal(new CeviriSonucu(6, 0), sonuc); // kategori, çay adı+açıklama, kahve açıklaması, kampanya başlığı, karşılama

        var urunler = _panel.Menu(_a)[0].Urunler.Select(u => _panel.Urun(_a, u.Id)!).ToList();
        Assert.Equal("EN Çay", urunler[0].AdEn);
        Assert.Equal("EN İnce belli bardakta", urunler[0].AciklamaEn);
        Assert.Equal("Turkish Coffee", urunler[1].AdEn); // elle girilen değişmedi
        Assert.Equal("EN Sıcak İçecekler", _panel.Menu(_a)[0].AdEn);
        Assert.Equal("", _panel.Kampanyalar(_a)[0].AciklamaEn); // boş açıklama çevrilmez
        Assert.Equal("EN Hoş geldiniz", _menu.IsletmeBul(_a)!.KarsilamaEn);
        Assert.Equal(0, _ceviri.Eksikler(_a).Toplam);
    }

    [Fact]
    public async Task Turkcesi_degisen_yeniden_cevrilir_elle_duzeltilen_korunur()
    {
        var k = Kategori(_a, "Sıcak İçecekler");
        Assert.Null(_panel.UrunKaydet(_a, null, new UrunBilgisi("Çay", "İnce belli", 3000, "", "", true, k), out var cay));
        Assert.Null(_panel.UrunKaydet(_a, null, new UrunBilgisi("Sahlep", "Tarçınlı", 6000, "", "", true, k), out var sahlep));
        await _ceviri.ArkaPlandaCevir(_a);
        Assert.Equal("EN Çay", _panel.Urun(_a, cay)!.AdEn);

        // Ad değişti, İngilizce formdaki eski haliyle geldi: çeviri silinir ve yeniden yapılır; açıklama aynı kaldığı için korunur
        Assert.Null(_panel.UrunKaydet(_a, cay, new UrunBilgisi("Demlik Çay", "İnce belli", 3000, "", "", true, k, AdEn: "EN Çay", AciklamaEn: "EN İnce belli")));
        Assert.Equal("", _panel.Urun(_a, cay)!.AdEn);
        Assert.Equal("EN İnce belli", _panel.Urun(_a, cay)!.AciklamaEn);
        await _ceviri.ArkaPlandaCevir(_a);
        Assert.Equal("EN Demlik Çay", _panel.Urun(_a, cay)!.AdEn);

        // Ad değişti ve İngilizcesi elle düzeltildi: elle girilen korunur
        Assert.Null(_panel.UrunKaydet(_a, sahlep, new UrunBilgisi("Salep", "Tarçınlı", 6000, "", "", true, k, AdEn: "Salep (hot milk)", AciklamaEn: "EN Tarçınlı")));
        Assert.Equal("Salep (hot milk)", _panel.Urun(_a, sahlep)!.AdEn);

        // Kategori ve kampanya için de aynı kural
        Assert.Null(_panel.KategoriAdDegistir(_a, k, "Sıcaklar", "EN Sıcak İçecekler"));
        Assert.Equal("", _panel.Menu(_a)[0].AdEn);
        Assert.Null(_panel.KampanyaKaydet(_a, null, new KampanyaBilgisi("Happy hour", "", true), out var c));
        await _ceviri.ArkaPlandaCevir(_a);
        Assert.Null(_panel.KampanyaKaydet(_a, c, new KampanyaBilgisi("Mutlu saat", "", true, "EN Happy hour"), out _));
        Assert.Equal("", _panel.Kampanyalar(_a)[0].BaslikEn);
    }

    [Fact]
    public async Task Arka_plan_cevirisi_bekleme_kilidine_takilmaz()
    {
        Kategori(_a, "Tatlılar");
        await _ceviri.HepsiniCevir(_a);
        Kategori(_a, "Soğuklar");
        var s = await _ceviri.ArkaPlandaCevir(_a); // düğmeye 20 sn içinde basılsa hata verirdi
        Assert.Equal(new CeviriSonucu(1, 0), s);
    }

    [Fact]
    public async Task Baska_isletmeye_dokunulmaz()
    {
        var ka = Kategori(_a, "Tatlılar");
        var kb = Kategori(_b, "Kahvaltı");
        await _ceviri.HepsiniCevir(_a);
        Assert.Equal("EN Tatlılar", _panel.Menu(_a)[0].AdEn);
        Assert.Equal("", _panel.Menu(_b)[0].AdEn);
        Assert.DoesNotContain(_cevirmen.Cagrilar.SelectMany(c => c), o => o.Kimlik == "k" + kb);
        Assert.Equal(1, _ceviri.Eksikler(_b).Toplam);
        _ = ka;
    }

    [Fact]
    public async Task Uzun_ceviri_sinira_kisaltilir_bos_ve_bilinmeyen_atlanir()
    {
        var k = Kategori(_a, "Ana Yemekler");
        Assert.Null(_panel.UrunKaydet(_a, null, new UrunBilgisi("Köfte", "Izgara", 30000, "", "", true, k)));
        _cevirmen.Cevir_ = o => o.Kimlik.StartsWith('k') ? new string('x', 30) + " " + new string('y', 30) : o.Kimlik.EndsWith(".d") ? "  " : "Meatballs";

        var sonuc = await _ceviri.HepsiniCevir(_a);
        var kat = _panel.Menu(_a)[0];
        Assert.Equal(new string('x', 30), kat.AdEn); // 40 karakter sınırı, kelimeden kesildi
        var urun = _panel.Urun(_a, kat.Urunler[0].Id)!;
        Assert.Equal("Meatballs", urun.AdEn);
        Assert.Equal("", urun.AciklamaEn); // boş yanıt yazılmaz
        Assert.Equal(new CeviriSonucu(2, 1), sonuc);
    }

    [Fact]
    public async Task Pes_pese_calistirma_engellenir_sonra_serbest()
    {
        Kategori(_a, "Tatlılar");
        await _ceviri.HepsiniCevir(_a);
        await Assert.ThrowsAsync<CeviriHatasi>(() => _ceviri.HepsiniCevir(_a));
        await _ceviri.HepsiniCevir(_b); // diğer işletme etkilenmez
        _zaman.Advance(CeviriServisi.Bekleme);
        await _ceviri.HepsiniCevir(_a);
    }

    [Fact]
    public async Task Buyuk_menu_parca_parca_gonderilir()
    {
        var k = Kategori(_a, "Menü");
        for (var i = 0; i < 70; i++)
            Assert.Null(_panel.UrunKaydet(_a, null, new UrunBilgisi($"Ürün {i}", "", 1000, "", "", true, k)));
        var sonuc = await _ceviri.HepsiniCevir(_a);
        Assert.Equal(new CeviriSonucu(71, 0), sonuc);
        Assert.Equal(2, _cevirmen.Cagrilar.Count);
        Assert.All(_cevirmen.Cagrilar, c => Assert.True(c.Count <= CeviriServisi.ParcaBoyu));
    }

    [Fact]
    public void Api_anahtari_diskte_sifreli_durur()
    {
        var ayar = new YapayZekaAyari(_yollar, new EphemeralDataProtectionProvider());
        Assert.False(ayar.AnahtarVar);
        Assert.NotNull(ayar.Kaydet("kisa"));
        const string anahtar = "test-anahtari-0123456789abcdef";
        Assert.Null(ayar.Kaydet(anahtar));
        Assert.True(ayar.AnahtarVar);
        Assert.Equal(anahtar, ayar.Anahtar());
        var dosyadaki = string.Concat(Directory.GetFiles(_klasor, "yapay-zeka-*").Select(File.ReadAllText));
        Assert.DoesNotContain(anahtar, dosyadaki);
        ayar.Sil();
        Assert.False(ayar.AnahtarVar);
        Assert.Null(ayar.Anahtar());
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_klasor, true); } catch (IOException) { }
    }
}
