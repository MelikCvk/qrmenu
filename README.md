# ÇevikPos QR Menü (qrmenu.cevikpos.com)

ASP.NET Core 10 (Razor Pages) + SQLite. Restoran ve kafeler için temassız dijital menü; misafir masadan garson ve hesap çağırır.

## Müşteri akışı
1. Sen `/yonetim` panelinde işletmeyi eklersin → sistem tek kullanımlık **kayıt anahtarı** üretir (`QRM-XXXX-XXXX-XXXX`, 14 gün geçerli, yalnızca bir kez gösterilir).
2. Müşteri `/kayit` sayfasında anahtar + ad soyad + e-posta + şifreyle hesabını açar → işletme **aktif** olur, anahtar silinir.
3. Müşteri `/giris` ile `/panel`'e girer.
4. İşletmeyi **askıya** alırsan menüsü, garson çağrıları ve paneli kapanır; açık oturumları düşer. Veriler silinmez.

Kayıt bekleyen ya da askıdaki işletmenin menü adresi 404 verir.

## Demo panel

- `/demo` → ziyaretçiye Örnek Kafe'nin kendine ait kopyası açılır, otomatik panele girer (şifre yok).
- Kopyada her şey değiştirilebilir; asıl Örnek Kafe hiç değişmez.
- "Demodan çık" → kopya anında silinir. Kimse çıkmasa da 2 saat sonra silinir (10 dakikada bir temizlik).
- Sınırlar: bir IP saatte en fazla 5 demo, aynı anda en fazla 300 açık demo.
- Demo kısa adları `demo-` ile başlar; yönetim listesinde görünmez, arama motorlarına kapalıdır, gerçek işletmeye `demo-` ile başlayan ad verilemez.
- Demoda şifre değiştirme kapalı.

## Firma alan adları (otomatik)

Dosya kopyalanmaz: bütün firmalar bu tek uygulamada çalışır; firma adresi Plesk'te bu siteye **takma ad** olarak eklenir.

**Bir kez:** Yönetim → **Sunucu** → Plesk adresi (`https://127.0.0.1:8443`), Plesk admin kullanıcı adı ve şifresi → Bağlan.
Şifre saklanmaz; Plesk'ten API anahtarı alınır ve `App_Data/plesk.dat` içinde şifreli durur.
Alt alan kökü (`cevikpos.com`) firmalara `kisa-ad.cevikpos.com` verir. Kökün DNS'i Plesk'te değilse alan adı firmasında
bir kez `*.cevikpos.com → CNAME → qrmenu.cevikpos.com` açılır.

**Her yeni firmada:** Yönetim → Yeni işletme ("Alt alan adı ver" işaretli ya da "Ayrı domain" yazılı) → kaydet. Arka planda (`AlanKurulumu`):
1. Plesk: alt alansa kökte CNAME, sonra `domalias --create <alan> -domain qrmenu.cevikpos.com`
2. DNS bekler (5 dk arayla, en çok 3 gün). Ayrı domainde nameserver'lar bu sunucuya yönlendirilmeli ya da CNAME/A açılmalı.
3. Let's Encrypt: `extension --exec letsencrypt cli.php -d qrmenu.cevikpos.com -d <yayındaki tüm adlar> -d <alan>`
   (tek sertifika, en çok 100 ad; DNS'i artık yönlenmeyen ad listeden çıkarılır)
4. `https://<alan>/robots.txt` bizim uygulamadan geliyorsa **kendiliğinden yayına alır**.

İşletme sayfası adımları canlı gösterir; hata olursa sebebini yazar ve "Tekrar dene" çıkar.
Plesk bağlı değilken eski elle kurulum (CNAME → alias → SSL → "Elle yayına al") aynen çalışır.

Özel alanda: `/` menü, `/m/{kod}` masa, `/garson` garson ekranı. Panel/yönetim/giriş ana adrese yönlenir;
başka işletmenin menüsü açılmaz (404). Eski `/kisa-ad` adresi ve basılı QR'lar çalışmaya devam eder.
Ana adres ayarı: `QrMenu:AnaAlan` (varsayılan `qrmenu.cevikpos.com`).

## Logo ve ürün fotoğrafları

- Panel → ürün düzenle → Fotoğraf; Panel → İşletme bilgileri → Logo.
- Fotoğraf tarayıcıda küçültülür (ürün 1200 px, logo 512 px, WebP; EXIF/konum silinir), sunucu yalnızca gerçek JPG/PNG/WebP kabul eder (en fazla 1,5 MB, işletme başına saatte 60 yükleme).
- Dosyalar `App_Data/gorseller/` altında rastgele adla durur, `/g/{ad}` adresinden süresiz önbellekle sunulur.
- Hiçbir kayıtta geçmeyen dosyalar 1 saat sonra arka plan temizliğiyle silinir.
- Demoda yükleme kapalı.

## Şablon ve renk
- Panel → Görünüm: 27 şablon (Büyük Fotoğraf, Lokanta, Lüks, Fast Food, Izgara, Kafe, Kara Tahta, Gazete, Pastane, Akdeniz, Neon, Kahvaltı, Ocakbaşı, Bahçe, Meyhane, Kahvehane, Sinematik, Atölye, Bistro, Lounge, Sokak, Saray, Gün Batımı, Kasap, Çay Ocağı, Otel, Trattoria; kodları: vitrin, klasik, gece, kart, galeri, sade, tahta, gazete, pastane, akdeniz, neon, kahvalti, ocakbasi, bahce, meyhane, kahveci, sinema, atolye, bistro, lounge, sokak, saray, gunbatimi, kasap, cayocagi, otel, trattoria) × 6 renk (turuncu, zeytin, lacivert, bordo, kahve, siyah). Seçim telefon önizlemesinde anında görünür, "Bu görünümü kullan" ile kaydedilir.
- Önizleme adresi: `/{kisa-ad}?sablon=gece&renk=bordo` (kaydetmez, yalnız o açılışta uygulanır). Menü sayfaları bu yüzden yalnızca aynı siteden iframe'e alınabilir; panel/yönetim sayfaları hiç alınamaz.
- Renkler `site.css` içinde `.renk-*` değişkenleri, şablonlar `.sablon-*` kurallarıdır; yeni renk/şablon için `Services/Tema.cs` listesine ve CSS'e eklemek yeterli.

- Kafe dışındaki şablonlar tam ekran açılış kapağıyla açılır (kapak fotoğrafı + karşılama yazısı, panelden). Kapak fotoğrafı yoksa öne çıkan ürünün fotoğrafı kullanılır; Büyük Fotoğraf'ta kategori karolarında her kategorinin ilk fotoğraflı ürünü görünür.
- Kartlar kaydırınca belirir; cihazda "hareketi azalt" açıksa animasyon yapılmaz.

## Kampanya, alerjen, porsiyon, dil
- Panel → Kampanyalar: en fazla 10 afiş (başlık, açıklama, fotoğraf, İngilizcesi). Menünün üstünde 5 sn'de bir kayar; dokununca durur.
- Ürün formu: porsiyon/boy seçenekleri (en fazla 6, ör. Küçük 120 / Büyük 150), 14 alerjen + Vejetaryen/Vegan/Acılı etiketleri.
- Görünüm → Dil: "İngilizce menüyü aç" ile menüde TR / EN düğmesi çıkar (`?dil=en`). Ürün, kategori ve kampanyaların İngilizce adları düzenleme sayfalarından girilir; çevirisi olmayan Türkçe görünür. Düğmeler ve sabit yazılar otomatik İngilizce olur.

## Tanıtım sitesi (yönetimden düzenlenir)

- **Yönetim → Site**: ana sayfadaki her şey: marka adı/logo, ana renk, sayfa başlığı ve Google açıklaması, üst menü, bölümler, alt bilgi.
- Bölümler eklenir, silinir, gizlenir, sıralanır. Türler: karşılama (isteğe bağlı canlı demo telefonu), numaralı adımlar, özellik kartları, görsel + metin, SSS, düz metin, koyu çağrı bandı.
- Yapı düğmeleri (ekle, taşı, sil) sayfayı **kaydetmeden** yeniden çizer; site yalnızca **Kaydet** ile değişir. Kaydedilmemiş değişiklikle çıkarken tarayıcı uyarır.
- Adresler denetlenir: `/sayfa`, `#bolum`, `https://…`, `mailto:`, `tel:`; `javascript:` ve benzerleri reddedilir.
- İçerik `SiteIcerik` tablosunda tek JSON belgesidir; "Siteyi ilk hâline döndür" varsayılana döner. Site logosu seçilmezse "Logo ve marka"daki genel logo kullanılır.
- **İletişim bilgileri** (WhatsApp, telefon, e-posta, adres) "İletişim" bölümünde ve sağ alttaki WhatsApp düğmesinde görünür. Bir düğmenin adresine `whatsapp` yazılırsa WhatsApp sohbeti (hazır mesajla) açılır; numara yoksa `#iletisim` bölümüne gider. Site hiçbir yerde cevikpos.com'a bağlanmaz.
- Eski kayıtlar ilk okunuşta yükseltilir: `cevikpos.com/#iletisim` bağlantıları `whatsapp` olur, İletişim bölümü ve rehber sayfaları eklenir.

## Google (SEO)

- Her tanıtım sayfasında: anahtar kelimeli başlık/açıklama, `canonical`, Open Graph/Twitter paylaşım etiketleri (`/og.png`, 1200×630), JSON-LD yapısal veri (Organization, WebSite, SoftwareApplication, SSS bölümlerinden FAQPage; rehberde BreadcrumbList).
- **Rehber sayfaları** (`/rehber/{adres}`): "QR menü nedir", "Restoran QR menü", "Kafe QR menü", "Dijital menü", "QR kod menü oluşturma", "Otel QR menü" hazır gelir (sonradan eklenen hazır sayfalar mevcut siteye bir kez eklenir; silinen geri gelmez). Yönetim → Site → "Rehber sayfaları"ndan eklenir, düzenlenir (adres, Google başlığı/açıklaması, bölümler), gizlenir, silinir. Yayındakiler alt bilgiye kendiliğinden eklenir.
- `/sitemap.xml`: ana sayfa, yayındaki rehber sayfaları ve aktif işletme menüleri (demo kopyaları ve özel alan adıyla yayında olanlar hariç). `robots.txt` site haritasını gösterir.
- Search Console: "URL ön eki" mülkü → "HTML etiketi" yöntemi → kod Yönetim → Site → Arama motoru alanına (etiketin tamamı da yapıştırılabilir) → Doğrula → Site haritaları'na `sitemap.xml` gönder.

## Yapay zekâ çevirisi

- Yönetici, **Yönetim → Yapay zekâ** sayfasına Claude API anahtarını girer. Anahtar `App_Data/yapay-zeka-anahtari.dat` içinde ASP.NET Data Protection ile şifreli durur; ekranda bir daha gösterilmez, git'e girmez.
- İşletme panelinde (Görünüm ve İngilizce açıksa Menü sayfası) "İngilizcesi eksik N ürün…" kartı ve **Hepsini çevir** düğmesi çıkar.
- Yalnızca boş İngilizce alanlar dolar (ürün adı/açıklaması, kategori, kampanya, karşılama yazısı); elle girilmiş çeviri asla ezilmez. Uzunluk sınırlarına göre kısaltılır.
- Model `claude-opus-5-5`, yapılandırılmış JSON çıktı, 60'lık parçalar; bir istek ~50 sn'yi geçerse kalanı için düğmeye yeniden basılır. Reddedilen isteklerde sunucu tarafı yedek model (`server-side-fallback`) açıktır.
- Aynı işletme 20 sn içinde iki kez çalıştıramaz; demoda kapalıdır.

## Adresler
| Adres | Ne |
|---|---|
| `/rehber/{adres}` | Arama motorları için rehber sayfaları (yönetimden düzenlenir) |
| `/sitemap.xml`, `/robots.txt`, `/og.png` | Site haritası, tarayıcı kuralları, paylaşım görseli |
| `/yonetim` | Senin panelin: işletme ekle, anahtar üret/yenile, askıya al. İlk açılışta kurulum |
| `/kayit?anahtar=...` | Müşterinin hesap açması |
| `/giris`, `/panel` | Müşterinin girişi ve paneli (özet: menü adresi, garson bağlantısı) |
| `/panel/menu` | Kategori ve ürün ekleme, toplu fiyat güncelleme, gizle/göster, sıralama |
| `/panel/urun/{id?}`, `/panel/kategori/{id}` | Ürün ve kategori düzenleme |
| `/panel/masalar` | Masa ekleme, ad değiştirme, QR indirme / yenileme, silme |
| `/panel/masalar/yazdir` | A4'e 6 masa kartı; tarayıcıdan PDF olarak kaydedilir |
| `/panel/ayarlar` | İşletme adı, çalışma saatleri, garson bağlantısını yenileme, şifre |
| `/{isletme}` | Genel menü (çağrı düğmesi yok) |
| `/{isletme}/m/{masa-anahtari}` | Masaya özel QR adresi: garson / hesap çağrısı açık |
| `/garson/{isletme}#{garson-anahtari}` | Garson ekranı. `#` sonrası sunucuya gitmez; cihazda saklanır |
| `POST /api/cagri` | Misafir çağrısı `{ isletme, masa, tur: "garson" \| "hesap" }` |
| `GET /api/cagri/{id}?isletme=&masa=` | Misafirin çağrı durumu |
| `GET /api/garson/{isletme}/cagrilar` | Açık + son 30 dk'da kapanan çağrılar (`X-Garson-Anahtari` başlığı) |
| `POST /api/garson/{isletme}/cagrilar/{id}/ilerle` | bekliyor → yolda → tamam |

## Güvenlik
- Şifreler PBKDF2-SHA256 (600.000 yineleme); kayıt anahtarının yalnızca SHA-256 özeti saklanır.
- Giriş, kurulum ve kayıt sayfalarında aynı IP'den 5 hatalı denemede 15 dk kilit.
- Yönetim ve işletme oturumları ayrı çerezlerdedir (`/yonetim`, `/panel`); biri diğerinin sayfasını açamaz.
- Şifre değişince ya da işletme askıya alınınca açık oturumlar kapanır.
- Panelin her sorgusu oturumdaki işletmeyle sınırlıdır; başka işletmenin kategori, ürün ya da masa kimliği tahmin edilse bile değiştirilemez (testlerle doğrulanır).
- Sınırlar: işletme başına 50 kategori, 500 ürün, 200 masa; fiyat en fazla 1.000.000 TL.

## Çağrı kuralları
- Bir masada aynı türde aynı anda tek açık çağrı olur; tekrar basmak aynı çağrıyı döndürür.
- Aynı masa aynı türde 60 sn içinde yeniden çağıramaz.
- 10 dk içinde kapanmayan çağrı kendiliğinden düşer ("yanıtsız kaldı").
- İşletme kapalıysa (açılış/kapanış saati dışında) çağrı alınmaz. Saatler Türkiye saatidir, gece yarısını geçebilir.
- Garson ekranı 3 sn'de, misafir sayfası 5 sn'de bir sunucuya sorar (WebSocket gerekmez).

## Dosyalar
```
Program.cs              uygulama, güvenlik başlıkları, istek sınırları
Services/               veritabanı + şema, menü okuma, çağrı kuralları, demo veri
Api/CagriApi.cs         çağrı uç noktaları
Pages/                  misafir menüsü, garson ekranı, ana sayfa, hata
wwwroot/                CSS, JS, favicon
tests/                  çağrı, hesap ve panel testleri (xUnit)
App_Data/               ÇALIŞMA VERİSİ (yayın paketine girmez, git'e girmez)
  qrmenu.db             veritabanı
  demo-baglantilar.txt  Örnek Kafe'nin masa ve garson bağlantıları
  kurulum-kodu.txt      ilk yönetici kurulum kodu (hesap oluşunca silinir)
  anahtarlar/           oturum çerezi anahtarları
```

## Yerelde çalıştırma
```
dotnet run --urls http://localhost:5400
dotnet test
```
İlk açılışta "Örnek Kafe" demo işletmesi kurulur; bağlantılar `App_Data/demo-baglantilar.txt` dosyasındadır.

## Yayına alma (Plesk, Windows/IIS)
**Otomatik:** `main` dalına her push'ta `.github/workflows/yayin.yml` testleri çalıştırır, siteyi derler ve FTPS ile
`qrmenu.cevikpos.com` klasörüne yükler. `FTP_PASSWORD` secret'ı yoksa yalnızca test + derleme yapılır.

**İlk kurulum:**
1. Plesk'te `qrmenu.cevikpos.com` alt alan adını açın (belge kökü `qrmenu.cevikpos.com`; farklıysa repoda `FTP_KLASORU` değişkenini tanımlayın).
2. Sunucuda **ASP.NET Core 10 Hosting Bundle** kurulu olmalı (cevikpos.com için zaten kurulu).
3. Repoya `FTP_PASSWORD` secret'ını ekleyin, Actions → "qrmenu.cevikpos.com yayını" → Run workflow.
4. Uygulama havuzu kullanıcısına `qrmenu.cevikpos.com/App_Data` klasörü için **yazma izni** verin.
5. `https://qrmenu.cevikpos.com/yonetim` adresini açın; kurulum kodunu Plesk Dosya Yöneticisi'nde `App_Data/kurulum-kodu.txt` içinden alıp yönetici hesabını oluşturun.
6. Demo bağlantılarını Plesk Dosya Yöneticisi'nde `App_Data/demo-baglantilar.txt` içinden alın.

Güncelleme yüklerken `App_Data` klasörünü **silmeyin, üzerine yazmayın**: veritabanı oradadır.

## KVKK ve gizlilik
- `/kvkk` (KVKK Aydınlatma Metni) ve `/gizlilik` (Gizlilik ve Çerez Politikası): tanıtım sitesinin alt bilgisinde ve site haritasında; kayıt formunda KVKK bağlantısı var. Metinler `Services/YasalMetin.cs` içinde.
- Veri sorumlusu, KVKK e-postası ve yazılı başvuru adresi **Yönetim → Site → Yasal bilgiler**'den girilir (boşsa marka adı ve iletişim bilgileri kullanılır).
- `kvkk` ve `gizlilik` işletme kısa adı olarak kullanılamaz.
