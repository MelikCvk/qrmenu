namespace QrMenu.Services;

/// <summary>
/// Sektöre göre hazır örnek menüler (Toplu ekle biçiminde, bkz. <see cref="TopluMenu"/>).
/// İşletme birini seçince liste Toplu ekle kutusuna dolar; fiyatları ve ürünleri düzenleyip kaydeder.
/// Fiyatlar yalnızca başlangıç önerisidir.
/// </summary>
public static class HazirMenuler
{
    public sealed record HazirMenu(string Kod, string Ad, string Simge, string Liste);

    public static readonly IReadOnlyList<HazirMenu> Liste =
    [
        new("kafe", "Kafe & Kahveci", "☕", """
            # Sıcak Kahveler
            Espresso | Tek 90 | Duble 120
            Americano | Orta 120 | Büyük 140
            Latte | Orta 140 | Büyük 160 | sütlü, yumuşak içim
            Cappuccino | Orta 140 | Büyük 160
            Flat White 150
            Mocha | Orta 155 | Büyük 175 | çikolatalı
            Türk Kahvesi | Tek 90 | Duble 130
            # Soğuk Kahveler
            Ice Latte 155
            Ice Americano 135
            Cold Brew | 150 | 12 saat demlenmiş
            Frappe | Karamel 165 | Çikolata 165 | Vanilya 165
            # Çaylar
            Çay | İnce Belli 25 | Fincan 40
            Bitki Çayı | 90 | ıhlamur, adaçayı, kuşburnu
            Sıcak Çikolata 140
            Salep | 130 | tarçınlı
            # Soğuk İçecekler
            Ev Yapımı Limonata 120
            Taze Portakal Suyu 130
            Smoothie | 160 | mevsim meyveleri
            Su | 20 | 500 ml
            Soda 40
            # Tatlılar
            San Sebastian Cheesecake 210
            Brownie | 160 | dondurma ile
            Tiramisu 190
            Kruvasan | Sade 110 | Çikolatalı 130
            # Atıştırmalıklar
            Tost | Kaşarlı 160 | Karışık 190
            Sandviç | 220 | günün sandviçi
            Kurabiye 70
            """),
        new("kahvalti", "Kahvaltı Salonu", "🍳", """
            # Kahvaltılar
            Serpme Kahvaltı | 2 Kişilik 1100 | 4 Kişilik 2000 | peynir çeşitleri, zeytin, reçel, bal-kaymak, sıcaklar, sınırsız çay
            Kahvaltı Tabağı | 420 | beyaz peynir, kaşar, zeytin, domates, salatalık, yumurta
            Köy Kahvaltısı 480
            # Yumurtalar
            Menemen | Sade 220 | Kaşarlı 250 | Sucuklu 280
            Sahanda Yumurta | Sade 180 | Sucuklu 240
            Omlet | Sade 190 | Peynirli 220 | Mantarlı 230
            Çılbır | 240 | yoğurtlu, tereyağlı
            # Sıcaklar
            Sigara Böreği | 180 | 6 adet
            Pişi | 160 | 4 adet
            Patates Kızartması 150
            Gözleme | Peynirli 220 | Patatesli 210 | Kıymalı 250
            # Ekstralar
            Bal Kaymak 190
            Sucuk Izgara 240
            Simit 30
            # İçecekler
            Çay | Bardak 25 | Demlik (2 kişilik) 120
            Türk Kahvesi 90
            Taze Portakal Suyu 130
            Ayran 45
            """),
        new("restoran", "Restoran & Lokanta", "🍽️", """
            # Çorbalar
            Mercimek Çorbası 140
            Ezogelin Çorbası 140
            Yayla Çorbası 150
            # Başlangıçlar
            Humus 180
            Haydari 160
            Şakşuka 170
            Sigara Böreği | 180 | 6 adet
            # Ana Yemekler
            Izgara Köfte | 380 | pilav ve közlenmiş biber ile
            Tavuk Şiş | 360 | pilav ve salata ile
            Et Sote 480
            Hünkar Beğendi 520
            Karnıyarık 340
            Kuru Fasulye | 260 | pilav ile
            # Salatalar
            Çoban Salata 150
            Mevsim Salata 160
            Sezar Salata | Sade 260 | Tavuklu 320
            # Tatlılar
            Sütlaç 140
            Künefe 240
            Kazandibi 150
            # İçecekler
            Ayran | 45 | 300 ml
            Kola 70
            Şalgam 50
            Su 20
            Çay 25
            """),
        new("kebap", "Kebap & Izgara", "🔥", """
            # Kebaplar
            Adana Kebap | 1 Porsiyon 450 | 1,5 Porsiyon 620 | acılı, közlenmiş domates ve biber ile
            Urfa Kebap | 1 Porsiyon 450 | 1,5 Porsiyon 620
            Beyti Sarma | 520 | yoğurt ve tereyağı ile
            İskender | 1 Porsiyon 480 | 1,5 Porsiyon 650
            Patlıcan Kebabı 520
            # Izgaralar
            Kuzu Şiş 560
            Tavuk Şiş 380
            Kanat 360
            Pirzola 650
            Izgara Köfte 400
            # Dürümler
            Adana Dürüm 300
            Tavuk Dürüm 250
            Ciğer Dürüm 280
            # Pide & Lahmacun
            Lahmacun 120
            Kıymalı Pide 280
            Kaşarlı Pide 250
            Kuşbaşılı Pide 340
            # Mezeler
            Ezme 120
            Haydari 130
            Atom 140
            # Tatlılar
            Künefe 240
            Katmer | 280 | Antep fıstıklı
            # İçecekler
            Ayran | Bardak 45 | Yayık 70
            Şalgam 50
            Kola 70
            Su 20
            """),
        new("burger", "Burger & Fast Food", "🍔", """
            # Burgerler
            Klasik Burger | 320 | 150 gr dana köfte, cheddar, turşu, özel sos
            Cheeseburger 340
            Double Burger | 450 | 2 x 150 gr köfte
            Tavuk Burger 280
            Mantarlı Burger 370
            # Menüler
            Burger Menü | 420 | burger + patates + içecek
            Tavuk Menü 380
            # Pizzalar
            Margarita | Orta 300 | Büyük 380
            Karışık | Orta 350 | Büyük 440
            Sucuklu | Orta 340 | Büyük 420
            # Yan Ürünler
            Patates Kızartması | Küçük 100 | Büyük 140
            Soğan Halkası 130
            Nugget | 160 | 8 adet
            # Soslar
            Ranch Sos 30
            Barbekü Sos 30
            # İçecekler
            Kola | Kutu 70 | Litre 110
            Ayran 45
            Milkshake | 150 | çilek, çikolata, vanilya
            Su 20
            """),
        new("pastane", "Pastane & Fırın", "🥐", """
            # Pastalar
            Çikolatalı Pasta | Dilim 160 | Bütün (8 kişilik) 1100
            Frambuazlı Pasta | Dilim 170 | Bütün (8 kişilik) 1150
            Profiterol 180
            Ekler | 60 | adet
            # Şerbetli Tatlılar
            Baklava | Porsiyon 240 | 1 kg 1400 | Antep fıstıklı
            Şöbiyet 260
            Kadayıf 220
            # Sütlü Tatlılar
            Sütlaç 140
            Kazandibi 150
            Supangle 150
            # Fırından
            Poğaça | Peynirli 35 | Zeytinli 35
            Açma 30
            Simit 30
            Su Böreği | 140 | porsiyon
            Kruvasan 70
            # Kurabiyeler
            Un Kurabiyesi | 250 gr 180 | 500 gr 340
            Tuzlu Kurabiye | 250 gr 170 | 500 gr 320
            # İçecekler
            Çay 25
            Türk Kahvesi 90
            Sıcak Çikolata 130
            Limonata 110
            """),
        new("bar", "Bar & Pub", "🍸", """
            # Biralar
            Fıçı Bira | 33 cl 160 | 50 cl 210
            Şişe Bira 190
            Craft Bira 260
            # Kokteyller
            Mojito 380
            Margarita 380
            Aperol Spritz 360
            Negroni 400
            Long Island 450
            # Viskiler
            Viski | Tek 300 | Duble 520
            # Şaraplar
            Kadeh Şarap | Kırmızı 220 | Beyaz 220 | Roze 220
            Şişe Şarap 1100
            # Alkolsüz
            Virgin Mojito 220
            Limonata 140
            Kola 90
            Soda 60
            Su 40
            # Atıştırmalıklar
            Çerez Tabağı 220
            Patates Kızartması 180
            Sıcak Sepeti | 420 | soğan halkası, nugget, patates, sigara böreği
            Peynir Tabağı 480
            """),
        new("meyhane", "Meyhane & Balık", "🐟", """
            # Soğuk Mezeler
            Haydari 150
            Atom 150
            Patlıcan Salatası 160
            Deniz Börülcesi 180
            Fava 160
            Lakerda 320
            # Ara Sıcaklar
            Kalamar Tava 380
            Karides Güveç 420
            Paçanga Böreği 260
            Midye Tava 300
            # Balıklar
            Levrek Izgara 520
            Çupra Izgara 520
            Somon Izgara 580
            Hamsi Tava | 340 | mevsiminde
            # Salatalar
            Roka Salatası 180
            Gavurdağı 200
            # Rakı
            Rakı | Tek 260 | Duble 420 | 35 cl 1400 | 70 cl 2600
            # İçecekler
            Şalgam 60
            Soda 50
            Su 30
            Kola 90
            # Tatlılar
            İrmik Helvası | 200 | dondurma ile
            """),
    ];

    public static HazirMenu? Bul(string? kod) => Liste.FirstOrDefault(m => m.Kod == kod);
}
