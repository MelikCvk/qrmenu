namespace QrMenu.Services;

/// <summary>
/// Sürüm 7: rehber sayfalarının derin içeriği (arama motorları kısa sayfaları "zayıf içerik" sayar).
/// Var olan sayfalara, son çağrı bandının önüne ayrıntılı metin ve soru-cevap bölümleri eklenir; aynı başlıklı bölüm
/// zaten varsa eklenmez (yöneticinin sildiği ya da düzenlediği içerik yeniden doldurulmaz, işlem tekrar tekrar çalışabilir).
/// Yeni arama sorgularına karşılık gelen sayfalar yoksa eklenir.
/// </summary>
public static class SiteRehber
{
    private static SiteBolum Metin(string baslik, params string[] paragraflar) =>
        new() { Kimlik = Site.YeniKimlik(), Tur = "metin", Baslik = baslik, Aciklama = string.Join("\n", paragraflar) };

    private static SiteBolum Sss(string baslik, params (string Soru, string Cevap)[] sorular) =>
        new() { Kimlik = Site.YeniKimlik(), Tur = "sss", Baslik = baslik, Ogeler = [.. sorular.Select(x => new SiteOge { Baslik = x.Soru, Metin = x.Cevap })] };

    private static SiteBolum Hero(string baslik, string aciklama, string rozet = "Rehber") =>
        new()
        {
            Kimlik = Site.YeniKimlik(), Tur = "hero", Rozet = rozet, Baslik = baslik, Aciklama = aciklama,
            Dugmeler = [new() { Metin = "Paneli ücretsiz dene", Adres = "/demo", Stil = "ana" }, new() { Metin = "Örnek menüyü gör", Adres = "/ornek-kafe", Stil = "cizgi" }],
        };

    private static SiteBolum Cagri() =>
        new()
        {
            Kimlik = Site.YeniKimlik(), Tur = "cagri", Baslik = "QR menünüz bugün hazır olsun",
            Aciklama = "Paneli ücretsiz deneyin ya da bize yazın, menünüzü birlikte girelim.",
            Dugmeler = [new() { Metin = "Paneli ücretsiz dene", Adres = "/demo", Stil = "amber" }, new() { Metin = "Bilgi al", Adres = Site.WhatsappAdresi, Stil = "acik" }],
        };

    /// <summary>Fiyatlar Yönetim → Ödemeler'den gelir ({aylik}/{yillik}); kazanç satırı hesaplanır.</summary>
    private static SiteBolum FiyatKartlari()
    {
        var b = Site.YeniBolum("fiyatlar");
        (b.Baslik, b.Aciklama) = ("Basit fiyat, sürpriz yok", "Tüm özellikler her pakette. Fiyatlara KDV dahildir; kurulum ve menü girişi ücretsiz.");
        b.Ogeler =
        [
            new() { Baslik = "Aylık", Fiyat = PaketFiyati.AylikIsareti, Donem = "/ ay", Metin = "Sınırsız ürün, kategori ve masa\nMasadan sipariş ve mutfak ekranı\nGarson ve hesap çağrısı\n20 dilde menü, otomatik çeviri\nFotoğraftan menü aktarma, 27 tasarım" },
            new() { Baslik = "Yıllık", Fiyat = PaketFiyati.YillikIsareti, Donem = "/ yıl", OneCikan = true, Metin = "Aylık paketteki her şey\n" + PaketFiyati.KazancIsareti + "\n12 ay fiyat sabit, zam yok\nÖncelikli WhatsApp desteği" },
        ];
        b.Dugmeler = [new() { Metin = "Paneli ücretsiz dene", Adres = "/demo", Stil = "ana" }];
        return b;
    }

    private static SiteOge K(string baslik, string metin) => new() { Baslik = baslik, Metin = metin };

    private static SiteBolum Kartlar(string baslik, string aciklama, params SiteOge[] ogeler) =>
        new() { Kimlik = Site.YeniKimlik(), Tur = "ozellikler", Baslik = baslik, Aciklama = aciklama, Ogeler = [.. ogeler] };

    /// <summary>Var olan rehber sayfalarına eklenen derin içerik (adres → bölümler).</summary>
    public static Dictionary<string, List<SiteBolum>> Ekler() => new()
    {
        ["qr-menu-nedir"] =
        [
            Metin("QR menü tam olarak nasıl çalışır?",
                "QR menü, işletmenin menüsünü internette yayımlayan ve bu adrese giden bağlantıyı bir karekoda (QR kod) dönüştüren sistemdir. Masaya konan karta basılan kod, telefonun kamerasıyla okutulduğunda menü tarayıcıda açılır. Misafirin uygulama indirmesine, üye olmasına ya da internet ayarı yapmasına gerek yoktur.",
                "Menü bir web sayfası olduğu için içerik tek yerden yönetilir: panelde bir fiyatı değiştirdiğinizde bütün masalardaki kodlar aynı anda güncel menüyü gösterir. Kart yeniden basılmaz, kod değişmez. Bu, QR menüyü basılı menüden ayıran asıl farktır.",
                "İyi bir QR menü yalnızca ürün listesinden ibaret değildir. Fotoğraflar, kısa açıklamalar, alerjen ve kalori bilgisi, saatlere göre değişen kategoriler (kahvaltı, öğle, akşam), birden fazla dil ve masadan garson ya da hesap çağırma gibi özellikler misafir deneyimini doğrudan etkiler."),
            Metin("Basılı menü ile QR menü arasındaki farklar",
                "Basılı menü her fiyat değişikliğinde yeniden tasarım ve baskı ister; zam dönemlerinde bu yılda birkaç kez tekrarlanır. Yıpranan, lekelenen ve kaybolan menüler de ayrıca yenilenir. QR menüde bu maliyetlerin yerini tek bir abonelik alır.",
                "Basılı menüde fotoğraf koymak sayfa sayısını ve maliyeti artırır. QR menüde her ürüne fotoğraf eklemek ücretsizdir ve misafirin sipariş kararını kolaylaştırır. Tükenen bir ürünü tek dokunuşla gizleyebilir, yeni ürünü dakikalar içinde ekleyebilirsiniz.",
                "Birçok işletme ikisini birlikte kullanır: masada QR kod, isteyen misafir için birkaç basılı menü. Bu durumda bile güncel ve eksiksiz menü her zaman QR menüdedir."),
            Sss("QR menü hakkında daha fazla soru",
                ("QR menü için internet gerekir mi?", "Misafirin telefonunda mobil veri ya da Wi-Fi olması yeterlidir. Menü hafif bir web sayfası olduğu için zayıf bağlantıda da hızlı açılır. Wi-Fi şifrenizi menüde göstererek misafire kolaylık da sağlayabilirsiniz."),
                ("Eski telefonlarda QR kod okunur mu?", "Son yıllarda çıkan iPhone ve Android telefonların hepsi kamerayla QR kodu doğrudan okur. Kamerası kodu tanımayan eski telefonlar için kartın altına kısa menü adresini de yazabilirsiniz."),
                ("QR kodu bir kez bastırmam yeterli mi?", "Evet. Kod menünüzün sabit adresine gider; menüdeki ürün, fiyat ve fotoğraf değişiklikleri koda yansımaz, kodu yeniden bastırmanız gerekmez."),
                ("QR menüyü kendim hazırlayabilir miyim?", "Evet. Panelde kategori ve ürünleri girer, tasarımı seçer, masa kodlarını yazdırırsınız. İsterseniz mevcut menünüzün fotoğrafını ya da PDF'ini yükleyip ürünlerin otomatik aktarılmasını sağlayabilirsiniz.")),
        ],
        ["restoran-qr-menu"] =
        [
            Metin("Restoranlar için QR menü neden fark yaratır?",
                "Restoranlarda menü sık değişir: mevsim ürünleri, günün yemekleri, tükenen tabaklar ve zamlar. QR menüde bu değişiklikler panelden saniyeler içinde yapılır ve bütün masalara aynı anda yansır. Servis ekibi \"o ürün kalmadı\" demek zorunda kalmaz; ürünü gizlemeniz yeterlidir.",
                "Yoğun saatlerde en çok zaman kaybettiren iş, garsonun masaya gidip gelmesidir. QR menüdeki garson ve hesap çağırma düğmeleri çağrıyı doğrudan garson ekranına düşürür; ekip hangi masanın ne istediğini anında görür.",
                "Masadan sipariş açıksa misafir ürünleri sepete ekleyip gönderir; yemekler mutfak ekranına, içecekler bar ekranına ayrı ayrı düşer. Sipariş yanlış yazılmaz, mutfakla salon arasında kâğıt dolaşmaz."),
            Metin("Fotoğraf, açıklama ve alerjen bilgisiyle daha iyi satış",
                "Misafirin tanımadığı bir yemeği sipariş etmesini sağlayan şey çoğunlukla iyi bir fotoğraf ve iki satırlık açıklamadır. Öne çıkarmak istediğiniz tabaklara \"Şefin önerisi\" ya da \"Popüler\" rozeti ekleyerek menünün üst kısmında vitrin oluşturabilirsiniz.",
                "Her ürünün yanında 14 resmi alerjen ve kalori bilgisini göstermek hem misafir güvenini artırır hem de servis ekibinin sık sorulan soruları tek tek yanıtlama yükünü azaltır. \"Yanında iyi gider\" önerileriyle tatlı ve içecek satışlarını da destekleyebilirsiniz."),
            Sss("Restoran QR menüsü hakkında sorular",
                ("Kahvaltı ve akşam menüm farklı, ikisi de olur mu?", "Evet. Kategorilere saat aralığı verebilirsiniz; kahvaltı kategorisi yalnız sabah, akşam yemekleri yalnız akşam gösterilir. Misafir saatine uygun menüyü görür."),
                ("Masaya özel QR kodu gerekiyor mu?", "Masadan sipariş ve garson çağrısı için her masanın kendi kodu olur; panel bu kodları masa numarasıyla birlikte yazdırılabilir kartlar hâlinde hazırlar."),
                ("Birden fazla şubem var, ayrı ayrı mı yöneteceğim?", "Her şube ayrı bir işletme olarak açılır ve aynı hesapla aralarında geçiş yapılır. Ekip üyelerini (müdür) her şubeye ayrı ayrı ekleyebilirsiniz."),
                ("Menümü kendi alan adımda yayınlayabilir miyim?", "Evet. Menünüz isterseniz kendi alan adınızda (örneğin menu.restoraniniz.com) açılır; QR kodları da bu adrese göre üretilir.")),
        ],
        ["kafe-qr-menu"] =
        [
            Metin("Kafeler için QR menünün avantajları",
                "Kafe menüleri genellikle uzundur: sıcak ve soğuk kahveler, çaylar, tatlılar, sandviçler ve mevsimlik içecekler. Basılı menüde bu kadar ürünü okunur biçimde sığdırmak zordur. QR menüde kategoriler üstte sabit bir şerit hâlinde durur, misafir istediği bölüme tek dokunuşla geçer.",
                "Süt seçimi, şurup, ekstra shot ya da boy seçeneği gibi ayrıntıları ürünlere seçenek olarak ekleyebilir, her seçeneğe ayrı fiyat verebilirsiniz. Misafir hem neyi ne kadara alacağını görür hem de siparişi baristaya eksiksiz ulaşır.",
                "Mevsimlik ürünleri (kış içecekleri, yaz soğukları) dönem geldiğinde açıp dönem bitince gizleyebilirsiniz. Yeni bir ürünü rozetle öne çıkarmak, kasada ayrıca anlatmaktan çok daha etkilidir."),
            Metin("Çalışma masası, Wi-Fi ve Instagram",
                "Kafelerde misafirlerin en sık sorduğu soru Wi-Fi şifresidir. Şifreyi menüde göstererek bu soruyu tamamen ortadan kaldırabilirsiniz. Instagram hesabınızı, telefonunuzu ve konumunuzu da menünün altında gösterebilirsiniz.",
                "Memnun misafiri Google yorumuna yönlendiren bağlantı, kafenizin haritalarda üst sıralarda görünmesine katkı sağlar. Menüden tek dokunuşla yorum sayfasına gidilir."),
            Sss("Kafe QR menüsü hakkında sorular",
                ("Self servis kafede QR menü işe yarar mı?", "Evet. Misafir kasaya gelmeden önce menüyü masada ya da sırada inceler, kararını verir; sıra daha hızlı ilerler. Masadan sipariş özelliğini kapalı tutup yalnız menü olarak kullanabilirsiniz."),
                ("Tasarımı kafemin tarzına uydurabilir miyim?", "27 hazır tasarım, renk ve yazı tipi seçenekleriyle menünüzü kafenizin kimliğine yaklaştırabilir, logonuzu ve kapak fotoğrafınızı ekleyebilirsiniz."),
                ("Fiyatları ne sıklıkla güncelleyebilirim?", "Sınırsız. Panelden yaptığınız her değişiklik anında yayına girer; toplu zamlarda tüm fiyatları tek ekrandan hızlıca düzenleyebilirsiniz.")),
        ],
        ["dijital-menu"] =
        [
            Metin("Dijital menü ile QR menü aynı şey mi?",
                "Dijital menü, menünün kâğıt yerine ekranda sunulduğu her çözümün genel adıdır: masadaki tablet, duvardaki ekran ya da telefonda açılan menü. QR menü ise dijital menünün en yaygın ve en düşük maliyetli biçimidir; misafir kendi telefonunu kullandığı için işletmenin cihaz almasına gerek kalmaz.",
                "Tablet menüler pahalıdır, şarj ve temizlik ister, kırılır ve çalınabilir. QR menüde tek donanım masadaki karttır. Bu yüzden küçük kafelerden büyük restoran zincirlerine kadar çoğu işletme dijital menü olarak QR menüyü tercih eder."),
            Metin("İyi bir dijital menüde olması gerekenler",
                "Hız: Menü birkaç saniye içinde açılmalı, fotoğraflar telefonu yormamalıdır. Okunurluk: Yazılar küçük ekranda rahat okunmalı, kategoriler kolayca bulunmalıdır. Güncellik: Fiyat ve ürün değişiklikleri anında yayına girmelidir.",
                "Bunların yanında çok dilli menü, alerjen ve kalori bilgisi, saate göre değişen kategoriler, masadan sipariş ve garson çağrısı dijital menüyü basit bir listeden gerçek bir satış ve servis aracına dönüştürür. Seçeceğiniz sistemi bu ölçütlere göre değerlendirin."),
            Sss("Dijital menü hakkında sorular",
                ("Dijital menü için uygulama indirmek gerekir mi?", "Hayır. Menü telefonun tarayıcısında açılır. Misafirden uygulama indirmesini istemek, menüyü açmayı zorlaştırır ve çoğu misafir vazgeçer."),
                ("Dijital menüyü sosyal medyada paylaşabilir miyim?", "Evet. Menünüzün bir web adresi vardır; Instagram profilinize, Google işletme kaydınıza ya da WhatsApp mesajlarınıza ekleyebilirsiniz."),
                ("Dijital menü Google'da çıkar mı?", "Menü sayfanız arama motorlarına açıktır ve ürünleriniz, fiyatlarınız yapısal veriyle işaretlenir. İşletme adınızla \"menü\" araması yapan misafirler menünüze ulaşabilir.")),
        ],
        ["qr-kod-menu-olusturma"] =
        [
            Metin("Adım adım QR kod menü oluşturma",
                "1. Hesap açın ve işletmenizin adını, logonuzu, çalışma saatlerinizi girin. 2. Kategorileri oluşturun (örneğin Kahvaltı, Ana Yemekler, İçecekler, Tatlılar). 3. Ürünleri ad, fiyat, kısa açıklama ve fotoğrafla ekleyin; elinizde basılı menü varsa fotoğrafını ya da PDF'ini yükleyerek ürünleri otomatik aktarın.",
                "4. 27 hazır tasarımdan birini seçin, renk ve yazı tipini işletmenize göre ayarlayın. 5. Masalarınızı tanımlayın; panel her masa için QR kodlu, yazdırılabilir bir kart hazırlar. 6. Kartları yazdırıp masalara yerleştirin. Menünüz yayında.",
                "Toplam süre menünüzün uzunluğuna bağlıdır; 40-50 ürünlük bir menü genellikle bir saat içinde tamamlanır. Daha sonra yapacağınız her değişiklik anında yayına girer."),
            Metin("QR kodu nereye ve nasıl yerleştirmeli?",
                "Kod, misafirin oturduğu yerden kolayca görebileceği ve telefonunu fazla eğmeden okutabileceği yerde olmalıdır. Masa standı, masaya yapıştırılan etiket ya da peçetelik üzeri en yaygın seçeneklerdir. Kodun yanında \"Menü için okutun\" gibi kısa bir yönlendirme mutlaka bulunmalıdır.",
                "Kodu en az 3x3 santimetre bastırın, parlak yüzeylerde yansımaya dikkat edin. Girişte, vitrinde ya da paket servis poşetlerinde de kod kullanarak misafirlerin menünüze dışarıdan ulaşmasını sağlayabilirsiniz."),
            Sss("QR kod menü oluşturma hakkında sorular",
                ("QR kod oluşturmak için ayrı bir siteye ihtiyacım var mı?", "Hayır. Kodlar panelde menünüzle birlikte otomatik oluşur ve masa kartı olarak yazdırılmaya hazır gelir."),
                ("Ücretsiz QR kod sitelerinden kod üretsem olur mu?", "Bazı ücretsiz QR kod siteleri kodu kendi yönlendirme adresleri üzerinden üretir ve bir süre sonra kodu kapatabilir ya da reklam gösterebilir. Menünüzün kendi sabit adresine giden kod kullanmanız daha güvenlidir."),
                ("Menüyü değiştirince kodu yeniden oluşturmam gerekir mi?", "Hayır. Kod hep aynı adrese gider; menüdeki değişiklikler koda yansımaz.")),
        ],
        ["otel-qr-menu"] =
        [
            Metin("Oteller için QR menünün sağladıkları",
                "Otellerde birden fazla menü aynı anda çalışır: restoran, lobi bar, havuz barı, oda servisi ve bazen spa. Her biri için ayrı menü bağlantısı ve ayrı QR kod oluşturabilir, kategorilere saat aralığı vererek kahvaltı, öğle ve akşam menülerini otomatik olarak değiştirebilirsiniz.",
                "Yabancı misafirler için menünün kendi dillerinde açılması büyük kolaylıktır. Menü İngilizce başta olmak üzere 20 dilde sunulabilir; misafir dili menünün üstünden seçer. Odalara yerleştirilen QR kartlarla oda servisi menüsü her an güncel kalır, basılı oda dosyalarını yenileme ihtiyacı ortadan kalkar."),
            Metin("Havuz başı ve bar için pratik çözüm",
                "Havuz başında ve plajda basılı menüler ıslanır, uçar ve çabuk yıpranır. Şezlonglara ya da masalara yerleştirilen dayanıklı QR etiketleri bu sorunu çözer. Garson çağırma düğmesiyle misafir yerinden kalkmadan servis isteyebilir.",
                "Her noktanın menüsünü ayrı tutmak, örneğin havuz barında yalnız içecek ve atıştırmalıkları göstermek, misafirin aradığını hızla bulmasını sağlar."),
            Sss("Otel QR menüsü hakkında sorular",
                ("Her restoran ve bar için ayrı menü mü açmalıyım?", "Tek işletme altında ayrı menü bağlantıları oluşturabilir ya da her noktayı ayrı işletme olarak açıp tek hesaptan yönetebilirsiniz."),
                ("Oda servisi siparişi alınabilir mi?", "Masadan sipariş özelliğinde her oda bir masa gibi tanımlanabilir; sipariş mutfak ekranına oda numarasıyla düşer."),
                ("Menü çevirilerini kim yapıyor?", "Ürün adları ve açıklamaları otomatik çevrilir; isterseniz her dildeki metni panelden elle düzeltebilirsiniz.")),
        ],
        ["qr-menu-siparis"] =
        [
            Metin("Masadan sipariş nasıl işler?",
                "Misafir masadaki QR kodu okutur ve menüyü açar. Ürünleri seçeneklerini (boy, pişirme derecesi, ekstra malzeme) belirleyerek sepete ekler, isterse not yazar ve siparişi gönderir. Sipariş, masa numarasıyla birlikte anında mutfak ekranına sesli bildirimle düşer.",
                "Yemekler mutfağa, içecekler bara ayrı ayrı yönlendirilir. Hazırlanan sipariş ekrandan \"hazır\" olarak işaretlenir ve garson servis eder. Misafir aynı masadan ek sipariş verebilir, hesap istediğinde hesap çağırma düğmesine basar."),
            Metin("Masadan siparişin işletmeye kazandırdıkları",
                "Garsonun masaya gidip sipariş yazması, mutfağa iletmesi ve sonra servis etmesi yoğun saatlerde ciddi bir darboğazdır. Masadan siparişte bu adımlardan ikisi ortadan kalkar; aynı ekip daha çok masaya hizmet verir.",
                "Sipariş misafirin kendi seçimiyle ve ekranda yazılı olarak geldiği için yanlış anlaşılma ve yanlış tabak çıkma oranı düşer. Fotoğraflı menü ve \"yanında iyi gider\" önerileri sepet ortalamasını artırmaya yardım eder."),
            Sss("Masadan sipariş hakkında sorular",
                ("Mutfak ekranı için özel cihaz gerekir mi?", "Hayır. Mutfak ve bar ekranı herhangi bir tablet, bilgisayar ya da telefonun tarayıcısında açılır."),
                ("Misafir yanlışlıkla sipariş verirse ne olur?", "Sipariş mutfak ekranında masa numarasıyla görünür; ekip hatalı siparişi tek dokunuşla iptal edebilir. Şüpheli durumda garson masaya uğrayıp siparişi doğrular."),
                ("Masadan siparişi bazı saatlerde kapatabilir miyim?", "Evet. Özelliği istediğiniz zaman açıp kapatabilir, servis saati dışındaki kategorilerden sipariş alınmasını engelleyebilirsiniz.")),
        ],
        ["bar-meyhane-qr-menu"] =
        [
            Metin("Bar ve meyhaneler için QR menü",
                "Meyhane ve bar menüleri uzun meze listeleri, kokteyller, şaraplar ve rakı seçenekleriyle doludur; fiyatlar da sık değişir. QR menüde bu listeyi kategorilere ayırıp fotoğraf ve açıklamalarla sunabilir, değişen fiyatları anında güncelleyebilirsiniz.",
                "Loş ışıkta basılı menü okumak zordur; telefonun parlak ekranında açılan menü bu sorunu çözer. Koyu renkli tasarımlar akşam atmosferine uyar ve göz yormaz."),
            Metin("Saatli menü, happy hour ve kokteyl kartları",
                "Kategorilere saat aralığı vererek happy hour fiyatlı içecekleri yalnız belirli saatlerde gösterebilir, gece menüsünü akşam saatlerinde otomatik açabilirsiniz. Kokteyllerin içeriğini açıklama alanında yazarak misafirin seçimini kolaylaştırırsınız.",
                "Turistik bölgelerdeki işletmeler için çok dilli menü özellikle önemlidir: meze adlarının açıklamalı çevirisi yabancı misafirin sipariş vermesini kolaylaştırır."),
            Sss("Bar ve meyhane QR menüsü hakkında sorular",
                ("Alkollü içecekleri menüde göstermek sorun olur mu?", "Menünüz yalnız masadaki kodu okutan ya da adresi bilen misafirlere açılır; ürünlerinizi istediğiniz gibi listeleyebilirsiniz."),
                ("Meze tabağını porsiyon seçenekleriyle gösterebilir miyim?", "Evet. Ürünlere küçük-büyük porsiyon ya da şişe-kadeh gibi seçenekler ekleyip her birine ayrı fiyat verebilirsiniz.")),
        ],
        ["kagit-menu-maliyeti"] =
        [
            Metin("Kâğıt menü maliyeti nasıl hesaplanır?",
                "Kâğıt menünün yıllık maliyeti üç kalemden oluşur: tasarım, baskı ve yenileme. Masa sayınızı masa başına düşen menü sayısıyla çarpın, bulduğunuz adet tek seferlik baskı miktarıdır. Bunu yıl içinde kaç kez yeniden bastırdığınızla (zam, yeni ürün, yıpranma) çarptığınızda yıllık baskı adedini bulursunuz.",
                "Kuşe ya da laminasyonlu menülerin birim fiyatı sayfa sayısına ve kâğıt kalitesine göre değişir. Her basımda tasarımcıya ödenen düzenleme ücreti de eklendiğinde, sık fiyat değişen dönemlerde yıllık tutar hızla büyür. Kendi rakamlarınızla hesaplamak için maliyet hesaplayıcımızı kullanabilirsiniz."),
            Metin("Gizli maliyetler: zaman ve kaçan satış",
                "Doğrudan baskı ücretinin yanında görünmeyen maliyetler de vardır: eski fiyatlı menü yüzünden kasada yaşanan tartışmalar, tükenen ürünün menüde kalması, fotoğrafsız menüde fark edilmeyen ürünler. Bunlar doğrudan ciroyu etkiler.",
                "QR menüde fiyat değişikliği bir dakikanızı alır ve maliyeti yoktur. Abonelik ücreti, çoğu işletme için yılda tek bir menü basımının maliyetinden azdır."),
            Sss("Menü maliyeti hakkında sorular",
                ("QR menüye geçince basılı menüye hiç gerek kalmaz mı?", "Çoğu işletme birkaç basılı menüyü telefon kullanmak istemeyen misafirler için elde tutar. Ancak masa başına menü basma ve sık yenileme ihtiyacı ortadan kalkar."),
                ("Masa kartlarının maliyeti ne kadar?", "QR kartları bir kez basılır ve menü değişse de değişmez. Basit bir masa standı ya da etiket, menü baskısına göre çok düşük maliyetlidir.")),
        ],
        ["cok-dilli-menu"] =
        [
            Metin("Çok dilli menü neden önemli?",
                "Türkiye'ye her yıl milyonlarca turist geliyor ve bu misafirlerin önemli bir kısmı Türkçe ya da İngilizce bilmiyor. Menüyü anlamayan misafir ya bildiği birkaç ürünü sipariş eder ya da işletmeden ayrılır. Kendi dilinde açılan menü, misafirin rahatça keşfetmesini ve daha fazla sipariş vermesini sağlar.",
                "Menü 20 dilde sunulabilir: İngilizce, Almanca, Rusça, Arapça, Farsça, Ukraynaca, Fransızca, İspanyolca, İtalyanca, Felemenkçe, Lehçe, Japonca, Çince, Korece ve daha fazlası. Misafir dilini menünün üstünden seçer."),
            Metin("Çeviriler nasıl yapılır ve düzeltilir?",
                "Ürün adları, açıklamalar, kategoriler ve seçenekler otomatik olarak çevrilir. Yöresel yemek adlarının bazıları çevrilmez, yanına açıklama eklenir; \"İskender\" ya da \"Mantı\" gibi adlar korunur, ne olduğu açıklamada anlatılır.",
                "Her dildeki metni panelden kontrol edip elle düzeltebilirsiniz. Yeni ürün eklediğinizde çevirisi de otomatik oluşur, ayrıca bir iş yapmanız gerekmez."),
            Sss("Çok dilli menü hakkında sorular",
                ("Arapça gibi sağdan sola yazılan dillerde menü düzgün görünür mü?", "Evet. Arapça ve Farsça seçildiğinde menü sağdan sola düzene geçer."),
                ("Hangi dilleri göstereceğimi seçebilir miyim?", "Evet. Panelde menünüzde görünecek dilleri tek tek seçersiniz; misafirlerinize uygun olmayan dilleri kapalı tutabilirsiniz.")),
        ],
        ["menu-fiyat-guncelleme"] =
        [
            Metin("Zam döneminde menü fiyatı nasıl güncellenir?",
                "Basılı menüde zam, yeni tasarım, yeni baskı ve eski menülerin toplanması demektir; bu süreç günler sürer ve bu sürede misafirler eski fiyatları görür. QR menüde panelden fiyatı değiştirip kaydetmeniz yeterlidir, yeni fiyat o an bütün masalarda görünür.",
                "Toplu zamlarda ürünleri tek tek açmak yerine fiyat listesini tek ekranda düzenleyebilirsiniz. Seçenekli ürünlerin (küçük-büyük, tek-duble) fiyatlarını da aynı ekrandan güncellersiniz."),
            Metin("Fiyat şeffaflığı ve misafir güveni",
                "Menüdeki fiyatla hesaptaki fiyatın farklı olması misafir şikâyetlerinin en sık nedenlerinden biridir. Fiyatların her zaman güncel olduğu bir menü bu tartışmaları ortadan kaldırır ve işletmenizin güvenilirliğini artırır.",
                "Fiyat etiketi yönetmeliği gereği fiyatların misafir tarafından görülebilir olması gerekir; QR menü bu bilgiyi her masada eksiksiz ve güncel sunar. Girişte ya da vitrinde de menü QR kodu bulundurarak misafirin içeri girmeden fiyatları görmesini sağlayabilirsiniz."),
            Sss("Fiyat güncelleme hakkında sorular",
                ("Fiyat değişikliği ne kadar sürede yayına girer?", "Kaydettiğiniz anda. Misafir menüyü yenilediğinde ya da yeniden açtığında yeni fiyatı görür."),
                ("Belirli bir ürünü geçici olarak gizleyebilir miyim?", "Evet. Tükenen ya da servis dışı ürünleri tek dokunuşla gizleyip daha sonra yeniden açabilirsiniz.")),
        ],
    };

    /// <summary>Yeni arama sorgularına karşılık gelen sayfalar (yoksa eklenir).</summary>
    public static List<SiteSayfasi> YeniSayfalar() =>
    [
        new()
        {
            Adres = "ucretsiz-qr-menu", Ad = "Ücretsiz QR menü",
            SeoBaslik = "Ücretsiz QR Menü Oluştur | Hemen Deneyin, Kart Gerekmez",
            SeoAciklama = "Ücretsiz QR menü oluşturun: menünüzü girin, tasarımı seçin, QR kodu yazdırın. Kredi kartı istemeden deneyin; 27 tasarım, 20 dil, masadan sipariş.",
            Bolumler =
            [
                Hero("Ücretsiz QR menü oluşturun", "Menünüzü girin, tasarımınızı seçin, masa QR kodlarını yazdırın. Paneli kredi kartı bilgisi vermeden ücretsiz deneyebilir, menünüzün masada nasıl görüneceğini hemen görebilirsiniz."),
                Metin("Ücretsiz QR menü ile neler yapabilirsiniz?",
                    "Deneme panelinde kategorilerinizi ve ürünlerinizi ekler, fotoğraf yükler, 27 hazır tasarımdan birini seçer ve menünüzü telefonda canlı olarak görürsünüz. Masa QR kartlarının nasıl görüneceğini, garson çağrısının ve masadan siparişin nasıl çalıştığını da deneyebilirsiniz.",
                    "Böylece karar vermeden önce sistemin işletmenize uyup uymadığını kendi menünüzle test etmiş olursunuz. Memnun kalırsanız menünüzü yayına alır, masa kodlarını yazdırır ve hemen kullanmaya başlarsınız."),
                Metin("\"Tamamen ücretsiz\" QR menülere dikkat",
                    "İnternette tamamen ücretsiz QR menü sunan pek çok site vardır. Bunların bir kısmı menünüzde reklam gösterir, bir kısmı QR kodu kendi yönlendirme adresi üzerinden üretir ve bir süre sonra ücret talep eder; ödeme yapılmazsa masadaki kodlar çalışmaz hâle gelir.",
                    "QR kodlarınızı bir kez bastırdığınız için kodun güvenilir bir adrese gitmesi önemlidir. Reklamsız, kendi markanızla açılan ve verileriniz size ait olan bir menü, uzun vadede çok daha ucuza gelir."),
                Kartlar("Denemede neler var?", "Ödeme yapmadan önce bütün özellikleri deneyebilirsiniz.",
                    K("Sınırsız ürün ve kategori", "Menünüzün tamamını girin, fotoğraf ve açıklama ekleyin."),
                    K("27 hazır tasarım", "Renk, yazı tipi, logo ve kapak fotoğrafıyla markanıza uydurun."),
                    K("20 dil", "Menünüz turist misafirler için otomatik çevrilir."),
                    K("Masadan sipariş", "Sipariş mutfak ve bar ekranına sesli düşer."),
                    K("Garson ve hesap çağrısı", "Misafir masadan tek dokunuşla çağırır."),
                    K("Fotoğraftan aktarma", "Basılı menünüzün fotoğrafını yükleyin, ürünler otomatik girilsin.")),
                Sss("Ücretsiz QR menü hakkında sorular",
                    ("Deneme için kredi kartı gerekiyor mu?", "Hayır. Paneli kart bilgisi vermeden deneyebilirsiniz."),
                    ("Deneme bitince menüm silinir mi?", "Hayır. Girdiğiniz ürünler hesabınızda kalır; paketinizi seçtiğinizde aynı menüyle devam edersiniz."),
                    ("Menümde reklam çıkar mı?", "Hayır. Menünüzde reklam gösterilmez; misafir yalnız sizin menünüzü görür."),
                    ("Ücretli pakete geçmek zorunda mıyım?", "Hayır. Denemeden sonra devam edip etmemek tamamen size kalmış; herhangi bir taahhüt yoktur.")),
                Cagri(),
            ],
        },
        new()
        {
            Adres = "qr-menu-fiyatlari", Ad = "QR menü fiyatları",
            SeoBaslik = "QR Menü Fiyatları 2027 | Aylık ve Yıllık Paketler",
            SeoAciklama = "QR menü fiyatları ne kadar? Aylık ve yıllık paketler, pakete dahil özellikler ve kâğıt menüyle maliyet karşılaştırması. Gizli ücret yok.",
            Bolumler =
            [
                Hero("QR menü fiyatları", "Tek paket, bütün özellikler dahil. Aylık ya da yıllık ödeyin; yıllık ödeme daha avantajlı. Kurulum ücreti ve gizli maliyet yok.", "Fiyatlar"),
                FiyatKartlari(),
                Metin("QR menü fiyatını neler belirler?",
                    "QR menü hizmetlerinin fiyatları genellikle ürün sayısı sınırı, tasarım seçenekleri, dil sayısı, masadan sipariş ve şube sayısı gibi özelliklere göre değişir. Bazı firmalar düşük başlangıç fiyatı verip temel özellikleri (fotoğraf, çok dil, sipariş) ek ücretli paketlere koyar.",
                    "Fiyatları karşılaştırırken yalnız aylık ücrete değil, ihtiyaç duyduğunuz özelliklerin hangi pakette olduğuna bakın. Bizim paketimizde sınırsız ürün, 27 tasarım, 20 dil, masadan sipariş, mutfak ekranı ve garson çağrısı aynı fiyata dahildir."),
                Metin("Kâğıt menüyle karşılaştırma",
                    "15 masalı bir işletme masa başına iki menüyle her basımda yaklaşık 30 menü bastırır. Zam ve ürün değişiklikleri nedeniyle yılda birkaç kez yeniden basım yapıldığında yalnız baskı maliyeti, QR menünün yıllık ücretini kolayca aşar.",
                    "Kendi masa sayınız ve baskı fiyatınızla hesaplamak için maliyet hesaplayıcımızı kullanabilirsiniz."),
                Sss("QR menü fiyatları hakkında sorular",
                    ("Kurulum ücreti var mı?", "Hayır. Paket ücreti dışında kurulum, tasarım ya da QR kod ücreti alınmaz."),
                    ("Ödemeyi nasıl yapıyorum?", "Panelinizdeki Paketim sayfasından paketinizi seçer, havale/EFT ile ödeme yapıp bildirirsiniz; onaydan sonra paketiniz uzatılır."),
                    ("İndirim kodu kullanabilir miyim?", "Evet. Kampanya dönemlerinde verilen indirim kodlarını Paketim sayfasında uygulayabilirsiniz."),
                    ("Şubelerim için ayrı ücret ödüyor muyum?", "Her şube ayrı bir menü ve ayrı bir paket olarak çalışır; tek hesaptan yönetirsiniz.")),
                Cagri(),
            ],
        },
        new()
        {
            Adres = "qr-menu-programi", Ad = "QR menü programı",
            SeoBaslik = "QR Menü Programı | Restoran ve Kafe için Menü Yazılımı",
            SeoAciklama = "Restoran ve kafeler için QR menü programı: kurulum gerektirmez, telefondan yönetilir. Masadan sipariş, mutfak ekranı, garson çağrısı ve 20 dil.",
            Bolumler =
            [
                Hero("QR menü programı: kurulum yok, telefondan yönetin", "Program indirmeye ya da bilgisayara kurmaya gerek yok. Menünüzü telefonunuzdan, tabletinizden ya da bilgisayarınızdan yönetin; değişiklikler anında yayında."),
                Metin("Bulut tabanlı QR menü yazılımı",
                    "Eskiden menü yazılımları bilgisayara kurulur, güncellemeleri elle yapılırdı. Bugün QR menü programları bulut üzerinde çalışır: hesabınıza tarayıcıdan girer, her yerden yönetirsiniz. Yedekleme, güvenlik ve güncellemeler sizin yerinize yapılır.",
                    "Panel telefona uygulama gibi eklenebilir; ana ekranınızdaki simgeye dokunarak doğrudan açabilirsiniz. Garson ve mutfak ekranları da ayrı birer uygulama gibi çalışır, bildirimleri sesli verir."),
                Kartlar("Programda neler var?", "Menü yönetiminden siparişe kadar tek panel.",
                    K("Menü yönetimi", "Kategori, ürün, fiyat, fotoğraf, seçenek, alerjen ve kalori."),
                    K("Tasarım", "27 hazır tasarım, serbest renk, yazı tipi, logo ve kapak videosu."),
                    K("Masa ve QR kartları", "Her masaya özel kod, yazdırılmaya hazır kartlar."),
                    K("Sipariş ve mutfak", "Masadan sipariş, mutfak ve bar ekranı, sesli bildirim."),
                    K("Garson ekranı", "Garson ve hesap çağrıları anında ekranda."),
                    K("Ekip ve şubeler", "Müdür ekleyin, şubeler arasında tek hesapla geçiş yapın.")),
                Sss("QR menü programı hakkında sorular",
                    ("Programı kullanmak için teknik bilgi gerekir mi?", "Hayır. Panel sade bir dille hazırlanmıştır; ürün eklemek bir mesaj yazmak kadar kolaydır."),
                    ("Adisyon ya da POS sistemimle birlikte kullanabilir miyim?", "Evet. QR menü mevcut kasa sisteminizden bağımsız çalışır; siparişleri mutfak ekranından takip edip kasanıza girersiniz."),
                    ("Verilerim güvende mi?", "Menü ve hesap bilgileriniz şifreli bağlantı üzerinden saklanır, düzenli olarak yedeklenir.")),
                Cagri(),
            ],
        },
        new()
        {
            Adres = "karekod-menu", Ad = "Karekod menü",
            SeoBaslik = "Karekod Menü | Restoran ve Kafeler için Karekodlu Menü",
            SeoAciklama = "Karekod menü nedir, nasıl yapılır? Masaya konan karekodu okutan misafir menünüzü telefonunda görür. Fotoğraflı, çok dilli ve her zaman güncel.",
            Bolumler =
            [
                Hero("Karekod menü: masada kod, telefonda menü", "Karekod (QR kod) okutulduğunda menünüz misafirin telefonunda açılır. Uygulama gerekmez, fiyatlarınız her zaman güncel kalır."),
                Metin("Karekod menü nedir?",
                    "Karekod menü, QR menünün Türkçe adıdır. \"Karekod\" kelimesi, İngilizce \"Quick Response\" kodunun karşılığı olarak kullanılır. Masaya konan kare biçimli kod telefon kamerasıyla okutulduğunda, işletmenin internetteki menüsü açılır.",
                    "Karekod menüde ürünler fotoğraf, açıklama ve fiyatlarıyla listelenir. İşletme fiyat ya da ürün değiştirdiğinde masadaki kod aynı kalır, misafir her zaman güncel menüyü görür."),
                Metin("Karekod menü nasıl yapılır?",
                    "Panelde hesap açıp menünüzü girersiniz; sistem menünüz için bir adres ve bu adrese giden karekodu otomatik oluşturur. Masalarınızı tanımladığınızda her masa için ayrı karekodlu kart hazırlanır. Kartları yazdırıp masalara koymanız yeterlidir.",
                    "Basılı menünüz varsa fotoğrafını yükleyerek ürünleri otomatik aktarabilir, menüyü sıfırdan yazmakla uğraşmazsınız."),
                Sss("Karekod menü hakkında sorular",
                    ("Karekod ile QR kod arasında fark var mı?", "Hayır. İkisi aynı şeydir; karekod, QR kodun Türkçe karşılığıdır."),
                    ("Karekodu telefonla nasıl okuturum?", "Telefonun kamerasını açıp koda doğru tutmanız yeterlidir; ekranda çıkan bağlantıya dokunduğunuzda menü açılır."),
                    ("Karekod menüyü kendi logomla yapabilir miyim?", "Evet. Menünüzde logonuz, kapak fotoğrafınız ve renkleriniz görünür; masa kartları da işletmenizin adıyla hazırlanır.")),
                Cagri(),
            ],
        },
        new()
        {
            Adres = "menu-tasarimi", Ad = "Menü tasarımı",
            SeoBaslik = "Restoran ve Kafe Menü Tasarımı | 27 Hazır QR Menü Tasarımı",
            SeoAciklama = "Restoran ve kafe menü tasarımı için ipuçları ve 27 hazır QR menü tasarımı. Fotoğraf, renk, yazı tipi ve kategori düzeniyle satan menü hazırlayın.",
            Bolumler =
            [
                Hero("Satan bir menü tasarımı nasıl olur?", "İyi tasarlanmış bir menü misafirin aradığını hızla bulmasını sağlar ve öne çıkarmak istediğiniz ürünleri satar. 27 hazır tasarımla dakikalar içinde başlayın.", "Tasarım"),
                Metin("Menü tasarımında temel ilkeler",
                    "Sadelik: Her sayfaya ya da ekrana sığdırılan bilgi azaldıkça menü daha kolay okunur. Kategorileri az ve anlaşılır tutun; 8-10 kategoriyi geçmemeye çalışın. Ürün açıklamalarını bir iki cümleyle sınırlayın.",
                    "Hiyerarşi: Misafirin gözü önce üst kısma ve fotoğraflı ürünlere gider. En çok kâr bıraktığınız ya da öne çıkarmak istediğiniz ürünleri rozetle işaretleyip üst sıralara koyun. Fiyatları sağa hizalı ve sade gösterin; para birimi simgesini her satırda tekrarlamak gerekmez.",
                    "Okunurluk: Yazı tipi telefonda rahat okunacak büyüklükte, zeminle yazı arasındaki kontrast yeterli olmalıdır. Koyu tasarımlar akşam işletmelerine, açık tasarımlar kahvaltı ve kafe işletmelerine daha uygundur."),
                Metin("Fotoğrafın menüdeki gücü",
                    "Fotoğraflı ürünler fotoğrafsız ürünlere göre çok daha fazla dikkat çeker. Fotoğrafları gün ışığında, sade bir zeminde ve tabağı yakından gösterecek biçimde çekin. Tüm fotoğraflarda benzer açı ve ışık kullanmak menüye bütünlük kazandırır.",
                    "Her ürüne fotoğraf koymak zorunda değilsiniz; en çok satan ve en çok kâr bıraktığınız ürünlerle başlayın. Kapak fotoğrafı ya da kısa bir kapak videosu menünün ilk izlenimini belirler."),
                Sss("Menü tasarımı hakkında sorular",
                    ("Tasarımcıya ihtiyacım var mı?", "Hayır. 27 hazır tasarımdan birini seçip renk, yazı tipi ve logonuzu eklemeniz yeterlidir; menü her ekranda otomatik olarak düzgün görünür."),
                    ("Tasarımı sonradan değiştirebilir miyim?", "Evet. Tasarımı istediğiniz an değiştirebilirsiniz; ürünleriniz ve QR kodlarınız aynı kalır."),
                    ("Kendi marka rengimi kullanabilir miyim?", "Evet. Hazır renklerin yanında serbest renk seçerek menünüzü marka renginize uydurabilirsiniz.")),
                Cagri(),
            ],
        },
    ];

    /// <summary>Sürüm 7: eksik derin içerik bölümlerini ve yeni sayfaları ekler; tekrar çalıştırılması zararsızdır.</summary>
    public static void Surum7(SiteIcerigi s)
    {
        s.Sayfalar ??= [];
        foreach (var (adres, ekler) in Ekler())
        {
            if (s.Sayfalar.FirstOrDefault(x => x.Adres == adres) is not { } sayfa) continue;
            // Son çağrı bandının (varsa) önüne eklenir
            var yer = sayfa.Bolumler.FindLastIndex(b => b.Tur == "cagri");
            if (yer < 0) yer = sayfa.Bolumler.Count;
            foreach (var b in ekler)
            {
                if (sayfa.Bolumler.Count >= Site.AzamiBolum) break;
                if (sayfa.Bolumler.Any(x => x.Baslik == b.Baslik)) continue;
                sayfa.Bolumler.Insert(yer++, b);
            }
        }
        foreach (var yeni in YeniSayfalar())
            if (s.Sayfalar.Count < Site.AzamiSayfa && s.Sayfalar.All(x => x.Adres != yeni.Adres)) s.Sayfalar.Add(yeni);
    }
}
