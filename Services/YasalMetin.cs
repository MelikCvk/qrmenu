namespace QrMenu.Services;

/// <summary>
/// KVKK aydınlatma metni ve gizlilik/çerez politikası (qrmenu). Tanıtım sitesinin bölüm yapısıyla çizilir:
/// her "## " başlığı bir metin bölümü, altındaki satırlar paragraf olur ("• " ile başlayan satırlar madde gibi görünür).
/// Veri sorumlusu bilgisi Yönetim → Site → Yasal bilgiler'den gelir.
/// </summary>
public static class YasalMetin
{
    public const string Guncelleme = "8 Aralık 2026";

    private static string Ilk(params string?[] d) => d.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x))?.Trim() ?? "";

    public static List<SiteBolum> Kvkk(SiteIcerigi s)
    {
        var marka = Ilk(s.MarkaAd, "QR Menü");
        var vs = Ilk(s.VeriSorumlusu, marka);
        var eposta = Ilk(s.KvkkEposta, s.Eposta, "sitedeki WhatsApp ve telefon kanalları");
        var adres = Ilk(s.KvkkAdres, s.Adres, "yazılı başvuru adresi için lütfen e-posta ile iletişime geçin");
        return Bolumle("KVKK Aydınlatma Metni", "Kişisel verileriniz",
            $"Bu metin, {marka} dijital menü hizmeti üzerinden işlenen kişisel veriler hakkında, 6698 sayılı Kişisel Verilerin Korunması Kanunu'nun (“KVKK”) 10. maddesi uyarınca sizi bilgilendirmek için hazırlanmıştır.",
            $"""
            ## 1. Veri sorumlusu
            • Veri sorumlusu: {vs}
            • Adres: {adres}
            • E-posta: {eposta}

            ## 2. Hangi kişisel verileri işliyoruz?
            İşletme hesabı sahipleri: ad soyad, e-posta adresi, şifrenin geri çevrilemez özeti, işletme adı, adres ve iletişim bilgileri, menüye eklenen logo, fotoğraf ve metinler.
            Menüyü açan misafirler: menüyü görüntülemek için kişisel bilgi istenmez. Garson veya hesap çağrısında yalnızca masa bilgisi ve çağrı zamanı işlenir.
            Demo kullanıcıları: demo süresince IP adresi (kötüye kullanımı önlemek için).
            Tüm ziyaretçiler: IP adresi, tarayıcı bilgisi ve sunucu kayıtları (güvenlik ve hata takibi için).

            ## 3. Hangi amaçlarla işliyoruz?
            • İşletme hesabını açmak, panele güvenli girişi sağlamak ve hizmeti sunmak
            • Dijital menüyü yayınlamak, garson ve hesap çağrılarını işletmeye iletmek
            • Hizmetin güvenliğini sağlamak, kötüye kullanımı önlemek
            • Destek taleplerine dönüş yapmak ve yasal yükümlülükleri yerine getirmek

            ## 4. Hukuki sebepler
            Kişisel verileriniz KVKK m.5/2 kapsamında; (c) bir sözleşmenin kurulması veya ifasıyla doğrudan ilgili olması, (ç) hukuki yükümlülüğün yerine getirilmesi ve (f) temel hak ve özgürlüklerinize zarar vermemek kaydıyla meşru menfaatimiz için zorunlu olması sebeplerine dayanılarak işlenir.

            ## 5. Kişisel veriler kimlere aktarılır?
            • Hizmet sağlayıcılar: sitenin barındırıldığı sunucu (hosting) hizmeti sağlayıcısı.
            • Yapay zekâ ile çeviri: işletme menü çevirisi özelliğini kullanırsa yalnızca menü metinleri (ürün adı, açıklama) yurt dışındaki yapay zekâ hizmet sağlayıcısına gönderilir; kişisel veri gönderilmez.
            • Yetkili kurumlar: kanunen talep edilmesi hâlinde yetkili kamu kurum ve kuruluşları.
            WhatsApp düğmesine bastığınızda yazışma WhatsApp (Meta Platforms) üzerinden, sizin başlatmanızla gerçekleşir. Kişisel verileriniz pazarlama amacıyla üçüncü kişilere satılmaz veya kiralanmaz.

            ## 6. Toplama yöntemi
            Verileriniz; kayıt ve giriş formları, işletme panelinde girilen bilgiler, menüdeki çağrı düğmeleri ve sunucu kayıtları aracılığıyla, elektronik ortamda toplanır.

            ## 7. Ne kadar süre saklıyoruz?
            • İşletme hesabı ve menü içeriği: hizmet süresince; hesap kapatıldığında silinir.
            • Garson ve hesap çağrıları: kısa süreli tutulur, geçmiş ekranında yalnızca son 30 dakika görünür.
            • Demo verileri: en geç 2 saat sonra otomatik silinir.
            • Sunucu kayıtları: güvenlik amacıyla sınırlı süre.

            ## 8. Haklarınız (KVKK m.11)
            Veri sorumlusuna başvurarak kişisel verilerinizin işlenip işlenmediğini öğrenme, işlenmişse bilgi talep etme, işlenme amacını ve amacına uygun kullanılıp kullanılmadığını öğrenme, aktarıldığı üçüncü kişileri bilme, eksik veya yanlış işlenmişse düzeltilmesini, KVKK m.7 şartlarıyla silinmesini veya yok edilmesini isteme, bu işlemlerin aktarıldığı üçüncü kişilere bildirilmesini isteme, otomatik sistemlerle analiz sonucu aleyhinize bir sonuca itiraz etme ve kanuna aykırı işleme sebebiyle zararın giderilmesini talep etme haklarına sahipsiniz.

            ## 9. Başvuru
            Taleplerinizi {eposta} adresine e-posta ile veya {adres} adresine yazılı olarak iletebilirsiniz. Başvurunuz en geç 30 gün içinde ücretsiz sonuçlandırılır.
            Son güncelleme: {Guncelleme}
            """);
    }

    public static List<SiteBolum> Gizlilik(SiteIcerigi s)
    {
        var marka = Ilk(s.MarkaAd, "QR Menü");
        var eposta = Ilk(s.KvkkEposta, s.Eposta, "sitedeki iletişim kanalları");
        return Bolumle("Gizlilik ve Çerez Politikası", "Gizlilik",
            $"{marka} olarak gizliliğinize önem veriyoruz. Bu sayfa, hangi bilgilerin tutulduğunu ve çerezleri nasıl kullandığımızı açıklar. Ayrıntılar için KVKK Aydınlatma Metni'ni inceleyebilirsiniz.",
            $"""
            ## Reklam ve takip yok
            Sitemizde ve menülerde reklam, sosyal medya takip pikseli veya analiz (istatistik) çerezi kullanılmaz. Ziyaretleriniz üçüncü taraf reklam şirketleriyle paylaşılmaz.

            ## Kullandığımız çerezler
            Yalnızca hizmetin çalışması için zorunlu çerezler kullanılır; bu çerezler için ayrıca onay gerekmez.
            • İşletme paneli oturum çerezi: panele giriş yapan işletme sahipleri için, oturumu açık tutar.
            • Yönetim paneli oturum çerezi: yalnızca site yöneticisi için.
            • Form güvenlik çerezi: kayıt, giriş ve demo formlarının kötüye kullanılmasını önler.
            Menüyü açan misafirler için çerez kullanılmaz.

            ## Tarayıcıda saklanan bilgiler
            İşletmenin garson ekranı, cihazın tekrar bağlanabilmesi için tarayıcıda bir erişim anahtarı saklar. Bu bilgi cihazda kalır; tarayıcı verileri silinerek kaldırılabilir.

            ## Güvenlik
            Bağlantılar şifreli (HTTPS) yapılır. Şifreler geri çevrilemez biçimde saklanır. Yüklenen fotoğraflardaki konum (EXIF) bilgisi silinir. Hatalı giriş denemeleri ve demo açılışları sınırlandırılır.

            ## Çerezleri nasıl kontrol edersiniz?
            Tarayıcınızın ayarlarından çerezleri silebilir veya engelleyebilirsiniz. Zorunlu çerezleri engellemeniz hâlinde panele giriş yapılamayabilir.

            ## İletişim
            Gizlilikle ilgili sorularınız için: {eposta}
            Son güncelleme: {Guncelleme}
            """);
    }

    private static List<SiteBolum> Bolumle(string baslik, string rozet, string giris, string metin)
    {
        var liste = new List<SiteBolum> { new() { Kimlik = "yasal-giris", Tur = "hero", Rozet = rozet, Baslik = baslik, Aciklama = giris } };
        var i = 0;
        foreach (var parca in metin.Replace("\r\n", "\n").Split("## ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var satirlar = parca.Split('\n', 2);
            liste.Add(new SiteBolum { Kimlik = $"yasal-{++i}", Tur = "metin", Baslik = satirlar[0].Trim(), Aciklama = satirlar.Length > 1 ? satirlar[1].Trim() : "" });
        }
        return liste;
    }
}
