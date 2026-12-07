# ÇevikPos QR Menü (qrmenu.cevikpos.com)

ASP.NET Core 10 (Razor Pages) + SQLite. Restoran ve kafeler için temassız dijital menü; misafir masadan garson ve hesap çağırır.

## Adresler
| Adres | Ne |
|---|---|
| `/{isletme}` | Genel menü (çağrı düğmesi yok) |
| `/{isletme}/m/{masa-anahtari}` | Masaya özel QR adresi: garson / hesap çağrısı açık |
| `/garson/{isletme}#{garson-anahtari}` | Garson ekranı. `#` sonrası sunucuya gitmez; cihazda saklanır |
| `POST /api/cagri` | Misafir çağrısı `{ isletme, masa, tur: "garson" \| "hesap" }` |
| `GET /api/cagri/{id}?isletme=&masa=` | Misafirin çağrı durumu |
| `GET /api/garson/{isletme}/cagrilar` | Açık + son 30 dk'da kapanan çağrılar (`X-Garson-Anahtari` başlığı) |
| `POST /api/garson/{isletme}/cagrilar/{id}/ilerle` | bekliyor → yolda → tamam |

## Çağrı kuralları
- Bir masada aynı türde aynı anda tek açık çağrı olur; tekrar basmak aynı çağrıyı döndürür.
- Aynı masa aynı türde 60 sn içinde yeniden çağıramaz.
- 10 dk içinde kapanmayan çağrı kendiliğinden düşer ("yanıtsız kaldı").
- İşletme kapalıysa (açılış/kapanış saati dışında) çağrı alınmaz. Saatler Türkiye saatidir, gece yarısını geçebilir.
- Garson ekranı ve misafir sayfası 5 sn'de bir sunucuya sorar (WebSocket gerekmez).

## Dosyalar
```
Program.cs              uygulama, güvenlik başlıkları, istek sınırları
Services/               veritabanı + şema, menü okuma, çağrı kuralları, demo veri
Api/CagriApi.cs         çağrı uç noktaları
Pages/                  misafir menüsü, garson ekranı, ana sayfa, hata
wwwroot/                CSS, JS, favicon
tests/                  çağrı kuralları ve saat testleri (xUnit)
App_Data/               ÇALIŞMA VERİSİ (yayın paketine girmez, git'e girmez)
  qrmenu.db             veritabanı
  demo-baglantilar.txt  Örnek Kafe'nin masa ve garson bağlantıları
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
5. Demo bağlantılarını Plesk Dosya Yöneticisi'nde `App_Data/demo-baglantilar.txt` içinden alın.

Güncelleme yüklerken `App_Data` klasörünü **silmeyin, üzerine yazmayın**: veritabanı oradadır.
