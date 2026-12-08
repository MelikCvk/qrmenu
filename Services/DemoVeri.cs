using System.Text;

namespace QrMenu.Services;

/// <summary>
/// Veritabanı boşsa "Örnek Kafe" demo işletmesini kurar (satışta gösterilecek canlı örnek).
/// Masa ve garson ekranı bağlantıları App_Data/demo-baglantilar.txt dosyasına yazılır.
/// </summary>
public static class DemoVeri
{
    public const string Slug = "ornek-kafe";

    public static void GerekirseOlustur(Veritabani db, VeriYollari yollar, TimeProvider zaman, ILogger log)
    {
        using var b = db.Ac();
        if (Convert.ToInt64(Veritabani.Calistir(b, "SELECT COUNT(*) FROM Isletme")) > 0) return;

        using var islem = b.BeginTransaction();
        var garsonAnahtari = Anahtar.Uret(24);
        // Demo her saatte denenebilsin diye açılış/kapanış boş (her zaman açık)
        var isletmeId = (long)Veritabani.Calistir(b,
            "INSERT INTO Isletme (Slug, Ad, GarsonAnahtari, Olusturma, Sablon, Karsilama) VALUES ($s, $a, $g, $o, 'vitrin', $k) RETURNING Id",
            ("$s", Slug), ("$a", "Örnek Kafe"), ("$g", garsonAnahtari), ("$o", Saat.SimdiMs(zaman)), ("$k", Karsilama))!;

        var masalar = new List<(string Ad, string Anahtar)>();
        for (var i = 1; i <= 10; i++)
        {
            var a = Anahtar.Uret(12);
            Veritabani.Calistir(b, "INSERT INTO Masa (IsletmeId, Ad, Anahtar, Sira) VALUES ($i, $a, $k, $s)",
                ("$i", isletmeId), ("$a", i.ToString()), ("$k", a), ("$s", i));
            masalar.Add((i.ToString(), a));
        }

        var menu = new (string Kategori, (string Ad, string Aciklama, int Tl, string Rozet, string Not)[] Urunler)[]
        {
            ("Kahvaltı", [
                ("Serpme Kahvaltı", "İki kişilik; peynir çeşitleri, zeytin, bal-kaymak, sıcaklar.", 650, "Popüler", "2 kişilik"),
                ("Menemen", "Domates, biber, köy yumurtası. Kaşarlı seçeneğiyle.", 180, "", "15 dk"),
                ("Kaşarlı Tost", "Ekşi mayalı ekmek, eski kaşar, yanında turşu.", 140, "", ""),
                ("Avokadolu Yumurta", "Tereyağında çırpılmış yumurta, dilim avokado, pul biber.", 220, "Yeni", "Vejetaryen")
            ]),
            ("Sıcak İçecekler", [
                ("Türk Kahvesi", "Lokum ile servis edilir.", 90, "", ""),
                ("Latte", "Çift shot espresso, buharda süt. Bitkisel süt seçeneği.", 120, "Popüler", ""),
                ("Demleme Çay", "İnce belli bardakta.", 35, "", "")
            ]),
            ("Soğuk İçecekler", [
                ("Ev Yapımı Limonata", "Taze nane ile.", 95, "", ""),
                ("Soğuk Çay", "Demleme çay, limon ve bol buz.", 85, "", "")
            ]),
            ("Tatlılar", [
                ("San Sebastian", "Akışkan çikolata sosu ile.", 210, "Yeni", ""),
                ("Fırın Sütlaç", "Fındık kırığı ile.", 120, "", "")
            ])
        };
        var kSira = 0;
        foreach (var (kategori, urunler) in menu)
        {
            var kId = (long)Veritabani.Calistir(b, "INSERT INTO Kategori (IsletmeId, Ad, Sira) VALUES ($i, $a, $s) RETURNING Id",
                ("$i", isletmeId), ("$a", kategori), ("$s", ++kSira))!;
            var uSira = 0;
            foreach (var u in urunler)
                Veritabani.Calistir(b, """
                    INSERT INTO Urun (KategoriId, Ad, Aciklama, Fiyat, Rozet, Not_, Sira)
                    VALUES ($k, $a, $c, $f, $r, $n, $s)
                    """, ("$k", kId), ("$a", u.Ad), ("$c", u.Aciklama), ("$f", u.Tl * 100L), ("$r", u.Rozet), ("$n", u.Not), ("$s", ++uSira));
        }
        islem.Commit();

        var metin = new StringBuilder()
            .AppendLine("Örnek Kafe demo bağlantıları (alan adının sonuna ekleyin, ör. https://qrmenu.cevikpos.com/...)")
            .AppendLine()
            .AppendLine($"Genel menü (masasız):  /{Slug}")
            .AppendLine($"Garson ekranı:         /garson/{Slug}#{garsonAnahtari}")
            .AppendLine("  (# sonrasındaki anahtar sunucuya gönderilmez; bağlantıyı yalnızca personelle paylaşın)")
            .AppendLine()
            .AppendLine("Masalar:");
        foreach (var (ad, a) in masalar) metin.AppendLine($"  Masa {ad,-3} /{Slug}/m/{a}");
        File.WriteAllText(yollar.DemoBaglantilariDosyasi, metin.ToString());
        log.LogWarning("Demo işletme oluşturuldu. Bağlantılar: {Dosya}", yollar.DemoBaglantilariDosyasi);
    }

    private const string Karsilama = "Taze demlenmiş çay, fırından yeni çıkmış lezzetler.";

    /// <summary>
    /// Canlıdaki mevcut Örnek Kafe'yi BİR KEZ yeni vitrin görünümüne geçirir (sonradan panelden seçilen görünüm korunur).
    /// </summary>
    public static void GorunumuGuncelle(Veritabani db, VeriYollari yollar)
    {
        var isaret = Path.Combine(yollar.Kok, "ornek-gorunum.v1");
        if (File.Exists(isaret)) return;
        using var b = db.Ac();
        Veritabani.Calistir(b, """
            UPDATE Isletme SET Sablon = 'vitrin', Karsilama = CASE WHEN Karsilama = '' THEN $k ELSE Karsilama END
            WHERE Slug = $s AND DemoBitis IS NULL
            """, ("$k", Karsilama), ("$s", Slug));
        File.WriteAllText(isaret, DateTime.UtcNow.ToString("O"));
    }

    // Ürün adı → Assets/ornek içindeki fotoğraf
    private static readonly Dictionary<string, string> Illustrasyonlar = new()
    {
        ["Serpme Kahvaltı"] = "serpme-kahvalti.jpg", ["Menemen"] = "menemen.jpg", ["Kaşarlı Tost"] = "kasarli-tost.jpg",
        ["Avokadolu Yumurta"] = "avokadolu-yumurta.jpg", ["Türk Kahvesi"] = "turk-kahvesi.jpg", ["Latte"] = "latte.jpg",
        ["Demleme Çay"] = "demleme-cay.jpg", ["Ev Yapımı Limonata"] = "limonata.jpg", ["Soğuk Çay"] = "soguk-cay.jpg",
        ["San Sebastian"] = "san-sebastian.jpg", ["Fırın Sütlaç"] = "firin-sutlac.jpg"
    };

    /// <summary>
    /// Örnek Kafe'ye logo ve ürün fotoğraflarını BİR KEZ ekler (canlıdaki mevcut veritabanı dahil).
    /// v1 (illüstrasyon) yüklenmiş bir kurulumda illüstrasyonları fotoğraflarla değiştirir; sonrasında
    /// panelden değiştirilen ya da kaldırılan görsel geri yazılmaz.
    /// </summary>
    public static void GorselleriEkle(Veritabani db, VeriYollari yollar, GorselDeposu gorseller, string kaynak, ILogger log)
    {
        var isaret = Path.Combine(yollar.Kok, "ornek-gorseller.v3");
        if (File.Exists(isaret) || !Directory.Exists(kaynak)) return;
        using var b = db.Ac();
        if (Veritabani.Calistir(b, "SELECT Id FROM Isletme WHERE Slug = $s AND DemoBitis IS NULL", ("$s", Slug)) is not long id) return;
        var yukselt = File.Exists(Path.Combine(yollar.Kok, "ornek-gorseller.v1")) || File.Exists(Path.Combine(yollar.Kok, "ornek-gorseller.v2"));

        if (yukselt)
        {
            // v1 menüsündeki Ice Latte, fotoğrafı olan Soğuk Çay'a dönüşür (yalnızca hâlâ ilk hâlindeyse)
            Veritabani.Calistir(b, """
                UPDATE Urun SET Ad = 'Soğuk Çay', Aciklama = 'Demleme çay, limon ve bol buz.', Fiyat = 8500
                WHERE Ad = 'Ice Latte' AND Aciklama = 'Buzlu, çift shot.' AND KategoriId IN (SELECT Id FROM Kategori WHERE IsletmeId = $i)
                """, ("$i", id));
            Veritabani.Calistir(b, """
                UPDATE Urun SET Aciklama = 'Tereyağında çırpılmış yumurta, dilim avokado, pul biber.'
                WHERE Ad = 'Avokadolu Yumurta' AND Aciklama = 'Ekşi maya üzerinde avokado ezmesi ve poşe yumurta.'
                  AND KategoriId IN (SELECT Id FROM Kategori WHERE IsletmeId = $i)
                """, ("$i", id));
        }

        var eklenen = 0;
        string? Aktar(string dosya) => File.Exists(Path.Combine(kaynak, dosya)) ? gorseller.IceAktar(File.ReadAllBytes(Path.Combine(kaynak, dosya))) : null;

        if (Aktar("logo.png") is { } logo)
            eklenen += Convert.ToInt32(Veritabani.Calistir(b, "UPDATE Isletme SET Logo = $l WHERE Id = $i AND Logo IS NULL RETURNING 1", ("$l", logo), ("$i", id)) ?? 0);
        foreach (var (urun, dosya) in Illustrasyonlar)
            if (Aktar(dosya) is { } ad)
                eklenen += Convert.ToInt32(Veritabani.Calistir(b, """
                    UPDATE Urun SET Gorsel = $g WHERE ($y = 1 OR Gorsel IS NULL) AND Ad = $a
                      AND KategoriId IN (SELECT Id FROM Kategori WHERE IsletmeId = $i) RETURNING 1
                    """, ("$g", ad), ("$y", yukselt ? 1 : 0), ("$a", urun), ("$i", id)) ?? 0);

        File.WriteAllText(isaret, DateTime.UtcNow.ToString("O"));
        log.LogInformation("Örnek Kafe'ye {Sayi} görsel eklendi.", eklenen);
    }
}
