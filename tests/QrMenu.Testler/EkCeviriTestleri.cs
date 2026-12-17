using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

/// <summary>İşletmenin seçtiği ek diller: İngilizceden ayrı, Türkçe değişince yenilenir.</summary>
public sealed class EkCeviriTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "qrmenu-test-" + Guid.NewGuid().ToString("N"));
    private readonly FakeTimeProvider _zaman = new(new DateTimeOffset(2026, 12, 8, 9, 0, 0, TimeSpan.Zero));
    private readonly PanelDeposu _panel;
    private readonly MenuDeposu _menu;
    private readonly EkCeviriServisi _ek;
    private readonly Sahte _cevirmen = new();
    private readonly long _a;

    private sealed class Sahte : ICevirmen
    {
        public bool Hazir => true;
        public int Oge { get; private set; }
        public Task<IReadOnlyDictionary<string, string>> Cevir(IReadOnlyList<CeviriOgesi> ogeler, CancellationToken iptal) => Cevir(ogeler, "en", iptal);
        public Task<IReadOnlyDictionary<string, string>> Cevir(IReadOnlyList<CeviriOgesi> ogeler, string hedef, CancellationToken iptal)
        {
            Oge += ogeler.Count;
            return Task.FromResult<IReadOnlyDictionary<string, string>>(ogeler.ToDictionary(o => o.Kimlik, o => $"{hedef.ToUpperInvariant()} {o.Metin}"));
        }
    }

    public EkCeviriTestleri()
    {
        var yollar = new VeriYollari(_klasor);
        var db = new Veritabani(yollar);
        db.Hazirla();
        var hesap = new HesapDeposu(db, yollar, _zaman, NullLogger<HesapDeposu>.Instance);
        _panel = new PanelDeposu(db);
        _menu = new MenuDeposu(db);
        _ek = new EkCeviriServisi(db, _cevirmen);
        var (id, anahtar) = hesap.IsletmeEkle("a-kafe", "a-kafe", out _)!.Value;
        hesap.KayitOl(anahtar, "Ad Soyad", "a@example.com", "guclu-sifre-123");
        _a = id;
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_klasor, true); } catch { }
    }

    [Fact]
    public async Task Ek_dil_cevrilir_ingilizceye_dokunulmaz_turkce_degisince_yenilenir()
    {
        Assert.Null(_panel.KategoriEkle(_a, "Sıcak İçecekler"));
        var k = _panel.Menu(_a)[0].Id;
        Assert.Null(_panel.UrunKaydet(_a, null, new UrunBilgisi("Çay", "İnce belli", 3000, "", "", true, k), out var cay));
        Assert.Null(_panel.UrunKaydet(_a, null, new UrunBilgisi("Sahlep", "", 6000, "", "", true, k), out var sahlep));
        Assert.Null(_panel.KarsilamaKaydet(_a, "Hoş geldiniz"));

        Assert.Equal(5, _ek.Eksik(_a, "de")); // kategori, çay adı+açıklama, sahlep adı, karşılama
        Assert.Equal(0, await _ek.Cevir(_a, "de"));
        var de = _ek.Sozluk(_a, "de");
        Assert.Equal("DE Çay", de.Ver($"u{cay}.a", "Çay"));
        Assert.Equal("DE İnce belli", de.Ver($"u{cay}.d", "İnce belli"));
        Assert.Equal("DE Sıcak İçecekler", de.Ver($"k{k}", "Sıcak İçecekler"));
        Assert.Equal("DE Hoş geldiniz", de.Ver("i.karsilama", "Hoş geldiniz"));
        // İngilizce sütunları boş kaldı; diğer dil ayrı
        Assert.Equal("", _panel.Urun(_a, cay)!.AdEn);
        Assert.Equal("Çay", _ek.Sozluk(_a, "ar").Ver($"u{cay}.a", "Çay"));

        // Türkçe değişti: eski çeviri gösterilmez, yeniden çevrilir
        Assert.Null(_panel.UrunKaydet(_a, cay, new UrunBilgisi("Demlik Çay", "İnce belli", 3000, "", "", true, k)));
        Assert.Equal("Demlik Çay", _ek.Sozluk(_a, "de").Ver($"u{cay}.a", "Demlik Çay"));
        Assert.Equal(1, _ek.Eksik(_a, "de"));
        var once = _cevirmen.Oge;
        await _ek.Cevir(_a, "de");
        Assert.Equal(once + 1, _cevirmen.Oge); // yalnızca değişen gitti
        Assert.Equal("DE Demlik Çay", _ek.Sozluk(_a, "de").Ver($"u{cay}.a", "Demlik Çay"));

        // Silinen ürünün çevirisi temizlenir
        Assert.True(_panel.UrunSil(_a, sahlep));
        await _ek.Cevir(_a, "de");
        Assert.Equal("Sahlep", _ek.Sozluk(_a, "de").Ver($"u{sahlep}.a", "Sahlep"));
    }

    [Fact]
    public async Task Bilinmeyen_dil_cevrilmez_ve_dil_secimi_temizlenir()
    {
        Assert.Null(_panel.KategoriEkle(_a, "Tatlılar"));
        Assert.Equal(0, await _ek.Cevir(_a, "xx"));
        Assert.Equal(0, _cevirmen.Oge);

        _panel.EkDilKaydet(_a, ["ru", "xx", "ar", null]);
        Assert.Equal("ar,ru", _menu.IsletmeBul(_a)!.EkDiller);
        Assert.Equal(["ar", "ru"], _menu.IsletmeBul(_a)!.EkDilListesi);
        _panel.EkDilKaydet(_a, []);
        Assert.Empty(_menu.IsletmeBul(_a)!.EkDilListesi);
    }
}
