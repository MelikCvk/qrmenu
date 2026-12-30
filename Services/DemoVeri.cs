using System.Text;

namespace QrMenu.Services;

/// <summary>
/// Veritabanı boşsa "Örnek Kafe" demo işletmesini kurar (satışta gösterilecek canlı örnek).
/// Masa ve garson ekranı bağlantıları App_Data/demo-baglantilar.txt dosyasına yazılır.
/// </summary>
public static class DemoVeri
{
    public const string Slug = "ornek-kafe";
    /// <summary>Tanıtım sayfasındaki QR'ın açtığı masa. Bütün ziyaretçiler ortak kullanır.</summary>
    public const string VitrinMasasi = "7";

    public static void GerekirseOlustur(Veritabani db, VeriYollari yollar, TimeProvider zaman, ILogger log)
    {
        using var b = db.Ac();
        if (Convert.ToInt64(Veritabani.Calistir(b, "SELECT COUNT(*) FROM Isletme")) > 0) return;

        using var islem = b.BeginTransaction();
        var garsonAnahtari = Anahtar.Uret(24);
        // Demo her saatte denenebilsin diye açılış/kapanış boş (her zaman açık)
        var isletmeId = (long)Veritabani.Calistir(b,
            "INSERT INTO Isletme (Slug, Ad, GarsonAnahtari, Olusturma, Sablon, Karsilama, SiparisAcik) VALUES ($s, $a, $g, $o, 'vitrin', $k, 1) RETURNING Id",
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

    // Örnek Kafe'nin vitrin içeriği: İngilizce adlar, alerjenler, porsiyon seçenekleri
    private static readonly (string Ad, string AdEn, string AciklamaEn, string Alerjen, string Secenek)[] UrunEkleri =
    [
        ("Serpme Kahvaltı", "Turkish Breakfast Spread", "For two: cheese selection, olives, honey & clotted cream, hot dishes.", "gluten,sut,yumurta,susam", ""),
        ("Menemen", "Menemen", "Tomatoes, peppers and free-range eggs. Also with kashar cheese.", "yumurta,vejetaryen", "Sade\t18000\nKaşarlı\t21000"),
        ("Kaşarlı Tost", "Cheese Toastie", "Sourdough bread, aged kashar cheese, pickles on the side.", "gluten,sut,vejetaryen", ""),
        ("Avokadolu Yumurta", "Avocado & Eggs", "Butter-scrambled eggs, sliced avocado, chili flakes.", "yumurta,sut,vejetaryen", ""),
        ("Türk Kahvesi", "Turkish Coffee", "Served with Turkish delight.", "vegan", "Tek\t9000\nDuble\t13000"),
        ("Latte", "Latte", "Double shot espresso, steamed milk. Plant milk available.", "sut,vejetaryen", "Küçük\t12000\nBüyük\t15000\nYulaf sütüyle\t14000"),
        ("Demleme Çay", "Brewed Tea", "In a traditional tulip glass.", "vegan", "Bardak\t3500\nFincan\t5500"),
        ("Ev Yapımı Limonata", "Homemade Lemonade", "With fresh mint.", "vegan", ""),
        ("Soğuk Çay", "Iced Tea", "Brewed tea, lemon and plenty of ice.", "vegan", ""),
        ("San Sebastian", "Basque Cheesecake", "With flowing chocolate sauce.", "gluten,sut,yumurta,vejetaryen", ""),
        ("Fırın Sütlaç", "Baked Rice Pudding", "Topped with crushed hazelnuts.", "sut,kuruyemis,vejetaryen", "")
    ];

    private static readonly (string Tr, string En)[] KategoriEkleri =
        [("Kahvaltı", "Breakfast"), ("Sıcak İçecekler", "Hot Drinks"), ("Soğuk İçecekler", "Cold Drinks"), ("Tatlılar", "Desserts")];

    // Başlık, açıklama, İngilizceleri, fotoğrafı alınacak ürün
    private static readonly (string Baslik, string Aciklama, string BaslikEn, string AciklamaEn, string Urun)[] Kampanyalar =
    [
        ("Kahvaltıda çay sınırsız", "Hafta içi 08.00–12.00, serpme kahvaltıyla.", "Free-flow tea at breakfast", "Weekdays 8–12 am with the breakfast spread.", "Serpme Kahvaltı"),
        ("Tatlı + kahve 250 ₺", "15.00–17.00 arası San Sebastian ya da sütlaç, yanında Türk kahvesi.", "Dessert + coffee for ₺250", "3–5 pm: cheesecake or rice pudding with Turkish coffee.", "San Sebastian"),
        ("Limonatada 2 al 1 öde", "Her gün 14.00'e kadar, taze naneli.", "Lemonade: buy 2, pay 1", "Every day until 2 pm.", "Ev Yapımı Limonata")
    ];

    /// <summary>
    /// Örnek Kafe'ye kampanyaları, alerjenleri, porsiyon seçeneklerini ve İngilizce menüyü BİR KEZ ekler
    /// (canlıdaki mevcut kayıt dahil; panelden doldurulmuş alanların üzerine yazmaz).
    /// </summary>
    public static void IcerikGuncelle(Veritabani db, VeriYollari yollar)
    {
        var isaret = Path.Combine(yollar.Kok, "ornek-icerik.v1");
        if (File.Exists(isaret)) return;
        using var b = db.Ac();
        if (Veritabani.Calistir(b, "SELECT Id FROM Isletme WHERE Slug = $s AND DemoBitis IS NULL", ("$s", Slug)) is not long id) return;
        using var islem = b.BeginTransaction();
        Veritabani.Calistir(b, "UPDATE Isletme SET Ingilizce = 1, KarsilamaEn = CASE WHEN KarsilamaEn = '' THEN $k ELSE KarsilamaEn END WHERE Id = $i",
            ("$k", "Freshly brewed tea, warm bakes straight from the oven."), ("$i", id));
        foreach (var (tr, en) in KategoriEkleri)
            Veritabani.Calistir(b, "UPDATE Kategori SET AdEn = $e WHERE IsletmeId = $i AND Ad = $a AND AdEn = ''", ("$e", en), ("$i", id), ("$a", tr));
        foreach (var u in UrunEkleri)
            Veritabani.Calistir(b, """
                UPDATE Urun SET AdEn = $ae, AciklamaEn = $ce,
                    Alerjen = CASE WHEN Alerjen = '' THEN $al ELSE Alerjen END,
                    Secenek = CASE WHEN Secenek = '' THEN $se ELSE Secenek END
                WHERE Ad = $a AND AdEn = '' AND KategoriId IN (SELECT Id FROM Kategori WHERE IsletmeId = $i)
                """, ("$ae", u.AdEn), ("$ce", u.AciklamaEn), ("$al", u.Alerjen), ("$se", u.Secenek), ("$a", u.Ad), ("$i", id));
        // "Vejetaryen" artık alerjen/içerik etiketi; kısa notta tekrar etmesin
        Veritabani.Calistir(b, "UPDATE Urun SET Not_ = '' WHERE Not_ = 'Vejetaryen' AND Alerjen LIKE '%vejetaryen%' AND KategoriId IN (SELECT Id FROM Kategori WHERE IsletmeId = $i)", ("$i", id));
        if (Convert.ToInt64(Veritabani.Calistir(b, "SELECT COUNT(*) FROM Kampanya WHERE IsletmeId = $i", ("$i", id))) == 0)
        {
            var sira = 0;
            foreach (var k in Kampanyalar)
                Veritabani.Calistir(b, """
                    INSERT INTO Kampanya (IsletmeId, Baslik, Aciklama, BaslikEn, AciklamaEn, Gorsel, Sira)
                    VALUES ($i, $b, $a, $be, $ae, (SELECT u.Gorsel FROM Urun u JOIN Kategori c ON c.Id = u.KategoriId WHERE c.IsletmeId = $i AND u.Ad = $u LIMIT 1), $s)
                    """, ("$i", id), ("$b", k.Baslik), ("$a", k.Aciklama), ("$be", k.BaslikEn), ("$ae", k.AciklamaEn), ("$u", k.Urun), ("$s", ++sira));
        }
        islem.Commit();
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

    // ---- Sürüm 2: örnek menü bütün özellikleri göstersin ----
    // (Kategori, saat aralığı, İngilizce ad)
    private static readonly (string Ad, string Saat, string AdEn)[] YeniKategoriler =
    [
        ("Öğle Menüsü", "12:00-16:00", "Lunch Menu"),
        ("Ana Yemekler", "", "Mains"),
    ];

    private sealed record YeniUrun(string Kategori, string Ad, string Aciklama, int Tl, string Rozet, string Not, string Alerjen, int Kalori,
        string Secenek, string AdEn, string AciklamaEn, string Gorsel = "");

    private static readonly YeniUrun[] YeniUrunler =
    [
        new("Kahvaltı", "Pankek", "Üç kat pankek, akçaağaç şurubu ve mevsim meyveleri.", 190, "", "", "gluten,sut,yumurta,vejetaryen", 520, "", "Pancakes", "Three fluffy pancakes, maple syrup and seasonal fruit.", "pankek.jpg"),
        new("Kahvaltı", "Sucuklu Yumurta", "Sahanda kasap sucuk ve iki köy yumurtası.", 210, "", "10 dk", "yumurta", 480, "", "Eggs with Sucuk", "Pan-fried Turkish beef sausage with two free-range eggs.", "sucuklu-yumurta.jpg"),
        new("Öğle Menüsü", "Günün Çorbası", "Mercimek çorbası; limon ve kıtır ekmekle.", 110, "", "", "gluten,kereviz,vejetaryen", 210, "", "Soup of the Day", "Red lentil soup with lemon and croutons.", "mercimek-corbasi.jpg"),
        new("Öğle Menüsü", "Öğle Tabağı", "Köri soslu tavuk, tereyağlı pilav ve mevsim salata.", 290, "Şefin önerisi", "", "sut,kereviz,hardal", 680, "Ayranlı\t29000\nLimonatalı\t32000", "Lunch Plate", "Chicken curry, buttered rice and a seasonal salad.", "kori-tavuk.jpg"),
        new("Ana Yemekler", "Ev Burgeri", "150 g dana köfte, cheddar, karamelize soğan; patates kızartmasıyla.", 340, "Popüler", "", "gluten,sut,yumurta,susam,hardal", 920, "Tek köfte\t34000\nDuble köfte\t42000", "House Burger", "150 g beef patty, cheddar, caramelised onions; with fries.", "hamburger.jpg"),
        new("Ana Yemekler", "Tavuk Wrap", "Izgara tavuk, roka, közlenmiş biber ve yoğurtlu sos.", 260, "", "", "gluten,sut", 610, "", "Chicken Wrap", "Grilled chicken, rocket, roasted peppers and yoghurt sauce.", "tavuk-wrap.jpg"),
        new("Ana Yemekler", "Sezar Salata", "Marul, ızgara tavuk, parmesan, kruton ve sezar sos.", 240, "", "", "gluten,sut,yumurta,balik,hardal", 450, "", "Caesar Salad", "Romaine, grilled chicken, parmesan, croutons, Caesar dressing.", "sezar-salata.jpg"),
        new("Ana Yemekler", "Fettuccine Alfredo", "Kremalı parmesan sos ve mantar; tavuklu seçeneğiyle.", 270, "", "", "gluten,sut,yumurta", 780, "Sade\t27000\nTavuklu\t31000", "Fettuccine Alfredo", "Creamy parmesan sauce and mushrooms; also with chicken.", "fettuccine.jpg"),
        new("Ana Yemekler", "Patates Kızartması", "Çıtır patates, ev yapımı sosla.", 110, "", "", "vegan", 380, "Küçük\t11000\nBüyük\t15000", "French Fries", "Crispy fries with our house dip.", "patates.jpg"),
        new("Sıcak İçecekler", "Americano", "Çift shot espresso, sıcak su.", 100, "", "", "vegan", 10, "Küçük\t10000\nBüyük\t12500", "Americano", "Double shot espresso topped with hot water.", "americano.jpg"),
        new("Sıcak İçecekler", "Cappuccino", "Espresso, buharda süt ve yoğun süt köpüğü.", 120, "", "", "sut,vejetaryen", 130, "", "Cappuccino", "Espresso, steamed milk and thick foam.", "cappuccino.jpg"),
        new("Sıcak İçecekler", "Sıcak Çikolata", "Bitter çikolata, buharda süt ve krema.", 140, "", "", "sut,vejetaryen", 320, "", "Hot Chocolate", "Dark chocolate, steamed milk and whipped cream.", "sicak-cikolata.jpg"),
        new("Soğuk İçecekler", "Ice Latte", "Çift shot espresso, soğuk süt ve buz.", 130, "", "", "sut,vejetaryen", 150, "Normal\t13000\nYulaf sütüyle\t15000", "Iced Latte", "Double shot espresso, cold milk and ice.", "ice-latte.jpg"),
        new("Soğuk İçecekler", "Çilekli Smoothie", "Çilek, muz ve yoğurt; şeker eklenmez.", 150, "Yeni", "", "sut,vejetaryen", 210, "", "Strawberry Smoothie", "Strawberry, banana and yoghurt; no added sugar.", "smoothie.jpg"),
        new("Soğuk İçecekler", "Taze Portakal Suyu", "Günlük sıkım portakal.", 120, "", "", "vegan", 110, "", "Fresh Orange Juice", "Freshly squeezed every day.", "portakal-suyu.jpg"),
        new("Tatlılar", "Tiramisu", "Mascarpone, espresso ile ıslatılmış kedi dili, kakao.", 220, "Popüler", "", "gluten,sut,yumurta,vejetaryen", 450, "", "Tiramisu", "Mascarpone, espresso-soaked ladyfingers and cocoa.", "tiramisu.jpg"),
        new("Tatlılar", "Brownie ve Dondurma", "Sıcak brownie, vanilyalı dondurma.", 200, "", "", "gluten,sut,yumurta,kuruyemis,vejetaryen", 520, "", "Brownie & Ice Cream", "Warm brownie with vanilla ice cream.", "brownie.jpg"),
        new("Tatlılar", "Waffle", "Çilek, muz ve çikolata sos.", 230, "", "", "gluten,sut,yumurta,vejetaryen", 610, "", "Waffle", "Strawberries, banana and chocolate sauce.", "waffle.jpg"),
    ];

    private static readonly (string Ad, int Kalori)[] EskiKaloriler =
    [
        ("Serpme Kahvaltı", 1100), ("Menemen", 320), ("Kaşarlı Tost", 450), ("Avokadolu Yumurta", 410), ("Türk Kahvesi", 10), ("Latte", 190),
        ("Demleme Çay", 2), ("Ev Yapımı Limonata", 140), ("Soğuk Çay", 90), ("San Sebastian", 480), ("Fırın Sütlaç", 300),
    ];

    private static readonly (string Urun, string[] Oneriler)[] Oneriler =
    [
        ("Serpme Kahvaltı", ["Demleme Çay", "Taze Portakal Suyu"]), ("Menemen", ["Demleme Çay"]), ("Kaşarlı Tost", ["Demleme Çay", "Ev Yapımı Limonata"]),
        ("Pankek", ["Latte", "Taze Portakal Suyu"]), ("Ev Burgeri", ["Patates Kızartması", "Ev Yapımı Limonata"]), ("Tavuk Wrap", ["Patates Kızartması", "Soğuk Çay"]),
        ("Sezar Salata", ["Ev Yapımı Limonata"]), ("Fettuccine Alfredo", ["Soğuk Çay"]), ("Latte", ["San Sebastian", "Brownie ve Dondurma"]),
        ("Türk Kahvesi", ["Fırın Sütlaç"]), ("Cappuccino", ["Tiramisu"]), ("Tiramisu", ["Türk Kahvesi"]), ("San Sebastian", ["Latte"]), ("Waffle", ["Sıcak Çikolata"]),
    ];

    private static readonly string[] KategoriSirasi = ["Kahvaltı", "Öğle Menüsü", "Ana Yemekler", "Sıcak İçecekler", "Soğuk İçecekler", "Tatlılar"];

    /// <summary>
    /// Örnek Kafe'yi BİR KEZ zenginleştirir: yeni kategori ve ürünler (fotoğraf, kalori, alerjen, seçenek, İngilizce), saatli öğle menüsü,
    /// "yanında iyi gider" önerileri, iletişim (WhatsApp, telefon, konum, Wi-Fi, rezervasyon) ve ek diller.
    /// Yalnızca boş alanlar doldurulur, aynı adlı ürün/kategori yeniden eklenmez; panelden yapılan değişikliğe dokunulmaz.
    /// </summary>
    public static void Zenginlestir(Veritabani db, VeriYollari yollar, GorselDeposu gorseller, string kaynak, string whatsapp, string telefon, ILogger log)
    {
        var isaret = Path.Combine(yollar.Kok, "ornek-icerik.v2");
        if (File.Exists(isaret)) return;
        using var b = db.Ac();
        if (Veritabani.Calistir(b, "SELECT Id FROM Isletme WHERE Slug = $s AND DemoBitis IS NULL", ("$s", Slug)) is not long id) return;

        // Fotoğraf kaynakları (lisans gereği ürün fotoğrafının altında gösterilir): dosya → "Foto: …"
        var kaynaklar = new Dictionary<string, string>();
        var kaynakDosyasi = Path.Combine(kaynak, "KAYNAKLAR.tsv");
        if (File.Exists(kaynakDosyasi))
            foreach (var satir in File.ReadAllLines(kaynakDosyasi))
                if (satir.Split('\t') is [var dosya, var metin, ..] && !dosya.StartsWith('#')) kaynaklar[dosya] = metin;
        string? Aktar(string dosya) => dosya.Length > 0 && File.Exists(Path.Combine(kaynak, dosya)) ? gorseller.IceAktar(File.ReadAllBytes(Path.Combine(kaynak, dosya))) : null;

        using var islem = b.BeginTransaction();
        long? KategoriBul(string ad) => Veritabani.Calistir(b, "SELECT Id FROM Kategori WHERE IsletmeId = $i AND Ad = $a", ("$i", id), ("$a", ad)) as long?;
        var eskiSira = string.Join(",", KategoriSirasi.Select(k => KategoriBul(k) is { } kid ? Convert.ToString(Veritabani.Calistir(b, "SELECT Sira FROM Kategori WHERE Id = $k", ("$k", kid))) : "-"));
        foreach (var (ad, saat, en) in YeniKategoriler)
            if (KategoriBul(ad) is null)
                Veritabani.Calistir(b, "INSERT INTO Kategori (IsletmeId, Ad, Sira, AdEn, Saat) VALUES ($i, $a, (SELECT COALESCE(MAX(Sira), 0) + 1 FROM Kategori WHERE IsletmeId = $i), $e, $s)",
                    ("$i", id), ("$a", ad), ("$e", en), ("$s", saat));
        // Kategoriler hâlâ ilk sıralarındaysa yeni sıraya diz (yönetici sırayı değiştirdiyse dokunma)
        if (eskiSira == "1,-,-,2,3,4")
            for (var i = 0; i < KategoriSirasi.Length; i++)
                Veritabani.Calistir(b, "UPDATE Kategori SET Sira = $s WHERE IsletmeId = $i AND Ad = $a", ("$s", i + 1), ("$i", id), ("$a", KategoriSirasi[i]));

        var eklenen = 0;
        foreach (var u in YeniUrunler)
        {
            if (KategoriBul(u.Kategori) is not { } kid) continue;
            if (Veritabani.Calistir(b, "SELECT 1 FROM Urun u JOIN Kategori c ON c.Id = u.KategoriId WHERE c.IsletmeId = $i AND u.Ad = $a", ("$i", id), ("$a", u.Ad)) is not null) continue;
            var gorsel = Aktar(u.Gorsel);
            Veritabani.Calistir(b, """
                INSERT INTO Urun (KategoriId, Ad, Aciklama, Fiyat, Rozet, Not_, Sira, Alerjen, Secenek, AdEn, AciklamaEn, Kalori, Gorsel, GorselKaynak)
                VALUES ($k, $a, $c, $f, $r, $n, (SELECT COALESCE(MAX(Sira), 0) + 1 FROM Urun WHERE KategoriId = $k), $al, $se, $ae, $ce, $kc, $g, $gk)
                """, ("$k", kid), ("$a", u.Ad), ("$c", u.Aciklama), ("$f", u.Tl * 100L), ("$r", u.Rozet), ("$n", u.Not), ("$al", u.Alerjen), ("$se", u.Secenek),
                ("$ae", u.AdEn), ("$ce", u.AciklamaEn), ("$kc", u.Kalori), ("$g", (object?)gorsel ?? DBNull.Value),
                ("$gk", gorsel is not null && kaynaklar.TryGetValue(u.Gorsel, out var k) ? k : ""));
            eklenen++;
        }
        foreach (var (ad, kcal) in EskiKaloriler)
            Veritabani.Calistir(b, "UPDATE Urun SET Kalori = $c WHERE Ad = $a AND Kalori IS NULL AND KategoriId IN (SELECT Id FROM Kategori WHERE IsletmeId = $i)", ("$c", kcal), ("$a", ad), ("$i", id));

        long? UrunId(string ad) => Veritabani.Calistir(b, "SELECT u.Id FROM Urun u JOIN Kategori c ON c.Id = u.KategoriId WHERE c.IsletmeId = $i AND u.Ad = $a ORDER BY u.Id LIMIT 1", ("$i", id), ("$a", ad)) as long?;
        foreach (var (urun, oneriler) in Oneriler)
        {
            var idler = oneriler.Select(UrunId).OfType<long>().ToList();
            if (UrunId(urun) is { } uid && idler.Count > 0)
                Veritabani.Calistir(b, "UPDATE Urun SET Oneri = $o WHERE Id = $u AND Oneri = ''", ("$o", string.Join(",", idler)), ("$u", uid));
        }

        // İletişim: tanıtım sitesinin numarası (misafir "WhatsApp"a dokununca bize yazar); konum ve Wi-Fi örnek
        static string Arti(string n) => n.Length > 0 && char.IsAsciiDigit(n[0]) && !n.StartsWith('0') && n.Length > 10 ? "+" + n : n;
        var (iletisim, _) = IletisimBilgisi.Temizle("", Arti(whatsapp), Arti(telefon), OrnekKonum,
            "OrnekKafe-Misafir", "hosgeldiniz", whatsapp.Length > 0 || telefon.Length > 0);
        iletisim ??= IletisimBilgisi.Temizle("", "", "", OrnekKonum, "OrnekKafe-Misafir", "hosgeldiniz", false).Bilgi;
        if (iletisim is not null)
            Veritabani.Calistir(b, "UPDATE Isletme SET Iletisim = $l WHERE Id = $i AND Iletisim = ''", ("$l", iletisim.Yaz()), ("$i", id));
        Veritabani.Calistir(b, "UPDATE Isletme SET EkDiller = 'ar,ru,de' WHERE Id = $i AND EkDiller = ''", ("$i", id));
        islem.Commit();
        File.WriteAllText(isaret, DateTime.UtcNow.ToString("O"));
        log.LogInformation("Örnek Kafe zenginleştirildi: {Sayi} yeni ürün.", eklenen);
    }

    /// <summary>
    /// Yeni ürünlerin fotoğrafları (Assets/ornek, kaynakları KAYNAKLAR.tsv): fotoğrafı OLMAYAN ürüne BİR KEZ eklenir;
    /// panelden konmuş ya da kaldırılmış fotoğrafa dokunulmaz.
    /// </summary>
    public static void YeniGorseller(Veritabani db, VeriYollari yollar, GorselDeposu gorseller, string kaynak, ILogger log)
    {
        // İşaret dosyası işlenmiş fotoğrafları tutar: sonradan eklenen fotoğraf da bir kez işlenir
        var isaret = Path.Combine(yollar.Kok, "ornek-gorseller.v4");
        var kaynakDosyasi = Path.Combine(kaynak, "KAYNAKLAR.tsv");
        if (!File.Exists(kaynakDosyasi)) return;
        var islenmis = File.Exists(isaret) ? File.ReadAllLines(isaret).ToHashSet() : [];
        using var b = db.Ac();
        if (Veritabani.Calistir(b, "SELECT Id FROM Isletme WHERE Slug = $s AND DemoBitis IS NULL", ("$s", Slug)) is not long id) return;
        var kaynaklar = File.ReadAllLines(kaynakDosyasi).Select(x => x.Split('\t')).Where(x => x.Length >= 2 && !x[0].StartsWith('#')).ToDictionary(x => x[0], x => x[1]);
        var eklenen = 0;
        foreach (var u in YeniUrunler)
        {
            if (islenmis.Contains(u.Gorsel) || !kaynaklar.TryGetValue(u.Gorsel, out var kaynakYazisi) || !File.Exists(Path.Combine(kaynak, u.Gorsel))) continue;
            islenmis.Add(u.Gorsel);
            var urunId = Veritabani.Calistir(b, """
                SELECT u.Id FROM Urun u JOIN Kategori c ON c.Id = u.KategoriId
                WHERE c.IsletmeId = $i AND u.Ad = $a AND u.Gorsel IS NULL ORDER BY u.Id LIMIT 1
                """, ("$i", id), ("$a", u.Ad)) as long?;
            if (urunId is not { } uid) continue;
            var ad = gorseller.IceAktar(File.ReadAllBytes(Path.Combine(kaynak, u.Gorsel)));
            if (ad is null) continue;
            Veritabani.Calistir(b, "UPDATE Urun SET Gorsel = $g, GorselKaynak = $k WHERE Id = $u AND Gorsel IS NULL", ("$g", ad), ("$k", kaynakYazisi), ("$u", uid));
            eklenen++;
        }
        // Ice Latte ilk eklendiğinde aynı adlı eski çizimi almıştı: gerçek fotoğrafla BİR KEZ değiştir
        if (!islenmis.Contains("ice-latte.v2") && kaynaklar.ContainsKey("ice-latte.jpg") && File.Exists(Path.Combine(kaynak, "ice-latte.jpg"))
            && gorseller.IceAktar(File.ReadAllBytes(Path.Combine(kaynak, "ice-latte.jpg"))) is { } latte)
        {
            eklenen += Convert.ToInt32(Veritabani.Calistir(b, """
                UPDATE Urun SET Gorsel = $g, GorselKaynak = '' WHERE Ad = 'Ice Latte'
                  AND KategoriId IN (SELECT Id FROM Kategori WHERE IsletmeId = $i) RETURNING 1
                """, ("$g", latte), ("$i", id)) ?? 0);
            islenmis.Add("ice-latte.v2");
        }
        File.WriteAllLines(isaret, islenmis);
        if (eklenen > 0) log.LogInformation("Örnek Kafe'ye {Sayi} yeni ürün fotoğrafı eklendi.", eklenen);
    }

    private const string OrnekKonum = "https://www.google.com/maps/search/?api=1&query=Kad%C4%B1k%C3%B6y+Moda+%C4%B0stanbul";
    private const string CevikPosHarita = "https://maps.app.goo.gl/gx4qfhkhwrjoKgQZA";

    /// <summary>
    /// Örnek Kafe'ye ÇevikPos'un gerçek Instagram'ını ve Google haritası/yorum bağlantısını BİR KEZ ekler.
    /// Yalnız boş alanlar ve önceki sürümün örnek konumu değişir; panelden girilen değere dokunulmaz.
    /// </summary>
    public static void Baglantilar(Veritabani db, VeriYollari yollar, ILogger log)
    {
        var isaret = Path.Combine(yollar.Kok, "ornek-baglantilar.v1");
        if (File.Exists(isaret)) return;
        using var b = db.Ac();
        if (Veritabani.Calistir(b, "SELECT Id FROM Isletme WHERE Slug = $s AND DemoBitis IS NULL", ("$s", Slug)) is not long id) return;
        var eski = IletisimBilgisi.Coz(Veritabani.Calistir(b, "SELECT Iletisim FROM Isletme WHERE Id = $i", ("$i", id)) as string);
        var yeni = eski with
        {
            Instagram = eski.Instagram.Length == 0 ? "cevikpos" : eski.Instagram,
            Harita = eski.Harita.Length == 0 || eski.Harita == OrnekKonum ? CevikPosHarita : eski.Harita,
        };
        if (yeni != eski) Veritabani.Calistir(b, "UPDATE Isletme SET Iletisim = $l WHERE Id = $i", ("$l", yeni.Yaz()), ("$i", id));
        Veritabani.Calistir(b, "UPDATE Isletme SET GoogleYorum = $g WHERE Id = $i AND GoogleYorum = ''", ("$g", CevikPosHarita), ("$i", id));
        File.WriteAllText(isaret, DateTime.UtcNow.ToString("O"));
        log.LogInformation("Örnek Kafe'ye Instagram ve Google bağlantıları eklendi.");
    }
}
