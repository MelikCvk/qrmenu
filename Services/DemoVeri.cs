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
            "INSERT INTO Isletme (Slug, Ad, GarsonAnahtari, Olusturma) VALUES ($s, $a, $g, $o) RETURNING Id",
            ("$s", Slug), ("$a", "Örnek Kafe"), ("$g", garsonAnahtari), ("$o", Saat.SimdiMs(zaman)))!;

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
                ("Avokadolu Yumurta", "Ekşi maya üzerinde avokado ezmesi ve poşe yumurta.", 220, "Yeni", "Vejetaryen")
            ]),
            ("Sıcak İçecekler", [
                ("Türk Kahvesi", "Lokum ile servis edilir.", 90, "", ""),
                ("Latte", "Çift shot espresso, buharda süt. Bitkisel süt seçeneği.", 120, "Popüler", ""),
                ("Demleme Çay", "İnce belli bardakta.", 35, "", "")
            ]),
            ("Soğuk İçecekler", [
                ("Ev Yapımı Limonata", "Taze nane ile.", 95, "", ""),
                ("Ice Latte", "Buzlu, çift shot.", 130, "", "")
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
}
