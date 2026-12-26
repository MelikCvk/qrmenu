using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using QrMenu.Services;
using Xunit;

namespace QrMenu.Testler;

/// <summary>Masadan sipariş: fiyat sunucudan, kurallar, durum akışı, servis saati, özet.</summary>
public sealed class SiparisTestleri : IDisposable
{
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "qrmenu-test-" + Guid.NewGuid().ToString("N"));
    // 2026-12-07 12:00 Türkiye saati
    private readonly FakeTimeProvider _zaman = new(new DateTimeOffset(2026, 12, 7, 9, 0, 0, TimeSpan.Zero));
    private readonly Veritabani _db;
    private readonly MenuDeposu _menu;
    private readonly SiparisServisi _siparis;
    private readonly Isletme _isletme;
    private readonly Masa _masa;
    private readonly VeriYollari _yollar;

    public SiparisTestleri()
    {
        _yollar = new VeriYollari(_klasor);
        _db = new Veritabani(_yollar);
        _db.Hazirla();
        DemoVeri.GerekirseOlustur(_db, _yollar, _zaman, NullLogger.Instance);
        _menu = new MenuDeposu(_db);
        _siparis = new SiparisServisi(_db, _zaman);
        (_isletme, _masa) = Masa("1");
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_klasor, true); } catch { }
    }

    private (Isletme, Masa) Masa(string ad)
    {
        var satir = File.ReadAllLines(_yollar.DemoBaglantilariDosyasi).First(s => s.TrimStart().StartsWith($"Masa {ad} "));
        return _menu.MasaBul(DemoVeri.Slug, satir[(satir.LastIndexOf('/') + 1)..])!.Value;
    }

    private IReadOnlyList<MenuUrun> Urunler => _menu.Menu(_isletme.Id).SelectMany(k => k.Urunler).ToList();
    private MenuUrun Seceneksiz => Urunler.First(u => Secenekler.Coz(u.Secenek).Count == 0);

    [Fact]
    public void Tanitim_menusunde_siparis_acik_yeni_isletmede_kapali()
    {
        Assert.True(_siparis.AcikMi(_isletme.Id));
        _siparis.Ayarla(_isletme.Id, false);
        Assert.False(_siparis.AcikMi(_isletme.Id));
        Assert.IsType<SiparisSonucu.Kapali>(_siparis.Olustur(_isletme, _masa, [new(Seceneksiz.Id, null, 1)], null));
    }

    [Fact]
    public void Fiyat_ve_ad_sunucudan_okunur_ayni_urun_birlesir()
    {
        var u = Seceneksiz;
        var s = Assert.IsType<SiparisSonucu.Olusturuldu>(_siparis.Olustur(_isletme, _masa, [new(u.Id, "", 2), new(u.Id, null, 1)], "  az\nşekerli  ")).Siparis;
        var k = Assert.Single(s.Kalemler);
        Assert.Equal(u.Ad, k.Ad);
        Assert.Equal(3, k.Adet);
        Assert.Equal(u.Fiyat, k.BirimFiyat);
        Assert.Equal(u.Fiyat * 3, s.Toplam);
        Assert.Equal("az şekerli", s.Not);
        Assert.Equal(_masa.Ad, s.Masa);
        Assert.Equal(SiparisDurumu.Yeni, s.Durum);
    }

    [Fact]
    public void Secenekli_urunde_porsiyon_zorunlu_ve_fiyati_secenekten()
    {
        var u = Urunler.FirstOrDefault(x => Secenekler.Coz(x.Secenek).Count > 0);
        if (u is null)
        {
            // Tanıtım menüsünde seçenekli ürün yoksa birini seçenekli yap
            u = Seceneksiz;
            using var b = _db.Ac();
            using var k = b.CreateCommand();
            k.CommandText = "UPDATE Urun SET Secenek = $s WHERE Id = $i";
            k.Parameters.AddWithValue("$s", "Küçük\t10000\nBüyük\t15000");
            k.Parameters.AddWithValue("$i", u.Id);
            k.ExecuteNonQuery();
        }
        var secenekler = Secenekler.Coz(_menu.Menu(_isletme.Id).SelectMany(k => k.Urunler).First(x => x.Id == u.Id).Secenek);
        Assert.IsType<SiparisSonucu.Gecersiz>(_siparis.Olustur(_isletme, _masa, [new(u.Id, null, 1)], null));
        Assert.IsType<SiparisSonucu.Gecersiz>(_siparis.Olustur(_isletme, _masa, [new(u.Id, "Dev boy", 1)], null));
        var son = secenekler[^1];
        var s = Assert.IsType<SiparisSonucu.Olusturuldu>(_siparis.Olustur(_isletme, _masa, [new(u.Id, son.Ad, 2)], null)).Siparis;
        Assert.Equal(son.Fiyat * 2, s.Toplam);
        Assert.Equal(son.Ad, s.Kalemler[0].Secenek);
    }

    [Fact]
    public void Gecersiz_sepetler_reddedilir()
    {
        var u = Seceneksiz;
        Assert.IsType<SiparisSonucu.Gecersiz>(_siparis.Olustur(_isletme, _masa, [], null));
        Assert.IsType<SiparisSonucu.Gecersiz>(_siparis.Olustur(_isletme, _masa, null, null));
        Assert.IsType<SiparisSonucu.Gecersiz>(_siparis.Olustur(_isletme, _masa, [new(u.Id, null, 0)], null));
        Assert.IsType<SiparisSonucu.Gecersiz>(_siparis.Olustur(_isletme, _masa, [new(u.Id, null, 21)], null));
        Assert.IsType<SiparisSonucu.Gecersiz>(_siparis.Olustur(_isletme, _masa, [new(u.Id, null, 15), new(u.Id, null, 15)], null));
        Assert.IsType<SiparisSonucu.Gecersiz>(_siparis.Olustur(_isletme, _masa, [new(999_999, null, 1)], null));
        Assert.IsType<SiparisSonucu.Gecersiz>(_siparis.Olustur(_isletme, _masa, [new(u.Id, "olmayan", 1)], null));
        Assert.IsType<SiparisSonucu.Gecersiz>(_siparis.Olustur(_isletme, _masa, [new(u.Id, null, 1)], new string('x', 201)));
        // Gizli ürün sipariş edilemez
        using (var b = _db.Ac())
        using (var k = b.CreateCommand())
        {
            k.CommandText = "UPDATE Urun SET Gorunur = 0 WHERE Id = $i";
            k.Parameters.AddWithValue("$i", u.Id);
            k.ExecuteNonQuery();
        }
        Assert.IsType<SiparisSonucu.Gecersiz>(_siparis.Olustur(_isletme, _masa, [new(u.Id, null, 1)], null));
    }

    [Fact]
    public void Ayni_masa_art_arda_siparis_bekler_ve_acik_siparis_siniri_var()
    {
        var u = Seceneksiz;
        Assert.IsType<SiparisSonucu.Olusturuldu>(_siparis.Olustur(_isletme, _masa, [new(u.Id, null, 1)], null));
        Assert.IsType<SiparisSonucu.Bekle>(_siparis.Olustur(_isletme, _masa, [new(u.Id, null, 1)], null));
        for (var i = 1; i < SiparisServisi.AzamiAcikMasada; i++)
        {
            _zaman.Advance(TimeSpan.FromSeconds(21));
            Assert.IsType<SiparisSonucu.Olusturuldu>(_siparis.Olustur(_isletme, _masa, [new(u.Id, null, 1)], null));
        }
        _zaman.Advance(TimeSpan.FromSeconds(21));
        Assert.IsType<SiparisSonucu.Gecersiz>(_siparis.Olustur(_isletme, _masa, [new(u.Id, null, 1)], null));
    }

    [Fact]
    public void Durum_akisi_iptal_ve_baska_masa_goremez()
    {
        var u = Seceneksiz;
        var s = Assert.IsType<SiparisSonucu.Olusturuldu>(_siparis.Olustur(_isletme, _masa, [new(u.Id, null, 1)], null)).Siparis;
        Assert.Single(_siparis.Liste(_isletme.Id).Acik);
        Assert.Equal(SiparisDurumu.Hazirlaniyor, _siparis.Ilerle(_isletme.Id, s.Id)!.Durum);
        Assert.Equal(SiparisDurumu.Hazir, _siparis.Ilerle(_isletme.Id, s.Id)!.Durum);
        Assert.Equal(SiparisDurumu.Hazir, _siparis.Durum(s.Id, _masa.Id)!.Durum);
        Assert.Equal(SiparisDurumu.Teslim, _siparis.Ilerle(_isletme.Id, s.Id)!.Durum);
        Assert.Null(_siparis.Ilerle(_isletme.Id, s.Id));
        Assert.Empty(_siparis.Liste(_isletme.Id).Acik);
        Assert.Single(_siparis.Liste(_isletme.Id).Biten);

        var (_, masa2) = Masa("2");
        Assert.Null(_siparis.Durum(s.Id, masa2.Id));
        Assert.Null(_siparis.Ilerle(_isletme.Id + 1000, s.Id));

        _zaman.Advance(TimeSpan.FromMinutes(1));
        var s2 = Assert.IsType<SiparisSonucu.Olusturuldu>(_siparis.Olustur(_isletme, _masa, [new(u.Id, null, 1)], null)).Siparis;
        Assert.Equal(SiparisDurumu.Iptal, _siparis.IptalEt(_isletme.Id, s2.Id)!.Durum);
        Assert.Null(_siparis.IptalEt(_isletme.Id, s2.Id));
    }

    [Fact]
    public void Eski_acik_siparis_alti_saatte_duser_ve_ozet_iptali_saymaz()
    {
        var u = Seceneksiz;
        var s = Assert.IsType<SiparisSonucu.Olusturuldu>(_siparis.Olustur(_isletme, _masa, [new(u.Id, null, 2)], null)).Siparis;
        _zaman.Advance(TimeSpan.FromMinutes(1));
        var iptal = Assert.IsType<SiparisSonucu.Olusturuldu>(_siparis.Olustur(_isletme, _masa, [new(u.Id, null, 5)], null)).Siparis;
        _siparis.IptalEt(_isletme.Id, iptal.Id);
        var ozet = _siparis.Bugun(_isletme.Id);
        Assert.Equal(1, ozet.Adet);
        Assert.Equal(u.Fiyat * 2, ozet.Ciro);
        Assert.Equal((u.Ad, 2, u.Fiyat * 2), Assert.Single(ozet.EnCokSatan));

        _zaman.Advance(TimeSpan.FromHours(6));
        Assert.Empty(_siparis.Liste(_isletme.Id).Acik);
        Assert.Equal(SiparisDurumu.Teslim, _siparis.Durum(s.Id, _masa.Id)!.Durum);
        Assert.Equal(2, _siparis.Son(_isletme.Id).Count);
    }

    [Fact]
    public void Servis_disi_kategoriden_siparis_verilmez()
    {
        var kat = _menu.Menu(_isletme.Id).First(k => k.Urunler.Any(x => Secenekler.Coz(x.Secenek).Count == 0));
        var u = kat.Urunler.First(x => Secenekler.Coz(x.Secenek).Count == 0);
        using (var b = _db.Ac())
        using (var k = b.CreateCommand())
        {
            k.CommandText = "UPDATE Kategori SET Saat = '18:00-23:00' WHERE Id = $i"; // saat 12:00
            k.Parameters.AddWithValue("$i", kat.Id);
            k.ExecuteNonQuery();
        }
        var g = Assert.IsType<SiparisSonucu.Gecersiz>(_siparis.Olustur(_isletme, _masa, [new(u.Id, null, 1)], null));
        Assert.Contains("servis dışı", g.Mesaj);
    }

    [Fact]
    public void Tanitim_masasinda_bekleme_yok()
    {
        var (i, vitrin) = Masa(DemoVeri.VitrinMasasi);
        for (var n = 0; n < 8; n++)
            Assert.IsType<SiparisSonucu.Olusturuldu>(_siparis.Olustur(i, vitrin, [new(Seceneksiz.Id, null, 1)], null));
        Assert.True(_siparis.Liste(i.Id).Acik.Count(s => s.Masa == DemoVeri.VitrinMasasi) <= 4);
    }

    [Fact]
    public void Demo_kopyasi_siparis_ayarini_tasir()
    {
        var (kullanici, _) = new DemoPanel(_db, _zaman, NullLogger<DemoPanel>.Instance).Olustur(DemoVeri.Slug)!.Value;
        Assert.True(_siparis.AcikMi(kullanici.IsletmeId));
    }

    [Fact]
    public void Ceviri_anahtarlari_tum_dillerde_var()
    {
        foreach (var anahtar in new[] { "Sepete ekle", "Siparişi gönder", "Siparişiniz alındı!", "Hazırlanıyor", "Porsiyon seçin" })
        {
            Assert.NotEqual(anahtar, Ceviri.M("en", anahtar));
            foreach (var d in MenuDili.Liste.Select(x => x.Kod))
                Assert.NotEqual(anahtar, Ceviri.M(d, anahtar));
        }
    }
}
