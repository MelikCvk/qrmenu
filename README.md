# ÇevikPos QR Menü — A'dan Z'ye teknik kılavuz

> **Adres:** https://qrmenu.cevikpos.com · **Depo:** `MelikCvk/qrmenu` (dal: `main`)
> **Teknoloji:** ASP.NET Core 10 (Razor Pages) + SQLite · Windows / IIS (Plesk) · GitHub Actions ile FTP yayını
>
> Bu belge bir şey bozulduğunda **"nereye bakayım?"** sorusunu nokta atışı cevaplamak için yazıldı.
> Kod değiştikçe güncel tutulur: yeni tablo, sayfa veya ayar eklendiğinde ilgili bölüm de güncellenir.

## Nereyi değiştireceğim?

Dosya ve satırı gösterir; bağlantıya basınca GitHub o satırı açar. Burada yoksa ekranda gördüğünüz yazıyı sayfada aratın (Ctrl+F): [Satır satır harita](#satır-satır-harita) bütün ekranları, tabloları ve işlemleri listeler.

| Değiştirmek istediğim | Yeri |
|---|---|
| Misafir menüsünün renkleri | [site.css:51](wwwroot/css/site.css#L51 ".renk-turuncu"), listesi [Tema.cs:50](Services/Tema.cs#L50 "Renkler =") |
| Menü şablonları | [Tema.cs:19](Services/Tema.cs#L19 "Sablonlar =") |
| Menü yazı tipleri | [Tema.cs:64](Services/Tema.cs#L64 "Yazilar =") |
| Ortak renkler | [site.css:5](wwwroot/css/site.css#L5 ":root {") |
| Misafir menüsü sayfası | `Pages/Menu.cshtml`, davranışı `wwwroot/js/menu.js` |
| Garson ekranı | `Pages/Garson.cshtml`, `wwwroot/js/garson.js` |
| Tanıtım sitesinin üst menüsü ve ana sayfası | `Pages/Shared/_SiteGovde.cshtml`, metinleri `Services/Site.cs` |
| Ana sayfadaki canlı demo | `Pages/Shared/_DemoSahne.cshtml`, `wwwroot/js/vitrin.js` |
| Panel ve yönetim menüsü | [_Panel.cshtml:130](Pages/Shared/_Panel.cshtml#L130 "aria-label=&quot;Panel&quot;"), yönetim [_Panel.cshtml:86](Pages/Shared/_Panel.cshtml#L86 "aria-label=&quot;Yönetim&quot;") |
| Paketler ve fiyatları | [Odeme.cs:18](Services/Odeme.cs#L18 "static class OdemePaketi") |
| Abonelik süresi kuralları | [SistemAyarlari.cs:39](Services/SistemAyarlari.cs#L39 "static class Sure") |
| Garson çağırma kuralları | [CagriServisi.cs:37](Services/CagriServisi.cs#L37 "class CagriServisi") |
| Sipariş durumlarının adları | [SiparisServisi.cs:14](Services/SiparisServisi.cs#L14 "string Ad(string d)") |
| Sipariş kuralları | `Services/SiparisServisi.cs` |
| E-postaların görünümü | [Eposta.cs:127](Services/Eposta.cs#L127 "static class EpostaSablonu") |
| Kampanya duyurusu | `Services/KampanyaDuyurusu.cs`, `Pages/Shared/_KampanyaDuyurusu.cshtml` |
| Karşılama yazısının uzunluk sınırı | [PanelDeposu.cs:438](Services/PanelDeposu.cs#L438 "int KarsilamaSiniri") |
| Dakikalık istek sınırları | [Program.cs:148](Program.cs#L148 "AddRateLimiter") |
| SMS ile girişte günlük sınır | [TelefonGirisi.cs:11](Services/TelefonGirisi.cs#L11 "VarsayilanGunlukSinir") |
| KVKK ve yasal metinler | `Services/YasalMetin.cs` |
| Kasa bağlantısı (API) | `Api/EntegrasyonApi.cs`, anlatımı `docs/CEVIKPOS-API.md` |
| Veritabanına tablo veya sütun ekleme | `Services/Veritabani.cs` (sonuna yeni adım) |

### Hata nerede?

Belirtiye göre arıza tablosu: [2. bölüm](#2-arıza-bulma-rehberi).

## İçindekiler

1. [Sistem tek bakışta](#1-sistem-tek-bakışta)
2. [Arıza bulma rehberi: "şu bozuldu → şuraya bak"](#2-arıza-bulma-rehberi)
3. [Klasör ve dosya haritası](#3-klasör-ve-dosya-haritası)
4. [Veritabanı: bütün tablolar ve sütunlar](#4-veritabanı)
5. [App_Data: sunucudaki çalışma dosyaları](#5-app_data-sunucudaki-çalışma-dosyaları)
6. [Bütün adresler (rotalar)](#6-bütün-adresler)
7. [İşletme paneli (/panel): sayfa sayfa](#7-işletme-paneli-panel)
8. [Yönetim paneli (/yonetim): sayfa sayfa](#8-yönetim-paneli-yonetim)
9. [Misafir menüsü: şablonlar, kapak, diller, çağrı](#9-misafir-menüsü)
10. [Garson ekranı ve çağrı kuralları](#10-garson-ekranı-ve-çağrı-kuralları)
11. [Servisler (Services/): hangi dosya ne yapar](#11-servisler)
12. [Arka plan işleri (zamanlanmış görevler)](#12-arka-plan-işleri)
13. [Çeviri sistemi](#13-çeviri-sistemi)
14. [Hesaplar, kayıt, deneme, abonelik süresi](#14-hesaplar-kayıt-deneme-abonelik-süresi)
15. [Alan adları (firma domaini)](#15-alan-adları)
16. [Görseller ve kapak videosu](#16-görseller-ve-kapak-videosu)
17. [Tanıtım sitesi, SEO, KVKK](#17-tanıtım-sitesi-seo-kvkk)
18. [Güvenlik ve sınırlar (tüm sayılar)](#18-güvenlik-ve-sınırlar)
19. [Ön yüz: JavaScript ve CSS](#19-ön-yüz-javascript-ve-css)
20. [Yayın, yedek, geri yükleme](#20-yayın-yedek-geri-yükleme)
21. [Testler](#21-testler)
22. [Yerelde çalıştırma](#22-yerelde-çalıştırma)
23. [Sık yapılan geliştirmeler: nasıl eklenir](#23-sık-yapılan-geliştirmeler)

---

## 1. Sistem tek bakışta

```
 Misafir (telefon)                İşletme sahibi                 Sen (yönetici)
 QR okutur                        /giris → /panel                /yonetim
      │                                 │                              │
      ▼                                 ▼                              ▼
 /{isletme}  veya                Menü, masalar, görünüm,        İşletme ekle, süre ver,
 /{isletme}/m/{masa-kodu}        kampanya, ayarlar              askıya al, domain, site,
      │  garson/hesap çağır             │                       e-posta, çeviri, marka
      ▼                                 ▼                              ▼
 POST /api/cagri ─────────►   ┌──────────────────────────────────────────────┐
                              │  TEK UYGULAMA (Program.cs) + TEK VERİTABANI  │
 /garson/{isletme}  ◄──────── │  App_Data/qrmenu.db (SQLite)                 │
 (garson tableti, 3 sn'de     │  App_Data/gorseller/ (foto + video)          │
  bir yeni çağrı sorar)       └──────────────────────────────────────────────┘
```

- **Bütün firmalar tek uygulamada çalışır.** Firma başına dosya kopyası yoktur. Firmayı adresteki kısa ad (`/mardizon`) ya da kendi alan adı ayırır.
- **Bütün veri `App_Data` klasöründedir.** Bu klasör ne git'e ne de yayın paketine girer.
- **Sunucu:** Plesk (Windows/IIS), IP `104.247.162.18`, site klasörü `/qrmenu.cevikpos.com/`. Aynı sunucuda `cevikpos.com`, `iadego.cevikpos.com`, `onlinedavetiye.cevikpos.com` de çalışır; onlara dokunulmaz.

---

## 2. Arıza bulma rehberi

| Belirti | İlk bakılacak yer | Sonra |
|---|---|---|
| Menü adresi **404** veriyor | `Isletme.Durum` (`aktif` olmalı), `Isletme.DemoBitis` (NULL olmalı) | Kısa ad değiştiyse `EskiSlug` tablosu, yönlendirme `Pages/Menu.cshtml.cs` (`GuncelSlug`) |
| Menü "kapalı" sayfası gösteriyor | `Isletme.Bitis` (abonelik bitişi) + 3 gün ek süre | `Services/SistemAyarlari.cs` → `Sure.MenuKapaliMi`. Yönetim → İşletme → Süre ver |
| Garson çağır düğmesi **yok** | Masa adresi mi (`/m/{kod}`)? `Isletme.CagriAcik` = 1 mi? | Çalışma saati: `Isletme.Acilis/Kapanis` (Türkiye saati) |
| Çağrı garson ekranına düşmüyor | `Cagri` tablosu (kayıt oluşmuş mu?) | `Api/CagriApi.cs`, `Services/CagriServisi.cs`, garson anahtarı (`Isletme.GarsonAnahtari`, adres `#` sonrası) |
| "Çok fazla istek" (429) | IP başına dakika sınırları | `Program.cs` → `AddRateLimiter` (misafir 30, olay 240, garson 300 / dk) |
| Fotoğraf yüklenmiyor | Boyut ≤ 1,5 MB, JPG/PNG/WebP, saatte 60 yükleme | `Services/GorselDeposu.cs`, tarayıcı tarafı `wwwroot/js/panel.js` |
| Kapak videosu yüklenmiyor / oynamıyor | ≤ 12 MB, MP4/WebM, `Isletme.KapakVideo` | `Pages/Panel/KapakVideo.cshtml.cs`, `/g/{ad}` Range desteği (`Program.cs`), `menu.js` (veri tasarrufu açıksa oynatmaz) |
| Fotoğraf görünmüyor | `/g/{dosya}` 404 mü? | `App_Data/gorseller/` içinde dosya var mı; hiçbir kayıtta geçmeyen dosya 1 saat sonra silinir |
| Çeviri gelmiyor | Yönetim → Ayarlar → Otomatik çeviri | `CeviriSayac` tablosu (günlük kota), `EkCeviri` tablosu, `Services/OtomatikCeviri.cs` |
| Dil düğmesi çıkmıyor | `Isletme.Ingilizce` = 1 mi, `Isletme.EkDiller` dolu mu? | `Pages/Menu.cshtml.cs` → `Diller` |
| Müşteri panele giremiyor | `Kullanici` tablosu, 5 hatalı denemede 15 dk kilit | Şifre sıfırlama: Yönetim → İşletme → Şifre yenileme bağlantısı |
| "Şifremi unuttum" e-postası gitmiyor | Yönetim → Ayarlar → E-posta (SMTP) | `App_Data/eposta-ayari.dat`, `Services/Eposta.cs`; ayarsızken talep yönetim ana sayfasına düşer |
| Yönetici şifresi unutuldu | `/yonetim/sifremi-unuttum` | Kod `App_Data/sifre-sifirlama-kodu.txt` (Plesk Dosya Yöneticisi) ve kurtarma e-postası |
| Firma domaini açılmıyor | Yönetim → İşletme → "Menü adresi ve alan adı" adımları | `Isletme.OzelAlan*` sütunları, `Services/AlanKurulumu.cs`, `Services/AlanAdlari.cs` |
| Site çok yavaş açılıyor (ilk istek) | IIS uygulama havuzu uykuya geçmiş | Plesk → IIS Idle timeout = 0; `Services/SicakTutma.cs` 4 dk'da bir ping atar |
| Yayından sonra site bakım sayfasında kaldı | Actions → son yayın → Re-run jobs | `.github/workflows/yayin.yml`, sunucuda `app_offline.htm` |
| Yayın 30 dk'da iptal oldu | Sunucunun FTP güvenlik duvarı | Biraz bekleyip yeniden çalıştır (`gh run rerun <id>`) |
| Yayın hiç başlamıyor | GitHub faturalandırma: depo gizliyken Actions çalışmıyor | Depoyu herkese açık yap → yayın → tekrar gizli yap |
| Bir ayar panelde kaydedilmiyor | İlgili `OnPost...` işleyicisi (bkz. Bölüm 7) | `Services/PanelDeposu.cs` içindeki sınır sabitleri (ör. `KarsilamaSiniri` = 120) |
| Bilinmeyen sunucu hatası (500) | `/hata` sayfası | Plesk → Günlükler (stdout), IIS günlükleri |

### Veritabanına hızlı bakış (SQLite)

Canlı veritabanının kopyası gece yedeğinden alınır (Bölüm 20). Açmak için: `sqlite3 qrmenu.db`.

```sql
-- Bir işletmenin bütün durumu
SELECT Id, Slug, Ad, Durum, Sablon, Renk, Ingilizce, EkDiller, CagriAcik,
       datetime(Bitis/1000,'unixepoch','+3 hours') AS Bitis, Deneme, OzelAlan, OzelAlanAktif, OzelAlanDurum
FROM Isletme WHERE Slug = 'mardizon';

-- İşletmenin kullanıcısı
SELECT k.AdSoyad, k.Eposta, datetime(k.SonGiris/1000,'unixepoch','+3 hours')
FROM Kullanici k JOIN Isletme i ON i.Id = k.IsletmeId WHERE i.Slug = 'mardizon';

-- Son 20 çağrı
SELECT c.Id, i.Slug, m.Ad, c.Tur, c.Durum, datetime(c.Olusturma/1000,'unixepoch','+3 hours')
FROM Cagri c JOIN Isletme i ON i.Id=c.IsletmeId JOIN Masa m ON m.Id=c.MasaId ORDER BY c.Id DESC LIMIT 20;

-- Şema sürümü (şu an 20 olmalı)
PRAGMA user_version;
```

> Zamanlar veritabanında **UTC milisaniye** olarak tutulur; ekranda Türkiye saati (UTC+3) gösterilir. Fiyatlar **kuruş** cinsindendir (`15000` = 150,00 TL).

---

## 3. Klasör ve dosya haritası

```
Program.cs                 Uygulamanın başlangıcı: servisler, güvenlik başlıkları (CSP), hız sınırları,
                           /g/{ad}, /robots.txt, /sitemap.xml, /site-ikonu, manifest uç noktaları
QrMenu.csproj / .sln       Proje dosyaları (paketler: QRCoder, MailKit, Microsoft.Data.Sqlite, Anthropic)
web.config                 IIS ayarı (in-process barındırma)
deploy/app_offline.htm     Yayın sırasında gösterilen bakım sayfası şablonu

Api/
  CagriApi.cs              Garson / hesap çağrısı API'si (misafir + garson ekranı)
  OlayApi.cs               Misafir olayları (ürün detayı açıldı, Google yorum tıklandı) → istatistik
  SiparisApi.cs            Masadan sipariş API'si (misafir sepeti + mutfak ekranı)

Pages/                     Razor sayfaları (.cshtml = görünüm, .cshtml.cs = sunucu mantığı)
  Index, Rehber, Kvkk, Gizlilik   Tanıtım sitesi (içerik yönetimden: SiteIcerik tablosu)
  Menu                     MİSAFİR MENÜSÜ (/{isletme} ve /{isletme}/m/{kod}) — en kritik sayfa
  Garson                   Garson ekranı
  Giris, Kayit, Deneme, DenemeOnay, SifremiUnuttum, SifreYenile   Müşteri hesap akışları
  Demo                     /demo: ziyaretçiye geçici demo panel
  Hata                     Hata / 404 sayfası
  Panel/                   İŞLETME PANELİ (Bölüm 7)
  Yonetim/                 YÖNETİM PANELİ (Bölüm 8)
  Shared/                  Ortak düzenler: _Panel (panel çerçevesi + üst menü), _Duzen, _SiteBas/_SiteGovde
                           (tanıtım sitesi), _UygulamaBas/_UygulamaPerde (ana ekrana eklenen uygulama),
                           _CeviriKarti, _DemoSahne, _PanelMesaj
  SiteSayfaModel.cs        Tanıtım sayfalarının ortak tabanı (SEO etiketleri, JSON-LD)

Services/                  İş mantığı ve veritabanı erişimi (Bölüm 11)
Assets/
  ornek/                   Örnek Kafe demo görselleri
  paketler/<ad>/paket.json Hazır menü içerik paketleri (bir kez uygulanır; ör. mardizon)
wwwroot/                   Statik dosyalar
  css/site.css             TEK stil dosyası (site, panel, yönetim, 33 şablon)
  js/menu.js               Misafir menüsü davranışları
  js/panel.js              İşletme paneli (görsel küçültme, video sıkıştırma, sıralama…)
  js/garson.js             Garson ekranı
  js/yonetim.js            Yönetim paneli
  js/tanitim.js, demo.js   Tanıtım sitesi ve demo
  sw.js                    Servis çalışanı (ana ekrana eklenen uygulamalar, çevrimdışı sayfa)
  uygulama/                Uygulama simgeleri, iOS açılış görselleri, çevrimdışı sayfa
  img/sablon/*.webp        Panelde şablon seçim önizlemeleri
tests/QrMenu.Testler/      xUnit testleri (Bölüm 21)
.github/workflows/         yayin.yml (yayın), yedek.yml (gece yedeği), geri-yukle.yml (geri yükleme)
.github/scripts/db-kontrol.py   Yedekteki veritabanının sağlamlık denetimi
App_Data/                  ÇALIŞMA VERİSİ: git'e ve yayın paketine GİRMEZ (Bölüm 5)
```

---

## 4. Veritabanı

**Dosya:** `App_Data/qrmenu.db` (SQLite, WAL kipi). **Şema:** `Services/Veritabani.cs`.
Şema sürümü `PRAGMA user_version` ile tutulur. Uygulama her açılışta eksik adımları sırayla çalıştırır (`V1` … `V23`).
**Mevcut sütun asla silinmez veya yeniden adlandırılmaz**; yeni ihtiyaç yeni `ALTER TABLE ... ADD COLUMN` adımıyla gelir.

### Göç (migration) geçmişi

| Sürüm | Ne ekledi |
|---|---|
| V1 | Isletme, Masa, Kategori, Urun, Cagri tabloları |
| V2 | İşletme durumu, kayıt anahtarı; Kullanici, Yonetici tabloları |
| V3 | Demo kopyaları (`DemoBitis`) |
| V4 | Firmanın kendi alan adı (`OzelAlan`) |
| V5 | Logo ve ürün fotoğrafı |
| V6 | Şablon ve renk |
| V7 | Açılış kapağı ve karşılama yazısı |
| V8 | Kampanya tablosu, alerjen, porsiyon seçenekleri, İngilizce alanlar |
| V9 | SiteIcerik (tanıtım sitesi) |
| V10–V11 | Otomatik alan adı kurulumu adımları |
| V12 | Kullanıcı şifre sıfırlama bağlantısı |
| V13 | Garson çağrısını açma/kapama (`CagriAcik`) |
| V14 | CeviriSayac (ücretsiz çeviri kotası) |
| V15 | Şifre talebi (e-posta ayarsızken) |
| V16 | Yönetici kurtarma e-postası |
| V17 | EskiSlug (kısa ad değişince eski QR'lar çalışsın) |
| V18 | Google yorum, ek diller, abonelik süresi, telefon; EkCeviri, Ziyaret, Olay, SistemAyari tabloları |
| V19 | DenemeBasvuru (e-posta onaylı ücretsiz deneme) |
| V20 | Karşılama ekranı: `Iletisim` (JSON), `KapakVideo`, `KapakAfis`, `KapakKategori` |
| V21 | `Urun.Kalori`, `Urun.Oneri` ("yanında iyi gider", virgüllü ürün Id'leri), `Kategori.Saat` (servis saati `08:00-12:00`) |
| V22 | `OdemeBildirimi` tablosu (Paketim → havale bildirimi → yönetim onayı) |
| V23 | `Isletme.SiparisAcik`; `Siparis`, `SiparisKalem` tabloları (masadan sipariş) |

### Isletme — her işletme bir satır

| Sütun | Tür | Anlamı |
|---|---|---|
| `Id` | INTEGER PK | İşletme kimliği (bütün tablolar buna bağlı) |
| `Slug` | TEXT UNIQUE | Kısa ad: `qrmenu.cevikpos.com/{Slug}` |
| `Ad` | TEXT | İşletme adı |
| `GarsonAnahtari` | TEXT | Garson ekranı anahtarı (adresin `#` sonrası) |
| `Acilis`, `Kapanis` | TEXT NULL | `"08:00"`, `"02:00"`; boşsa her zaman açık. Dışında çağrı alınmaz |
| `Olusturma` | INTEGER | UTC ms |
| `Durum` | TEXT | `kayit-bekliyor` \| `aktif` \| `askida` (yalnız `aktif` menüsü açılır) |
| `KayitAnahtariOzet`, `KayitAnahtariSonu` | TEXT / INTEGER | Kayıt anahtarının SHA-256 özeti ve son geçerlilik |
| `DemoBitis` | INTEGER NULL | Doluysa bu bir demo kopyasıdır; bu zamanda silinir |
| `OzelAlan`, `OzelAlanAktif` | TEXT / 0-1 | Firmanın domaini ve yayında mı |
| `OzelAlanDurum`, `OzelAlanMesaj`, `OzelAlanSira`, `OzelAlanDeneme`, `OzelAlanBaslangic`, `OzelAlanPlesk` | | Otomatik domain kurulumunun adımı, mesajı, sonraki deneme zamanı, deneme sayısı, başlangıcı; takma adı bu uygulama mı ekledi |
| `Logo` | TEXT NULL | `App_Data/gorseller` içindeki dosya adı |
| `Sablon`, `Renk` | TEXT | Menü şablonu (33 seçenek) ve vurgu rengi (6 seçenek), bkz. `Services/Tema.cs` |
| `Kapak`, `Karsilama`, `KarsilamaEn` | | Kapak fotoğrafı, karşılama yazısı (en fazla 120 karakter) ve İngilizcesi |
| `KapakVideo`, `KapakAfis` | TEXT NULL | Kapak videosu (`.mp4`/`.webm`) ve ilk karesi (poster) |
| `KapakKategori` | 0-1 | Kapakta kategori düğmeleri |
| `Iletisim` | TEXT (JSON) | `{"ig","wa","tel","harita","wifi","wifiSifre","rez"}`, bkz. `Services/Iletisim.cs` |
| `Ingilizce` | 0-1 | Menüde TR/EN düğmesi |
| `EkDiller` | TEXT | Virgüllü ek dil kodları: `ar,ru,de,fr,es,it,fa,zh` |
| `CagriAcik` | 0-1 | Masa QR'ında garson/hesap çağır düğmeleri |
| `SiparisAcik` | 0-1 | Masadan sipariş (V23). Açıkken masa QR'ında "Sepete ekle" görünür |
| `GoogleYorum` | TEXT | Google yorum bağlantısı (menü sonunda "Bizi beğendiniz mi?") |
| `Telefon` | TEXT | Deneme kaydında alınan iletişim numarası |
| `Bitis` | INTEGER NULL | Abonelik/deneme bitişi (UTC ms). **NULL = süresiz** |
| `Deneme` | 0-1 | Ücretsiz denemeyle mi açıldı |

### Diğer tablolar

| Tablo | Sütunlar | Ne tutar |
|---|---|---|
| **Masa** | `Id, IsletmeId, Ad, Anahtar (UNIQUE), Sira, Aktif` | Masalar; `Anahtar` QR adresindeki tahmin edilemez kod (`/{slug}/m/{Anahtar}`) |
| **Kategori** | `Id, IsletmeId, Ad, AdEn, Sira, Saat` | Menü kategorileri. `Saat`: `"08:00-12:00"` (boş = her zaman); dışında menüde soluk "Şu an servis dışı" görünür ve sipariş verilemez (`Services/KategoriSaati.cs`) |
| **Urun** | `Id, KategoriId, Ad, Aciklama, AdEn, AciklamaEn, Fiyat (kuruş), Rozet, Not_, Sira, Gorunur, Gorsel, Alerjen, Secenek, Kalori, Oneri` | Ürünler. `Alerjen`: `"gluten,sut,vejetaryen"`; `Secenek`: satır başına `Ad<TAB>kuruş` (en fazla 6); `Kalori`: kcal (NULL = yok, en fazla 5000); `Oneri`: "yanında iyi gider" ürün Id'leri `"12,15"` (en fazla 3, aynı işletmeden) |
| **Kampanya** | `Id, IsletmeId, Baslik, Aciklama, BaslikEn, AciklamaEn, Gorsel, Aktif, Sira` | Menü üstünde kayan afişler (en fazla 10) |
| **Cagri** | `Id, IsletmeId, MasaId, Tur, Durum, Olusturma, Guncelleme` | `Tur`: garson \| hesap; `Durum`: bekliyor → yolda → tamam (ya da zamanasimi) |
| **Kullanici** | `Id, IsletmeId, AdSoyad, Eposta (UNIQUE, büyük/küçük harf duyarsız), SifreOzet, Damga, Olusturma, SonGiris, SifirlamaOzet, SifirlamaSonu, SifreTalebi` | İşletme sahibinin hesabı. `Damga` değişince açık oturumlar kapanır |
| **Yonetici** | `Id (=1), KullaniciAdi, SifreOzet, Damga, Eposta` | Tek yönetici hesabı (sen) |
| **EskiSlug** | `Slug (PK), IsletmeId, Tarih` | Kısa adı değişen işletmenin eski adları → yeni adrese yönlendirilir; başka işletmeye verilmez |
| **EkCeviri** | `IsletmeId, Dil, Kimlik, Kaynak, Metin` | Ek dil çevirileri. `Kimlik`: `u12.a` (ürün adı), `u12.d` (açıklama), `k3` (kategori), `c5.b/c5.d` (kampanya), `i.karsilama`. `Kaynak` değişmişse çeviri gösterilmez |
| **Ziyaret** | `IsletmeId, Gun, Saat, Masali, Sayi` | Menü görüntülenme sayıları (kişisel veri yok) |
| **Olay** | `IsletmeId, Gun, Tur, Hedef, Sayi` | `urun` (ürün detayı açıldı, Hedef = ürün Id), `yorum` (Google yorum düğmesi) |
| **SiteIcerik** | `Ad (PK), Json` | Tanıtım sitesinin tamamı tek JSON belgesi |
| **SistemAyari** | `Ad (PK), Deger` | Genel ayarlar: `deneme.acik` (0/1), `deneme.gun` (1–90, varsayılan 14); ödeme: `odeme.acik`, `odeme.aylik`, `odeme.yillik` (kuruş), `odeme.iban`, `odeme.alici`, `odeme.banka`, `odeme.not` |
| **DenemeBasvuru** | `Id, KodOzet, IsletmeAdi, AdSoyad, Eposta, Telefon, Olusturma, Son` | E-posta onayı bekleyen ücretsiz deneme başvuruları (24 saat geçerli) |
| **CeviriSayac** | `Gun, Servis, Karakter` | Ücretsiz çeviri servislerinin günlük karakter kullanımı |
| **OdemeBildirimi** | `Id, IsletmeId, Paket (aylik\|yillik), Tutar (kuruş), Gonderen, Not_, Olusturma, Durum, Sonuc, Islem` | İşletmenin "Ödemeyi yaptım" bildirimi. `Durum`: bekliyor → onaylandi \| reddedildi. Onayda `Isletme.Bitis` 30/365 gün uzar (`Services/Odeme.cs`) |
| **Siparis** | `Id, IsletmeId, MasaId, Durum, Not_, Toplam (kuruş), Olusturma, Guncelleme` | Masadan sipariş. `Durum`: yeni → hazirlaniyor → hazir → teslim (ya da iptal). 6 saatte kapanmayan teslim sayılır |
| **SiparisKalem** | `Id, SiparisId, UrunId (NULL olabilir), Ad, Secenek, Adet, BirimFiyat (kuruş)` | Siparişin satırları; ad ve fiyat **sipariş anındaki** hâliyle saklanır |

Silme kuralı: işletme silinirse (`ON DELETE CASCADE`) masaları, kategorileri, ürünleri, çağrıları, kullanıcısı ve istatistikleri de silinir.

---

## 5. App_Data: sunucudaki çalışma dosyaları

Plesk → Dosya Yöneticisi → `qrmenu.cevikpos.com/App_Data`. **Yayın bu klasöre asla dokunmaz; elle silmeyin.**

| Dosya / klasör | Ne | Kim yazar |
|---|---|---|
| `qrmenu.db` (+ `-wal`, `-shm`) | Veritabanı | Uygulama |
| `yedek-anlik/qrmenu.db` | Saatlik tutarlı veritabanı kopyası (gece yedeği bunu da alır) | `YedekAnligi` |
| `gorseller/` | Logo, ürün, kampanya, kapak fotoğrafları ve kapak videoları (rastgele adla) | `GorselDeposu` |
| `anahtarlar/` | Oturum çerezi ve şifreleme anahtarları (Data Protection). **Silinirse herkes oturumdan düşer ve `.dat` dosyaları okunamaz** | ASP.NET |
| `kurulum-kodu.txt` | İlk yönetici kurulum kodu (hesap oluşunca silinir) | `HesapDeposu` |
| `sifre-sifirlama-kodu.txt` | Yönetici şifre sıfırlama kodu (30 dk geçerli) | `/yonetim/sifremi-unuttum` |
| `demo-baglantilar.txt` | Örnek Kafe masa ve garson bağlantıları | `DemoVeri` |
| `eposta-ayari.dat` | SMTP ayarları (şifreli) | Yönetim → E-posta |
| `ceviri-ayari.dat` | Azure / MyMemory ayarları (şifreli) | Yönetim → Otomatik çeviri |
| `yapay-zeka-anahtari.dat` | Claude API anahtarı (şifreli) | Yönetim → Otomatik çeviri |
| `plesk.dat` | Plesk API anahtarı ve site bilgisi (şifreli) | Yönetim → Sunucu |
| `marka.json`, `marka-logo.*` | Platform marka adı, logo, bakım sayfası metinleri | Yönetim → Logo ve marka |
| `bakim.htm` | Güncel marka bilgileriyle üretilen bakım sayfası (yayında `app_offline.htm` olarak kullanılır) | `MarkaAyari` |
| `ornek-*.v1/v2/v3`, `paket-*.v1` | "Bu güncelleme bir kez uygulandı" işaret dosyaları. **Silinirse ilgili içerik bir kez daha uygulanır** | `DemoVeri`, `IcerikPaketi` |

---

## 6. Bütün adresler

### Herkese açık

| Adres | Sayfa / dosya | Not |
|---|---|---|
| `/` | `Pages/Index` | Tanıtım sitesi (içerik: Yönetim → Site) |
| `/rehber/{adres}` | `Pages/Rehber` | SEO rehber sayfaları |
| `/kvkk`, `/gizlilik` | `Pages/Kvkk`, `Pages/Gizlilik` | Metinler `Services/YasalMetin.cs` |
| `/demo` | `Pages/Demo` | Ziyaretçiye 2 saatlik demo panel |
| `/{isletme}` | `Pages/Menu` | Genel menü (çağrı düğmesi yok) |
| `/{isletme}/m/{masa-kodu}` | `Pages/Menu` | Masa QR'ı: garson/hesap çağrısı açık |
| `/{isletme}?sablon=gece&renk=bordo&dil=en` | `Pages/Menu` | Önizleme; kaydetmez |
| `/garson/{isletme}#{garson-anahtari}` | `Pages/Garson` | Garson ekranı (`#` sonrası sunucuya gitmez) |
| `/g/{dosya}` | `Program.cs` | Görsel ve video sunumu (süresiz önbellek, Range desteği) |
| `/sitemap.xml`, `/robots.txt` | `Program.cs` | Arama motorları |
| `/site-ikonu`, `/favicon.ico` | `Program.cs` | Sekme simgesi (yönetimdeki logo) |
| `/hata?kod=404` | `Pages/Hata` | Hata sayfası |

### Müşteri hesabı

| Adres | Sayfa | Ne |
|---|---|---|
| `/giris` | `Pages/Giris` | İşletme sahibi girişi |
| `/kayit?anahtar=QRM-…` | `Pages/Kayit` | Yöneticinin verdiği anahtarla hesap açma |
| `/kayit/deneme` | `Pages/Deneme` | Ücretsiz deneme başvurusu (yalnız yönetimde açıksa) |
| `/kayit/deneme/onay?kod=…` | `Pages/DenemeOnay` | E-posta onayı + şifre belirleme → işletme açılır |
| `/sifremi-unuttum` | `Pages/SifremiUnuttum` | Şifre yenileme bağlantısı ister |
| `/sifre-yenile?kod=…` | `Pages/SifreYenile` | Tek kullanımlık bağlantıyla yeni şifre |

### API

| Yöntem ve adres | Dosya | Ne |
|---|---|---|
| `POST /api/cagri` | `Api/CagriApi.cs` | Misafir çağrısı `{ isletme, masa, tur: "garson" \| "hesap" }` |
| `GET /api/cagri/{id}?isletme=&masa=` | `Api/CagriApi.cs` | Misafirin çağrı durumu |
| `GET /api/garson/{isletme}/cagrilar` | `Api/CagriApi.cs` | Açık + son 30 dk'da kapanan çağrılar; sipariş açıksa `siparis: { acik, biten }` da gelir (`X-Garson-Anahtari` başlığı gerekli) |
| `POST /api/garson/{isletme}/cagrilar/{id}/ilerle` | `Api/CagriApi.cs` | bekliyor → yolda → tamam |
| `POST /api/siparis` | `Api/SiparisApi.cs` | Misafir siparişi `{ isletme, masa, not, kalemler: [{ urun, secenek, adet }] }`. Fiyat istemciden alınmaz |
| `GET /api/siparis/{id}?isletme=&masa=` | `Api/SiparisApi.cs` | Misafirin sipariş durumu |
| `/api/v1/*` | `Api/EntegrasyonApi.cs` | Kasa (ÇevikPos) entegrasyonu: menü/fiyat/stok senkronu, sipariş ve çağrı okuma, durum bildirme, uzun sorgu. `Authorization: Bearer qrm_...` (Panel › ÇevikPos). Ayrıntı ve C# örneği: [`docs/CEVIKPOS-API.md`](docs/CEVIKPOS-API.md) |
| `POST /api/garson/{isletme}/siparisler/{id}/ilerle` | `Api/SiparisApi.cs` | yeni → hazirlaniyor → hazir → teslim |
| `POST /api/garson/{isletme}/siparisler/{id}/iptal` | `Api/SiparisApi.cs` | Siparişi iptal et |
| `POST /api/olay` | `Api/OlayApi.cs` | Ürün detayı / yorum tıklaması sayacı |
| `GET /api/uygulama/{panel\|yonetim\|garson}.webmanifest` | `Program.cs` | Ana ekrana ekleme bildirimi |

Panel ve yönetim adresleri Bölüm 7 ve 8'de.

**Firma kendi domaininden girerse** (`AlanYonlendirme`, `Services/AlanAdlari.cs`): `/` → menü, `/m/{kod}` → masa, `/garson` → garson ekranı. Panel, yönetim ve giriş yalnızca ana adreste açılır.

---

## 7. İşletme paneli (/panel)

Giriş: `/giris`. Çerez: `qrm_panel` (yol `/panel`, 14 gün). Her sorgu oturumdaki işletmeyle sınırlıdır; başka işletmenin kaydına erişilemez.
Ortak taban: `Pages/Panel/PanelSayfasi.cs`. Çerçeve ve üst menü: `Pages/Shared/_Panel.cshtml` (süre bitimine 5 gün kala uyarı şeridi de burada).
Veritabanı işlemleri: `Services/PanelDeposu.cs`.

| Adres | Dosya | Sayfada ne var | Form işleyicileri (`OnPost…`) | Yazdığı yer |
|---|---|---|---|---|
| `/panel` | `Panel/Index` | Menü adresi, garson ekranı bağlantısı, hızlı işlemler, **son 30 gün istatistikleri** (ziyaret, en çok bakılan ürünler) | — | Okur: `Ziyaret`, `Olay` |
| `/panel/menu` | `Panel/Menu` | Kategoriler ve ürünler, toplu fiyat güncelleme, gizle/göster, sıralama, kategori ekleme | `Fiyatlar`, `Gizle`, `KategoriEkle`, `KategoriTasi`, `UrunTasi`, `UrunSil` | `Kategori`, `Urun` |
| `/panel/urun/{id?}` (`?kategori=5` ile yeni) | `Panel/Urun` | Ad, açıklama, fiyat, rozet, not, fotoğraf, porsiyon seçenekleri, alerjenler, **kalori**, **yanında iyi gider (3 öneri)**, İngilizce | `OnPostAsync` (kaydet), `Sil` | `Urun` + `gorseller/` |
| `/panel/kategori/{id}` | `Panel/Kategori` | Kategori adı ve İngilizcesi, **servis saati** (başlangıç–bitiş) | `OnPost`, `Sil` | `Kategori` |
| `/panel/toplu-ekle` | `Panel/Toplu` | "Menüyü hızlı kur": **📷 Fotoğraftan/PDF'ten aktar** (yapay zekâ, en fazla 4 dosya × 8 MB; Claude anahtarı gerekir), **📋 8 hazır sektör menüsü** (`?hazir=kebap`), liste yapıştırma (en fazla 600 satır). Yapay zekâ ve hazır menü yalnızca listeyi doldurur; kayıt "Listeyi ekle" ile | `Oku` (fotoğraf), `OnPost` (kaydet) | `Kategori`, `Urun` (`Services/TopluMenu.cs`, `MenuOkuyucu.cs`, `HazirMenuler.cs`) |
| `/panel/siparisler` | `Panel/Siparisler` | Bugünkü sipariş sayısı ve tutarı, en çok sipariş edilenler, son 50 sipariş; garson/mutfak ekranı bağlantısı. Sekme yalnızca sipariş açıkken görünür | — | Okur: `Siparis`, `SiparisKalem` |
| `/panel/paketim` | `Panel/Paketim` | Kalan süre, aylık/yıllık paket kartları, havale bilgileri (IBAN ve açıklama kodu `QRM-{Id}` kopyalanır), "Ödemeyi yaptım" formu, ödeme geçmişi. Yönetimde satış kapalıysa iletişime yönlendirir | `OnPost` (bildir; yöneticiye e-posta) | `OdemeBildirimi` |
| `/panel/kampanyalar` | `Panel/Kampanyalar` | Kampanya listesi, sıralama | `Tasi` | `Kampanya` |
| `/panel/kampanya/{id?}` | `Panel/Kampanya` | Başlık, açıklama, fotoğraf, aktif, İngilizce | `OnPostAsync`, `Sil` | `Kampanya` |
| `/panel/masalar` | `Panel/Masalar` | Masa ekleme, ad değiştirme, QR indirme/yenileme, silme | `Ekle`, `Ad`, `QrYenile`, `Sil`; `OnGetQr` (PNG indirme) | `Masa` |
| `/panel/masalar/yazdir` | `Panel/Yazdir` | A4'e 6 masa kartı (Wi-Fi girildiyse karta Wi-Fi QR'ı da basılır) → "PDF olarak kaydet" | — | Okur |
| `/panel/gorunum` | `Panel/Gorunum` | Şablon (27), renk (6), açılış kapağı (fotoğraf, karşılama yazısı, kapakta kategoriler), **kapak videosu**, dil (İngilizce + ek diller), çeviri kartı; canlı telefon önizlemesi | `OnPost` (görünüm), `KapakAsync` (kapak foto), `CevirAsync` (Hepsini çevir) | `Isletme` |
| `/panel/kapak-video` | `Panel/KapakVideo` | Görünüm sayfasındaki video formunun hedefi (12 MB'a kadar istek kabul eder) | `OnPostAsync` (yükle/kaldır) | `Isletme.KapakVideo/KapakAfis` |
| `/panel/ayarlar` | `Panel/Ayarlar` | İşletme bilgileri ve çalışma saatleri, logo, **iletişim ve sosyal medya** (Instagram, WhatsApp, telefon, konum, Wi-Fi, rezervasyon), garson çağrısı aç/kapa, **masadan sipariş aç/kapa**, garson bağlantısını yenileme, Google yorum bağlantısı, şifre değiştirme | `Bilgiler`, `LogoAsync`, `Iletisim`, `Cagri`, `Siparis`, `GarsonYenile`, `Yorum`, `Sifre` | `Isletme`, `Kullanici` |
| `/panel/cikis` | `Panel/Cikis` | Çıkış (demodaysa demo kopyasını siler) | `OnPostAsync` | — |

Panelde bir şey kaydedilince `CeviriKuyrugu.Durt(isletmeId)` çağrılır; eksik çeviriler arka planda dolar.

---

## 8. Yönetim paneli (/yonetim)

Giriş: `/yonetim/giris`. Çerez: `qrm_yonetim` (yol `/yonetim`, 8 saat). Yönetici hesabı yoksa her yönetim adresi `/yonetim/kurulum`'a gider (kod: `App_Data/kurulum-kodu.txt`).

| Adres | Dosya | Sayfada ne var | İşleyiciler |
|---|---|---|---|
| `/yonetim` | `Yonetim/Index` | İşletme listesi (sekmeler: Tümü, Müşteriler, Deneme, Süresi dolan, Kayıt bekliyor, Askıda), arama, **yeni işletme ekle**, şifre yenileme talepleri, Örnek Kafe paneline geçiş | `OnPost` (yeni işletme), `Ornek` |
| `/yonetim/isletme/{id}` | `Yonetim/Isletme` | Bilgiler, hesap, **süre (30 gün / 1 yıl / süresiz)**, askıya al/aç, kısa ad değiştirme, kayıt anahtarı yenileme, şifre yenileme bağlantısı, alan adı kurulumu, işletmenin paneline geçiş | `Sure`, `Durum`, `Slug`, `AnahtarYenile`, `Sifirlama`, `Alan`, `AlanTekrar`, `AlanYayin`, `Panel` |
| `/yonetim/odemeler` | `Yonetim/Odemeler` | Bekleyen ödeme bildirimleri (**Onayla** → süre uzar + e-posta, **Reddet** + sebep), paket fiyatları, IBAN/alıcı/banka/not, son sonuçlananlar. İşletmeler listesinde "💳 Ödemeler · N bekliyor" | `Ayar`, `Onayla`, `Reddet` |
| `/yonetim/ayarlar` | `Yonetim/Ayarlar` | Bir kez kurulan ayarların durumu ve bağlantıları | — |
| `/yonetim/site` | `Yonetim/Site` | Tanıtım sitesi düzenleyici: marka, üst menü, bölümler, alt bilgi, iletişim, arama motoru, KVKK bilgileri, rehber sayfaları | `OnPostAsync` (kaydet), `SayfaEkle`, `SayfaSil`, `Sifirla` |
| `/yonetim/marka` | `Yonetim/Marka` | Platform logosu, marka adı, bakım sayfası metinleri | `OnPost`, `OnGetOnizle` |
| `/yonetim/deneme` | `Yonetim/Deneme` | Ücretsiz deneme kaydını aç/kapat, deneme günü | `OnPost` |
| `/yonetim/eposta` | `Yonetim/Eposta` | SMTP ayarı (sunucu, port, kullanıcı, şifre), deneme e-postası | `Kaydet`, `DeneAsync`, `Sil` |
| `/yonetim/yapayzeka` | `Yonetim/YapayZeka` | Otomatik çeviri: Azure, MyMemory, Claude anahtarları ve günlük kullanım | `Azure`, `AzureSil`, `MyMemory`, `Claude`, `ClaudeSil`, `DeneAsync` |
| `/yonetim/sunucu` | `Yonetim/Sunucu` | Plesk bağlantısı (domain otomasyonu), alt alan kökü | `BaglanAsync`, `Ayarlar`, `Kaldir`, `OnGetKoru` |
| `/yonetim/sifre` | `Yonetim/Sifre` | Yönetici şifresi ve kurtarma e-postası | `SifreAsync`, `Eposta` |
| `/yonetim/sifremi-unuttum` | `Yonetim/SifremiUnuttum` | Kodla şifre sıfırlama | `OnPostAsync` |
| `/yonetim/cikis` | `Yonetim/Cikis` | Çıkış | — |

Hesap ve işletme işlemlerinin hepsi `Services/HesapDeposu.cs` içindedir.

---

## 9. Misafir menüsü

**Dosyalar:** `Pages/Menu.cshtml` (görünüm), `Pages/Menu.cshtml.cs` (mantık), `wwwroot/js/menu.js`, `wwwroot/css/site.css`.

Sayfa açılırken (`OnGetAsync`) sırasıyla şunlara bakılır:
1. İşletme aktif mi? Değilse 404. Eski kısa adsa yeni adrese 301 yönlendirir.
2. Masa adresiyse masa kodu geçerli mi?
3. Süre doldu ve 3 günlük ek süre de geçti mi? Öyleyse "menü kapalı" sayfası gösterilir.
4. Dil (`?dil=`), şablon ve renk önizleme parametreleri okunur.
5. Ziyaret sayılır (`Istatistik`: önizleme, bot ve ön yükleme sayılmaz).

### Şablonlar ve renkler (`Services/Tema.cs`, CSS `.sablon-*`, `.renk-*`)

`vitrin` Büyük Fotoğraf · `klasik` Lokanta · `gece` Lüks · `kart` Fast Food · `galeri` Izgara · `sade` Kafe (kapaksız) · `tahta` Kara Tahta · `gazete` · `pastane` · `akdeniz` · `neon` · `kahvalti` · `ocakbasi` · `bahce` · `meyhane` · `kahveci` Kahvehane · `sinema` Sinematik · `atolye` · `bistro` · `lounge` · `sokak` · `saray` · `gunbatimi` · `kasap` · `cayocagi` · `otel` · `trattoria`
Renkler: `turuncu`, `zeytin`, `lacivert`, `bordo`, `kahve`, `mono` (Siyah).

### Sayfanın bölümleri (yukarıdan aşağı)

| Bölüm | HTML sınıfı | Ne zaman görünür |
|---|---|---|
| Açılış kapağı | `.m-giris` | `sade` dışındaki bütün şablonlar |
| ↳ Kapak videosu | `.m-giris-video` | `KapakVideo` doluysa. Veri tasarrufu / hareketi azalt açıkken oynamaz, poster kalır |
| ↳ Kategori düğmeleri | `.m-giris-kategoriler` | `KapakKategori` = 1 ve en az 2 kategori |
| ↳ Rezervasyon | `.m-giris-rez` | `Iletisim.rez` = true ve WhatsApp ya da telefon var. WhatsApp varsa hazır mesaj (misafirin dilinde), yoksa arama |
| ↳ Yuvarlak düğmeler | `.m-giris-baglantilar` | Instagram / WhatsApp / telefon / konum / Wi-Fi'den girilenler |
| Dil seçici | `.m-dil` | İngilizce veya ek dil açıksa |
| Kategori şeridi (alt/üst gezinme) | `.menu-kategoriler` | Kategoriler arası hızlı geçiş |
| Kampanyalar | `.m-kampanya*` | Aktif kampanya varsa (5 sn'de bir kayar) |
| Öne çıkanlar, kategoriler, ürünler | `.urun`, `#k-{id}` | Her zaman |
| Ürün detayı penceresi | `dialog.m-detay` | Ürüne dokununca (alerjen, porsiyonlar) |
| Google yorum | `.m-yorum` | `GoogleYorum` doluysa |
| "Bize ulaşın" kartı | `.m-iletisim` | İletişim bilgisi girildiyse (rezervasyon satırı dahil) |
| Wi-Fi penceresi | `dialog#wifi` | Wi-Fi girildiyse. Açılınca şifre panoya kopyalanır; Wi-Fi QR'ı başka telefonla okutulunca "Ağa katıl" der |
| Çağrı çubuğu | `.cagri-cubugu` | Yalnız masa adresinde ve `CagriAcik` = 1 |

Sabit menü metinleri: Türkçe/İngilizce `Services/MenuEk.cs` (`Ceviri`), ek diller `Services/MenuSozlugu.cs` (`EnEk` + 8 dil). Arapça ve Farsça sağdan sola (`dir="rtl"`) gösterilir.

---

## 10. Garson ekranı ve çağrı kuralları

- **Garson ekranı:** `/garson/{isletme}#{anahtar}` (`Pages/Garson`, `wwwroot/js/garson.js`). Anahtar cihazda saklanır; ekran ana ekrana uygulama olarak eklenebilir.
- **Kurallar** (`Services/CagriServisi.cs`):
  - Bir masada aynı türde tek açık çağrı olur. Tekrar basmak aynı çağrıyı döndürür.
  - Aynı masa aynı türde 60 sn içinde yeniden çağıramaz.
  - 10 dk içinde kapanmayan çağrı `zamanasimi` olur.
  - İşletme kapalıyken (çalışma saati dışında) çağrı alınmaz.
  - Değişiklik anında yansır (`Services/Degisim.cs`): ekran `/bekle` ucunda en çok 20 sn bekler, sipariş ya da çağrı değiştiği an yanıt alıp listeyi okur. Bağlantı koparsa garson ekranı 3 sn'de, misafir 5–8 sn'de bir sorar (WebSocket yok).
- Garson bağlantısı panelden yenilenince (Ayarlar → Garson bağlantısı) eski tabletler çalışmaz, yeni bağlantı açılmalıdır.

### Masadan sipariş (`Services/SiparisServisi.cs`, `Api/SiparisApi.cs`)

- Panel → İşletme bilgileri → **Masadan sipariş** ile açılır (açınca garson çağrısı da açılır). Yalnızca masa QR'ında (`/{slug}/m/{kod}`) çalışır.
- Misafir: ürün detayında porsiyon + adet → **Sepete ekle**; alttaki yeşil çubuk → sepet (adet, not) → **Siparişi gönder**. Sepet ve siparişlerim sekmede saklanır (`sessionStorage`), durum 8 sn'de bir sorulur. Kod: `wwwroot/js/menu.js` "Masadan sipariş: sepet".
- Mutfak/garson: aynı garson ekranında üstte **Siparişler** kartları (yeni = yeşil, hazırlanıyor = mavi, hazır = sarı), yeni siparişte ses. Düğmeler: Hazırlamaya başla → Hazır → Teslim ettim, İptal.
- **Kurallar:** fiyat ve ad her zaman veritabanından; gizli/başka işletmenin ürünü, servis saati dışındaki kategori, geçersiz porsiyon reddedilir; satır başına 1–20 adet, en fazla 30 satır, not 200 karakter; aynı masadan 20 sn'de bir sipariş, masada en fazla 5 açık sipariş; işletme kapalıyken ya da süre dolup menü kapandıysa sipariş alınmaz. Tanıtım masasında (Örnek Kafe Masa 7) bekleme yoktur.

---

## 11. Servisler

| Dosya | Sınıf(lar) | Görevi |
|---|---|---|
| `Veritabani.cs` | `VeriYollari`, `Veritabani` | App_Data yolları, bağlantı, şema göçleri |
| `MenuDeposu.cs` | `Isletme` (kayıt), `MenuDeposu` | Misafir tarafı okumalar: işletme, masa, menü, kampanya, eski kısa ad |
| `PanelDeposu.cs` | `PanelDeposu` | İşletme panelinin bütün yazma işlemleri ve sınırları |
| `HesapDeposu.cs` | `HesapDeposu` | Kayıt, giriş, şifre, yönetici, işletme ekleme/durum/süre, deneme başvurusu |
| `CagriServisi.cs` | `CagriServisi` | Çağrı kuralları |
| `SiparisServisi.cs` | `SiparisServisi`, `SiparisDurumu` | Masadan sipariş kuralları, durum akışı, günlük özet |
| `Odeme.cs` | `OdemeDeposu`, `OdemeBilgisi`, `OdemePaketi`, `OdemeDurumu` | Paket fiyatları, IBAN doğrulama (mod-97), ödeme bildirimi, onay/ret |
| `KategoriSaati.cs` | `KategoriSaati` | Kategori servis saati çözümleme |
| `HazirMenuler.cs` | `HazirMenuler` | 8 hazır sektör menüsü (toplu liste biçiminde) |
| `MenuOkuyucu.cs` | `MenuOkuyucu`, `AktarmaHatasi` | Fotoğraf/PDF → Claude (JSON şeması) → toplu liste metni |
| `Iletisim.cs` | `IletisimBilgisi` | İletişim/sosyal medya JSON'u: doğrulama, adresler, Wi-Fi QR metni |
| `GorselDeposu.cs` | `GorselDeposu` | Foto/video kaydetme, dosya türü denetimi, yetim dosya temizliği |
| `QrKod.cs` | `QrKod` | QR PNG üretimi (QRCoder) |
| `Tema.cs` | `Tema` | Şablon ve renk listesi, kapaklı şablonlar |
| `MenuEk.cs` | `Alerjen`, `Secenekler`, `Ceviri` | Alerjenler, porsiyonlar, TR/EN sabit metinler |
| `MenuDili.cs`, `MenuSozlugu.cs` | `MenuDili`, `MenuSozlugu` | Ek diller ve arayüz sözlükleri |
| `EkCeviriServisi.cs` | `EkCeviriServisi` | Ek dil çevirilerini doldurur/okur |
| `OtomatikCeviri.cs` | `CeviriAyari`, `AzureCevirmen`, `MyMemoryCevirmen`, `CeviriZinciri`, `CeviriKuyrugu`, `CeviriSayaci` | Ücretsiz çeviri servisleri ve arka plan kuyruğu |
| `YapayZeka.cs` | `YapayZekaAyari`, `ClaudeCevirmen`, `CeviriServisi` | Claude ile çeviri, "Hepsini çevir" |
| `Istatistik.cs` | `Istatistik` | Ziyaret/olay sayaçları (dakikada bir toplu yazar) |
| `Oturum.cs` | `Oturum` | Yönetim ve panel çerezleri, politikalar |
| `Sifre.cs` | `Sifre`, `DenemeSiniri`, `GirisSiniri`, `KayitSiniri`, `DenemeKayitSiniri` | PBKDF2 şifre özeti, kaba kuvvet kilidi |
| `SistemAyarlari.cs` | `SistemAyarlari`, `Sure` | Deneme ayarları; süre hesapları (ek süre 3 gün, uyarı 5 gün) |
| `Eposta.cs` | `EpostaAyari`, `SmtpGonderici`, `SistemEpostalari`, `EpostaSablonu` | SMTP ve sistem e-postaları |
| `DemoPanel.cs` | `DemoPanel`, `DemoTemizleyici` | /demo kopyaları ve temizliği |
| `DemoVeri.cs` | `DemoVeri` | Örnek Kafe'yi kurar/günceller |
| `IcerikPaketi.cs` | `IcerikPaketi` | `Assets/paketler` içeriklerini bir kez uygular |
| `TopluMenu.cs` | `TopluMenu` | Toplu ekleme metnini çözümler |
| `AlanAdlari.cs` | `AlanAdlari`, `AlanYonlendirme` | Domain → işletme eşlemesi, adres yeniden yazma |
| `AlanKurulumu.cs` | `AlanKurulumu`, `AlanDenetci` | Plesk → DNS → SSL → yayın otomasyonu |
| `Plesk.cs` | `PleskAyari`, `PleskIstemcisi` | Plesk REST/XML API |
| `Site.cs` | `SiteDeposu`, `SiteIcerigi`… | Tanıtım sitesi içeriği |
| `YasalMetin.cs` | `YasalMetin` | KVKK ve gizlilik metinleri |
| `MarkaAyari.cs` | `MarkaAyari` | Platform logosu, marka adı, bakım sayfası |
| `Uygulama.cs` | `Uygulama` | Ana ekrana eklenen uygulamalar (panel, yönetim, garson) |
| `Gorunum.cs`, `Yardimci.cs` | `Gorunum`, `Anahtar`, `Saat` | Ortak biçimler, rastgele anahtar, Türkiye saati |
| `TurkceDogrulama.cs` | | Form doğrulama mesajlarını Türkçeleştirir |
| `SicakTutma.cs` | `SicakTutma` | Siteleri uyanık tutar |
| `YedekAnligi.cs` | `YedekAnligi` | Saatlik tutarlı veritabanı kopyası |

---

## 12. Arka plan işleri

| İş | Sıklık | Ne yapar | Dosya |
|---|---|---|---|
| Demo temizliği | 10 dk | Süresi dolan demo kopyalarını ve kullanılmayan görselleri siler | `DemoPanel.cs` → `DemoTemizleyici` |
| İstatistik yazma | 1 dk | Bellekteki ziyaret/olay sayaçlarını veritabanına yazar | `Istatistik.cs` |
| Çeviri kuyruğu | Kayıt anında + 15 dk'da bir tarama | Eksik İngilizce ve ek dil çevirilerini doldurur | `OtomatikCeviri.cs` → `CeviriKuyrugu` |
| Alan adı kurulumu | 1 dk | Bekleyen domain adımlarını ilerletir | `AlanKurulumu.cs` |
| Sıcak tutma | 4 dk | ÇevikPos sitelerine hafif istek atar (yalnız yayında) | `SicakTutma.cs` |
| Anlık yedek | 1 saat | `App_Data/yedek-anlik/qrmenu.db` yazar | `YedekAnligi.cs` |
| Gece yedeği | 03:43 (tekrar 05:43, 08:43) | GitHub Actions: App_Data'yı indirir, şifreler, saklar | `.github/workflows/yedek.yml` |

---

## 13. Çeviri sistemi

- **İngilizce:** Panelde boş kalan İngilizce alanlar (ürün, kategori, kampanya, karşılama) otomatik doldurulur. **Elle girilmiş çeviri asla ezilmez.**
- **Ek diller (8 dil):** `EkCeviri` tablosuna yazılır. Türkçe metin değişirse eski çeviri gösterilmez, yeniden çevrilir.
- **Servis zinciri** (`CeviriZinciri`, sırayla denenir):
  1. Azure Translator (ücretsiz katman: ayda 2 milyon karakter)
  2. MyMemory (anahtarsız; günde yaklaşık 5.000, e-postayla 50.000 karakter)
  3. Claude (yönetimde anahtar girildiyse)

  Hata veren servis bir süre atlanır (kota dolduysa saatlerce). Günlük kullanım: `CeviriSayac` tablosu, Yönetim → Otomatik çeviri.
- **Menü arayüzü** (düğmeler, "Rezervasyon", "Şifre" vb.) sabit sözlüktedir: `Services/MenuSozlugu.cs`. **Yeni bir arayüz metni eklerken 9 dilin hepsine eklenmelidir**; test bunu denetler.

---

## 14. Hesaplar, kayıt, deneme, abonelik süresi

**Yöneticinin açtığı işletme:**
1. Yönetim → Yeni işletme ekle. Tek kullanımlık kayıt anahtarı üretilir (`QRM-XXXX-XXXX-XXXX`, 14 gün geçerli, bir kez gösterilir).
2. Müşteri `/kayit` sayfasında anahtar, ad soyad, e-posta ve şifre girer. İşletme `aktif` olur.

**Ücretsiz deneme (açıksa):**
1. `/kayit/deneme`: işletme adı, ad soyad, e-posta, telefon. Onay e-postası gider (24 saat geçerli; aynı e-postaya saatte en çok 3).
2. Onay bağlantısında şifre belirlenir. İşletme `Deneme` = 1 ve `Bitis` = şimdi + deneme günü olarak açılır.

**Süre:**
- `Isletme.Bitis` NULL ise süresizdir.
- Bitişe 5 gün kala panelde uyarı çıkar.
- Süre dolunca 3 gün ek süre verilir, sonra misafir menüsü kapanır. Veri silinmez.
- Yönetim → İşletme → Süre: +30 gün, +1 yıl, süresiz.

**Askıya alma:** Menü, garson ekranı ve panel kapanır; açık oturumlar düşer; veri silinmez.

**Şifre:**
- Kullanıcı `/sifremi-unuttum` ile e-postaya bağlantı ister (1 saat geçerli, tek kullanımlık).
- E-posta ayarlı değilse talep yönetim ana sayfasına düşer. Yönetici 24 saatlik bağlantı üretip müşteriye iletir.
- Şifre değişince "şifreniz değişti" e-postası gider.

---

## 15. Alan adları

- **Bir kez:** Yönetim → Sunucu → Plesk adresi + yönetici bilgileri → Bağlan. Şifre saklanmaz; API anahtarı alınıp `plesk.dat` içinde şifreli tutulur.
- **Her firmada:** İşletme sayfası → alan adı gir. `AlanKurulumu` sırasıyla şunları yapar (her adım `Isletme.OzelAlanDurum` sütununda görünür):
  1. **Plesk:** takma ad (`domalias`) ekler.
  2. **DNS:** yönlenmeyi bekler (5 dk arayla, en çok 72 saat).
  3. **SSL:** Let's Encrypt (bütün adlar tek sertifikada).
  4. **Kontrol:** `https://{alan}/robots.txt` bizden geliyorsa kendiliğinden yayına alır.
- Hata olursa sebep yazılır ve "Tekrar dene" çıkar. `www.` ile gelen istek çıplak alan adına toplanır.
- Firma domain alınca yönlendirme: domainin DNS'inde `A` kaydı `104.247.162.18`'e ya da `CNAME` `qrmenu.cevikpos.com`'a yönlendirilir.
- Basılı QR'lar her zaman ana adresle üretilir; domain değişse bile çalışır.

---

## 16. Görseller ve kapak videosu

- **Fotoğraf:**
  - Tarayıcıda küçültülür (ürün 1200 px, logo 512 px, WebP; EXIF/konum silinir).
  - Sunucu yalnızca gerçek JPG/PNG/WebP kabul eder (dosya başlığından anlaşılır), en fazla 1,5 MB.
  - İşletme başına saatte 60 yükleme.
- **Video** (`panel.js` → `videoKucult`):
  - Tarayıcıda canvas + MediaRecorder ile yeniden kodlanır: en uzun kenar 1280 px, ilk 15 sn, sessiz, yaklaşık 2 Mbps. Tarayıcı destekliyorsa H.264 MP4, değilse WebM.
  - İlk kare JPEG poster olur.
  - Sunucu MP4 (`ftyp`) / WebM (EBML) başlığını denetler, en fazla 12 MB.
  - Genel yükleme sınırı 2 MB'tır (`Program.cs`); yalnız `/panel/kapak-video` sayfası kendi sınırını yükseltir.
- **Saklama ve sunum:**
  - Dosyalar `App_Data/gorseller/` altında rastgele 24 karakterlik adla durur.
  - `/g/{ad}` adresinden süresiz önbellekle ve Range (206) desteğiyle sunulur (Safari için gerekli).
  - Hiçbir kayıtta geçmeyen dosya 1 saat sonra silinir.
- **Demoda** yükleme kapalıdır.

---

## 17. Tanıtım sitesi, SEO, KVKK

- **İçerik:** Yönetim → Site. Bütün site tek JSON olarak `SiteIcerik` tablosundadır (`Services/Site.cs`).
  - Bölüm türleri: karşılama, adımlar, özellik kartları, görsel+metin, SSS, düz metin, çağrı bandı.
  - Görselli bölümler: rakam şeridi, görselli adımlar, sipariş yolculuğu, tasarım vitrini, görselli özellikler. Kartın görseli yönetimden seçilir (`Site.OgeGorselleri`, çizimler `_SiteGorsel.cshtml`, görüntüler `wwwroot/img/ana`).
  - Sınırlar: 20 bölüm, bölüm başına 12 öğe, 12 rehber sayfası.
  - **Sürüm yükseltmeleri** (`Site.Yukselt`, `SayfaSurumu`): yeni hazır içerik eski kayda **bir kez** eklenir; yönetici silerse geri gelmez, yazdığı metne dokunulmaz.
    Sürüm 4: "Rakiplerde olan her şey, fazlasıyla" özellik kartları (`#ozellikler`), fiyat bölümü ₺000 yer tutucusundaysa ₺500/ay – ₺4.990/yıl ile açılır, 4 yeni SSS, üst menüye "Fiyatlar", rehber sayfaları `qr-menu-siparis` ve `bar-meyhane-qr-menu`. Fiyatları değiştirmek için: Yönetim → Site → Fiyat paketleri (Paketim'deki fiyatlar ayrıca Yönetim → Ödemeler'den).
- **SEO:**
  - Her sayfada `canonical`, Open Graph (`/og.png`) ve JSON-LD (Organization, WebSite, SoftwareApplication, FAQPage) etiketleri var (`Pages/SiteSayfaModel.cs`).
  - `/sitemap.xml`: ana sayfa, rehberler, KVKK, gizlilik ve aktif işletme menüleri (demo ve özel alanlılar hariç).
  - Google Search Console doğrulama dosyası: `wwwroot/google4493f2bc0477e172.html`.
- **KVKK:** `/kvkk`, `/gizlilik`. Veri sorumlusu bilgileri Yönetim → Site → Yasal bilgiler bölümünden girilir. Sistem adları (`kvkk`, `gizlilik`, `admin`, `panel`, `api`, `garson`, `demo`, `rehber`…; tam liste `HesapDeposu.AyrilmisAdlar`) ve `demo-` ile başlayanlar işletme kısa adı olarak kullanılamaz.

---

## 18. Güvenlik ve sınırlar

**Güvenlik**
- **Şifreler:** PBKDF2-SHA256, 600.000 yineleme. Kayıt anahtarı, sıfırlama ve onay kodlarının yalnızca SHA-256 özeti saklanır.
- **Kaba kuvvet:** Aynı IP'den 5 hatalı denemede 15 dk kilit (giriş, kurulum, kayıt). Ücretsiz deneme kaydı: IP başına 15 dk'da 5.
- **Başlıklar** (`Program.cs`):
  - CSP: `default-src 'self'; img-src 'self' data: blob:; media-src 'self' blob:`. Satır içi betik/stil yasak; bütün JS ve CSS ayrı dosyadadır.
  - Panel, yönetim ve API: `X-Frame-Options: DENY`, `no-store`, `noindex`.
  - Menü sayfaları yalnızca aynı siteden iframe'e alınabilir (panel önizlemesi için).
- **Oturumlar:** Yönetim ve panel çerezleri ayrıdır. Şifre değişince ya da işletme askıya alınınca açık oturumlar düşer.
- **Gizli bilgiler:** FTP şifresi yalnızca GitHub secret'ındadır. SMTP, Plesk ve API anahtarları yalnız yönetim formlarından girilir ve `App_Data/*.dat` içinde şifreli durur. Hiçbiri git'e girmez.

**Sayısal sınırlar**

| Sınır | Değer | Yer |
|---|---|---|
| Kategori / ürün / masa / kampanya (işletme başına) | 50 / 500 / 200 / 10 | `PanelDeposu.cs` |
| En yüksek fiyat | 1.000.000 TL | `PanelDeposu.AzamiFiyat` |
| Karşılama yazısı | 120 karakter | `PanelDeposu.KarsilamaSiniri` |
| Porsiyon seçeneği | 6 | `Secenekler.Azami` |
| Toplu ekleme | 600 satır | `TopluMenu.AzamiSatir` |
| Fotoğraf / video / logo | 1,5 MB / 12 MB / 1 MB | `GorselDeposu`, `MarkaAyari` |
| Wi-Fi adı / şifresi | 32 / 63 karakter | `IletisimBilgisi` |
| Demo | 2 saat ömür, IP başına saatte 5, aynı anda 300 | `DemoPanel.cs` |
| API hız sınırı (IP başına, dakikada) | Misafir çağrısı 30, olay 240, garson ekranı 300 | `Program.cs` |
| Kayıt anahtarı | 14 gün | `HesapDeposu.AnahtarSuresi` |
| Şifre bağlantıları | E-posta 1 saat, yönetici üretimi 24 saat, yönetici kodu 30 dk | `HesapDeposu.cs` |

---

## 19. Ön yüz: JavaScript ve CSS

- **`wwwroot/css/site.css`:** Tek dosya. Bölümleri sırayla: genel ve tanıtım sitesi → misafir menüsü temeli (`.m-*`) → şablonlar (`.sablon-{kod}`) → renkler (`.renk-{kod}`) → panel ve yönetim → garson ekranı → yazdırma (`.qr-kart`) → en sonda karşılama ekranı eklemeleri (video, iletişim, Wi-Fi). Bir şablona ait kuralı bulmak için `.sablon-gazete` gibi arayın.
- **`menu.js`:** Ürün detayı penceresi, kampanya kaydırma, dil menüsü, kaydırınca beliren kartlar, alt menü, çağrı düğmeleri ve durum sorgusu, olay sayacı (`/api/olay`), Wi-Fi penceresi + kopyalama, kapak videosu oynat/durdur.
- **`panel.js`:** Görsel küçültme ve yükleme, video sıkıştırma (`videoKucult`), sürükle-bırak sıralama, görünüm önizlemesi, kaydedilmemiş değişiklik uyarısı, yazdır düğmesi.
- **`garson.js`:** Garson ekranı: anlık haber (`dinle`), yeni çağrıda ses/uyarı, çağrıyı ilerletme düğmeleri.
- **`yonetim.js`:** Yönetim paneli yardımcıları.
- **Sürümleme:** CSS/JS bağlantıları `asp-append-version` ile `?v=` alır. Tarayıcı önbelleği yayından sonra kendiliğinden yenilenir.

---

## 20. Yayın, yedek, geri yükleme

### Yayın (`.github/workflows/yayin.yml`)

`main` dalına her push'ta çalışır (Actions → "qrmenu.cevikpos.com yayını" → Run workflow ile elle de başlatılabilir):
1. Testleri çalıştırır; biri bile düşerse yayın yapılmaz.
2. Yayın paketini oluşturur (`dotnet publish`).
3. FTP ile tek bağlantıda yükler. Yalnız değişen dosyaları gönderir (sunucudaki `yayin-ozet.txt`).
   - Önce statik dosyaları yükler.
   - Sonra `app_offline.htm` (bakım sayfası) koyar, DLL'leri yükler.
   - Boyutları doğrular, eksik kalanları yeniden gönderir.
   - Bakım sayfasını kaldırır.
4. Siteyi kontrol eder (HTTP 200).

Önemli notlar:
- **Depo gizliyken GitHub faturalandırma nedeniyle Actions çalışmıyor.** Yayın için depo kısa süre herkese açık yapılır, iş bitince yeniden gizlenir.
- Art arda yayınlarda sunucunun FTP güvenlik duvarı bağlantıyı tutabilir. Yayın 30 dk'da iptal olursa biraz bekleyip yeniden çalıştırın.
- Secret / değişkenler: `FTP_PASSWORD` (zorunlu), `FTP_USERNAME` (varsayılan `cevikpos`), `FTP_KLASORU` (varsayılan `qrmenu.cevikpos.com`).

### Gece yedeği (`yedek.yml`)

Her gece 03:43'te (başarısızsa 05:43 ve 08:43'te yeniden) çalışır:
1. App_Data'yı FTP ile indirir.
2. Veritabanını `db-kontrol.py` ile denetler. Asıl kopya bozuksa `yedek-anlik` kopyasını kullanır.
3. `YEDEK_ANAHTARI` secret'ıyla AES-256 şifreler.
4. GitHub'da 30 gün saklar. `GDRIVE_*` secret'ları varsa Google Drive'a da kopyalar.

Yedeği açmak:

```bash
openssl enc -d -aes-256-cbc -pbkdf2 -iter 200000 -pass env:YEDEK_ANAHTARI -in qrmenu-<zaman>.tar.gz.enc | tar -xzf -
```

### Geri yükleme (`geri-yukle.yml`)

Actions → "Geri yükle" → tarih (boşsa en son yedek) + "Eminim" → Run.
1. Önce sitenin o anki hali ayrıca yedeklenir.
2. Site kısa süre bakımda kalır, seçilen yedek yüklenir.
3. Açılış kontrol edilir.

---

## 21. Testler

`tests/QrMenu.Testler` (xUnit, 387 test). Çalıştırmak için: `dotnet test`. Her test kendi geçici veritabanında çalışır.

| Dosya | Kapsam |
|---|---|
| `CagriTestleri` | Çağrı kuralları, bekleme, zaman aşımı, kapalı saat |
| `HesapTestleri` | Kayıt anahtarı, giriş, şifre, kilit, askıya alma |
| `PanelTestleri` | Panel işlemleri, sınırlar, başka işletmenin verisine erişilememesi |
| `DemoTestleri` | Demo kopyası, sınırlar, temizlik |
| `DenemeTestleri` | Ücretsiz deneme başvurusu ve onayı |
| `GorselTestleri` | Görsel türü denetimi, yetim temizliği |
| `AlanTestleri`, `AlanKurulumTestleri` | Domain eşleme ve kurulum adımları |
| `CeviriTestleri`, `EkCeviriTestleri`, `OtomatikCeviriTestleri`, `ClaudeCevirmenTestleri` | Çeviri zinciri, ek diller |
| `SiteTestleri`, `MarkaTestleri` | Tanıtım sitesi, marka |
| `UygulamaTestleri` | Manifest, uygulama sayfaları |
| `YeniOzellikTestleri` | İstatistik, Google yorum, ek diller |
| `KarsilamaTestleri` | İletişim doğrulama, Wi-Fi QR, video türü, V20 alanları, 9 dilde metinler |
| `YedekAnligiTestleri` | Tutarlı veritabanı kopyası |
| `MenuGelistirmeTestleri` | Kalori, öneriler, kategori saati, hazır menüler, fotoğraftan aktarma (sahte Claude sunucusu) |
| `OdemeTestleri` | IBAN, bildirim kuralları, onayda süre uzaması, çift onay, ret, demo |
| `SiparisTestleri` | Fiyat sunucudan, porsiyon, sınırlar, bekleme, durum akışı, servis saati, özet, 9 dil |

---

## 22. Yerelde çalıştırma

```bash
dotnet run --urls http://localhost:5400
```

```bash
dotnet test
```

- İlk açılışta `App_Data` oluşur ve Örnek Kafe kurulur.
- Yönetici kurulumu: `/yonetim` → kod `App_Data/kurulum-kodu.txt`.
- Örnek Kafe bağlantıları: `App_Data/demo-baglantilar.txt`.

---

## 23. Sık yapılan geliştirmeler

| Ne | Adımlar |
|---|---|
| **Yeni veritabanı sütunu** | 1) `Veritabani.cs`: yeni `V21` sabiti (`ALTER TABLE ... ADD COLUMN ... DEFAULT ...`) ve `if (surum < 21) Adim(b, 21, V21);`. 2) `Isletme` kaydına alan ekleyin; `MenuDeposu.IsletmeOku` sütun sırasına ve 3 SELECT'e ekleyin. 3) Demo kopyası için `DemoPanel.cs` INSERT/SELECT. 4) Test yazın. |
| **Yeni şablon** | `Tema.cs` listesine kod/ad ekleyin → `site.css`'e `.sablon-{kod}` kuralları → `wwwroot/img/sablon/{kod}.webp` önizleme. Kapaklıysa `Tema.KapakVar`'a bakın. |
| **Yeni renk** | `Tema.cs` renk listesi + `site.css` `.renk-{kod}` değişkenleri |
| **Yeni menü dili** | `MenuDili.cs` listesine ekleyin + `MenuSozlugu.Diller` altında tam sözlük |
| **Yeni arayüz metni (menüde)** | `Model.T("Türkçe")` kullanın → `MenuSozlugu.EnEk` + 8 dilin hepsine çeviri (test denetler) |
| **Yeni panel sayfası** | `Pages/Panel/X.cshtml` + `X.cshtml.cs` (`PanelSayfasi`'ndan türetin); menüye eklemek için `_Panel.cshtml`. Formlarda `action=` yerine `asp-page` / `asp-page-handler` kullanın (antiforgery anahtarı ancak böyle eklenir). |
| **Yeni sistem ayarı** | `SistemAyarlari.cs` (`SistemAyari` tablosu, anahtar-değer) |
| **Yayına alma** | `main`'e push → depo herkese açık değilse açın → Actions'ı izleyin → canlıyı kontrol edin → depoyu gizleyin |

## Satır satır harita

Bu bölümü `python3 araclar/rehber.py` koddan yazar; elle düzenlenmez. Başlığa basınca açılır.

<details>
<summary><b>Sayfalar: ekranda ne yazıyor, hangi satırda</b></summary>

<!-- otomatik:sayfalar Pages -->

| Adres | Sayfa adı | Görünüm | İşlemler | Ekrandaki başlıklar | Alanlar, düğmeler, sütunlar |
|---|---|---|---|---|---|
| `/davet` | Ekip daveti | [Davet.cshtml](Pages/Davet.cshtml#L1) · [kod](Pages/Davet.cshtml.cs#L1) | [OnGet](Pages/Davet.cshtml.cs#L18), [OnPost](Pages/Davet.cshtml.cs#L24) | [Ekip daveti](Pages/Davet.cshtml#L11) · [ekibine katılın](Pages/Davet.cshtml#L17) | [Şifre](Pages/Davet.cshtml#L33) · [Daveti kabul et](Pages/Davet.cshtml#L34) · [Ad soyad](Pages/Davet.cshtml#L39) · [Şifre (tekrar)](Pages/Davet.cshtml#L41) · [Hesabımı aç ve katıl](Pages/Davet.cshtml#L42) |
| `/demo` | Demo panel · QR Menü | [Demo.cshtml](Pages/Demo.cshtml#L1) · [kod](Pages/Demo.cshtml.cs#L1) | [OnGet](Pages/Demo.cshtml.cs#L17), [OnPost](Pages/Demo.cshtml.cs#L19) | [Demo sıfırlandı](Pages/Demo.cshtml#L13) · [Demo açılamadı](Pages/Demo.cshtml#L18) · [Demo panel hazırlanıyor](Pages/Demo.cshtml#L23) |  |
| `/kayit/deneme` | gün ücretsiz deneyin | [Deneme.cshtml](Pages/Deneme.cshtml#L1) · [kod](Pages/Deneme.cshtml.cs#L1) | [OnGet](Pages/Deneme.cshtml.cs#L30), [OnPost](Pages/Deneme.cshtml.cs#L32) | [E-postanızı kontrol edin](Pages/Deneme.cshtml#L10) · [gün ücretsiz deneyin](Pages/Deneme.cshtml#L17) | [İşletmenizin adı](Pages/Deneme.cshtml#L31) · [Ad soyad](Pages/Deneme.cshtml#L32) · [E-posta](Pages/Deneme.cshtml#L33) · [Telefon](Pages/Deneme.cshtml#L34) · [Web sitesi](Pages/Deneme.cshtml#L35) · [KVKK Aydınlatma Metni 'ni okudum; bilgilerimin hizmeti…](Pages/Deneme.cshtml#L36) · [Kampanya, indirim ve yeniliklerden e-posta ile haberdar…](Pages/Deneme.cshtml#L37) · [Onay bağlantısı gönder](Pages/Deneme.cshtml#L38) |
| `/kayit/deneme/onay` | Hesabınızı açın | [DenemeOnay.cshtml](Pages/DenemeOnay.cshtml#L1) · [kod](Pages/DenemeOnay.cshtml.cs#L1) | [OnGet](Pages/DenemeOnay.cshtml.cs#L19), [OnPost](Pages/DenemeOnay.cshtml.cs#L26) | [Bağlantı geçersiz](Pages/DenemeOnay.cshtml#L10) · [Şifrenizi belirleyin](Pages/DenemeOnay.cshtml#L16) | [E-posta](Pages/DenemeOnay.cshtml#L21) · [Şifre](Pages/DenemeOnay.cshtml#L22) · [Şifre (tekrar)](Pages/DenemeOnay.cshtml#L23) · [Hesabımı aç](Pages/DenemeOnay.cshtml#L24) |
| `/garson/{isletme}` |  | [Garson.cshtml](Pages/Garson.cshtml#L1) · [kod](Pages/Garson.cshtml.cs#L1) | [OnGet](Pages/Garson.cshtml.cs#L19) | [Bekleyen çağrılar · 0](Pages/Garson.cshtml#L33) · [Son 30 dakika](Pages/Garson.cshtml#L38) · [Vardiyaya başla](Pages/Garson.cshtml#L45) | [Ses kapalı](Pages/Garson.cshtml#L18) · [Bildirimleri başlat](Pages/Garson.cshtml#L47) · [Bu cihaza uygulama olarak ekle](Pages/Garson.cshtml#L48) |
| `/giris` | Giriş | [Giris.cshtml](Pages/Giris.cshtml#L1) · [kod](Pages/Giris.cshtml.cs#L1) | [OnGet](Pages/Giris.cshtml.cs#L14), [OnPost](Pages/Giris.cshtml.cs#L17) | [İşletme girişi](Pages/Giris.cshtml#L13) | [E-posta](Pages/Giris.cshtml#L31) · [Şifre](Pages/Giris.cshtml#L32) · [&lt;input type="checkbox" Bu cihazda oturumum açık kalsın](Pages/Giris.cshtml#L33) · [Giriş yap](Pages/Giris.cshtml#L34) |
| `/giris/telefon` | Telefonla giriş | [GirisTelefon.cshtml](Pages/GirisTelefon.cshtml#L1) · [kod](Pages/GirisTelefon.cshtml.cs#L1) | [OnGet](Pages/GirisTelefon.cshtml.cs#L17), [OnPostKod](Pages/GirisTelefon.cshtml.cs#L19), [OnPostGiris](Pages/GirisTelefon.cshtml.cs#L31) | [Telefonla giriş](Pages/GirisTelefon.cshtml#L8) | [Cep telefonu](Pages/GirisTelefon.cshtml#L15) · [Kod gönder](Pages/GirisTelefon.cshtml#L16) · [SMS kodu](Pages/GirisTelefon.cshtml#L23) · [Giriş yap](Pages/GirisTelefon.cshtml#L24) · [Kod gelmedi, yeniden gönder](Pages/GirisTelefon.cshtml#L28) |
| `/gizlilik` |  | [Gizlilik.cshtml](Pages/Gizlilik.cshtml#L1) · [kod](Pages/Gizlilik.cshtml.cs#L1) | [OnGet](Pages/Gizlilik.cshtml.cs#L7) |  |  |
| `/hata` |  | [Hata.cshtml](Pages/Hata.cshtml#L1) · [kod](Pages/Hata.cshtml.cs#L1) | [OnGet](Pages/Hata.cshtml.cs#L11), [OnPost](Pages/Hata.cshtml.cs#L12) | [Menü bulunamadı](Pages/Hata.cshtml#L11) · [Bir sorun oluştu](Pages/Hata.cshtml#L16) |  |
| `/hesapla` |  | [Hesapla.cshtml](Pages/Hesapla.cshtml#L1) · [kod](Pages/Hesapla.cshtml.cs#L1) | [OnGet](Pages/Hesapla.cshtml.cs#L9) |  |  |
| `/ileti/ret` | E-posta aboneliği | [IletiRet.cshtml](Pages/IletiRet.cshtml#L1) · [kod](Pages/IletiRet.cshtml.cs#L1) | [OnGet](Pages/IletiRet.cshtml.cs#L15), [OnPost](Pages/IletiRet.cshtml.cs#L17) | [Kampanya e-postaları](Pages/IletiRet.cshtml#L9) | [Evet, e-posta listesinden çık](Pages/IletiRet.cshtml#L24) |
| `/` |  | [Index.cshtml](Pages/Index.cshtml#L1) · [kod](Pages/Index.cshtml.cs#L1) | [OnGet](Pages/Index.cshtml.cs#L8) |  |  |
| `/kayit` | Hesap aç | [Kayit.cshtml](Pages/Kayit.cshtml#L1) · [kod](Pages/Kayit.cshtml.cs#L1) | [OnGet](Pages/Kayit.cshtml.cs#L19), [OnPost](Pages/Kayit.cshtml.cs#L28) | [Hesabınızı açın](Pages/Kayit.cshtml#L11) | [Kayıt anahtarı](Pages/Kayit.cshtml#L22) · [Ad soyad](Pages/Kayit.cshtml#L23) · [E-posta](Pages/Kayit.cshtml#L24) · [Şifre](Pages/Kayit.cshtml#L25) · [Şifre (tekrar)](Pages/Kayit.cshtml#L26) · [Kampanya, indirim ve yeniliklerden e-posta ile haberdar…](Pages/Kayit.cshtml#L27) · [Hesabı aç](Pages/Kayit.cshtml#L28) |
| `/kayit/google` | Google ile hesap aç | [KayitGoogle.cshtml](Pages/KayitGoogle.cshtml#L1) · [kod](Pages/KayitGoogle.cshtml.cs#L1) | [OnGet](Pages/KayitGoogle.cshtml.cs#L38), [OnPost](Pages/KayitGoogle.cshtml.cs#L40) | [gün ücretsiz deneyin](Pages/KayitGoogle.cshtml#L8) | [İşletmenizin adı](Pages/KayitGoogle.cshtml#L12) · [Ad soyad](Pages/KayitGoogle.cshtml#L13) · [Telefon](Pages/KayitGoogle.cshtml#L14) · [KVKK Aydınlatma Metni 'ni okudum; bilgilerimin hizmeti…](Pages/KayitGoogle.cshtml#L15) · [Kampanya, indirim ve yeniliklerden e-posta ile haberdar…](Pages/KayitGoogle.cshtml#L16) · [Hesabımı aç](Pages/KayitGoogle.cshtml#L17) |
| `/kvkk` |  | [Kvkk.cshtml](Pages/Kvkk.cshtml#L1) · [kod](Pages/Kvkk.cshtml.cs#L1) | [OnGet](Pages/Kvkk.cshtml.cs#L7) |  |  |
| `/{isletme}` `/{isletme}/m/{anahtar}` `/{isletme}/menu/{altmenu}` |  | [Menu.cshtml](Pages/Menu.cshtml#L1) · [kod](Pages/Menu.cshtml.cs#L1) | [OnGet](Pages/Menu.cshtml.cs#L59) | [🎨 Tasarımı değiştir ✕ Kapat](Pages/Menu.cshtml#L408) · [Menünüz nasıl görünsün?](Pages/Menu.cshtml#L412) · [Wi-Fi](Pages/Menu.cshtml#L500) | [@… … (etiketli)](Pages/Menu.cshtml#L83) · [🛒 0 … ₺0](Pages/Menu.cshtml#L559) |
| `/panel/ayarlar` | İşletme bilgileri | [Ayarlar.cshtml](Pages/Panel/Ayarlar.cshtml#L1) · [kod](Pages/Panel/Ayarlar.cshtml.cs#L1) | [OnGet](Pages/Panel/Ayarlar.cshtml.cs#L25), [OnPostIletisim](Pages/Panel/Ayarlar.cshtml.cs#L39), [OnPostBilgiler](Pages/Panel/Ayarlar.cshtml.cs#L56), [OnPostLogo](Pages/Panel/Ayarlar.cshtml.cs#L66), [OnPostGarsonYenile](Pages/Panel/Ayarlar.cshtml.cs#L83), [OnPostTelKod](Pages/Panel/Ayarlar.cshtml.cs#L90), [OnPostTelOnay](Pages/Panel/Ayarlar.cshtml.cs#L100), [OnPostTelKaldir](Pages/Panel/Ayarlar.cshtml.cs#L111), [OnPostIleti](Pages/Panel/Ayarlar.cshtml.cs#L126), [OnPostCagri](Pages/Panel/Ayarlar.cshtml.cs#L134), [OnPostSiparis](Pages/Panel/Ayarlar.cshtml.cs#L142), [OnPostYorum](Pages/Panel/Ayarlar.cshtml.cs#L151), [OnPostSifre](Pages/Panel/Ayarlar.cshtml.cs#L160) | [İşletme bilgileri](Pages/Panel/Ayarlar.cshtml#L4) · [Menüde görünen bilgiler](Pages/Panel/Ayarlar.cshtml#L10) · [İletişim ve sosyal medya](Pages/Panel/Ayarlar.cshtml#L40) · [Logo](Pages/Panel/Ayarlar.cshtml#L83) · [Garson çağrısı](Pages/Panel/Ayarlar.cshtml#L113) · [Masadan sipariş Yeni](Pages/Panel/Ayarlar.cshtml#L123) · [Google yorumları](Pages/Panel/Ayarlar.cshtml#L133) · [Garson bağlantısı](Pages/Panel/Ayarlar.cshtml#L146) · [Telefonla giriş](Pages/Panel/Ayarlar.cshtml#L158) · [E-posta tercihi](Pages/Panel/Ayarlar.cshtml#L191) · [Şifre değiştir](Pages/Panel/Ayarlar.cshtml#L201) | [İşletme adı](Pages/Panel/Ayarlar.cshtml#L13) · [Açılış](Pages/Panel/Ayarlar.cshtml#L18) · [Kapanış](Pages/Panel/Ayarlar.cshtml#L22) · [Kaydet](Pages/Panel/Ayarlar.cshtml#L35) · [Instagram](Pages/Panel/Ayarlar.cshtml#L45) · [WhatsApp](Pages/Panel/Ayarlar.cshtml#L51) · [Telefon](Pages/Panel/Ayarlar.cshtml#L55) · [Kapakta Rezervasyon düğmesi göster (WhatsApp varsa hazır…](Pages/Panel/Ayarlar.cshtml#L59) · [Konum (Google Haritalar bağlantısı)](Pages/Panel/Ayarlar.cshtml#L61) · [Wi-Fi ağ adı](Pages/Panel/Ayarlar.cshtml#L67) · [Wi-Fi şifresi](Pages/Panel/Ayarlar.cshtml#L71) · [Logoyu kaldır](Pages/Panel/Ayarlar.cshtml#L105) · [Google yorum bağlantısı](Pages/Panel/Ayarlar.cshtml#L137) · [0 ? "dugme-cizgi" : "dugme-ana")">Kaydet](Pages/Panel/Ayarlar.cshtml#L141) · [Bağlantıyı yenile](Pages/Panel/Ayarlar.cshtml#L149) · [Telefonla girişi kapat](Pages/Panel/Ayarlar.cshtml#L164) · [SMS kodu](Pages/Panel/Ayarlar.cshtml#L171) · [Doğrula](Pages/Panel/Ayarlar.cshtml#L172) · [Kod gelmedi, yeniden gönder](Pages/Panel/Ayarlar.cshtml#L176) · [Cep telefonu](Pages/Panel/Ayarlar.cshtml#L183) · [Doğrulama kodu gönder](Pages/Panel/Ayarlar.cshtml#L184) · [Mevcut şifre](Pages/Panel/Ayarlar.cshtml#L204) · [Yeni şifre](Pages/Panel/Ayarlar.cshtml#L205) · [Yeni şifre (tekrar)](Pages/Panel/Ayarlar.cshtml#L206) · [Şifreyi değiştir](Pages/Panel/Ayarlar.cshtml#L207) |
| `/panel/cikis` |  | [Cikis.cshtml](Pages/Panel/Cikis.cshtml#L1) · [kod](Pages/Panel/Cikis.cshtml.cs#L1) | [OnGet](Pages/Panel/Cikis.cshtml.cs#L10), [OnPost](Pages/Panel/Cikis.cshtml.cs#L12) |  |  |
| `/panel/ekip` | Ekip | [Ekip.cshtml](Pages/Panel/Ekip.cshtml#L1) · [kod](Pages/Panel/Ekip.cshtml.cs#L1) | [OnGet](Pages/Panel/Ekip.cshtml.cs#L17), [OnPostDavet](Pages/Panel/Ekip.cshtml.cs#L25), [OnPostDavetSil](Pages/Panel/Ekip.cshtml.cs#L38), [OnPostRol](Pages/Panel/Ekip.cshtml.cs#L45), [OnPostCikar](Pages/Panel/Ekip.cshtml.cs#L51) | [Ekip](Pages/Panel/Ekip.cshtml#L5) · [Panele girebilenler](Pages/Panel/Ekip.cshtml#L10) · [Ekibe kişi ekle](Pages/Panel/Ekip.cshtml#L49) · [Bekleyen davetler](Pages/Panel/Ekip.cshtml#L72) · [Birden çok işletmeniz mi var?](Pages/Panel/Ekip.cshtml#L84) | [Kişi](Pages/Panel/Ekip.cshtml#L14) · [Rol](Pages/Panel/Ekip.cshtml#L14) · [Son giriş](Pages/Panel/Ekip.cshtml#L14) · [Kaydet](Pages/Panel/Ekip.cshtml#L27) · [Çıkar](Pages/Panel/Ekip.cshtml#L36) · [Kopyala](Pages/Panel/Ekip.cshtml#L56) · [E-posta](Pages/Panel/Ekip.cshtml#L62) · [Davet et](Pages/Panel/Ekip.cshtml#L67) · [İptal](Pages/Panel/Ekip.cshtml#L78) |
| `/panel/entegrasyon` | Entegrasyon | [Entegrasyon.cshtml](Pages/Panel/Entegrasyon.cshtml#L1) · [kod](Pages/Panel/Entegrasyon.cshtml.cs#L1) | [OnGet](Pages/Panel/Entegrasyon.cshtml.cs#L20), [OnPostAnahtar](Pages/Panel/Entegrasyon.cshtml.cs#L27), [OnPostAnahtarSil](Pages/Panel/Entegrasyon.cshtml.cs#L36), [OnPostWebhook](Pages/Panel/Entegrasyon.cshtml.cs#L42), [OnPostGizliYenile](Pages/Panel/Entegrasyon.cshtml.cs#L49), [OnPostDeneme](Pages/Panel/Entegrasyon.cshtml.cs#L57) | [Kasa entegrasyonu](Pages/Panel/Entegrasyon.cshtml#L4) · [1. API anahtarı](Pages/Panel/Entegrasyon.cshtml#L14) · [Neler aktarılır?](Pages/Panel/Entegrasyon.cshtml#L64) · [2. Anlık bildirim (isteğe bağlı)](Pages/Panel/Entegrasyon.cshtml#L76) | [API adresi](Pages/Panel/Entegrasyon.cshtml#L17) · [Kopyala](Pages/Panel/Entegrasyon.cshtml#L19) · [Ad](Pages/Panel/Entegrasyon.cshtml#L33) · [Anahtar](Pages/Panel/Entegrasyon.cshtml#L33) · [Son kullanım](Pages/Panel/Entegrasyon.cshtml#L33) · [Sil](Pages/Panel/Entegrasyon.cshtml#L44) · [Anahtar adı](Pages/Panel/Entegrasyon.cshtml#L55) · [Anahtar oluştur](Pages/Panel/Entegrasyon.cshtml#L59) · [Webhook adresi](Pages/Panel/Entegrasyon.cshtml#L80) · [Kaydet](Pages/Panel/Entegrasyon.cshtml#L84) · [İmza anahtarı](Pages/Panel/Entegrasyon.cshtml#L89) · [Deneme gönder](Pages/Panel/Entegrasyon.cshtml#L95) · [Anahtarı yenile](Pages/Panel/Entegrasyon.cshtml#L96) |
| `/panel/gorunum` | Görünüm | [Gorunum.cshtml](Pages/Panel/Gorunum.cshtml#L1) · [kod](Pages/Panel/Gorunum.cshtml.cs#L1) | [OnGet](Pages/Panel/Gorunum.cshtml.cs#L26), [OnPost](Pages/Panel/Gorunum.cshtml.cs#L37), [OnPostKapak](Pages/Panel/Gorunum.cshtml.cs#L53), [OnPostCevir](Pages/Panel/Gorunum.cshtml.cs#L71) | [Menü görünümü](Pages/Panel/Gorunum.cshtml#L4) · [Şablon](Pages/Panel/Gorunum.cshtml#L10) · [Renk](Pages/Panel/Gorunum.cshtml#L27) · [Başlık yazı tipi](Pages/Panel/Gorunum.cshtml#L50) · [Açılış kapağı](Pages/Panel/Gorunum.cshtml#L67) · [Dil](Pages/Panel/Gorunum.cshtml#L77) · [Diğer diller (isteğe bağlı)](Pages/Panel/Gorunum.cshtml#L85) · [Kapak fotoğrafı](Pages/Panel/Gorunum.cshtml#L121) · [Kapak videosu Yeni](Pages/Panel/Gorunum.cshtml#L151) | [Daha fazla şablon göster](Pages/Panel/Gorunum.cshtml#L23) · [Özel](Pages/Panel/Gorunum.cshtml#L37) · [Markanızın rengini seçin (“Özel” işaretliyken…](Pages/Panel/Gorunum.cshtml#L45) · [Aa Şablonun kendi yazısı](Pages/Panel/Gorunum.cshtml#L52) · [Lezzet](Pages/Panel/Gorunum.cshtml#L58) · [Karşılama yazısı (isteğe bağlı)](Pages/Panel/Gorunum.cshtml#L69) · [Kapakta kategori düğmeleri göster (misafir “İçecekler”e…](Pages/Panel/Gorunum.cshtml#L72) · [İngilizce menüyü aç (menüde TR / EN düğmesi çıkar)](Pages/Panel/Gorunum.cshtml#L78) · [İngilizce karşılama yazısı (isteğe bağlı)](Pages/Panel/Gorunum.cshtml#L80) · [Bu görünümü kullan](Pages/Panel/Gorunum.cshtml#L105) · [Kapağı kaldır](Pages/Panel/Gorunum.cshtml#L143) · [Yükle](Pages/Panel/Gorunum.cshtml#L169) · [Videoyu kaldır](Pages/Panel/Gorunum.cshtml#L172) |
| `/panel` | görüntülenme | [Index.cshtml](Pages/Panel/Index.cshtml#L1) · [kod](Pages/Panel/Index.cshtml.cs#L1) | [OnGet](Pages/Panel/Index.cshtml.cs#L32) | [Menünüzü tamamlayın](Pages/Panel/Index.cshtml#L61) · [Menü adresiniz](Pages/Panel/Index.cshtml#L91) · [Garson ekranı](Pages/Panel/Index.cshtml#L101) · [Menü istatistikleri](Pages/Panel/Index.cshtml#L120) · [Son 14 gün · günlük görüntülenme](Pages/Panel/Index.cshtml#L139) · [En çok bakılan ürünler (30 gün)](Pages/Panel/Index.cshtml#L161) | [Kopyala](Pages/Panel/Index.cshtml#L96) · [Menü adresini kopyala](Pages/Panel/Index.cshtml#L127) |
| `/panel/isletmeler` | İşletmelerim | [Isletmeler.cshtml](Pages/Panel/Isletmeler.cshtml#L1) · [kod](Pages/Panel/Isletmeler.cshtml.cs#L1) | [OnGet](Pages/Panel/Isletmeler.cshtml.cs#L12), [OnPost](Pages/Panel/Isletmeler.cshtml.cs#L14) | [İşletmelerim](Pages/Panel/Isletmeler.cshtml#L6) |  |
| `/panel/kampanya/{id:long?}` |  | [Kampanya.cshtml](Pages/Panel/Kampanya.cshtml#L1) · [kod](Pages/Panel/Kampanya.cshtml.cs#L1) | [OnGet](Pages/Panel/Kampanya.cshtml.cs#L17), [OnPost](Pages/Panel/Kampanya.cshtml.cs#L28), [OnPostSil](Pages/Panel/Kampanya.cshtml.cs#L50) | [İngilizce (isteğe bağlı)](Pages/Panel/Kampanya.cshtml#L40) | [Başlık](Pages/Panel/Kampanya.cshtml#L10) · [Kısa açıklama (isteğe bağlı)](Pages/Panel/Kampanya.cshtml#L14) · [Fotoğrafı kaldır](Pages/Panel/Kampanya.cshtml#L33) · [İngilizce başlık](Pages/Panel/Kampanya.cshtml#L42) · [İngilizce açıklama](Pages/Panel/Kampanya.cshtml#L46) · [&lt;input type="checkbox" Menüde göster](Pages/Panel/Kampanya.cshtml#L50) · [Kaydet](Pages/Panel/Kampanya.cshtml#L52) · [Kampanyayı sil](Pages/Panel/Kampanya.cshtml#L55) |
| `/panel/kampanyalar` | Kampanyalar | [Kampanyalar.cshtml](Pages/Panel/Kampanyalar.cshtml#L1) · [kod](Pages/Panel/Kampanyalar.cshtml.cs#L1) | [OnGet](Pages/Panel/Kampanyalar.cshtml.cs#L10), [OnPostTasi](Pages/Panel/Kampanyalar.cshtml.cs#L12) | [Kampanyalar](Pages/Panel/Kampanyalar.cshtml#L6) |  |
| `/panel/kapak-video` |  | [KapakVideo.cshtml](Pages/Panel/KapakVideo.cshtml#L1) · [kod](Pages/Panel/KapakVideo.cshtml.cs#L1) | [OnGet](Pages/Panel/KapakVideo.cshtml.cs#L14), [OnPost](Pages/Panel/KapakVideo.cshtml.cs#L16) |  |  |
| `/panel/kategori/{id:long}` |  | [Kategori.cshtml](Pages/Panel/Kategori.cshtml#L1) · [kod](Pages/Panel/Kategori.cshtml.cs#L1) | [OnGet](Pages/Panel/Kategori.cshtml.cs#L14), [OnPost](Pages/Panel/Kategori.cshtml.cs#L23), [OnPostSil](Pages/Panel/Kategori.cshtml.cs#L35) | [Kategoriyi düzenle](Pages/Panel/Kategori.cshtml#L9) · [Servis saati (isteğe bağlı)](Pages/Panel/Kategori.cshtml#L21) | [Kategori adı](Pages/Panel/Kategori.cshtml#L13) · [İngilizce adı (isteğe bağlı)](Pages/Panel/Kategori.cshtml#L17) · [Başlangıç &lt;input type="time"](Pages/Panel/Kategori.cshtml#L24) · [Bitiş &lt;input type="time"](Pages/Panel/Kategori.cshtml#L25) · [Kaydet](Pages/Panel/Kategori.cshtml#L29) · [0 ? $"“…” ve içindeki … ürün silinsin mi? Bu işlem geri…](Pages/Panel/Kategori.cshtml#L30) |
| `/panel/masalar` | Masalar ve QR | [Masalar.cshtml](Pages/Panel/Masalar.cshtml#L1) · [kod](Pages/Panel/Masalar.cshtml.cs#L1) | [OnGet](Pages/Panel/Masalar.cshtml.cs#L11), [OnPostEkle](Pages/Panel/Masalar.cshtml.cs#L15), [OnPostAd](Pages/Panel/Masalar.cshtml.cs#L21), [OnPostQrYenile](Pages/Panel/Masalar.cshtml.cs#L27), [OnPostSil](Pages/Panel/Masalar.cshtml.cs#L34), [OnGetQr](Pages/Panel/Masalar.cshtml.cs#L41) | [Masalar ve QR](Pages/Panel/Masalar.cshtml#L6) · [Masa ekle](Pages/Panel/Masalar.cshtml#L20) · [Masalar](Pages/Panel/Masalar.cshtml#L32) | [Kaç masa?](Pages/Panel/Masalar.cshtml#L23) · [Ekle](Pages/Panel/Masalar.cshtml#L27) · [Masa adı](Pages/Panel/Masalar.cshtml#L47) |
| `/panel/menu` | Menü ve fiyatlar | [Menu.cshtml](Pages/Panel/Menu.cshtml#L1) · [kod](Pages/Panel/Menu.cshtml.cs#L1) | [OnGet](Pages/Panel/Menu.cshtml.cs#L19), [OnPostKategoriEkle](Pages/Panel/Menu.cshtml.cs#L21), [OnPostFiyatlar](Pages/Panel/Menu.cshtml.cs#L27), [OnPostGizle](Pages/Panel/Menu.cshtml.cs#L34), [OnPostTukendi](Pages/Panel/Menu.cshtml.cs#L37), [OnPostTopluFiyat](Pages/Panel/Menu.cshtml.cs#L46), [OnPostUrunTasi](Pages/Panel/Menu.cshtml.cs#L60), [OnPostKategoriTasi](Pages/Panel/Menu.cshtml.cs#L63), [OnPostUrunSil](Pages/Panel/Menu.cshtml.cs#L66) | [Menü ve fiyatlar](Pages/Panel/Menu.cshtml#L9) · [Kategori ekle](Pages/Panel/Menu.cshtml#L22) · [💸 Toplu fiyat güncelle Zam ya da indirimi tek seferde…](Pages/Panel/Menu.cshtml#L36) | [Yeni kategori](Pages/Panel/Menu.cshtml#L25) · [Kategori ekle](Pages/Panel/Menu.cshtml#L28) · [▲ Zam](Pages/Panel/Menu.cshtml#L39) · [▼ İndirim](Pages/Panel/Menu.cshtml#L40) · [Yüzde](Pages/Panel/Menu.cshtml#L43) · [ve/veya tutar](Pages/Panel/Menu.cshtml#L44) · [Nereye](Pages/Panel/Menu.cshtml#L45) · [Yuvarla](Pages/Panel/Menu.cshtml#L47) · [Fiyatları güncelle](Pages/Panel/Menu.cshtml#L51) · [Ürün ara](Pages/Panel/Menu.cshtml#L64) · [fiyatı ₺](Pages/Panel/Menu.cshtml#L101) · [Fiyatları kaydet](Pages/Panel/Menu.cshtml#L130) |
| `/panel/menuler` | Ayrı menüler | [Menuler.cshtml](Pages/Panel/Menuler.cshtml#L1) · [kod](Pages/Panel/Menuler.cshtml.cs#L1) | [OnGet](Pages/Panel/Menuler.cshtml.cs#L22), [OnPost](Pages/Panel/Menuler.cshtml.cs#L24), [OnPostSil](Pages/Panel/Menuler.cshtml.cs#L32), [OnGetQr](Pages/Panel/Menuler.cshtml.cs#L38) | [Ayrı menü bağlantıları](Pages/Panel/Menuler.cshtml#L5) · [Düzenle](Pages/Panel/Menuler.cshtml#L30) · [Gösterilecek kategoriler](Pages/Panel/Menuler.cshtml#L38) · [Yeni menü bağlantısı](Pages/Panel/Menuler.cshtml#L56) | [Menü adı](Pages/Panel/Menuler.cshtml#L34) · [Kaydet](Pages/Panel/Menuler.cshtml#L45) · [Sil](Pages/Panel/Menuler.cshtml#L46) · [Oluştur](Pages/Panel/Menuler.cshtml#L69) |
| `/panel/paketim` | Paketim | [Paketim.cshtml](Pages/Panel/Paketim.cshtml#L1) · [kod](Pages/Panel/Paketim.cshtml.cs#L1) | [OnPostKupon](Pages/Panel/Paketim.cshtml.cs#L43), [OnGet](Pages/Panel/Paketim.cshtml.cs#L67), [OnPost](Pages/Panel/Paketim.cshtml.cs#L75) | [Paketim](Pages/Panel/Paketim.cshtml#L9) · [1 · Paketinizi seçin](Pages/Panel/Paketim.cshtml#L36) · [2 · Havale / EFT yapın](Pages/Panel/Paketim.cshtml#L82) · [3 · Bize bildirin](Pages/Panel/Paketim.cshtml#L100) · [Ödeme geçmişi](Pages/Panel/Paketim.cshtml#L122) | [Yıllık … (tasarruf > 0) … ……](Pages/Panel/Paketim.cshtml#L51) · [İndirim kodunuz var mı?](Pages/Panel/Paketim.cshtml#L60) · [Uygula](Pages/Panel/Paketim.cshtml#L63) · [Kopyala](Pages/Panel/Paketim.cshtml#L90) · [Havaleyi gönderen ad soyad / firma](Pages/Panel/Paketim.cshtml#L108) · [Not (isteğe bağlı: fatura bilgisi, vergi no vb.)](Pages/Panel/Paketim.cshtml#L112) · [Ödemeyi yaptım](Pages/Panel/Paketim.cshtml#L115) |
| `/panel/siparisler` | Siparişler | [Siparisler.cshtml](Pages/Panel/Siparisler.cshtml#L1) · [kod](Pages/Panel/Siparisler.cshtml.cs#L1) | [OnGet](Pages/Panel/Siparisler.cshtml.cs#L17) | [Siparişler](Pages/Panel/Siparisler.cshtml#L8) · [Bugün en çok sipariş edilenler](Pages/Panel/Siparisler.cshtml#L46) · [Son siparişler](Pages/Panel/Siparisler.cshtml#L55) |  |
| `/panel/toplu-ekle` | Menüyü hızlı kur | [Toplu.cshtml](Pages/Panel/Toplu.cshtml#L1) · [kod](Pages/Panel/Toplu.cshtml.cs#L1) | [OnGet](Pages/Panel/Toplu.cshtml.cs#L34), [OnPostOku](Pages/Panel/Toplu.cshtml.cs#L44), [OnPost](Pages/Panel/Toplu.cshtml.cs#L71) | [Menüyü hızlı kur](Pages/Panel/Toplu.cshtml#L8) · [📷 Fotoğraftan aktar](Pages/Panel/Toplu.cshtml#L14) · [📋 Hazır menüden başla](Pages/Panel/Toplu.cshtml#L36) · [Liste nasıl yazılır?](Pages/Panel/Toplu.cshtml#L68) | [Fotoğraf / PDF seç](Pages/Panel/Toplu.cshtml#L27) · [Menüyü oku](Pages/Panel/Toplu.cshtml#L30) · [✍️ Menü listesi (yapıştırın ya da düzenleyin)](Pages/Panel/Toplu.cshtml#L62) · [Listeyi ekle](Pages/Panel/Toplu.cshtml#L65) |
| `/panel/urun/{id:long?}` |  | [Urun.cshtml](Pages/Panel/Urun.cshtml#L1) · [kod](Pages/Panel/Urun.cshtml.cs#L1) | [OnGet](Pages/Panel/Urun.cshtml.cs#L54), [OnPost](Pages/Panel/Urun.cshtml.cs#L80), [OnPostSil](Pages/Panel/Urun.cshtml.cs#L112) | [Porsiyon / boy seçenekleri (isteğe bağlı)](Pages/Panel/Urun.cshtml#L44) · [Alerjen ve içerik (isteğe bağlı)](Pages/Panel/Urun.cshtml#L57) · [Yanında iyi gider (isteğe bağlı, en fazla …)](Pages/Panel/Urun.cshtml#L79) · [İngilizce (…)](Pages/Panel/Urun.cshtml#L102) · [Hazır görseller](Pages/Panel/Urun.cshtml#L161) | [Kategori](Pages/Panel/Urun.cshtml#L12) · [Ürün adı](Pages/Panel/Urun.cshtml#L21) · [Fiyat (₺)](Pages/Panel/Urun.cshtml#L25) · [Açıklama (isteğe bağlı)](Pages/Panel/Urun.cshtml#L29) · [Rozet (isteğe bağlı)](Pages/Panel/Urun.cshtml#L34) · [Kısa not (isteğe bağlı)](Pages/Panel/Urun.cshtml#L39) · [Kalori (kcal) (isteğe bağlı)](Pages/Panel/Urun.cshtml#L69) · [İngilizce ad](Pages/Panel/Urun.cshtml#L104) · [İngilizce açıklama](Pages/Panel/Urun.cshtml#L108) · [🖼️ Hazır görsellerden seç](Pages/Panel/Urun.cshtml#L120) · [Fotoğrafı kaldır](Pages/Panel/Urun.cshtml#L136) · [&lt;input type="checkbox" Menüde göster](Pages/Panel/Urun.cshtml#L142) · [Kaydet](Pages/Panel/Urun.cshtml#L144) · [Kaydet ve yeni ekle](Pages/Panel/Urun.cshtml#L147) · [Ürünü sil](Pages/Panel/Urun.cshtml#L151) · [Kapat](Pages/Panel/Urun.cshtml#L162) |
| `/panel/masalar/yazdir` | Masa QR'ları | [Yazdir.cshtml](Pages/Panel/Yazdir.cshtml#L1) · [kod](Pages/Panel/Yazdir.cshtml.cs#L1) | [OnGet](Pages/Panel/Yazdir.cshtml.cs#L15) |  | [Yazdır / PDF](Pages/Panel/Yazdir.cshtml#L18) |
| `/rehber/{adres}` |  | [Rehber.cshtml](Pages/Rehber.cshtml#L1) · [kod](Pages/Rehber.cshtml.cs#L1) | [OnGet](Pages/Rehber.cshtml.cs#L9) |  |  |
| parça |  | [_CeviriKarti.cshtml](Pages/Shared/_CeviriKarti.cshtml#L1) |  | [İngilizce çeviri](Pages/Shared/_CeviriKarti.cshtml#L12) | [✨ Şimdi çevir](Pages/Shared/_CeviriKarti.cshtml#L26) |
| parça |  | [_DemoSahne.cshtml](Pages/Shared/_DemoSahne.cshtml#L1) | [SiteSayfaModel.cs:12](Pages/SiteSayfaModel.cs#L12) |  | [Garson çağır](Pages/Shared/_DemoSahne.cshtml#L133) · [Hesap iste](Pages/Shared/_DemoSahne.cshtml#L134) · [Gidiyorum](Pages/Shared/_DemoSahne.cshtml#L154) |
| parça |  | [_Duzen.cshtml](Pages/Shared/_Duzen.cshtml#L1) |  |  |  |
| parça |  | [_KampanyaDuyurusu.cshtml](Pages/Shared/_KampanyaDuyurusu.cshtml#L1) |  |  | [Kopyala](Pages/Shared/_KampanyaDuyurusu.cshtml#L31) |
| parça | QR Menü | [_Panel.cshtml](Pages/Shared/_Panel.cshtml#L1) |  |  | [Uygulamayı yükle](Pages/Shared/_Panel.cshtml#L53) |
| parça |  | [_PanelMesaj.cshtml](Pages/Shared/_PanelMesaj.cshtml#L1) |  |  |  |
| parça |  | [_SiteBas.cshtml](Pages/Shared/_SiteBas.cshtml#L1) | [SiteSayfaModel.cs:12](Pages/SiteSayfaModel.cs#L12) |  |  |
| parça |  | [_SiteGorsel.cshtml](Pages/Shared/_SiteGorsel.cshtml#L1) |  |  |  |
| parça |  | [_SiteGovde.cshtml](Pages/Shared/_SiteGovde.cshtml#L1) | [SiteSayfaModel.cs:12](Pages/SiteSayfaModel.cs#L12) |  | [&lt;img src="~/img/ana/t-…-k.webp" alt="" width="44"…](Pages/Shared/_SiteGovde.cshtml#L195) · [Masa sayısı](Pages/Shared/_SiteGovde.cshtml#L354) · [Masa başına menü](Pages/Shared/_SiteGovde.cshtml#L355) · [Bir menünün baskı maliyeti (₺)](Pages/Shared/_SiteGovde.cshtml#L356) · [Yılda kaç kez yeniden basılıyor? Zam, yıpranma, yeni ürün](Pages/Shared/_SiteGovde.cshtml#L357) |
| parça |  | [_UygulamaBas.cshtml](Pages/Shared/_UygulamaBas.cshtml#L1) |  |  |  |
| parça |  | [_UygulamaPerde.cshtml](Pages/Shared/_UygulamaPerde.cshtml#L1) |  |  |  |
| `/sifre-yenile` | Yeni şifre | [SifreYenile.cshtml](Pages/SifreYenile.cshtml#L1) · [kod](Pages/SifreYenile.cshtml.cs#L1) | [OnGet](Pages/SifreYenile.cshtml.cs#L16), [OnPost](Pages/SifreYenile.cshtml.cs#L18) | [Yeni şifre belirleyin](Pages/SifreYenile.cshtml#L8) | [Yeni şifre](Pages/SifreYenile.cshtml#L21) · [Yeni şifre (tekrar)](Pages/SifreYenile.cshtml#L22) · [Şifreyi kaydet ve giriş yap](Pages/SifreYenile.cshtml#L23) |
| `/sifremi-unuttum` | Şifremi unuttum | [SifremiUnuttum.cshtml](Pages/SifremiUnuttum.cshtml#L1) · [kod](Pages/SifremiUnuttum.cshtml.cs#L1) | [OnGet](Pages/SifremiUnuttum.cshtml.cs#L24), [OnPost](Pages/SifremiUnuttum.cshtml.cs#L26) | [Şifremi unuttum](Pages/SifremiUnuttum.cshtml#L8) | [E-posta](Pages/SifremiUnuttum.cshtml#L22) · [Bağlantı gönder](Pages/SifremiUnuttum.cshtml#L23) |
| `/yonetim/ayarlar` | Ayarlar | [Ayarlar.cshtml](Pages/Yonetim/Ayarlar.cshtml#L1) · [kod](Pages/Yonetim/Ayarlar.cshtml.cs#L1) | [OnGet](Pages/Yonetim/Ayarlar.cshtml.cs#L18) | [Ayarlar](Pages/Yonetim/Ayarlar.cshtml#L5) |  |
| `/yonetim/cikis` |  | [Cikis.cshtml](Pages/Yonetim/Cikis.cshtml#L1) · [kod](Pages/Yonetim/Cikis.cshtml.cs#L1) | [OnGet](Pages/Yonetim/Cikis.cshtml.cs#L10), [OnPost](Pages/Yonetim/Cikis.cshtml.cs#L12) |  |  |
| `/yonetim/deneme` | Ücretsiz deneme kaydı | [Deneme.cshtml](Pages/Yonetim/Deneme.cshtml#L1) · [kod](Pages/Yonetim/Deneme.cshtml.cs#L1) | [OnGet](Pages/Yonetim/Deneme.cshtml.cs#L17), [OnPost](Pages/Yonetim/Deneme.cshtml.cs#L19) | [Ücretsiz deneme kaydı](Pages/Yonetim/Deneme.cshtml#L6) · [Nasıl işler?](Pages/Yonetim/Deneme.cshtml#L22) | [Ücretsiz deneme kaydını aç](Pages/Yonetim/Deneme.cshtml#L15) · [Deneme süresi (gün)](Pages/Yonetim/Deneme.cshtml#L17) · [Kaydet](Pages/Yonetim/Deneme.cshtml#L20) · [Kopyala](Pages/Yonetim/Deneme.cshtml#L24) |
| `/yonetim/eposta` | E-posta gönderimi | [Eposta.cshtml](Pages/Yonetim/Eposta.cshtml#L1) · [kod](Pages/Yonetim/Eposta.cshtml.cs#L1) | [OnGet](Pages/Yonetim/Eposta.cshtml.cs#L21), [OnPostKaydet](Pages/Yonetim/Eposta.cshtml.cs#L30), [OnPostDene](Pages/Yonetim/Eposta.cshtml.cs#L38), [OnPostSil](Pages/Yonetim/Eposta.cshtml.cs#L52) | [E-posta gönderimi](Pages/Yonetim/Eposta.cshtml#L6) · [Bilgileri nereden bulurum?](Pages/Yonetim/Eposta.cshtml#L14) · [Deneme e-postası](Pages/Yonetim/Eposta.cshtml#L43) | [Giden posta sunucusu (SMTP)](Pages/Yonetim/Eposta.cshtml#L19) · [Port](Pages/Yonetim/Eposta.cshtml#L21) · [Kullanıcı adı (e-posta adresi)](Pages/Yonetim/Eposta.cshtml#L29) · [Gönderen adı](Pages/Yonetim/Eposta.cshtml#L35) · [Kaydet](Pages/Yonetim/Eposta.cshtml#L36) · [Alıcı](Pages/Yonetim/Eposta.cshtml#L45) · [Deneme gönder](Pages/Yonetim/Eposta.cshtml#L46) · [E-posta ayarını sil](Pages/Yonetim/Eposta.cshtml#L48) |
| `/yonetim/giris` | Yönetim girişi | [Giris.cshtml](Pages/Yonetim/Giris.cshtml#L1) · [kod](Pages/Yonetim/Giris.cshtml.cs#L1) | [OnGet](Pages/Yonetim/Giris.cshtml.cs#L14), [OnPost](Pages/Yonetim/Giris.cshtml.cs#L16) | [Yönetim girişi](Pages/Yonetim/Giris.cshtml#L5) | [Kullanıcı adı](Pages/Yonetim/Giris.cshtml#L9) · [Şifre](Pages/Yonetim/Giris.cshtml#L10) · [Giriş yap](Pages/Yonetim/Giris.cshtml#L11) |
| `/yonetim/google` | Google ile giriş | [Google.cshtml](Pages/Yonetim/Google.cshtml#L1) · [kod](Pages/Yonetim/Google.cshtml.cs#L1) | [OnGet](Pages/Yonetim/Google.cshtml.cs#L17), [OnPost](Pages/Yonetim/Google.cshtml.cs#L19) | [Google ile giriş](Pages/Yonetim/Google.cshtml#L6) · [Kurulum (bir kez, ~10 dakika)](Pages/Yonetim/Google.cshtml#L11) | [Kopyala](Pages/Yonetim/Google.cshtml#L15) · [Client ID](Pages/Yonetim/Google.cshtml#L20) · [Client secret](Pages/Yonetim/Google.cshtml#L24) · [Kaydet](Pages/Yonetim/Google.cshtml#L27) |
| `/yonetim` | İşletmeler | [Index.cshtml](Pages/Yonetim/Index.cshtml#L1) · [kod](Pages/Yonetim/Index.cshtml.cs#L1) | [OnGet](Pages/Yonetim/Index.cshtml.cs#L54), [OnPost](Pages/Yonetim/Index.cshtml.cs#L61), [OnPostOrnek](Pages/Yonetim/Index.cshtml.cs#L82) | [İşletmeler](Pages/Yonetim/Index.cshtml#L14) · [Bugün ilgilenmeniz gerekenler](Pages/Yonetim/Index.cshtml#L51) · [🔑 Şifre yenileme talepleri (…)](Pages/Yonetim/Index.cshtml#L85) · [+ Yeni işletme ekle Ad ve menü adresi yeter; müşteriye…](Pages/Yonetim/Index.cshtml#L97) · [İşletme listesi](Pages/Yonetim/Index.cshtml#L121) · [Örnek Kafe (demo menüsü)](Pages/Yonetim/Index.cshtml#L173) | [İşletme adı](Pages/Yonetim/Index.cshtml#L102) · [Kısa ad (menü adresi)](Pages/Yonetim/Index.cshtml#L106) · [Firmanın kendi domaini (isteğe bağlı)](Pages/Yonetim/Index.cshtml#L111) · [İşletmeyi ekle](Pages/Yonetim/Index.cshtml#L115) · [Örnek Kafe'yi düzenle](Pages/Yonetim/Index.cshtml#L176) |
| `/yonetim/isletme/{id:long}` |  | [Isletme.cshtml](Pages/Yonetim/Isletme.cshtml#L1) · [kod](Pages/Yonetim/Isletme.cshtml.cs#L1) | [OnGet](Pages/Yonetim/Isletme.cshtml.cs#L37), [OnPostAlan](Pages/Yonetim/Isletme.cshtml.cs#L57), [OnPostAlanTekrar](Pages/Yonetim/Isletme.cshtml.cs#L77), [OnPostAlanYayin](Pages/Yonetim/Isletme.cshtml.cs#L83), [OnPostSlug](Pages/Yonetim/Isletme.cshtml.cs#L92), [OnPostPanel](Pages/Yonetim/Isletme.cshtml.cs#L104), [OnPostAnahtarYenile](Pages/Yonetim/Isletme.cshtml.cs#L116), [OnPostSifirlama](Pages/Yonetim/Isletme.cshtml.cs#L123), [OnPostSure](Pages/Yonetim/Isletme.cshtml.cs#L131), [OnPostDurum](Pages/Yonetim/Isletme.cshtml.cs#L142) | [Müşteriye gönderin](Pages/Yonetim/Isletme.cshtml#L19) · [Anahtarı ve bağlantıyı göster](Pages/Yonetim/Isletme.cshtml#L26) · [Şifre yenileme bağlantısı](Pages/Yonetim/Isletme.cshtml#L39) · [Ne yapmak istiyorsunuz?](Pages/Yonetim/Isletme.cshtml#L50) · [Bilgiler](Pages/Yonetim/Isletme.cshtml#L77) · [Hesap](Pages/Yonetim/Isletme.cshtml#L111) · [Menü adresi](Pages/Yonetim/Isletme.cshtml#L137) · [Firmanın kendi domaini](Pages/Yonetim/Isletme.cshtml#L150) · [Firmanın alan adı panelinde açılacak](Pages/Yonetim/Isletme.cshtml#L184) | [Bağlantıyı kopyala](Pages/Yonetim/Isletme.cshtml#L23) · [Anahtarı kopyala](Pages/Yonetim/Isletme.cshtml#L29) · [Kayıt bağlantısı gönder Müşteri hesabını bununla açar.…](Pages/Yonetim/Isletme.cshtml#L55) · [Menüsünü düzenle Müşterinin paneline girin: ürün, fiyat,…](Pages/Yonetim/Isletme.cshtml#L61) · [+1 ay](Pages/Yonetim/Isletme.cshtml#L102) · [+1 yıl](Pages/Yonetim/Isletme.cshtml#L103) · [Süresiz yap](Pages/Yonetim/Isletme.cshtml#L104) · [Şifre yenileme bağlantısı üret](Pages/Yonetim/Isletme.cshtml#L121) · [Askıya al](Pages/Yonetim/Isletme.cshtml#L124) · [Yeniden aç](Pages/Yonetim/Isletme.cshtml#L129) · [Kısa adı değiştir](Pages/Yonetim/Isletme.cshtml#L141) · [Değiştir](Pages/Yonetim/Isletme.cshtml#L145) · [Tekrar dene](Pages/Yonetim/Isletme.cshtml#L178) · [Tür](Pages/Yonetim/Isletme.cshtml#L186) · [Ad / Host](Pages/Yonetim/Isletme.cshtml#L187) · [Değer / Hedef](Pages/Yonetim/Isletme.cshtml#L188) · [TTL](Pages/Yonetim/Isletme.cshtml#L189) · [Talimatı kopyala](Pages/Yonetim/Isletme.cshtml#L206) · [Otomatik kur](Pages/Yonetim/Isletme.cshtml#L221) · [Kaydet](Pages/Yonetim/Isletme.cshtml#L253) |
| `/yonetim/kurulum` | Kurulum | [Kurulum.cshtml](Pages/Yonetim/Kurulum.cshtml#L1) · [kod](Pages/Yonetim/Kurulum.cshtml.cs#L1) | [OnGet](Pages/Yonetim/Kurulum.cshtml.cs#L16), [OnPost](Pages/Yonetim/Kurulum.cshtml.cs#L18) | [Yönetici hesabını oluştur](Pages/Yonetim/Kurulum.cshtml#L5) | [Kurulum kodu](Pages/Yonetim/Kurulum.cshtml#L9) · [Kullanıcı adı](Pages/Yonetim/Kurulum.cshtml#L10) · [Şifre](Pages/Yonetim/Kurulum.cshtml#L11) · [Şifre (tekrar)](Pages/Yonetim/Kurulum.cshtml#L12) · [Hesabı oluştur](Pages/Yonetim/Kurulum.cshtml#L13) |
| `/yonetim/marka` | Logo ve marka | [Marka.cshtml](Pages/Yonetim/Marka.cshtml#L1) · [kod](Pages/Yonetim/Marka.cshtml.cs#L1) | [OnGet](Pages/Yonetim/Marka.cshtml.cs#L21), [OnPost](Pages/Yonetim/Marka.cshtml.cs#L27), [OnGetOnizle](Pages/Yonetim/Marka.cshtml.cs#L37) | [Logo ve marka](Pages/Yonetim/Marka.cshtml#L6) · [Güncelleme sayfası](Pages/Yonetim/Marka.cshtml#L26) | [Logo](Pages/Yonetim/Marka.cshtml#L13) · [Logoyu kaldır, varsayılan işarete dön](Pages/Yonetim/Marka.cshtml#L20) · [Marka adı](Pages/Yonetim/Marka.cshtml#L23) · [Başlık](Pages/Yonetim/Marka.cshtml#L28) · [Açıklama](Pages/Yonetim/Marka.cshtml#L32) · [Kaydet](Pages/Yonetim/Marka.cshtml#L36) |
| `/yonetim/odemeler` | Ödemeler | [Odemeler.cshtml](Pages/Yonetim/Odemeler.cshtml#L1) · [kod](Pages/Yonetim/Odemeler.cshtml.cs#L1) | [OnPostKampanya](Pages/Yonetim/Odemeler.cshtml.cs#L42), [OnGet](Pages/Yonetim/Odemeler.cshtml.cs#L49), [OnPostAyar](Pages/Yonetim/Odemeler.cshtml.cs#L55), [OnPostOnayla](Pages/Yonetim/Odemeler.cshtml.cs#L63), [OnPostReddet](Pages/Yonetim/Odemeler.cshtml.cs#L78), [OnPostKupon](Pages/Yonetim/Odemeler.cshtml.cs#L85), [OnPostKuponDurum](Pages/Yonetim/Odemeler.cshtml.cs#L93) | [Ödemeler](Pages/Yonetim/Odemeler.cshtml#L6) · [Bekleyen bildirimler (…)](Pages/Yonetim/Odemeler.cshtml#L11) · [Paketler ve havale bilgileri](Pages/Yonetim/Odemeler.cshtml#L42) · [İndirim kodları](Pages/Yonetim/Odemeler.cshtml#L81) · [Kampanya duyurusu](Pages/Yonetim/Odemeler.cshtml#L129) · [Görünüm (birden çok seçebilirsiniz)](Pages/Yonetim/Odemeler.cshtml#L139) · [Son sonuçlananlar](Pages/Yonetim/Odemeler.cshtml#L175) | [Onayla](Pages/Yonetim/Odemeler.cshtml#L30) · [Reddet](Pages/Yonetim/Odemeler.cshtml#L34) · [İşletmeler Paketim sayfasından paket alabilsin (havale/EFT)](Pages/Yonetim/Odemeler.cshtml#L44) · [Aylık fiyat (₺) 0 = yok](Pages/Yonetim/Odemeler.cshtml#L47) · [Yıllık fiyat (₺) 0 = yok](Pages/Yonetim/Odemeler.cshtml#L51) · [IBAN](Pages/Yonetim/Odemeler.cshtml#L56) · [Alıcı adı (hesap sahibi)](Pages/Yonetim/Odemeler.cshtml#L61) · [Banka (isteğe bağlı)](Pages/Yonetim/Odemeler.cshtml#L65) · [İşletmelere not (isteğe bağlı, ör. “Faturanız e-posta…](Pages/Yonetim/Odemeler.cshtml#L70) · [Kaydet](Pages/Yonetim/Odemeler.cshtml#L73) · [Kod](Pages/Yonetim/Odemeler.cshtml#L101) · [Geçerli paket](Pages/Yonetim/Odemeler.cshtml#L105) · [İndirim türü](Pages/Yonetim/Odemeler.cshtml#L109) · [İndirim](Pages/Yonetim/Odemeler.cshtml#L113) · [Son gün (isteğe bağlı)](Pages/Yonetim/Odemeler.cshtml#L117) · [Kullanım sınırı (boş = sınırsız)](Pages/Yonetim/Odemeler.cshtml#L121) · [Kodu ekle](Pages/Yonetim/Odemeler.cshtml#L125) · [Duyuruyu yayınla](Pages/Yonetim/Odemeler.cshtml#L136) · [İndirim kodu](Pages/Yonetim/Odemeler.cshtml#L148) · [Nerede görünsün](Pages/Yonetim/Odemeler.cshtml#L155) · [Başlık](Pages/Yonetim/Odemeler.cshtml#L161) · [Açıklama (pencere ve köşe kartında)](Pages/Yonetim/Odemeler.cshtml#L162) · [Düğme yazısı (ana sitede)](Pages/Yonetim/Odemeler.cshtml#L164) · [Düğme bağlantısı](Pages/Yonetim/Odemeler.cshtml#L165) |
| `/yonetim/sifre` | Şifre değiştir | [Sifre.cshtml](Pages/Yonetim/Sifre.cshtml#L1) · [kod](Pages/Yonetim/Sifre.cshtml.cs#L1) | [OnGet](Pages/Yonetim/Sifre.cshtml.cs#L18), [OnPostEposta](Pages/Yonetim/Sifre.cshtml.cs#L20), [OnPostSifre](Pages/Yonetim/Sifre.cshtml.cs#L29) | [Şifre değiştir](Pages/Yonetim/Sifre.cshtml#L6) · [Kurtarma e-postası](Pages/Yonetim/Sifre.cshtml#L19) | [Mevcut şifre](Pages/Yonetim/Sifre.cshtml#L11) · [Yeni şifre](Pages/Yonetim/Sifre.cshtml#L12) · [Yeni şifre (tekrar)](Pages/Yonetim/Sifre.cshtml#L13) · [Şifreyi değiştir](Pages/Yonetim/Sifre.cshtml#L14) · [E-posta](Pages/Yonetim/Sifre.cshtml#L23) · [Kaydet](Pages/Yonetim/Sifre.cshtml#L24) |
| `/yonetim/sifremi-unuttum` | Şifremi unuttum | [SifremiUnuttum.cshtml](Pages/Yonetim/SifremiUnuttum.cshtml#L1) · [kod](Pages/Yonetim/SifremiUnuttum.cshtml.cs#L1) | [OnGet](Pages/Yonetim/SifremiUnuttum.cshtml.cs#L18), [OnPost](Pages/Yonetim/SifremiUnuttum.cshtml.cs#L36) | [Yönetici şifresini sıfırla](Pages/Yonetim/SifremiUnuttum.cshtml#L5) | [Sıfırlama kodu](Pages/Yonetim/SifremiUnuttum.cshtml#L17) · [Kullanıcı adı](Pages/Yonetim/SifremiUnuttum.cshtml#L18) · [Yeni şifre](Pages/Yonetim/SifremiUnuttum.cshtml#L19) · [Yeni şifre (tekrar)](Pages/Yonetim/SifremiUnuttum.cshtml#L20) · [Şifreyi değiştir ve giriş yap](Pages/Yonetim/SifremiUnuttum.cshtml#L21) |
| `/yonetim/site` |  | [Site.cshtml](Pages/Yonetim/Site.cshtml#L1) · [kod](Pages/Yonetim/Site.cshtml.cs#L1) | [OnGet](Pages/Yonetim/Site.cshtml.cs#L28), [OnPost](Pages/Yonetim/Site.cshtml.cs#L39), [OnPostSayfaEkle](Pages/Yonetim/Site.cshtml.cs#L147), [OnPostSayfaSil](Pages/Yonetim/Site.cshtml.cs#L163), [OnPostSifirla](Pages/Yonetim/Site.cshtml.cs#L171) | [Site içeriği](Pages/Yonetim/Site.cshtml#L37) · [Rehber sayfası](Pages/Yonetim/Site.cshtml#L43) · [Sayfa ve arama motoru](Pages/Yonetim/Site.cshtml#L61) · [Marka ve görünüm](Pages/Yonetim/Site.cshtml#L76) · [Arama motoru](Pages/Yonetim/Site.cshtml#L98) · [İletişim bilgileri](Pages/Yonetim/Site.cshtml#L109) · [Yasal bilgiler (KVKK)](Pages/Yonetim/Site.cshtml#L123) · [Üst menü](Pages/Yonetim/Site.cshtml#L134) · [Bölümler · … / … · sitede yukarıdan aşağı bu sırayla görünür](Pages/Yonetim/Site.cshtml#L142) · [Alt bilgi](Pages/Yonetim/Site.cshtml#L273) · [Rehber sayfaları (Google için)](Pages/Yonetim/Site.cshtml#L281) | [Sil](Pages/Yonetim/Site.cshtml#L27) · [Kaydet](Pages/Yonetim/Site.cshtml#L48) · [Sitede yayında (alt bilgide ve site haritasında görünür)](Pages/Yonetim/Site.cshtml#L62) · [Adres /rehber/](Pages/Yonetim/Site.cshtml#L65) · [Alt bilgideki bağlantı adı](Pages/Yonetim/Site.cshtml#L66) · [Sayfa başlığı (Google'daki mavi başlık)](Pages/Yonetim/Site.cshtml#L68) · [Google'da görünen açıklama](Pages/Yonetim/Site.cshtml#L69) · [Marka adı](Pages/Yonetim/Site.cshtml#L78) · [Yanındaki küçük yazı](Pages/Yonetim/Site.cshtml#L79) · [Ana renk](Pages/Yonetim/Site.cshtml#L80) · [Logo seç](Pages/Yonetim/Site.cshtml#L88) · [Logoyu kaldır](Pages/Yonetim/Site.cshtml#L90) · [Sayfa başlığı (tarayıcı sekmesi)](Pages/Yonetim/Site.cshtml#L99) · [Google Search Console doğrulama kodu](Pages/Yonetim/Site.cshtml#L102) · [WhatsApp numarası](Pages/Yonetim/Site.cshtml#L112) · [Telefon](Pages/Yonetim/Site.cshtml#L113) · [E-posta](Pages/Yonetim/Site.cshtml#L114) · [Adres](Pages/Yonetim/Site.cshtml#L115) · [WhatsApp hazır mesajı](Pages/Yonetim/Site.cshtml#L117) · [Sağ altta sabit WhatsApp düğmesi göster](Pages/Yonetim/Site.cshtml#L118) · [Veri sorumlusu](Pages/Yonetim/Site.cshtml#L127) · [KVKK başvuru e-postası](Pages/Yonetim/Site.cshtml#L128) · [Yazılı başvuru adresi](Pages/Yonetim/Site.cshtml#L130) · [+ Bağlantı ekle](Pages/Yonetim/Site.cshtml#L137) · [Sitede göster](Pages/Yonetim/Site.cshtml#L159) · [Bölümü sil](Pages/Yonetim/Site.cshtml#L164) · [Üst küçük yazı (rozet)](Pages/Yonetim/Site.cshtml#L169) · [Bağlantı adı (menüden #ile gelmek için)](Pages/Yonetim/Site.cshtml#L170) · [Başlık](Pages/Yonetim/Site.cshtml#L172) · [Metin (her satır ayrı paragraf)](Pages/Yonetim/Site.cshtml#L173) · [Yanında canlı demo telefonu ve QR kodu göster](Pages/Yonetim/Site.cshtml#L177) · [Kaldır](Pages/Yonetim/Site.cshtml#L195) · [Görselin yeri](Pages/Yonetim/Site.cshtml#L199) · [Öne çıkar (“Önerilen” etiketi)](Pages/Yonetim/Site.cshtml#L235) · [+ … ekle](Pages/Yonetim/Site.cshtml#L245) · [+ Düğme ekle](Pages/Yonetim/Site.cshtml#L252) · [Yeni bölüm ekle](Pages/Yonetim/Site.cshtml#L261) · [+ Bölümü ekle](Pages/Yonetim/Site.cshtml#L266) · [Yazı](Pages/Yonetim/Site.cshtml#L274) · [+ Yeni sayfa](Pages/Yonetim/Site.cshtml#L295) · [Kaydet ve yayına al](Pages/Yonetim/Site.cshtml#L301) · [Siteyi ilk hâline döndür](Pages/Yonetim/Site.cshtml#L308) |
| `/yonetim/sms` | SMS ile giriş | [Sms.cshtml](Pages/Yonetim/Sms.cshtml#L1) · [kod](Pages/Yonetim/Sms.cshtml.cs#L1) | [OnGet](Pages/Yonetim/Sms.cshtml.cs#L19), [OnPost](Pages/Yonetim/Sms.cshtml.cs#L21), [OnPostDeneme](Pages/Yonetim/Sms.cshtml.cs#L28) | [SMS ile giriş](Pages/Yonetim/Sms.cshtml#L6) · [Kurulum (Netgsm)](Pages/Yonetim/Sms.cshtml#L11) · [Deneme SMS'i](Pages/Yonetim/Sms.cshtml#L28) | [Kullanıcı kodu](Pages/Yonetim/Sms.cshtml#L19) · [API şifresi](Pages/Yonetim/Sms.cshtml#L20) · [Gönderici adı (başlık)](Pages/Yonetim/Sms.cshtml#L21) · [Günlük en çok SMS](Pages/Yonetim/Sms.cshtml#L22) · [Kaydet](Pages/Yonetim/Sms.cshtml#L23) · [Cep telefonu](Pages/Yonetim/Sms.cshtml#L30) · [Deneme gönder](Pages/Yonetim/Sms.cshtml#L31) |
| `/yonetim/sunucu` | Sunucu (Plesk) | [Sunucu.cshtml](Pages/Yonetim/Sunucu.cshtml#L1) · [kod](Pages/Yonetim/Sunucu.cshtml.cs#L1) | [OnGet](Pages/Yonetim/Sunucu.cshtml.cs#L24), [OnPostBaglan](Pages/Yonetim/Sunucu.cshtml.cs#L36), [OnPostAyarlar](Pages/Yonetim/Sunucu.cshtml.cs#L81), [OnPostKaldir](Pages/Yonetim/Sunucu.cshtml.cs#L98) | [Sunucu (Plesk)](Pages/Yonetim/Sunucu.cshtml#L6) · [Firmanın domaini nasıl bağlanır?](Pages/Yonetim/Sunucu.cshtml#L44) · [Eski alt alan adları için SSL ayarı (firma.…)](Pages/Yonetim/Sunucu.cshtml#L50) | [Plesk adresi](Pages/Yonetim/Sunucu.cshtml#L16) · [Plesk kullanıcı adı](Pages/Yonetim/Sunucu.cshtml#L22) · [Plesk şifresi](Pages/Yonetim/Sunucu.cshtml#L26) · [Bağlan](Pages/Yonetim/Sunucu.cshtml#L32) · [Ayarları kaydet](Pages/Yonetim/Sunucu.cshtml#L39) · [Plesk bağlantısını kaldır](Pages/Yonetim/Sunucu.cshtml#L41) |
| `/yonetim/tanitim` | Tanıtım e-postaları | [Tanitim.cshtml](Pages/Yonetim/Tanitim.cshtml#L1) · [kod](Pages/Yonetim/Tanitim.cshtml.cs#L1) | [OnGet](Pages/Yonetim/Tanitim.cshtml.cs#L22), [OnGetCsv](Pages/Yonetim/Tanitim.cshtml.cs#L26), [OnPostDeneme](Pages/Yonetim/Tanitim.cshtml.cs#L28), [OnPostGonder](Pages/Yonetim/Tanitim.cshtml.cs#L41) | [Tanıtım e-postaları](Pages/Yonetim/Tanitim.cshtml#L6) · [Yeni e-posta](Pages/Yonetim/Tanitim.cshtml#L23) · [Onay verenler CSV indir](Pages/Yonetim/Tanitim.cshtml#L38) | [Konu](Pages/Yonetim/Tanitim.cshtml#L25) · [Metin](Pages/Yonetim/Tanitim.cshtml#L26) · [Düğme yazısı (isteğe bağlı)](Pages/Yonetim/Tanitim.cshtml#L28) · [Düğme adresi](Pages/Yonetim/Tanitim.cshtml#L29) · [Önce kendinize deneme gönderin](Pages/Yonetim/Tanitim.cshtml#L31) · [Bana deneme gönder](Pages/Yonetim/Tanitim.cshtml#L33) · [kişiye gönder](Pages/Yonetim/Tanitim.cshtml#L34) · [İşletme](Pages/Yonetim/Tanitim.cshtml#L45) · [Ad soyad](Pages/Yonetim/Tanitim.cshtml#L45) · [E-posta](Pages/Yonetim/Tanitim.cshtml#L45) · [Onay](Pages/Yonetim/Tanitim.cshtml#L45) |
| `/yonetim/yapayzeka` | Otomatik çeviri | [YapayZeka.cshtml](Pages/Yonetim/YapayZeka.cshtml#L1) · [kod](Pages/Yonetim/YapayZeka.cshtml.cs#L1) | [OnGet](Pages/Yonetim/YapayZeka.cshtml.cs#L26), [OnPostAzure](Pages/Yonetim/YapayZeka.cshtml.cs#L35), [OnPostAzureSil](Pages/Yonetim/YapayZeka.cshtml.cs#L41), [OnPostMyMemory](Pages/Yonetim/YapayZeka.cshtml.cs#L47), [OnPostClaude](Pages/Yonetim/YapayZeka.cshtml.cs#L53), [OnPostClaudeSil](Pages/Yonetim/YapayZeka.cshtml.cs#L59), [OnPostDene](Pages/Yonetim/YapayZeka.cshtml.cs#L66) | [Otomatik çeviri](Pages/Yonetim/YapayZeka.cshtml#L13) · [1 · Microsoft Azure Translator ücretsiz · ayda 2 milyon…](Pages/Yonetim/YapayZeka.cshtml#L25) · [Anahtar nasıl alınır?](Pages/Yonetim/YapayZeka.cshtml#L29) · [2 · MyMemory ücretsiz · anahtarsız](Pages/Yonetim/YapayZeka.cshtml#L56) · [3 · Claude ücretli · isteğe bağlı yedek](Pages/Yonetim/YapayZeka.cshtml#L71) | [Çeviriyi dene](Pages/Yonetim/YapayZeka.cshtml#L20) · [Konum / bölge](Pages/Yonetim/YapayZeka.cshtml#L43) · [Kaydet](Pages/Yonetim/YapayZeka.cshtml#L47) · [Azure anahtarını sil](Pages/Yonetim/YapayZeka.cshtml#L51) · [MyMemory'yi kullan](Pages/Yonetim/YapayZeka.cshtml#L60) · [İletişim e-postası (isteğe bağlı)](Pages/Yonetim/YapayZeka.cshtml#L63) · [Claude anahtarını sil (tamamen ücretsiz)](Pages/Yonetim/YapayZeka.cshtml#L84) |
| parça |  | [_SunucuAyarlari.cshtml](Pages/Yonetim/_SunucuAyarlari.cshtml#L1) | [Sunucu.cshtml.cs:11](Pages/Yonetim/Sunucu.cshtml.cs#L11) | [Gelişmiş: alt alan adı kökü (yeni işletmelerde…](Pages/Yonetim/_SunucuAyarlari.cshtml#L8) | [Plesk'teki site](Pages/Yonetim/_SunucuAyarlari.cshtml#L3) · [Alt alan adı kökü](Pages/Yonetim/_SunucuAyarlari.cshtml#L10) · [SSL bildirim e-postası (isteğe bağlı)](Pages/Yonetim/_SunucuAyarlari.cshtml#L16) |

<!-- /otomatik -->

</details>

<details>
<summary><b>API ve özel adresler</b></summary>

<!-- otomatik:adresler Api Program.cs Services -->

| Adres | Yeri |
|---|---|
| `GET /api/bekle` | [CagriApi.cs:55](Api/CagriApi.cs#L55) |
| `GET /api/cagri/{id:long}` | [CagriApi.cs:47](Api/CagriApi.cs#L47) |
| `POST /api/cagri` | [CagriApi.cs:24](Api/CagriApi.cs#L24) |
| `POST /api/olay` | [OlayApi.cs:17](Api/OlayApi.cs#L17) |
| `GET /api/siparis/{id:long}` | [SiparisApi.cs:40](Api/SiparisApi.cs#L40) |
| `POST /api/siparis` | [SiparisApi.cs:20](Api/SiparisApi.cs#L20) |
| `GET /api/uygulama/{kod}.webmanifest` | [Program.cs:299](Program.cs#L299) |
| `GET /api/v1/bekle` | [EntegrasyonApi.cs:124](Api/EntegrasyonApi.cs#L124) |
| `POST /api/v1/cagrilar/{id:long}/kapat` | [EntegrasyonApi.cs:117](Api/EntegrasyonApi.cs#L117) |
| `GET /api/v1/cagrilar` | [EntegrasyonApi.cs:111](Api/EntegrasyonApi.cs#L111) |
| `GET /api/v1/isletme` | [EntegrasyonApi.cs:54](Api/EntegrasyonApi.cs#L54) |
| `GET /api/v1/menu` | [EntegrasyonApi.cs:64](Api/EntegrasyonApi.cs#L64) |
| `PUT /api/v1/menu` | [EntegrasyonApi.cs:69](Api/EntegrasyonApi.cs#L69) |
| `POST /api/v1/siparisler/{id:long}/durum` | [EntegrasyonApi.cs:103](Api/EntegrasyonApi.cs#L103) |
| `GET /api/v1/siparisler` | [EntegrasyonApi.cs:92](Api/EntegrasyonApi.cs#L92) |
| `POST /api/v1/stok` | [EntegrasyonApi.cs:85](Api/EntegrasyonApi.cs#L85) |
| `PATCH /api/v1/urunler/{kod}` | [EntegrasyonApi.cs:78](Api/EntegrasyonApi.cs#L78) |
| `GET /favicon.ico` | [Program.cs:315](Program.cs#L315) |
| `GET /g/{ad}` | [Program.cs:248](Program.cs#L248) |
| `GET /garson/{isletme}/bekle` | [CagriApi.cs:90](Api/CagriApi.cs#L90) |
| `POST /garson/{isletme}/cagrilar/{id:long}/ilerle` | [CagriApi.cs:95](Api/CagriApi.cs#L95) |
| `GET /garson/{isletme}/cagrilar` | [CagriApi.cs:62](Api/CagriApi.cs#L62) |
| `POST /garson/{isletme}/siparisler/{id:long}/ilerle` | [SiparisApi.cs:48](Api/SiparisApi.cs#L48) |
| `POST /garson/{isletme}/siparisler/{id:long}/iptal` | [SiparisApi.cs:55](Api/SiparisApi.cs#L55) |
| `GET /giris/google/donus` | [GoogleGirisApi.cs:33](Api/GoogleGirisApi.cs#L33) |
| `GET /giris/google` | [GoogleGirisApi.cs:19](Api/GoogleGirisApi.cs#L19) |
| `GET /robots.txt` | [Program.cs:264](Program.cs#L264) |
| `GET /site-ikonu` | [Program.cs:257](Program.cs#L257) |
| `GET /sitemap.xml` | [Program.cs:269](Program.cs#L269) |
| `GET /stil/renk/{hex}.css` | [StilApi.cs:13](Api/StilApi.cs#L13) |

<!-- /otomatik -->

</details>

<details>
<summary><b>Veritabanı tabloları</b></summary>

<!-- otomatik:sema -->

| Tablo | Kurulduğu yer | Sonradan eklenen |
|---|---|---|
| `AltMenu` | [Veritabani.cs:433](Services/Veritabani.cs#L433) |  |
| `ApiAnahtari` | [Veritabani.cs:493](Services/Veritabani.cs#L493) |  |
| `Cagri` | [Veritabani.cs:149](Services/Veritabani.cs#L149) |  |
| `CeviriSayac` | [Veritabani.cs:256](Services/Veritabani.cs#L256) |  |
| `Davet` | [Veritabani.cs:527](Services/Veritabani.cs#L527) |  |
| `DenemeBasvuru` | [Veritabani.cs:329](Services/Veritabani.cs#L329) | [Ileti](Services/Veritabani.cs#L449) |
| `EkCeviri` | [Veritabani.cs:297](Services/Veritabani.cs#L297) |  |
| `EskiSlug` | [Veritabani.cs:279](Services/Veritabani.cs#L279) |  |
| `IletiIzniKaydi` | [Veritabani.cs:450](Services/Veritabani.cs#L450) |  |
| `Isletme` | [Veritabani.cs:115](Services/Veritabani.cs#L115) | [Durum](Services/Veritabani.cs#L167), [KayitAnahtariOzet](Services/Veritabani.cs#L168), [KayitAnahtariSonu](Services/Veritabani.cs#L169), [DemoBitis](Services/Veritabani.cs#L191), [OzelAlan](Services/Veritabani.cs#L197), [OzelAlanAktif](Services/Veritabani.cs#L198), [Logo](Services/Veritabani.cs#L204), [Sablon](Services/Veritabani.cs#L210), [Renk](Services/Veritabani.cs#L211), [Kapak](Services/Veritabani.cs#L216), [Karsilama](Services/Veritabani.cs#L217), [OzelAlanDurum](Services/Veritabani.cs#L231), [OzelAlanMesaj](Services/Veritabani.cs#L232), [OzelAlanSira](Services/Veritabani.cs#L233), [OzelAlanDeneme](Services/Veritabani.cs#L234), [OzelAlanBaslangic](Services/Veritabani.cs#L235), [OzelAlanPlesk](Services/Veritabani.cs#L241), [CagriAcik](Services/Veritabani.cs#L251), [GoogleYorum](Services/Veritabani.cs#L292), [EkDiller](Services/Veritabani.cs#L293), [Bitis](Services/Veritabani.cs#L294), [Deneme](Services/Veritabani.cs#L295), [Telefon](Services/Veritabani.cs#L296), [Iletisim](Services/Veritabani.cs#L344), [KapakVideo](Services/Veritabani.cs#L345), [KapakAfis](Services/Veritabani.cs#L346), [KapakKategori](Services/Veritabani.cs#L347), [SiparisAcik](Services/Veritabani.cs#L377), [OzelRenk](Services/Veritabani.cs#L422), [Yazi](Services/Veritabani.cs#L423), [WebhookAdres](Services/Veritabani.cs#L491), [WebhookGizli](Services/Veritabani.cs#L492), [Ingilizce](Services/Veritabani.cs#L557), [KarsilamaEn](Services/Veritabani.cs#L558) |
| `IsletmeUye` | [Veritabani.cs:510](Services/Veritabani.cs#L510) |  |
| `Kampanya` | [Veritabani.cs:540](Services/Veritabani.cs#L540) |  |
| `Kategori` | [Veritabani.cs:132](Services/Veritabani.cs#L132) | [Saat](Services/Veritabani.cs#L354), [DisKod](Services/Veritabani.cs#L490), [AdEn](Services/Veritabani.cs#L556) |
| `Kullanici` | [Veritabani.cs:170](Services/Veritabani.cs#L170) | [SifirlamaOzet](Services/Veritabani.cs#L245), [SifirlamaSonu](Services/Veritabani.cs#L246), [SifreTalebi](Services/Veritabani.cs#L266), [Ileti](Services/Veritabani.cs#L446), [IletiTarih](Services/Veritabani.cs#L447), [IletiKaynak](Services/Veritabani.cs#L448), [Telefon](Services/Veritabani.cs#L464) |
| `Kupon` | [Veritabani.cs:405](Services/Veritabani.cs#L405) |  |
| `Masa` | [Veritabani.cs:124](Services/Veritabani.cs#L124) |  |
| `OdemeBildirimi` | [Veritabani.cs:359](Services/Veritabani.cs#L359) | [Kupon](Services/Veritabani.cs#L416), [Indirim](Services/Veritabani.cs#L417) |
| `Olay` | [Veritabani.cs:313](Services/Veritabani.cs#L313) |  |
| `Siparis` | [Veritabani.cs:378](Services/Veritabani.cs#L378) |  |
| `SiparisKalem` | [Veritabani.cs:390](Services/Veritabani.cs#L390) |  |
| `SistemAyari` | [Veritabani.cs:321](Services/Veritabani.cs#L321) |  |
| `SiteIcerik` | [Veritabani.cs:223](Services/Veritabani.cs#L223) |  |
| `SmsKod` | [Veritabani.cs:466](Services/Veritabani.cs#L466) |  |
| `Urun` | [Veritabani.cs:138](Services/Veritabani.cs#L138) | [Gorsel](Services/Veritabani.cs#L205), [Kalori](Services/Veritabani.cs#L352), [Oneri](Services/Veritabani.cs#L353), [GorselKaynak](Services/Veritabani.cs#L428), [DisKod](Services/Veritabani.cs#L489), [TukendiGun](Services/Veritabani.cs#L506), [Alerjen](Services/Veritabani.cs#L552), [Secenek](Services/Veritabani.cs#L553), [AdEn](Services/Veritabani.cs#L554), [AciklamaEn](Services/Veritabani.cs#L555) |
| `Yonetici` | [Veritabani.cs:181](Services/Veritabani.cs#L181) | [Eposta](Services/Veritabani.cs#L271) |
| `Ziyaret` | [Veritabani.cs:305](Services/Veritabani.cs#L305) |  |

<!-- /otomatik -->

</details>

<details>
<summary><b>Kayıtların alanları</b></summary>

<!-- otomatik:veri Services Api -->

| Kayıt | Ne tutar | Yeri | Alanlar |
|---|---|---|---|
| **CagriIstegi** |  | [CagriApi.cs:18](Api/CagriApi.cs#L18) | Isletme, Masa, Tur |
| **StokIstegi** |  | [EntegrasyonApi.cs:25](Api/EntegrasyonApi.cs#L25) | Urunler |
| **DurumIstegi** |  | [EntegrasyonApi.cs:26](Api/EntegrasyonApi.cs#L26) | Durum |
| **OlayIstegi** |  | [OlayApi.cs:13](Api/OlayApi.cs#L13) | I, T, U |
| **SiparisIstegi** |  | [SiparisApi.cs:14](Api/SiparisApi.cs#L14) | Isletme, Masa, Kalemler, Not |
| **OzelAlanBilgisi** |  | [AlanAdlari.cs:8](Services/AlanAdlari.cs#L8) | Alan, Aktif |
| **AlanAdlari** | Müşterinin kendi alan adı. İstek hangi adresle gelirse gelsin veri aynı veritabanından okunur: menu.ornekkafe.com/ → /ornek-kafe menu.ornekkafe.com/m/… → /ornek-kafe/m/… menu.ornekkafe.com/garson → /garson/ornek-kafe… | [AlanAdlari.cs:17](Services/AlanAdlari.cs#L17) | [AnaAlan](Services/AlanAdlari.cs#L19) |
| **DnsKaydi** | Firmanın alan adı firmasına açtıracağı DNS kaydı. | [AlanAdlari.cs:117](Services/AlanAdlari.cs#L117) | Tur, Ad, Deger, Kok |
| **AlanKurulumDurumu** |  | [AlanKurulumu.cs:17](Services/AlanKurulumu.cs#L17) | Alan, Aktif, Adim, Mesaj |
| **AltMenu** | Ayrı menü: işletmenin seçtiği kategorilerden oluşan, kendi adresi ve QR'ı olan menü. | [AltMenu.cs:4](Services/AltMenu.cs#L4) | Id, IsletmeId, Ad, Kod, Kategoriler |
| **Cagri** |  | [CagriServisi.cs:20](Services/CagriServisi.cs#L20) | Id, Masa, Tur, Durum, Olusturma, Guncelleme |
| **Olusturuldu** |  | [CagriServisi.cs:24](Services/CagriServisi.cs#L24) | Cagri |
| **ZatenVar** | Aynı masada aynı türde açık çağrı zaten var; yenisi açılmaz, o döner. | [CagriServisi.cs:26](Services/CagriServisi.cs#L26) | Cagri |
| **Bekle** |  | [CagriServisi.cs:27](Services/CagriServisi.cs#L27) | Saniye |
| **IsletmeKapali** |  | [CagriServisi.cs:28](Services/CagriServisi.cs#L28) | db, zaman |
| **EkCeviriServisi** | İşletmenin seçtiği ek dillere (Arapça, Rusça…) otomatik çeviri. İngilizceden tamamen ayrıdır: EkCeviri tablosuna yazar, ∗En sütunlarına ve elle girilmiş İngilizceye dokunmaz. Her çeviri, çevrildiği andaki Türkçe… | [EkCeviriServisi.cs:19](Services/EkCeviriServisi.cs#L19) | [Hazir](Services/EkCeviriServisi.cs#L24) |
| **EkipUyesi** |  | [Ekip.cs:5](Services/Ekip.cs#L5) | KullaniciId, AdSoyad, Eposta, Rol, SonGiris |
| **UyeIsletmesi** |  | [Ekip.cs:6](Services/Ekip.cs#L6) | IsletmeId, Ad, Slug, Rol |
| **EkipDaveti** |  | [Ekip.cs:7](Services/Ekip.cs#L7) | Id, Eposta, Rol, Son |
| **DavetBilgisi** |  | [Ekip.cs:8](Services/Ekip.cs#L8) | Id, IsletmeId, IsletmeAdi, Eposta, Rol, HesapVar |
| **ApiAnahtarKaydi** |  | [Entegrasyon.cs:13](Services/Entegrasyon.cs#L13) | Id, Ad, Onek, Olusturma, SonKullanim |
| **SenkronKategori** |  | [Entegrasyon.cs:15](Services/Entegrasyon.cs#L15) | Kod, Ad |
| **SenkronSecenek** |  | [Entegrasyon.cs:16](Services/Entegrasyon.cs#L16) | Ad, Fiyat |
| **SenkronUrun** |  | [Entegrasyon.cs:17](Services/Entegrasyon.cs#L17) | Kod, Kategori, Ad, Fiyat, Aciklama, Gorunur, Tukendi, Secenekler |
| **SenkronIstegi** |  | [Entegrasyon.cs:19](Services/Entegrasyon.cs#L19) | Kategoriler, Urunler, EksikleriGizle |
| **SenkronSonucu** |  | [Entegrasyon.cs:20](Services/Entegrasyon.cs#L20) | Eklenen, Guncellenen, Gizlenen, YeniKategori |
| **UrunGuncelleme** |  | [Entegrasyon.cs:21](Services/Entegrasyon.cs#L21) | Fiyat, Gorunur, Tukendi |
| **StokSatiri** |  | [Entegrasyon.cs:22](Services/Entegrasyon.cs#L22) | Kod, Tukendi |
| **EntegrasyonUrun** |  | [Entegrasyon.cs:24](Services/Entegrasyon.cs#L24) | Id, Kod, KategoriId, Ad, Aciklama, Fiyat, Gorunur, Tukendi, Secenekler |
| **EntegrasyonKategori** |  | [Entegrasyon.cs:26](Services/Entegrasyon.cs#L26) | Id, Kod, Ad, Urunler |
| **EntegrasyonKalemi** |  | [Entegrasyon.cs:27](Services/Entegrasyon.cs#L27) | UrunId, UrunKod, Ad, Secenek, Adet, BirimFiyat |
| **EntegrasyonSiparisi** |  | [Entegrasyon.cs:28](Services/Entegrasyon.cs#L28) | Id, Masa, Durum, Not, Toplam, Olusturma, Guncelleme, Kalemler |
| **EntegrasyonCagrisi** |  | [Entegrasyon.cs:30](Services/Entegrasyon.cs#L30) | Id, Masa, Tur, Durum, Olusturma, Guncelleme |
| **SonDurum** |  | [Entegrasyon.cs:475](Services/Entegrasyon.cs#L475) | Zaman, Basarili, Mesaj, [Bekleme](Services/Entegrasyon.cs#L481) |
| **Degerler** |  | [Eposta.cs:14](Services/Eposta.cs#L14) | Sunucu, Port, Kullanici, Sifre, GonderenAd, [Hazir](Services/Eposta.cs#L20) |
| **SmtpGonderici** | SMTP ile e-posta gönderir (Plesk posta kutusu, Gmail uygulama şifresi vb.). | [Eposta.cs:74](Services/Eposta.cs#L74) | [Hazir](Services/Eposta.cs#L76) |
| **SistemEpostalari** | Sistem e-postalarını hazırlayıp arka planda gönderir (istek beklemez; hata kayda düşer). | [Eposta.cs:234](Services/Eposta.cs#L234) | [Hazir](Services/Eposta.cs#L236) |
| **GoogleGirisi** | "Google ile giriş": yönetici Google Cloud'da OAuth istemcisi açıp Client ID ve gizli anahtarı Yönetim → Google ile giriş'e girince giriş sayfasında düğme çıkar. Yalnız kayıtlı e-postayla eşleşen hesaba girer; yeni… | [GoogleGirisi.cs:13](Services/GoogleGirisi.cs#L13) | [IstemciId](Services/GoogleGirisi.cs#L18), [Hazir](Services/GoogleGirisi.cs#L20), [DonusAdresi](Services/GoogleGirisi.cs#L21) |
| **HavuzGorseli** | Havuzdaki bir fotoğraf: wwwroot/img/havuz/….webp. | [GorselHavuzu.cs:7](Services/GorselHavuzu.cs#L7) | Kod, Ad, Etiket, Yazar, Lisans, Kaynak, [Adres](Services/GorselHavuzu.cs#L9), [KaynakSatiri](Services/GorselHavuzu.cs#L11), [Etiketler](Services/GorselHavuzu.cs#L12) |
| **GorselHavuzu** | Hazır görsel havuzu: fotoğrafı olmayan ürüne tek dokunuşla lisanslı (Wikimedia Commons, CC0 / CC BY / CC BY-SA) yemek fotoğrafı. Liste wwwroot/img/havuz/havuz.json'dadır; seçilen dosya işletmenin görsel deposuna… | [GorselHavuzu.cs:19](Services/GorselHavuzu.cs#L19) | [Tumu](Services/GorselHavuzu.cs#L23) |
| **HazirMenu** |  | [HazirMenuler.cs:10](Services/HazirMenuler.cs#L10) | Kod, Ad, Simge, Liste |
| **IsletmeSatiri** |  | [HesapDeposu.cs:13](Services/HesapDeposu.cs#L13) | Id, Slug, Ad, Durum, Eposta, AdSoyad, Olusturma, AnahtarSonu, SonGiris, Bitis, Deneme, Telefon |
| **Kullanici** |  | [HesapDeposu.cs:15](Services/HesapDeposu.cs#L15) | Id, IsletmeId, AdSoyad, Eposta, Damga |
| **Basarili** |  | [HesapDeposu.cs:19](Services/HesapDeposu.cs#L19) | Kullanici |
| **Hatali** |  | [HesapDeposu.cs:20](Services/HesapDeposu.cs#L20) | Mesaj, AnahtarHatasi |
| **SifreTalebi** |  | [HesapDeposu.cs:209](Services/HesapDeposu.cs#L209) | IsletmeId, IsletmeAd, Eposta, Zaman |
| **DenemeBasvurusu** |  | [HesapDeposu.cs:492](Services/HesapDeposu.cs#L492) | IsletmeAdi, AdSoyad, Eposta, Telefon, Ileti |
| **BasvuruSonucu** | Başvuru sonucu: e-posta kayıtlıysa Kod null, KayitliHesap true (sayfa yine "e-postanızı kontrol edin" der). | [HesapDeposu.cs:495](Services/HesapDeposu.cs#L495) | Hata, Kod, KayitliHesap, Eposta, AdSoyad |
| **IletisimBilgisi** | İşletmenin menüde görünen iletişim ve sosyal medya bilgileri (Isletme.Iletisim sütununda JSON). Boş alanın düğmesi menüde hiç çıkmaz. Değerler kaydedilirken temizlenir: Instagram yalnızca kullanıcı adı, numaralar… | [Iletisim.cs:12](Services/Iletisim.cs#L12) | Instagram, Whatsapp, Telefon, Harita, WifiAd, WifiSifre, Rezervasyon, WifiAdSiniri, [Dolu](Services/Iletisim.cs#L26), [RezervasyonVar](Services/Iletisim.cs#L29), [InstagramAdresi](Services/Iletisim.cs#L31), [WhatsappAdresi](Services/Iletisim.cs#L32), [TelefonAdresi](Services/Iletisim.cs#L33) |
| **GunSayisi** |  | [Istatistik.cs:5](Services/Istatistik.cs#L5) | Gun, Sayi |
| **UrunSayisi** |  | [Istatistik.cs:6](Services/Istatistik.cs#L6) | Id, Ad, Sayi |
| **IstatistikRaporu** | İşletmenin panelinde gösterilen menü istatistikleri (son 30 gün). | [Istatistik.cs:9](Services/Istatistik.cs#L9) | Bugun, Son7, Son30, Masadan30, Gunler, Saatler, EnCokBakilan, YorumTiklama30, Cagri30, 0, [YogunSaat](Services/Istatistik.cs#L14) |
| **KampanyaDuyurusu** | Sitede / panelde gösterilecek kampanya duyurusu (hazır, geçerli kuponla). | [KampanyaDuyurusu.cs:4](Services/KampanyaDuyurusu.cs#L4) | Bicimler, Baslik, Metin, Kod, KuponAciklama, SonGun, DugmeMetni, DugmeAdresi, Surum |
| **Ayar** |  | [KampanyaDuyurusu.cs:20](Services/KampanyaDuyurusu.cs#L20) | Acik, Bicim, Yer, Baslik, Metin, Kod, DugmeMetni, DugmeAdresi, Surum |
| **Marka** | Platformun marka ayarları: logo, marka adı ve güncelleme (bakım) sayfası metinleri. | [MarkaAyari.cs:7](Services/MarkaAyari.cs#L7) | [MarkaAdi](Services/MarkaAyari.cs#L9), [BakimBaslik](Services/MarkaAyari.cs#L10), [BakimMetin](Services/MarkaAyari.cs#L11) |
| **Isletme** |  | [MenuDeposu.cs:6](Services/MenuDeposu.cs#L6) | Id, Slug, Ad, GarsonAnahtari, Acilis, Kapanis, Durum, OzelAlan, Logo, Sablon, Renk, Kapak, Karsilama, Ingilizce, KarsilamaEn, CagriAcik, GoogleYorum, EkDiller, Bitis, Deneme, Iletisim, KapakVideo, KapakAfis, KapakKategori, OzelRenk, Yazi, [Aktif](Services/MenuDeposu.cs#L10), [EkDilListesi](Services/MenuDeposu.cs#L12), [Baglantilar](Services/MenuDeposu.cs#L15) |
| **Masa** |  | [MenuDeposu.cs:17](Services/MenuDeposu.cs#L17) | Id, IsletmeId, Ad, Anahtar |
| **MenuUrun** |  | [MenuDeposu.cs:18](Services/MenuDeposu.cs#L18) | Id, Ad, Aciklama, Fiyat, Rozet, Not, Gorsel, Alerjen, Secenek, AdEn, AciklamaEn, Kalori, Oneri, GorselKaynak, TukendiGun |
| **MenuKategori** |  | [MenuDeposu.cs:20](Services/MenuDeposu.cs#L20) | Id, Ad, Urunler, AdEn, Saat |
| **DilBilgisi** |  | [MenuDili.cs:7](Services/MenuDili.cs#L7) | Kod, Ad, Yerel, Sag |
| **AlerjenBilgisi** |  | [MenuEk.cs:5](Services/MenuEk.cs#L5) | Kod, Simge, Tr, En, Diyet |
| **Secenek** |  | [MenuEk.cs:6](Services/MenuEk.cs#L6) | Ad, Fiyat |
| **Kampanya** |  | [MenuEk.cs:7](Services/MenuEk.cs#L7) | Id, Baslik, Aciklama, Gorsel, Aktif, BaslikEn, AciklamaEn |
| **MenuOkuyucu** | Kâğıt menünün fotoğrafını ya da PDF'ini Claude ile okuyup Toplu ekle biçiminde listeye çevirir. Hiçbir şey doğrudan kaydedilmez: liste Toplu ekle kutusuna dolar, işletme kontrol edip kaydeder. Anahtar Yönetim →… | [MenuOkuyucu.cs:18](Services/MenuOkuyucu.cs#L18) | [Hazir](Services/MenuOkuyucu.cs#L86), [Adres](Services/MenuOkuyucu.cs#L89) |
| **OdemeBilgisi** | Paket fiyatları ve havale bilgileri (SistemAyari tablosu, Yönetim → Ödemeler). | [Odeme.cs:7](Services/Odeme.cs#L7) | Acik, Aylik, Yillik, Iban, Alici, Banka, Not, 0, [Hazir](Services/Odeme.cs#L10), [IbanGrupla](Services/Odeme.cs#L15) |
| **OdemeBildirimi** |  | [Odeme.cs:27](Services/Odeme.cs#L27) | Id, IsletmeId, Paket, Tutar, Gonderen, Not, Olusturma, Durum, Sonuc, Islem, IsletmeAdi, Slug, Kupon, Indirim |
| **Kupon** | İndirim kuponu (Yönetim → Ödemeler). Deger : yüzde (1–90) ya da kuruş. | [Odeme.cs:31](Services/Odeme.cs#L31) | Id, Kod, Tur, Deger, Paket, SonTarih, Sinir, Aktif, Kullanim, [Aciklama](Services/Odeme.cs#L33) |
| **Degerler** |  | [OtomatikCeviri.cs:16](Services/OtomatikCeviri.cs#L16) | AzureAnahtar, AzureBolge, MyMemoryAcik, MyMemoryEposta |
| **CeviriHttp** | Çeviri servislerinin ortak HTTP istemcisi. | [OtomatikCeviri.cs:63](Services/OtomatikCeviri.cs#L63) | Istemci |
| **AzureCevirmen** | Microsoft Azure Translator (ücretsiz F0 katmanı: ayda 2 milyon karakter). | [OtomatikCeviri.cs:97](Services/OtomatikCeviri.cs#L97) | [Adres](Services/OtomatikCeviri.cs#L100), [Hazir](Services/OtomatikCeviri.cs#L102) |
| **MyMemoryCevirmen** | MyMemory: anahtarsız ücretsiz çeviri (günde ~5.000 karakter; e-postayla ~50.000). Her metin ayrı istekle gider. | [OtomatikCeviri.cs:165](Services/OtomatikCeviri.cs#L165) | [Adres](Services/OtomatikCeviri.cs#L170), [Hazir](Services/OtomatikCeviri.cs#L172) |
| **CeviriZinciri** | Servisleri sırayla dener: Azure → MyMemory → (anahtarı varsa) Claude. Sınırı dolan ya da hata veren servis bir süre atlanır; bir servisin çeviremediğini sonraki tamamlar. | [OtomatikCeviri.cs:285](Services/OtomatikCeviri.cs#L285) | [Hazir](Services/OtomatikCeviri.cs#L289), [SonServis](Services/OtomatikCeviri.cs#L292) |
| **PanelUrun** |  | [PanelDeposu.cs:6](Services/PanelDeposu.cs#L6) | Id, KategoriId, Ad, Aciklama, Fiyat, Rozet, Not, Gorunur, Gorsel, Alerjen, Secenek, AdEn, AciklamaEn, TukendiGun |
| **PanelKategori** |  | [PanelDeposu.cs:8](Services/PanelDeposu.cs#L8) | Id, Ad, Urunler, AdEn, Saat |
| **UrunEki** | Ürünün ek bilgileri: kalori ve "yanında iyi gider" önerileri. | [PanelDeposu.cs:10](Services/PanelDeposu.cs#L10) | Kalori, Oneriler |
| **UrunBilgisi** |  | [PanelDeposu.cs:11](Services/PanelDeposu.cs#L11) | Ad, Aciklama, Fiyat, Rozet, Not, Gorunur, KategoriId, Alerjen, Secenek, AdEn, AciklamaEn |
| **KampanyaBilgisi** |  | [PanelDeposu.cs:13](Services/PanelDeposu.cs#L13) | Baslik, Aciklama, Aktif, BaslikEn, AciklamaEn |
| **PleskBilgi** | Plesk bağlantısı. İki tür hesap: - "rest": Plesk yöneticisi (admin). Şifre saklanmaz; bir kez API anahtarı alınır. - "xml": bayi (reseller) ya da müşteri hesabı. Plesk'in XML API'si anahtar vermediği için şifre… | [Plesk.cs:24](Services/Plesk.cs#L24) | Adres, Anahtar, Site, AltAlanKoku, Eposta, Tur, Kullanici, Sifre, SiteId, KokId, [Xml](Services/Plesk.cs#L27) |
| **PleskAyari** |  | [Plesk.cs:31](Services/Plesk.cs#L31) | [Hazir](Services/Plesk.cs#L43) |
| **PleskKomutSonucu** |  | [Plesk.cs:53](Services/Plesk.cs#L53) | Basarili, Cikti |
| **PleskHatasi** | Yöneticiye gösterilecek Türkçe açıklamalı Plesk hatası. | [Plesk.cs:56](Services/Plesk.cs#L56) | [Ulasilamadi](Services/Plesk.cs#L59) |
| **PleskIstemcisi** | Plesk REST API (/api/v2, yönetici) ve XML API (/enterprise/control/agent.php, bayi/müşteri). | [Plesk.cs:76](Services/Plesk.cs#L76) | [Code](Services/Plesk.cs#L344), [Stdout](Services/Plesk.cs#L345), [Stderr](Services/Plesk.cs#L346) |
| **SepetSatiri** | Misafirin sepetindeki bir satır (istemciden gelir; fiyat sunucuda veritabanından okunur). | [SiparisServisi.cs:21](Services/SiparisServisi.cs#L21) | Urun, Secenek, Adet |
| **SiparisKalemi** |  | [SiparisServisi.cs:23](Services/SiparisServisi.cs#L23) | Ad, Secenek, Adet, BirimFiyat, KategoriId, [Tutar](Services/SiparisServisi.cs#L25) |
| **Siparis** |  | [SiparisServisi.cs:28](Services/SiparisServisi.cs#L28) | Id, Masa, Durum, Not, Toplam, Olusturma, Guncelleme, Kalemler |
| **Olusturuldu** |  | [SiparisServisi.cs:32](Services/SiparisServisi.cs#L32) | Siparis |
| **Gecersiz** |  | [SiparisServisi.cs:33](Services/SiparisServisi.cs#L33) | Mesaj |
| **Bekle** |  | [SiparisServisi.cs:34](Services/SiparisServisi.cs#L34) | Saniye |
| **Kapali** |  | [SiparisServisi.cs:35](Services/SiparisServisi.cs#L35) | Mesaj |
| **GunlukSiparisOzeti** |  | [SiparisServisi.cs:38](Services/SiparisServisi.cs#L38) | Adet, Ciro, Ad, Adet, Tutar, EnCokSatan |
| **SistemAyarlari** | Yönetimden değiştirilen genel ayarlar (SistemAyari tablosu). Hepsi varsayılan olarak kapalıdır. | [SistemAyarlari.cs:4](Services/SistemAyarlari.cs#L4) | [DenemeAcik](Services/SistemAyarlari.cs#L9), [DenemeGunu](Services/SistemAyarlari.cs#L11) |
| **SiteBaglanti** |  | [Site.cs:13](Services/Site.cs#L13) | [Metin](Services/Site.cs#L15), [Adres](Services/Site.cs#L16), [Stil](Services/Site.cs#L18) |
| **SiteOge** |  | [Site.cs:21](Services/Site.cs#L21) | [Baslik](Services/Site.cs#L23), [Metin](Services/Site.cs#L24), [Fiyat](Services/Site.cs#L26), [Donem](Services/Site.cs#L27), [OneCikan](Services/Site.cs#L28), [Simge](Services/Site.cs#L30) |
| **SiteBolum** |  | [Site.cs:33](Services/Site.cs#L33) | [Kimlik](Services/Site.cs#L35), [Tur](Services/Site.cs#L36), [Gorunur](Services/Site.cs#L37), [Capa](Services/Site.cs#L39), [Rozet](Services/Site.cs#L40), [Baslik](Services/Site.cs#L41), [Aciklama](Services/Site.cs#L42), [Gorsel](Services/Site.cs#L43), [Demo](Services/Site.cs#L45), [Yon](Services/Site.cs#L47), [Dugmeler](Services/Site.cs#L48), [Ogeler](Services/Site.cs#L49) |
| **SiteIcerigi** |  | [Site.cs:52](Services/Site.cs#L52) | [MarkaAd](Services/Site.cs#L54), [MarkaAlt](Services/Site.cs#L55), [Logo](Services/Site.cs#L56), [Renk](Services/Site.cs#L57), [SeoBaslik](Services/Site.cs#L58), [SeoAciklama](Services/Site.cs#L59), [UstBaglantilar](Services/Site.cs#L60), [Bolumler](Services/Site.cs#L61), [AltMetin](Services/Site.cs#L62), [AltBaglantilar](Services/Site.cs#L63), [Whatsapp](Services/Site.cs#L66), [WhatsappMesaji](Services/Site.cs#L67), [WhatsappDugmesi](Services/Site.cs#L68), [Telefon](Services/Site.cs#L69), [Eposta](Services/Site.cs#L70), [Adres](Services/Site.cs#L71), [VeriSorumlusu](Services/Site.cs#L73), [KvkkEposta](Services/Site.cs#L76), [KvkkAdres](Services/Site.cs#L77), [GoogleDogrulama](Services/Site.cs#L80), [Sayfalar](Services/Site.cs#L83), [SayfaSurumu](Services/Site.cs#L86) |
| **SiteSayfasi** | Arama motorları için ayrı sayfa (ör. /rehber/restoran-qr-menu). Üst menü ve alt bilgi ana sayfadan gelir. | [Site.cs:90](Services/Site.cs#L90) | [Adres](Services/Site.cs#L92), [Gorunur](Services/Site.cs#L93), [Ad](Services/Site.cs#L95), [SeoBaslik](Services/Site.cs#L96), [SeoAciklama](Services/Site.cs#L97), [Bolumler](Services/Site.cs#L98) |
| **BolumTuru** |  | [Site.cs:101](Services/Site.cs#L101) | Kod, Ad, Aciklama, Ogeler, Gorsel, OgeAdi |
| **Tasarim** |  | [SiteVitrini.cs:6](Services/SiteVitrini.cs#L6) | Kod, Ad, Kime |
| **IzinliKisi** | Kampanya/tanıtım e-postasına izin veren işletme kullanıcısı. | [Tanitim.cs:6](Services/Tanitim.cs#L6) | Id, AdSoyad, Eposta, IsletmeAdi, Tarih, Kaynak |
| **TanitimGonderimi** | Yönetimden toplu tanıtım e-postası: arka planda, saniyede bir, tek seferde bir gönderim. | [Tanitim.cs:91](Services/Tanitim.cs#L91) | [Toplam](Services/Tanitim.cs#L94), [Gonderilen](Services/Tanitim.cs#L95), [Hatali](Services/Tanitim.cs#L96), [SonKonu](Services/Tanitim.cs#L97), [Calisiyor](Services/Tanitim.cs#L98) |
| **SmsAyari** | SMS sağlayıcı ayarı (Yönetim → SMS). Şifre veri koruma anahtarıyla şifrelenip saklanır, sayfada gösterilmez. | [TelefonGirisi.cs:8](Services/TelefonGirisi.cs#L8) | [Kullanici](Services/TelefonGirisi.cs#L13), [Baslik](Services/TelefonGirisi.cs#L14), [GunlukSinir](Services/TelefonGirisi.cs#L15), [Hazir](Services/TelefonGirisi.cs#L25) |
| **NetgsmGonderici** | Netgsm (api.netgsm.com.tr): kullanıcı kodu + API şifresi + onaylı gönderici adı. | [TelefonGirisi.cs:64](Services/TelefonGirisi.cs#L64) | [Hazir](Services/TelefonGirisi.cs#L67) |
| **TelefonGirisi** | İşletme sahibinin kayıtlı (doğrulanmış) cep telefonuyla SMS koduyla girişi. Kodlar 6 hane, 5 dk geçerli, en çok 5 deneme; veritabanında yalnız özeti durur. Kötüye kullanıma karşı: numara başına 60 sn bekleme ve… | [TelefonGirisi.cs:110](Services/TelefonGirisi.cs#L110) | [Hazir](Services/TelefonGirisi.cs#L116) |
| **SablonBilgisi** |  | [Tema.cs:3](Services/Tema.cs#L3) | Kod, Ad, Aciklama |
| **RenkBilgisi** |  | [Tema.cs:4](Services/Tema.cs#L4) | Kod, Ad, Ornek |
| **YaziBilgisi** |  | [Tema.cs:5](Services/Tema.cs#L5) | Kod, Ad, Aile |
| **TopluUrun** | Toplu eklenecek bir ürün: adı, fiyatı (kuruş), açıklaması ve porsiyon seçenekleri. | [TopluMenu.cs:6](Services/TopluMenu.cs#L6) | Satir, Kategori, Ad, Fiyat, Aciklama, Secenekler |
| **UygulamaBilgisi** | Ana ekrana eklenebilen bir uygulama (PWA): adı, simgesi, açılış adresi ve kapsadığı sayfalar. | [Uygulama.cs:9](Services/Uygulama.cs#L9) | Kod, Ad, KisaAd, Slogan, Gorsel, Baslangic, Kapsam, Kimlik, Zemin, ManifestAdresi |
| **VeriYollari** | App_Data klasörü ve içindeki dosyaların yolları. | [Veritabani.cs:6](Services/Veritabani.cs#L6) | [Kok](Services/Veritabani.cs#L14), [VeritabaniDosyasi](Services/Veritabani.cs#L15), [DemoBaglantilariDosyasi](Services/Veritabani.cs#L16), [KurulumKoduDosyasi](Services/Veritabani.cs#L17), [SifirlamaKoduDosyasi](Services/Veritabani.cs#L18), [AnahtarKlasoru](Services/Veritabani.cs#L19), [GorselKlasoru](Services/Veritabani.cs#L20) |
| **YapayZekaAyari** | Claude API anahtarı. Yönetim panelinden girilir; diskte şifreli durur (koda, gite ya da kayda hiç yazılmaz). | [YapayZeka.cs:14](Services/YapayZeka.cs#L14) | [AnahtarVar](Services/YapayZeka.cs#L19) |
| **CeviriOgesi** | Çevrilecek tek metin: EnCok karakteri geçmemeli. | [YapayZeka.cs:41](Services/YapayZeka.cs#L41) | Kimlik, Metin, EnCok |
| **CeviriHatasi** | Kullanıcıya gösterilecek Türkçe açıklamayla biten çeviri hatası. | [YapayZeka.cs:45](Services/YapayZeka.cs#L45) | [Ara](Services/YapayZeka.cs#L47) |
| **ClaudeCevirmen** | Türkçe menü metinlerini Claude ile İngilizceye çevirir. | [YapayZeka.cs:62](Services/YapayZeka.cs#L62) | [Hazir](Services/YapayZeka.cs#L99), [Adres](Services/YapayZeka.cs#L102) |
| **EksikCeviri** | Bir işletmede İngilizcesi boş olan alanlar. | [YapayZeka.cs:195](Services/YapayZeka.cs#L195) | Urun, Kategori, Kampanya, Karsilama, [Toplam](Services/YapayZeka.cs#L197) |
| **CeviriSonucu** |  | [YapayZeka.cs:200](Services/YapayZeka.cs#L200) | Cevrilen, Kalan |
| **CeviriServisi** | "Hepsini çevir": İngilizcesi boş alanları toplar, parça parça çevirir ve yalnızca hâlâ boş olanlara yazar. Elle girilmiş çeviriye asla dokunmaz. | [YapayZeka.cs:206](Services/YapayZeka.cs#L206) | [Hazir](Services/YapayZeka.cs#L215) |
| **YedekAnligi** | Gece yedeği App_Data'yı site çalışırken FTP ile indirir; o sırada qrmenu.db, -wal ve -shm farklı anlarda kopyalanabildiği için tutarsız olabilir. Bu servis saatte bir veritabanının tutarlı bir kopyasını (VACUUM INTO)… | [YedekAnligi.cs:9](Services/YedekAnligi.cs#L9) | [Dosya](Services/YedekAnligi.cs#L13) |

<!-- /otomatik -->

</details>

<details>
<summary><b>Servisler ve API kodu</b></summary>

<!-- otomatik:siniflar Services Api -->

| Sınıf | Ne yapar | Yeri | İşlemleri |
|---|---|---|---|
| **CagriApi** | Misafir: POST /api/cagri … → çağrı aç GET /api/cagri/…?isletme=&masa= → durumunu sor Garson: GET /api/garson/…/cagrilar → açık + son kapanan çağrılar POST /api/garson/…/cagrilar/…/ilerle → bekliyor → yolda → tamam… | [CagriApi.cs:12](Api/CagriApi.cs#L12) | [MasaBul](Api/CagriApi.cs#L104), [GarsonDogrula](Api/CagriApi.cs#L109), [Hata](Api/CagriApi.cs#L117) |
| **EntegrasyonApi** | Kasa entegrasyonu (ÇevikPos vb.), sürüm 1. Kimlik: "Authorization: Bearer qrm_..." ya da "X-Api-Anahtari: qrm_...". Anahtar panelde (Entegrasyon) işletmeye özel üretilir; işletme anahtardan bulunur, adreste işletme… | [EntegrasyonApi.cs:20](Api/EntegrasyonApi.cs#L20) | [Esle](Api/EntegrasyonApi.cs#L38) |
| **GoogleGirisApi** | Google ile giriş uç noktaları (yalnız ana adreste; ayar yapılmadıysa 404). /giris/google → kayıtlı hesapla giriş; hesap yoksa ve ücretsiz deneme açıksa Google ile kayda geçer /giris/google?davet=KOD → ekip davetini… | [GoogleGirisApi.cs:11](Api/GoogleGirisApi.cs#L11) | [Esle](Api/GoogleGirisApi.cs#L17) |
| **OlayApi** | Misafir menüsünden gelen sayım olayları: POST /api/olay …. Yalnızca sayı tutulur; yanıt her zaman boştur (menü sonucu beklemez). | [OlayApi.cs:9](Api/OlayApi.cs#L9) |  |
| **SiparisApi** | Misafir: POST /api/siparis …), not } → sipariş ver GET /api/siparis/…?isletme=&masa= → durumunu sor Garson: POST /api/garson/…/siparisler/…/ilerle → yeni → hazırlanıyor → hazır → teslim POST… | [SiparisApi.cs:12](Api/SiparisApi.cs#L12) | [Disari](Api/SiparisApi.cs#L64) |
| **StilApi** | Özel marka rengi: GET /stil/renk/1a7f5a.css → .renk-ozel değişkenleri. Satır içi stil (CSP) yasak olduğu için renk ayrı, önbelleğe alınabilen bir dosya olarak verilir; aynı renk her zaman aynı içeriği üretir. | [StilApi.cs:9](Api/StilApi.cs#L9) | [Esle](Api/StilApi.cs#L11) |
| **AlanAdlari** | Müşterinin kendi alan adı. İstek hangi adresle gelirse gelsin veri aynı veritabanından okunur: menu.ornekkafe.com/ → /ornek-kafe menu.ornekkafe.com/m/… → /ornek-kafe/m/… menu.ornekkafe.com/garson → /garson/ornek-kafe… | [AlanAdlari.cs:17](Services/AlanAdlari.cs#L17) | [OnbellekTemizle](Services/AlanAdlari.cs#L25), [Slug](Services/AlanAdlari.cs#L28), [WwwYonlendirmesi](Services/AlanAdlari.cs#L46), [Bilgi](Services/AlanAdlari.cs#L54), [Kaydet](Services/AlanAdlari.cs#L65), [OnbellegiTemizle](Services/AlanAdlari.cs#L87), [YayinDurumu](Services/AlanAdlari.cs#L89), [DnsYonleniyorMu](Services/AlanAdlari.cs#L100), [WwwKaydi](Services/AlanAdlari.cs#L135), [KokMu](Services/AlanAdlari.cs#L138), [SunucuIp](Services/AlanAdlari.cs#L145), [Normalle](Services/AlanAdlari.cs#L159) |
| **AlanYonlendirme** | Alan adına göre yol yeniden yazma (UseRouting'den önce çalışır). | [AlanAdlari.cs:178](Services/AlanAdlari.cs#L178) | [Kullan](Services/AlanAdlari.cs#L182) |
| **AlanAdimi** | Otomatik alan adı kurulumunun adımları (Isletme.OzelAlanDurum). | [AlanKurulumu.cs:6](Services/AlanKurulumu.cs#L6) |  |
| **IAlanDenetci** | DNS ve HTTPS denetimi (testlerde sahtesi kullanılır). | [AlanKurulumu.cs:20](Services/AlanKurulumu.cs#L20) |  |
| **AlanDenetci** |  | [AlanKurulumu.cs:28](Services/AlanKurulumu.cs#L28) | [Dns](Services/AlanKurulumu.cs#L32), [Https](Services/AlanKurulumu.cs#L34) |
| **AlanKurulumu** | Firmanın alan adını baştan sona kendisi bağlar: Plesk takma adı → DNS → Let's Encrypt → https denetimi → yayına alma. Dosya kopyalanmaz: bütün firmalar aynı uygulamada çalışır, takma ad yalnızca adresi bu siteye… | [AlanKurulumu.cs:61](Services/AlanKurulumu.cs#L61) | [Baslat](Services/AlanKurulumu.cs#L69), [Durum](Services/AlanKurulumu.cs#L82), [BizEkledik](Services/AlanKurulumu.cs#L93), [TakmaAdSil](Services/AlanKurulumu.cs#L103), [ExecuteAsync](Services/AlanKurulumu.cs#L114), [Calistir](Services/AlanKurulumu.cs#L126) |
| **AltMenuDeposu** | "Paket servis menüsü", "Bar menüsü", "Kahvaltı" gibi ayrı QR'lar (Panel → Masalar ve QR → Ayrı menüler). | [AltMenu.cs:7](Services/AltMenu.cs#L7) | [Liste](Services/AltMenu.cs#L11), [Bul](Services/AltMenu.cs#L23), [Kaydet](Services/AltMenu.cs#L26), [Sil](Services/AltMenu.cs#L61) |
| **CagriTuru** |  | [CagriServisi.cs:5](Services/CagriServisi.cs#L5) | [GecerliMi](Services/CagriServisi.cs#L9) |
| **CagriServisi** | Garson / hesap çağrıları. Kurallar: • bir masada aynı türde aynı anda tek açık çağrı olur, • aynı masa aynı türde 60 sn içinde yeniden çağıramaz, • 10 dk içinde kapanmayan çağrı kendiliğinden düşer (zaman aşımı). | [CagriServisi.cs:37](Services/CagriServisi.cs#L37) | [Olustur](Services/CagriServisi.cs#L46), [Durum](Services/CagriServisi.cs#L83), [Liste](Services/CagriServisi.cs#L92), [Ilerle](Services/CagriServisi.cs#L104) |
| **Degisim** | Sipariş ve çağrı değişince bekleyen ekranlara anında haber verir. Ekran son gördüğü sürümle sorar; yeni bir şey yoksa istek açık bekler, değişiklik olduğu an yanıtlanır. Veri taşımaz: ekran asıl listeyi kendi ucundan… | [Degisim.cs:9](Services/Degisim.cs#L9) | [Yeni](Services/Degisim.cs#L19), [Isletme](Services/Degisim.cs#L25), [Masa](Services/Degisim.cs#L26), [Bildir](Services/Degisim.cs#L29), [Bekle](Services/Degisim.cs#L44) |
| **DemoPanel** | Herkese açık demo panel. Her ziyaretçiye Örnek Kafe'nin kendine ait bir kopyası açılır; istediği gibi oynar, çıkışta ya da en geç 2 saat sonra kopya silinir. Asıl Örnek Kafe hiç değişmez. Demo işletmelerin kısa adı… | [DemoPanel.cs:12](Services/DemoPanel.cs#L12) | [HakKullan](Services/DemoPanel.cs#L23), [Olustur](Services/DemoPanel.cs#L40), [Sil](Services/DemoPanel.cs#L115), [Temizle](Services/DemoPanel.cs#L123), [DemoMu](Services/DemoPanel.cs#L134) |
| **DemoTemizleyici** | Süresi dolan demoları ve hiçbir yerde kullanılmayan fotoğrafları 10 dakikada bir temizler. | [DemoPanel.cs:144](Services/DemoPanel.cs#L144) | [ExecuteAsync](Services/DemoPanel.cs#L146) |
| **DemoVeri** | Veritabanı boşsa "Örnek Kafe" demo işletmesini kurar (satışta gösterilecek canlı örnek). Masa ve garson ekranı bağlantıları App_Data/demo-baglantilar.txt dosyasına yazılır. | [DemoVeri.cs:9](Services/DemoVeri.cs#L9) | [GerekirseOlustur](Services/DemoVeri.cs#L15), [GorunumuGuncelle](Services/DemoVeri.cs#L90), [IcerikGuncelle](Services/DemoVeri.cs#L133), [GorselleriEkle](Services/DemoVeri.cs#L180), [Zenginlestir](Services/DemoVeri.cs#L272), [YeniGorseller](Services/DemoVeri.cs#L341), [Baglantilar](Services/DemoVeri.cs#L387) |
| **EkCeviriSozlugu** | Bir dilin menüdeki çevirileri: Türkçe metin değiştiyse eski çeviri gösterilmez, Türkçesi görünür. | [EkCeviriServisi.cs:6](Services/EkCeviriServisi.cs#L6) | [Ver](Services/EkCeviriServisi.cs#L10) |
| **EkCeviriServisi** | İşletmenin seçtiği ek dillere (Arapça, Rusça…) otomatik çeviri. İngilizceden tamamen ayrıdır: EkCeviri tablosuna yazar, ∗En sütunlarına ve elle girilmiş İngilizceye dokunmaz. Her çeviri, çevrildiği andaki Türkçe… | [EkCeviriServisi.cs:19](Services/EkCeviriServisi.cs#L19) | [Sozluk](Services/EkCeviriServisi.cs#L28), [Eksik](Services/EkCeviriServisi.cs#L35), [Cevir](Services/EkCeviriServisi.cs#L42) |
| **EkipDeposu** | Ekip ve şubeler. Roller: sahip her şeyi yönetir (ekip, paket ve ödeme dahil); müdür menü, fiyat, masa, sipariş, kampanya ve görünümü yönetir, paket/ödeme ve ekip sayfalarına giremez. Her işletmede en az bir sahip kalır. | [Ekip.cs:14](Services/Ekip.cs#L14) | [RolAdi](Services/Ekip.cs#L20), [RolGecerli](Services/Ekip.cs#L21), [Rol](Services/Ekip.cs#L26), [Uyeler](Services/Ekip.cs#L32), [Isletmeleri](Services/Ekip.cs#L49), [VarsayilanYap](Services/Ekip.cs#L65), [UyeEkle](Services/Ekip.cs#L72), [RolDegistir](Services/Ekip.cs#L81), [UyeCikar](Services/Ekip.cs#L98), [DavetOlustur](Services/Ekip.cs#L118), [Davetler](Services/Ekip.cs#L139), [DavetSil](Services/Ekip.cs#L152), [DavetBul](Services/Ekip.cs#L158), [DavetKabul](Services/Ekip.cs#L175), [DavetleHesapAc](Services/Ekip.cs#L190) |
| **EntegrasyonDeposu** | Kasa programı (ÇevikPos vb.) entegrasyonu: işletmeye özel API anahtarı, kasadan menü/fiyat/stok senkronu, kasanın masadan gelen sipariş ve çağrıları okuması. Ürün ve kategoriler kasadaki kodla (DisKod) eşlenir. | [Entegrasyon.cs:36](Services/Entegrasyon.cs#L36) | [Ozet](Services/Entegrasyon.cs#L44), [Anahtarlar](Services/Entegrasyon.cs#L48), [AnahtarOlustur](Services/Entegrasyon.cs#L59), [AnahtarSil](Services/Entegrasyon.cs#L73), [Dogrula](Services/Entegrasyon.cs#L80), [Webhook](Services/Entegrasyon.cs#L96), [AdresHatasi](Services/Entegrasyon.cs#L104), [WebhookKaydet](Services/Entegrasyon.cs#L117), [WebhookGizliYenile](Services/Entegrasyon.cs#L132), [Menu](Services/Entegrasyon.cs#L142), [Kurus](Services/Entegrasyon.cs#L166), [Senkron](Services/Entegrasyon.cs#L177), [UrunBul](Services/Entegrasyon.cs#L324), [UrunGuncelle](Services/Entegrasyon.cs#L328), [Stok](Services/Entegrasyon.cs#L342), [Siparisler](Services/Entegrasyon.cs#L365), [Siparis](Services/Entegrasyon.cs#L389), [SiparisDurumu_](Services/Entegrasyon.cs#L394), [Cagrilar](Services/Entegrasyon.cs#L407), [CagriKapat](Services/Entegrasyon.cs#L421) |
| **EntegrasyonJson** | API ve webhook'un ortak JSON biçimi (fiyatlar TL, zamanlar UTC Unix ms). | [Entegrasyon.cs:445](Services/Entegrasyon.cs#L445) | [Tl](Services/Entegrasyon.cs#L447), [Urun](Services/Entegrasyon.cs#L449), [Siparis](Services/Entegrasyon.cs#L455), [Cagri](Services/Entegrasyon.cs#L464) |
| **WebhookGonderici** | Yeni sipariş ve çağrıyı işletmenin webhook adresine imzalı POST ile iletir (arka planda, 3 deneme). Gövde HMAC-SHA256 ile imzalanır: "X-QrMenu-Imza: sha256=&lt;hex>". Yerel ağ adreslerine bağlanılmaz. Webhook… | [Entegrasyon.cs:473](Services/Entegrasyon.cs#L473) | [SiparisYeni](Services/Entegrasyon.cs#L493), [CagriYeni](Services/Entegrasyon.cs#L494), [Son](Services/Entegrasyon.cs#L495), [ExecuteAsync](Services/Entegrasyon.cs#L497), [Dene](Services/Entegrasyon.cs#L528), [Imza](Services/Entegrasyon.cs#L539), [IzinliMi](Services/Entegrasyon.cs#L564) |
| **EpostaAyari** | Gönderen e-posta hesabı (ör. noreply@cevikpos.com). Yönetim panelinden girilir; şifre diskte şifreli durur ve bir daha gösterilmez. | [Eposta.cs:12](Services/Eposta.cs#L12) | [Kaydet](Services/Eposta.cs#L35), [Sil](Services/Eposta.cs#L57) |
| **SmtpGonderici** | SMTP ile e-posta gönderir (Plesk posta kutusu, Gmail uygulama şifresi vb.). | [Eposta.cs:74](Services/Eposta.cs#L74) | [Gonder](Services/Eposta.cs#L78) |
| **EpostaSablonu** | Tüm sistem e-postalarının ortak görünümü: üstte marka, beyaz kart, turuncu düğme, altta küçük not. E-posta istemcileri için tablo düzeni ve satır içi stil (Gmail, Outlook, iOS Mail). | [Eposta.cs:127](Services/Eposta.cs#L127) | [Html](Services/Eposta.cs#L134) |
| **SifreEpostasi** | Şifre e-postaları: yenileme bağlantısı ve "şifreniz değişti" bildirimi. | [Eposta.cs:185](Services/Eposta.cs#L185) | [Olustur](Services/Eposta.cs#L190), [Degisti](Services/Eposta.cs#L214) |
| **SistemEpostalari** | Sistem e-postalarını hazırlayıp arka planda gönderir (istek beklemez; hata kayda düşer). | [Eposta.cs:234](Services/Eposta.cs#L234) | [SifreBaglantisi](Services/Eposta.cs#L249), [SifreDegisti](Services/Eposta.cs#L252), [DenemeOnayi](Services/Eposta.cs#L260), [HesapZatenVar](Services/Eposta.cs#L274), [YoneticiKodu](Services/Eposta.cs#L282), [OdemeBildirildi](Services/Eposta.cs#L289), [OdemeOnaylandi](Services/Eposta.cs#L301), [EkipDaveti](Services/Eposta.cs#L312), [Tanitim](Services/Eposta.cs#L325), [Deneme](Services/Eposta.cs#L336) |
| **GoogleGirisi** | "Google ile giriş": yönetici Google Cloud'da OAuth istemcisi açıp Client ID ve gizli anahtarı Yönetim → Google ile giriş'e girince giriş sayfasında düğme çıkar. Yalnız kayıtlı e-postayla eşleşen hesaba girer; yeni… | [GoogleGirisi.cs:13](Services/GoogleGirisi.cs#L13) | [Kaydet](Services/GoogleGirisi.cs#L23), [DurumUret](Services/GoogleGirisi.cs#L35), [YetkiAdresi](Services/GoogleGirisi.cs#L37), [EpostaAl](Services/GoogleGirisi.cs#L42), [BilgiAl](Services/GoogleGirisi.cs#L45), [KimliktenAd](Services/GoogleGirisi.cs#L70), [KimliktenEposta](Services/GoogleGirisi.cs#L83) |
| **GorselDeposu** | Logo ve ürün fotoğrafları. Fotoğraf tarayıcıda küçültülüp gelir (panel.js); sunucu yalnızca gerçekten JPEG / PNG / WebP olduğunu ve boyutunu denetler, rastgele adla App_Data/gorseller'e yazar. Dosya adı her yüklemede… | [GorselDeposu.cs:13](Services/GorselDeposu.cs#L13) | [Kaydet](Services/GorselDeposu.cs#L21), [VideoKaydet](Services/GorselDeposu.cs#L43), [VideoUzantisi](Services/GorselDeposu.cs#L61), [IceAktar](Services/GorselDeposu.cs#L67), [Bul](Services/GorselDeposu.cs#L77), [Temizle](Services/GorselDeposu.cs#L87), [Uzanti](Services/GorselDeposu.cs#L126), [GecerliAd](Services/GorselDeposu.cs#L139), [VideoMu](Services/GorselDeposu.cs#L141) |
| **HavuzGorseli** | Havuzdaki bir fotoğraf: wwwroot/img/havuz/….webp. | [GorselHavuzu.cs:7](Services/GorselHavuzu.cs#L7) |  |
| **GorselHavuzu** | Hazır görsel havuzu: fotoğrafı olmayan ürüne tek dokunuşla lisanslı (Wikimedia Commons, CC0 / CC BY / CC BY-SA) yemek fotoğrafı. Liste wwwroot/img/havuz/havuz.json'dadır; seçilen dosya işletmenin görsel deposuna… | [GorselHavuzu.cs:19](Services/GorselHavuzu.cs#L19) | [Bul](Services/GorselHavuzu.cs#L37), [Oku](Services/GorselHavuzu.cs#L39), [Oner](Services/GorselHavuzu.cs#L42) |
| **Gorunum** | Panellerde ortak metin biçimleri. | [Gorunum.cs:4](Services/Gorunum.cs#L4) | [Tarih](Services/Gorunum.cs#L11), [DurumAdi](Services/Gorunum.cs#L14), [MasaEtiketi](Services/Gorunum.cs#L23), [TamAdres](Services/Gorunum.cs#L26), [MenuAdresi](Services/Gorunum.cs#L29), [MasaAdresi](Services/Gorunum.cs#L34), [AltMenuAdresi](Services/Gorunum.cs#L37), [GarsonAdresi](Services/Gorunum.cs#L40) |
| **HazirMenuler** | Sektöre göre hazır örnek menüler (Toplu ekle biçiminde, bkz. TopluMenu). İşletme birini seçince liste Toplu ekle kutusuna dolar; fiyatları ve ürünleri düzenleyip kaydeder. Fiyatlar yalnızca başlangıç önerisidir. | [HazirMenuler.cs:8](Services/HazirMenuler.cs#L8) |  |
| **HesapDeposu** | Hesaplar: tek yönetici (sen) ve işletme kullanıcıları. Akış: yönetici işletmeyi açar → sistem tek kullanımlık kayıt anahtarı üretir (14 gün geçerli) → işletme sahibi anahtarla /kayit sayfasında hesabını açar →… | [HesapDeposu.cs:28](Services/HesapDeposu.cs#L28) | [YoneticiKur](Services/HesapDeposu.cs#L60), [YoneticiDogrula](Services/HesapDeposu.cs#L81), [YoneticiDamgasi](Services/HesapDeposu.cs#L93), [YoneticiSifreDegistir](Services/HesapDeposu.cs#L99), [YoneticiSifirlamaKoduHazirla](Services/HesapDeposu.cs#L120), [YoneticiEpostasi](Services/HesapDeposu.cs#L134), [YoneticiEpostasiKaydet](Services/HesapDeposu.cs#L141), [YoneticiSifirla](Services/HesapDeposu.cs#L163), [EpostaIleSifirlamaKoduUret](Services/HesapDeposu.cs#L190), [SifreTalepleri](Services/HesapDeposu.cs#L223), [KullaniciSifirlamaKoduUret](Services/HesapDeposu.cs#L238), [SifirlamaEpostasi](Services/HesapDeposu.cs#L251), [KullaniciSifirla](Services/HesapDeposu.cs#L260), [Isletmeler](Services/HesapDeposu.cs#L292), [IsletmeSatiri](Services/HesapDeposu.cs#L313), [IsletmeEkle](Services/HesapDeposu.cs#L316), [SlugDegistir](Services/HesapDeposu.cs#L354), [BosSlug](Services/HesapDeposu.cs#L384), [Slugla](Services/HesapDeposu.cs#L399), [TelefonHatasi](Services/HesapDeposu.cs#L412), [DenemeAc](Services/HesapDeposu.cs#L425), [GeciciEpostaMi](Services/HesapDeposu.cs#L458), [TelefonAnahtari](Services/HesapDeposu.cs#L467), [TelefonKullanildi](Services/HesapDeposu.cs#L474), [Basvuru](Services/HesapDeposu.cs#L536), [DenemeOnayla](Services/HesapDeposu.cs#L549), [SureVer](Services/HesapDeposu.cs#L563), [AnahtarYenile](Services/HesapDeposu.cs#L574), [DurumDegistir](Services/HesapDeposu.cs#L586), [AnahtarIsletmesi](Services/HesapDeposu.cs#L606), [KayitOl](Services/HesapDeposu.cs#L616), [IsletmeEpostasiMi](Services/HesapDeposu.cs#L670), [EpostaIleBul](Services/HesapDeposu.cs#L680), [KullaniciIdBul](Services/HesapDeposu.cs#L698), [IdIleBul](Services/HesapDeposu.cs#L705), [KullaniciDogrula](Services/HesapDeposu.cs#L723), [IsletmeKullanicisi](Services/HesapDeposu.cs#L768), [OrnekKullanicisi](Services/HesapDeposu.cs#L781), [OturumGecerliMi](Services/HesapDeposu.cs#L805), [KullaniciSifreDegistir](Services/HesapDeposu.cs#L816) |
| **IcerikPaketi** | Hazırlanmış menü içeriğini (Assets/paketler/&lt;ad>/paket.json) bir işletmeye BİR KEZ uygular: adıyla verilen yanlış ürünleri kaldırır, listeyi toplu ekler (açıklama ve fiyatlar), boş İngilizce adları doldurur,… | [IcerikPaketi.cs:10](Services/IcerikPaketi.cs#L10) | [Uygula](Services/IcerikPaketi.cs#L16) |
| **IletisimBilgisi** | İşletmenin menüde görünen iletişim ve sosyal medya bilgileri (Isletme.Iletisim sütununda JSON). Boş alanın düğmesi menüde hiç çıkmaz. Değerler kaydedilirken temizlenir: Instagram yalnızca kullanıcı adı, numaralar… | [Iletisim.cs:12](Services/Iletisim.cs#L12) | [RezervasyonAdresi](Services/Iletisim.cs#L48), [NumaraGoster](Services/Iletisim.cs#L52), [Coz](Services/Iletisim.cs#L59), [Yaz](Services/Iletisim.cs#L66), [Temizle](Services/Iletisim.cs#L69), [InstagramAdi](Services/Iletisim.cs#L90), [Numara](Services/Iletisim.cs#L101), [HaritaAdresi](Services/Iletisim.cs#L117) |
| **IstatistikRaporu** | İşletmenin panelinde gösterilen menü istatistikleri (son 30 gün). | [Istatistik.cs:9](Services/Istatistik.cs#L9) |  |
| **Istatistik** | Menü görüntülenmelerini ve misafir olaylarını sayar. Sayaçlar bellekte birikir, dakikada bir toplu yazılır: menünün açılışı veritabanı yazmasını beklemez. Kişisel veri tutulmaz (IP, çerez yok), yalnızca sayılar. | [Istatistik.cs:21](Services/Istatistik.cs#L21) | [Ziyaret](Services/Istatistik.cs#L32), [Olay](Services/Istatistik.cs#L38), [SayilmazMi](Services/Istatistik.cs#L42), [Yaz](Services/Istatistik.cs#L53), [Rapor](Services/Istatistik.cs#L94), [ExecuteAsync](Services/Istatistik.cs#L150), [StopAsync](Services/Istatistik.cs#L163) |
| **KampanyaDuyurusu** | Sitede / panelde gösterilecek kampanya duyurusu (hazır, geçerli kuponla). | [KampanyaDuyurusu.cs:4](Services/KampanyaDuyurusu.cs#L4) |  |
| **KampanyaDuyurusuDeposu** | Yeni üyelere kampanya duyurusu (Yönetim → Ödemeler). Dört görünüm: açılır pencere, üst şerit, kayan yazı, köşe kartı; birden çoğu seçilebilir. Sıra: önce pencere / köşe kartı; kapatılıp sayfa kaydırılınca üst bant… | [KampanyaDuyurusu.cs:13](Services/KampanyaDuyurusu.cs#L13) | [BicimListesi](Services/KampanyaDuyurusu.cs#L38), [Kaydet](Services/KampanyaDuyurusu.cs#L41), [Getir](Services/KampanyaDuyurusu.cs#L75), [Durum](Services/KampanyaDuyurusu.cs#L86), [OdemesiVar](Services/KampanyaDuyurusu.cs#L100) |
| **KategoriSaati** | Saate göre kategori: "08:00-12:00" (kahvaltı), "22:00-03:00" (gece yarısını geçebilir). Boş = her saat. Saat Türkiye saatine göre değerlendirilir. Servis dışındaki kategori menüde gizlenmez, "şu an servis dışı"… | [KategoriSaati.cs:9](Services/KategoriSaati.cs#L9) | [SaatGecerli](Services/KategoriSaati.cs#L11), [Coz](Services/KategoriSaati.cs#L14), [Serviste](Services/KategoriSaati.cs#L21), [Yazi](Services/KategoriSaati.cs#L27) |
| **Marka** | Platformun marka ayarları: logo, marka adı ve güncelleme (bakım) sayfası metinleri. | [MarkaAyari.cs:7](Services/MarkaAyari.cs#L7) |  |
| **MarkaAyari** | Platform yöneticisinin panelden yönettiği marka. Logo App_Data/marka-logo.∗ olarak saklanır (işletme görsellerinden ayrı, temizlik silmez). Her kayıtta App_Data/bakim.htm yeniden üretilir; yayın iş akışı bu dosyayı… | [MarkaAyari.cs:24](Services/MarkaAyari.cs#L24) | [Oku](Services/MarkaAyari.cs#L43), [Kaydet](Services/MarkaAyari.cs#L55), [Logo](Services/MarkaAyari.cs#L72), [LogoKaydet](Services/MarkaAyari.cs#L83), [LogoSil](Services/MarkaAyari.cs#L101), [BakimSayfasi](Services/MarkaAyari.cs#L113), [BakimSayfasiniYaz](Services/MarkaAyari.cs#L132), [BakimSayfasiUret](Services/MarkaAyari.cs#L145) |
| **MenuDeposu** | İşletme, masa ve menü okumaları (misafir tarafı). | [MenuDeposu.cs:23](Services/MenuDeposu.cs#L23) | [AktifIsletme](Services/MenuDeposu.cs#L26), [AktifMasa](Services/MenuDeposu.cs#L28), [GuncelSlug](Services/MenuDeposu.cs#L31), [IsletmeBul](Services/MenuDeposu.cs#L37), [Masalar](Services/MenuDeposu.cs#L47), [MasaBul](Services/MenuDeposu.cs#L70), [UrunIsletmeninMi](Services/MenuDeposu.cs#L89), [Menu](Services/MenuDeposu.cs#L96), [Kampanyalar](Services/MenuDeposu.cs#L126) |
| **MenuDili** | Menünün ek dilleri. İngilizce eskisi gibi ayrı açılır (Isletme.Ingilizce, ∗En sütunları, elle düzeltilebilir); buradaki diller işletmenin seçimine bağlıdır (Isletme.EkDiller: "ar,ru") ve otomatik çevrilir. | [MenuDili.cs:13](Services/MenuDili.cs#L13) | [Bul](Services/MenuDili.cs#L37), [Coz](Services/MenuDili.cs#L40), [Temizle](Services/MenuDili.cs#L47), [SagdanMi](Services/MenuDili.cs#L50), [AzureKodu](Services/MenuDili.cs#L53), [MyMemoryKodu](Services/MenuDili.cs#L56), [IngilizceAdi](Services/MenuDili.cs#L59) |
| **Alerjen** | Alerjenler (Türk Gıda Kodeksi / AB'deki 14 alerjen) ve beslenme etiketleri. Üründe virgülle ayrılmış kodlar olarak saklanır: "gluten,sut,vejetaryen". | [MenuEk.cs:13](Services/MenuEk.cs#L13) | [Temizle](Services/MenuEk.cs#L37), [Coz](Services/MenuEk.cs#L43) |
| **Secenekler** | Porsiyon / boy seçenekleri ("Küçük 120 ₺, Büyük 150 ₺"). Satır başına bir seçenek, "Ad\tKuruş" olarak saklanır. | [MenuEk.cs:54](Services/MenuEk.cs#L54) | [Coz](Services/MenuEk.cs#L58), [Yaz](Services/MenuEk.cs#L70) |
| **Ceviri** | Misafir menüsünün sabit metinleri (Türkçe / İngilizce). | [MenuEk.cs:75](Services/MenuEk.cs#L75) | [Gecerli](Services/MenuEk.cs#L77), [Secenek](Services/MenuEk.cs#L123), [M](Services/MenuEk.cs#L138), [Sec](Services/MenuEk.cs#L146) |
| **AktarmaHatasi** | Menü fotoğrafı / PDF'i okunamadığında kullanıcıya gösterilecek mesaj. | [MenuOkuyucu.cs:11](Services/MenuOkuyucu.cs#L11) |  |
| **MenuOkuyucu** | Kâğıt menünün fotoğrafını ya da PDF'ini Claude ile okuyup Toplu ekle biçiminde listeye çevirir. Hiçbir şey doğrudan kaydedilmez: liste Toplu ekle kutusuna dolar, işletme kontrol edip kaydeder. Anahtar Yönetim →… | [MenuOkuyucu.cs:18](Services/MenuOkuyucu.cs#L18) | [Tur](Services/MenuOkuyucu.cs#L92), [Oku](Services/MenuOkuyucu.cs#L103), [TopluMetni](Services/MenuOkuyucu.cs#L180) |
| **MenuSeo** | İşletme menü sayfalarının arama motoru bilgileri: başlık, açıklama, kanonik adres, paylaşım görseli ve schema.org Restaurant + Menu yapısal verisi (Google'ın menü ve fiyatları anlayabilmesi için). Az ürünlü (deneme /… | [MenuSeo.cs:11](Services/MenuSeo.cs#L11) | [UrunSayisi](Services/MenuSeo.cs#L16), [Indekslenir](Services/MenuSeo.cs#L17), [Baslik](Services/MenuSeo.cs#L19), [Aciklama](Services/MenuSeo.cs#L21), [Kanonik](Services/MenuSeo.cs#L35), [Gorsel](Services/MenuSeo.cs#L41), [YapisalVeri](Services/MenuSeo.cs#L45) |
| **MenuSozlugu** | Menünün İngilizce dışındaki dillerinin sabit metinleri (düğmeler, alerjenler, porsiyonlar, çağrı mesajları). | [MenuSozlugu.cs:5](Services/MenuSozlugu.cs#L5) |  |
| **OdemeBilgisi** | Paket fiyatları ve havale bilgileri (SistemAyari tablosu, Yönetim → Ödemeler). | [Odeme.cs:7](Services/Odeme.cs#L7) | [Fiyat](Services/Odeme.cs#L12) |
| **OdemePaketi** |  | [Odeme.cs:18](Services/Odeme.cs#L18) | [Gecerli](Services/Odeme.cs#L22), [Ad](Services/Odeme.cs#L23), [Sure](Services/Odeme.cs#L24) |
| **Kupon** | İndirim kuponu (Yönetim → Ödemeler). Deger : yüzde (1–90) ya da kuruş. | [Odeme.cs:31](Services/Odeme.cs#L31) | [Indirim](Services/Odeme.cs#L36) |
| **OdemeDurumu** |  | [Odeme.cs:43](Services/Odeme.cs#L43) | [Ad](Services/Odeme.cs#L48) |
| **OdemeDeposu** | Paketim: işletme havale/EFT yapıp "ödemeyi yaptım" der, yönetici hesabı kontrol edip onaylar; onayda süre bugünden ya da mevcut bitişten (hangisi ileriyse) 30 / 365 gün uzar. Online kart ödemesi (iyzico/PayTR) şirket… | [Odeme.cs:56](Services/Odeme.cs#L56) | [Bilgi](Services/Odeme.cs#L64), [IbanTemizle](Services/Odeme.cs#L80), [BilgiKaydet](Services/Odeme.cs#L95), [AciklamaKodu](Services/Odeme.cs#L122), [Bildir](Services/Odeme.cs#L125), [KuponTemizle](Services/Odeme.cs#L160), [Kuponlar](Services/Odeme.cs#L162), [KuponBul](Services/Odeme.cs#L180), [KuponEkle](Services/Odeme.cs#L192), [KuponAktif](Services/Odeme.cs#L217), [Gecmis](Services/Odeme.cs#L223), [Bekleyenler](Services/Odeme.cs#L225), [Sonuclananlar](Services/Odeme.cs#L227), [Gelir](Services/Odeme.cs#L230), [BekleyenSayisi](Services/Odeme.cs#L248), [Bul](Services/Odeme.cs#L254), [Onayla](Services/Odeme.cs#L257), [Reddet](Services/Odeme.cs#L275) |
| **CeviriAyari** | Ücretsiz çeviri servislerinin ayarları: Microsoft Azure Translator (ücretsiz katman) ve MyMemory (anahtarsız). Diskte şifreli durur; anahtar bir daha ekranda gösterilmez. | [OtomatikCeviri.cs:14](Services/OtomatikCeviri.cs#L14) | [AzureKaydet](Services/OtomatikCeviri.cs#L40), [AzureSil](Services/OtomatikCeviri.cs#L50), [MyMemoryKaydet](Services/OtomatikCeviri.cs#L52) |
| **CeviriSayaci** | Servis başına günlük karakter sayacı: ücretsiz sınırlara ne kadar yaklaşıldığını gösterir. | [OtomatikCeviri.cs:66](Services/OtomatikCeviri.cs#L66) | [Ekle](Services/OtomatikCeviri.cs#L70), [Bugunku](Services/OtomatikCeviri.cs#L80), [BuAy](Services/OtomatikCeviri.cs#L82) |
| **AzureCevirmen** | Microsoft Azure Translator (ücretsiz F0 katmanı: ayda 2 milyon karakter). | [OtomatikCeviri.cs:97](Services/OtomatikCeviri.cs#L97) | [Cevir](Services/OtomatikCeviri.cs#L104) |
| **MyMemoryCevirmen** | MyMemory: anahtarsız ücretsiz çeviri (günde ~5.000 karakter; e-postayla ~50.000). Her metin ayrı istekle gider. | [OtomatikCeviri.cs:165](Services/OtomatikCeviri.cs#L165) | [Cevir](Services/OtomatikCeviri.cs#L174), [Bol](Services/OtomatikCeviri.cs#L256) |
| **CeviriZinciri** | Servisleri sırayla dener: Azure → MyMemory → (anahtarı varsa) Claude. Sınırı dolan ya da hata veren servis bir süre atlanır; bir servisin çeviremediğini sonraki tamamlar. | [OtomatikCeviri.cs:285](Services/OtomatikCeviri.cs#L285) | [Durum](Services/OtomatikCeviri.cs#L297), [Sifirla](Services/OtomatikCeviri.cs#L303), [Duzelt](Services/OtomatikCeviri.cs#L313), [Cevir](Services/OtomatikCeviri.cs#L332) |
| **CeviriKuyrugu** | Otomatik çeviri: panelde bir şey kaydedilince o işletmenin eksik İngilizcelerini (ve seçtiği ek dilleri) arka planda doldurur; ayrıca 15 dakikada bir çevirisi açık tüm işletmeleri tarar (servis o an çalışmadıysa… | [OtomatikCeviri.cs:372](Services/OtomatikCeviri.cs#L372) | [Durt](Services/OtomatikCeviri.cs#L378), [ExecuteAsync](Services/OtomatikCeviri.cs#L380) |
| **Oturum** | İki ayrı oturum çerezi: senin yönetim panelin (/yonetim) ve işletme paneli (/panel). Biri diğerinin sayfalarını açamaz. Şifre değişirse ya da işletme askıya alınırsa açık oturumlar kapanır. | [Oturum.cs:11](Services/Oturum.cs#L11) | [Ekle](Services/Oturum.cs#L18), [YoneticiGirisi](Services/Oturum.cs#L74), [IsletmeGirisi](Services/Oturum.cs#L82), [OrnekMi](Services/Oturum.cs#L98), [YoneticiMi](Services/Oturum.cs#L100), [DemoBitis](Services/Oturum.cs#L103), [IsletmeId](Services/Oturum.cs#L105), [KullaniciId](Services/Oturum.cs#L106), [Ip](Services/Oturum.cs#L108), [GuvenliDonus](Services/Oturum.cs#L111) |
| **PanelDeposu** | İşletme panelinin yazma işlemleri. HER sorgu işletme kimliğiyle sınırlıdır: bir işletme başka işletmenin kategori, ürün ya da masasına dokunamaz (kimlik tahmin edilse bile). | [PanelDeposu.cs:19](Services/PanelDeposu.cs#L19) | [Menu](Services/PanelDeposu.cs#L30), [KategoriEkle](Services/PanelDeposu.cs#L52), [KategoriAdDegistir](Services/PanelDeposu.cs#L65), [KategoriSil](Services/PanelDeposu.cs#L75), [KategoriTasi](Services/PanelDeposu.cs#L81), [Urun](Services/PanelDeposu.cs#L84), [UrunKaydet](Services/PanelDeposu.cs#L100), [UrunEk](Services/PanelDeposu.cs#L157), [OneriCoz](Services/PanelDeposu.cs#L166), [UrunEkKaydet](Services/PanelDeposu.cs#L171), [KategoriSaatiKaydet](Services/PanelDeposu.cs#L185), [OnerileriEsle](Services/PanelDeposu.cs#L203), [TopluEkle](Services/PanelDeposu.cs#L235), [UrunGorseli](Services/PanelDeposu.cs#L292), [GorunumKaydet](Services/PanelDeposu.cs#L307), [Kampanyalar](Services/PanelDeposu.cs#L330), [Kampanya](Services/PanelDeposu.cs#L341), [KampanyaKaydet](Services/PanelDeposu.cs#L343), [KampanyaGorseli](Services/PanelDeposu.cs#L371), [KampanyaSil](Services/PanelDeposu.cs#L377), [KampanyaTasi](Services/PanelDeposu.cs#L383), [DilKaydet](Services/PanelDeposu.cs#L386), [EkDilKaydet](Services/PanelDeposu.cs#L395), [YorumAdresiHatasi](Services/PanelDeposu.cs#L407), [GoogleYorumKaydet](Services/PanelDeposu.cs#L423), [CagriKaydet](Services/PanelDeposu.cs#L432), [KarsilamaKaydet](Services/PanelDeposu.cs#L441), [KapakKaydet](Services/PanelDeposu.cs#L450), [KapakVideoKaydet](Services/PanelDeposu.cs#L457), [KapakKategoriKaydet](Services/PanelDeposu.cs#L464), [IletisimKaydet](Services/PanelDeposu.cs#L471), [LogoKaydet](Services/PanelDeposu.cs#L477), [UrunSil](Services/PanelDeposu.cs#L483), [UrunGorunurluk](Services/PanelDeposu.cs#L490), [UrunTukendi](Services/PanelDeposu.cs#L498), [TopluFiyat](Services/PanelDeposu.cs#L511), [UrunTasi](Services/PanelDeposu.cs#L547), [FiyatlariKaydet](Services/PanelDeposu.cs#L557), [FiyatOku](Services/PanelDeposu.cs#L575), [FiyatYaz](Services/PanelDeposu.cs#L594), [Masalar](Services/PanelDeposu.cs#L599), [MasaEkle](Services/PanelDeposu.cs#L610), [MasaAdDegistir](Services/PanelDeposu.cs#L626), [MasaQrYenile](Services/PanelDeposu.cs#L635), [MasaSil](Services/PanelDeposu.cs#L643), [BilgileriKaydet](Services/PanelDeposu.cs#L651), [GarsonAnahtariYenile](Services/PanelDeposu.cs#L665) |
| **PleskBilgi** | Plesk bağlantısı. İki tür hesap: - "rest": Plesk yöneticisi (admin). Şifre saklanmaz; bir kez API anahtarı alınır. - "xml": bayi (reseller) ya da müşteri hesabı. Plesk'in XML API'si anahtar vermediği için şifre… | [Plesk.cs:24](Services/Plesk.cs#L24) | [ToString](Services/Plesk.cs#L28) |
| **PleskAyari** |  | [Plesk.cs:31](Services/Plesk.cs#L31) | [Oku](Services/Plesk.cs#L36), [Kaydet](Services/Plesk.cs#L45), [Sil](Services/Plesk.cs#L47), [AltAlan](Services/Plesk.cs#L50) |
| **PleskHatasi** | Yöneticiye gösterilecek Türkçe açıklamalı Plesk hatası. | [Plesk.cs:56](Services/Plesk.cs#L56) |  |
| **PleskIstemcisi** | Plesk REST API (/api/v2, yönetici) ve XML API (/enterprise/control/agent.php, bayi/müşteri). | [Plesk.cs:76](Services/Plesk.cs#L76) | [SertifikaHatasiYokSayilir](Services/Plesk.cs#L103), [YerelMi](Services/Plesk.cs#L112), [BuSunucuMu](Services/Plesk.cs#L118), [SunucuIpleri](Services/Plesk.cs#L126), [DenenecekAdresler](Services/Plesk.cs#L146), [AdresNormalle](Services/Plesk.cs#L170), [Baglan](Services/Plesk.cs#L191), [TakmaAdEkle](Services/Plesk.cs#L221), [TakmaAdSil](Services/Plesk.cs#L230), [DnsEkle](Services/Plesk.cs#L239), [SslAl](Services/Plesk.cs#L249), [AnahtarAl](Services/Plesk.cs#L295), [Dene](Services/Plesk.cs#L317), [Komut](Services/Plesk.cs#L327) |
| **QrKod** | Masa QR kodları (PNG). Orta düzey hata düzeltme: hafif çizik/leke olsa da okunur. | [QrKod.cs:6](Services/QrKod.cs#L6) | [Png](Services/QrKod.cs#L8), [DataUri](Services/QrKod.cs#L15), [DosyaAdi](Services/QrKod.cs#L19) |
| **SicakTutma** | IIS, bir süre istek gelmeyen uygulamayı uykuya alır; ardından gelen ilk ziyaretçi uygulamanın yeniden başlamasını bekler (ölçülen: 2-4 sn). Bu servis ÇevikPos sitelerine birkaç dakikada bir hafif bir istek atarak… | [SicakTutma.cs:10](Services/SicakTutma.cs#L10) | [ExecuteAsync](Services/SicakTutma.cs#L23) |
| **Sifre** | Şifre özeti: "pbkdf2-sha256$yineleme$tuz$özet" (PBKDF2-SHA256, 600.000 yineleme). | [Sifre.cs:8](Services/Sifre.cs#L8) | [Ozetle](Services/Sifre.cs#L12), [DogruMu](Services/Sifre.cs#L19), [Kontrol](Services/Sifre.cs#L28), [KodOzeti](Services/Sifre.cs#L33), [KodNormalle](Services/Sifre.cs#L37) |
| **DenemeSiniri** | Kaba kuvvet koruması: bir IP'den 15 dk içinde 5 hatalı deneme olursa 15 dk kilit. Giriş ve kayıt sayfaları ayrı örnek kullanır. | [Sifre.cs:45](Services/Sifre.cs#L45) | [KilitliMi](Services/Sifre.cs#L51), [Hata](Services/Sifre.cs#L54), [Temizle](Services/Sifre.cs#L69) |
| **DenemeKayitSiniri** | Ücretsiz deneme kaydı: başarılı ya da değil her deneme sayılır (bir IP 15 dk'da en çok 5 işletme açabilir). | [Sifre.cs:82](Services/Sifre.cs#L82) |  |
| **SiparisDurumu** |  | [SiparisServisi.cs:6](Services/SiparisServisi.cs#L6) | [Acik](Services/SiparisServisi.cs#L13), [Ad](Services/SiparisServisi.cs#L14) |
| **SiparisServisi** | Masadan sipariş. Kurallar: • yalnızca masa QR'ından, işletme siparişi açtıysa ve çalışma saatindeyse, • fiyat ve ürün adı her zaman veritabanından okunur (istemcinin gönderdiği fiyat yok sayılır), • gizli / başka… | [SiparisServisi.cs:48](Services/SiparisServisi.cs#L48) | [AcikMi](Services/SiparisServisi.cs#L60), [Ayarla](Services/SiparisServisi.cs#L66), [Olustur](Services/SiparisServisi.cs#L72), [Durum](Services/SiparisServisi.cs#L153), [Liste](Services/SiparisServisi.cs#L161), [Ilerle](Services/SiparisServisi.cs#L173), [IptalEt](Services/SiparisServisi.cs#L177), [Bugun](Services/SiparisServisi.cs#L194), [IstasyonaSuz](Services/SiparisServisi.cs#L230), [Son](Services/SiparisServisi.cs#L235) |
| **SistemAyarlari** | Yönetimden değiştirilen genel ayarlar (SistemAyari tablosu). Hepsi varsayılan olarak kapalıdır. | [SistemAyarlari.cs:4](Services/SistemAyarlari.cs#L4) | [DenemeKaydet](Services/SistemAyarlari.cs#L13) |
| **Sure** | Deneme ve kullanım süresi. Bitis NULL olan işletmenin süresi yoktur (bugüne kadar açılan tüm işletmeler böyle); süre dolunca panel açık kalır, menü EkSure sonra kapanır. | [SistemAyarlari.cs:39](Services/SistemAyarlari.cs#L39) | [KalanGun](Services/SistemAyarlari.cs#L45), [DolduMu](Services/SistemAyarlari.cs#L50), [MenuKapaliMi](Services/SistemAyarlari.cs#L53) |
| **SiteSayfasi** | Arama motorları için ayrı sayfa (ör. /rehber/restoran-qr-menu). Üst menü ve alt bilgi ana sayfadan gelir. | [Site.cs:90](Services/Site.cs#L90) |  |
| **Site** |  | [Site.cs:103](Services/Site.cs#L103) | [GorselliTur](Services/Site.cs#L132), [UluslararasiNumara](Services/Site.cs#L139), [WhatsappLinki](Services/Site.cs#L148), [Coz](Services/Site.cs#L154), [AciklamaSiniri](Services/Site.cs#L168), [Tur](Services/Site.cs#L172), [YeniKimlik](Services/Site.cs#L174), [YeniBolum](Services/Site.cs#L177), [Paragraflar](Services/Site.cs#L193), [GuvenliAdres](Services/Site.cs#L197), [Denetle](Services/Site.cs#L204), [Varsayilan](Services/Site.cs#L321), [VarsayilanSayfalar](Services/Site.cs#L412), [Yukselt](Services/Site.cs#L566), [YeniBolumleriEkle](Services/Site.cs#L581), [Surum4](Services/Site.cs#L599), [Surum5](Services/Site.cs#L676), [Surum6](Services/Site.cs#L719), [KampanyaBolumu](Services/Site.cs#L961), [FiyatBolumu](Services/Site.cs#L969) |
| **SiteDeposu** | Site içeriğini okur/yazar. Okuma bellekten gelir; her kayıtta yenilenir. | [Site.cs:1000](Services/Site.cs#L1000) | [Oku](Services/Site.cs#L1008), [Kopya](Services/Site.cs#L1011), [Kaydet](Services/Site.cs#L1013), [Sifirla](Services/Site.cs#L1026), [Gorseller](Services/Site.cs#L1051) |
| **PaketFiyati** | Ana sayfadaki paket kartlarının fiyatı Yönetim → Ödemeler'deki fiyattan gelir; orada değişince sitede de değişir. Kartta … / … yazılırsa o fiyat, … satırı yıllık ödemenin avantajı olur. Eski kurulumların hazır… | [Site.cs:1064](Services/Site.cs#L1064) | [Tutar](Services/Site.cs#L1070), [Maddeler](Services/Site.cs#L1079), [Kazanc](Services/Site.cs#L1093) |
| **SiteRehber** | Sürüm 7: rehber sayfalarının derin içeriği (arama motorları kısa sayfaları "zayıf içerik" sayar). Var olan sayfalara, son çağrı bandının önüne ayrıntılı metin ve soru-cevap bölümleri eklenir; aynı başlıklı bölüm… | [SiteRehber.cs:9](Services/SiteRehber.cs#L9) | [Ekler](Services/SiteRehber.cs#L52), [Surum7](Services/SiteRehber.cs#L328) |
| **SiteVitrini** | Ana sayfadaki tasarım vitrininde gösterilen şablonlar; görüntüler wwwroot/img/ana/t-…-∗.webp. | [SiteVitrini.cs:4](Services/SiteVitrini.cs#L4) |  |
| **TanitimIzni** | Ticari elektronik ileti (tanıtım e-postası) izni. Onay kutusu hiçbir zaman önceden işaretli gelmez; her onay ve ret tarih, kaynak ve IP ile IletiIzniKaydi tablosunda kanıt olarak saklanır. Her tanıtım e-postasında… | [Tanitim.cs:13](Services/Tanitim.cs#L13) | [Ayarla](Services/Tanitim.cs#L17), [IzinVarMi](Services/Tanitim.cs#L30), [Izinliler](Services/Tanitim.cs#L37), [ToplamKullanici](Services/Tanitim.cs#L53), [RetKodu](Services/Tanitim.cs#L62), [RetCoz](Services/Tanitim.cs#L64), [TarihYazisi](Services/Tanitim.cs#L71), [KaynakAdi](Services/Tanitim.cs#L74), [Csv](Services/Tanitim.cs#L80) |
| **TanitimGonderimi** | Yönetimden toplu tanıtım e-postası: arka planda, saniyede bir, tek seferde bir gönderim. | [Tanitim.cs:91](Services/Tanitim.cs#L91) | [Denetle](Services/Tanitim.cs#L100), [Baslat](Services/Tanitim.cs#L110) |
| **SmsAyari** | SMS sağlayıcı ayarı (Yönetim → SMS). Şifre veri koruma anahtarıyla şifrelenip saklanır, sayfada gösterilmez. | [TelefonGirisi.cs:8](Services/TelefonGirisi.cs#L8) | [Kaydet](Services/TelefonGirisi.cs#L27) |
| **ISmsGonderici** | SMS gönderen sağlayıcı. Başka bir sağlayıcıya geçmek için yalnızca bu arayüzün yeni bir uygulaması yazılır. | [TelefonGirisi.cs:55](Services/TelefonGirisi.cs#L55) |  |
| **NetgsmGonderici** | Netgsm (api.netgsm.com.tr): kullanıcı kodu + API şifresi + onaylı gönderici adı. | [TelefonGirisi.cs:64](Services/TelefonGirisi.cs#L64) | [Gonder](Services/TelefonGirisi.cs#L69), [NetgsmHatasi](Services/TelefonGirisi.cs#L92) |
| **TelefonGirisi** | İşletme sahibinin kayıtlı (doğrulanmış) cep telefonuyla SMS koduyla girişi. Kodlar 6 hane, 5 dk geçerli, en çok 5 deneme; veritabanında yalnız özeti durur. Kötüye kullanıma karşı: numara başına 60 sn bekleme ve… | [TelefonGirisi.cs:110](Services/TelefonGirisi.cs#L110) | [Temizle](Services/TelefonGirisi.cs#L119), [Goster](Services/TelefonGirisi.cs#L128), [Maskele](Services/TelefonGirisi.cs#L129), [KayitliTelefon](Services/TelefonGirisi.cs#L131), [KodGonder](Services/TelefonGirisi.cs#L138), [KodDogrula](Services/TelefonGirisi.cs#L186), [TelefonBagla](Services/TelefonGirisi.cs#L210), [TelefonKaldir](Services/TelefonGirisi.cs#L219) |
| **Tema** | Misafir menüsünün görünümü: şablon (yerleşim ve zemin) × renk (vurgu rengi). Renkler beyaz ve koyu zeminde okunurluk (WCAG AA) gözetilerek seçildi. | [Tema.cs:11](Services/Tema.cs#L11) | [KapakVar](Services/Tema.cs#L61), [YaziVar](Services/Tema.cs#L81), [Yazi](Services/Tema.cs#L82), [YaziTipiDosyalari](Services/Tema.cs#L85), [OzelRenkTemizle](Services/Tema.cs#L110), [OzelRenkCss](Services/Tema.cs#L121), [Kontrast](Services/Tema.cs#L145), [SablonVar](Services/Tema.cs#L152), [RenkVar](Services/Tema.cs#L153), [Sablon](Services/Tema.cs#L156), [Renk](Services/Tema.cs#L157), [TarayiciRengi](Services/Tema.cs#L160), [YaziDosyalari](Services/Tema.cs#L195) |
| **TopluMenu** | Yapıştırılan menü listesini çözer. Biçim: # Pilavlar Sade Pilav \| Yarım 100 \| 1 Porsiyon 130 \| 1,5 Porsiyon 160 Sütlaç 120 Ayran \| 30 \| 300 ml "#" ile başlayan ya da ":" ile biten satır kategoridir. Ürün satırında… | [TopluMenu.cs:20](Services/TopluMenu.cs#L20) | [Coz](Services/TopluMenu.cs#L27) |
| **TurkceDogrulama** | Kendi mesajı yazılmamış doğrulama kurallarına (uzunluk, aralık, zorunlu alan, e-posta) ve form bağlama hatalarına Türkçe mesaj verir. Özel mesajı olan alanlara dokunmaz. | [TurkceDogrulama.cs:11](Services/TurkceDogrulama.cs#L11) | [Ekle](Services/TurkceDogrulama.cs#L13), [CreateValidationMetadata](Services/TurkceDogrulama.cs#L28) |
| **UygulamaBilgisi** | Ana ekrana eklenebilen bir uygulama (PWA): adı, simgesi, açılış adresi ve kapsadığı sayfalar. | [Uygulama.cs:9](Services/Uygulama.cs#L9) |  |
| **Uygulama** | Hangi sayfanın hangi uygulamaya ait olduğu ve uygulama bildirimi (manifest) içeriği. | [Uygulama.cs:13](Services/Uygulama.cs#L13) | [Bul](Services/Uygulama.cs#L22), [Panel](Services/Uygulama.cs#L29), [Yonetim](Services/Uygulama.cs#L32), [Garson](Services/Uygulama.cs#L36), [Manifest](Services/Uygulama.cs#L48), [AcilisGorselleri](Services/Uygulama.cs#L76) |
| **VeriYollari** | App_Data klasörü ve içindeki dosyaların yolları. | [Veritabani.cs:6](Services/Veritabani.cs#L6) | [YazmaDene](Services/Veritabani.cs#L23) |
| **Veritabani** | SQLite bağlantıları ve şema. Uygulama tek süreçte çalışır (IIS in-process); yazma çakışmalarına karşı bağlantılar meşgulse 5 sn bekler. | [Veritabani.cs:35](Services/Veritabani.cs#L35) | [Ac](Services/Veritabani.cs#L50), [Hazirla](Services/Veritabani.cs#L61), [Calistir](Services/Veritabani.cs#L561) |
| **YapayZekaAyari** | Claude API anahtarı. Yönetim panelinden girilir; diskte şifreli durur (koda, gite ya da kayda hiç yazılmaz). | [YapayZeka.cs:14](Services/YapayZeka.cs#L14) | [Kaydet](Services/YapayZeka.cs#L21), [Sil](Services/YapayZeka.cs#L30), [Anahtar](Services/YapayZeka.cs#L32) |
| **CeviriHatasi** | Kullanıcıya gösterilecek Türkçe açıklamayla biten çeviri hatası. | [YapayZeka.cs:45](Services/YapayZeka.cs#L45) |  |
| **ClaudeCevirmen** | Türkçe menü metinlerini Claude ile İngilizceye çevirir. | [YapayZeka.cs:62](Services/YapayZeka.cs#L62) | [Cevir](Services/YapayZeka.cs#L104), [TalimatFor](Services/YapayZeka.cs#L108) |
| **EksikCeviri** | Bir işletmede İngilizcesi boş olan alanlar. | [YapayZeka.cs:195](Services/YapayZeka.cs#L195) |  |
| **CeviriServisi** | "Hepsini çevir": İngilizcesi boş alanları toplar, parça parça çevirir ve yalnızca hâlâ boş olanlara yazar. Elle girilmiş çeviriye asla dokunmaz. | [YapayZeka.cs:206](Services/YapayZeka.cs#L206) | [Eksikler](Services/YapayZeka.cs#L219), [HepsiniCevir](Services/YapayZeka.cs#L226), [ArkaPlandaCevir](Services/YapayZeka.cs#L241) |
| **Anahtar** |  | [Yardimci.cs:6](Services/Yardimci.cs#L6) | [Uret](Services/Yardimci.cs#L11), [EsitMi](Services/Yardimci.cs#L13) |
| **Saat** | Zaman: veritabanında UTC milisaniye, ekranda Türkiye saati. | [Yardimci.cs:19](Services/Yardimci.cs#L19) | [SimdiMs](Services/Yardimci.cs#L26), [YerelSaatDegeri](Services/Yardimci.cs#L29), [YerelZaman](Services/Yardimci.cs#L32), [Bugun](Services/Yardimci.cs#L35), [YerelSaat](Services/Yardimci.cs#L37), [AcikMi](Services/Yardimci.cs#L41), [Fiyat](Services/Yardimci.cs#L47) |
| **YasalMetin** | KVKK aydınlatma metni ve gizlilik/çerez politikası (qrmenu). Tanıtım sitesinin bölüm yapısıyla çizilir: her "## " başlığı bir metin bölümü, altındaki satırlar paragraf olur ("• " ile başlayan satırlar madde gibi… | [YasalMetin.cs:8](Services/YasalMetin.cs#L8) | [Kvkk](Services/YasalMetin.cs#L14), [Gizlilik](Services/YasalMetin.cs#L67) |
| **YedekAnligi** | Gece yedeği App_Data'yı site çalışırken FTP ile indirir; o sırada qrmenu.db, -wal ve -shm farklı anlarda kopyalanabildiği için tutarsız olabilir. Bu servis saatte bir veritabanının tutarlı bir kopyasını (VACUUM INTO)… | [YedekAnligi.cs:9](Services/YedekAnligi.cs#L9) | [ExecuteAsync](Services/YedekAnligi.cs#L15), [Al](Services/YedekAnligi.cs#L30) |

<!-- /otomatik -->

</details>

<details>
<summary><b>Görünüm ve betik dosyaları</b></summary>

<!-- otomatik:stil wwwroot -->

| Dosya | Satır | Bölümler |
|---|---|---|
| [site.css](wwwroot/css/site.css#L1) | 4380 | [QR Menü — misafir menüsü ve garson ekranı. Mobil öncelikli.](wwwroot/css/site.css#L1) · [Bilgi sayfaları (ana sayfa, hata)](wwwroot/css/site.css#L41) · [Misafir menüsü: renkler](wwwroot/css/site.css#L49) · [v: vurgu, --v-yumusak: vurgunun açık zemini, --v-gece: koyu…](wwwroot/css/site.css#L50) · [Misafir menüsü: ortak yapı (Sade şablon varsayılan)](wwwroot/css/site.css#L58) · [Kategoriler: altı çizili sekmeler](wwwroot/css/site.css#L95) · [Vitrin (Kart ve Gece şablonlarında)](wwwroot/css/site.css#L113) · [Ürünler: Sade'de çizgiyle ayrılmış liste](wwwroot/css/site.css#L127) · [Ürün detayı](wwwroot/css/site.css#L157) · [Çağrı çubuğu](wwwroot/css/site.css#L179) · [Açılış kapağı (Sade dışındaki şablonlar)](wwwroot/css/site.css#L197) · [Yakınlaşma, fotoğraf tamamen çözüldükten sonra başlar (menu.js…](wwwroot/css/site.css#L204) · [Kapaktan sonra kimlik kompakt bir satır olarak kalır: menüde marka…](wwwroot/css/site.css#L233) · [Fiyat satırı: varsayılan alt satırda; Klasik'te ad ile aynı…](wwwroot/css/site.css#L243) · [Kaydırınca beliren kartlar](wwwroot/css/site.css#L246) · [Kategori karoları (Vitrin)](wwwroot/css/site.css#L253) · [Dil düğmesi](wwwroot/css/site.css#L274) · [Kampanyalar](wwwroot/css/site.css#L283) · [Porsiyon seçenekleri ve alerjenler](wwwroot/css/site.css#L304) · [Şablon yazı tipleri (SIL OFL, wwwroot/fonts/OFL.txt). Tarayıcı…](wwwroot/css/site.css#L319) · [Şablonlar: her biri kendi yerleşimi, yazı tipi, kart yapısı ve…](wwwroot/css/site.css#L392) · [Lüks (gece): dergi kapağı; altın baş harf, ince çizgiler, sağlı…](wwwroot/css/site.css#L397) · [Bölüm başlığı: dergi bölümü gibi, numara ve ince çizgi](wwwroot/css/site.css#L442) · [Ürünler: fotoğraflılar sağlı sollu, fotoğrafsızlar ince satır](wwwroot/css/site.css#L449) · [Kafe (sade): kapaksız, yulaf zemin, küçük harf başlık, mono fiyat](wwwroot/css/site.css#L502) · [Fast-food (kart): güneş sarısı, kalın kontur, sert gölge, etiket fiyat](wwwroot/css/site.css#L547) · [Lokanta (klasik): kâğıt dokusu, çerçeveli kapak ve başlık, noktalı…](wwwroot/css/site.css#L625) · [Izgara (galeri): bölünmüş kapak, kıl çizgili ızgara, numaralı karolar](wwwroot/css/site.css#L697) · [Çizgiler hücre gölgesinden: aramada gizlenen ürünün yeri boş…](wwwroot/css/site.css#L733) · [Büyük Fotoğraf (vitrin): sade, ilk tasarım](wwwroot/css/site.css#L776) · [Ortak cilalar (tüm şablonlar)](wwwroot/css/site.css#L795) · [Porsiyonlu üründe fiyatlar porsiyonlarda yazar; tek fiyat ayrıca…](wwwroot/css/site.css#L796) · [Tek kampanya tam genişlik; fotoğrafsız kampanyada dekoratif yüzde…](wwwroot/css/site.css#L799) · [Büyük Fotoğraf: porsiyonlar ad üstte, fiyat altta küçük kutular](wwwroot/css/site.css#L807) · [Lokanta: porsiyonlu üründe ad ile porsiyon listesi arasına süs…](wwwroot/css/site.css#L809) · [Fast Food: porsiyonlar boy seçici kutular](wwwroot/css/site.css#L813) · [Izgara: porsiyonlar çizgili mini liste](wwwroot/css/site.css#L819) · [Kafe: porsiyonlar ince metin, ara noktalı](wwwroot/css/site.css#L826) · [3. tur: kategori çubuğu ipucu, sayaç etiketi, şablona özel detay…](wwwroot/css/site.css#L832) · [Kategori şeridi kaydırılabiliyorsa sağ kenar zemine doğru solar](wwwroot/css/site.css#L833) · [Kompakt kimlik satırı: şablonların kendi dili](wwwroot/css/site.css#L837) · [Bölüm sayacı](wwwroot/css/site.css#L848) · [Ürün detayı: her şablon kendi kâğıdında](wwwroot/css/site.css#L850) · [Yeni 6 şablon: Kara Tahta, Gazete, Pastane, Akdeniz, Neon, Kahvaltı](wwwroot/css/site.css#L885) · [Kara Tahta (tahta): arduvaz, tebeşir el yazısı, el çizimi çerçeve,…](wwwroot/css/site.css#L889) · [Gazete (gazete): birinci sayfa kapak, iki sütun haber düzeni,…](wwwroot/css/site.css#L973) · [Pastane (pastane): pudra pembe, kemer pencere, el yazısı başlık](wwwroot/css/site.css#L1060) · [Akdeniz (akdeniz): kartpostal; pul logo, posta damgası, üstü…](wwwroot/css/site.css#L1136) · [Kartpostal: beyaz kenarlı fotoğraf, sağ üstte pul (logo), üzerinde…](wwwroot/css/site.css#L1147) · [Ürünler: kartpostal kartlar, fotoğraf üstte, fiyat pul gibi köşede](wwwroot/css/site.css#L1178) · [Neon (neon): gece moru, parlayan tabela yazısı, ışıklı kartlar](wwwroot/css/site.css#L1225) · [Kahvaltı (kahvalti): uygulama gibi; tam fotoğraf üstünde alt…](wwwroot/css/site.css#L1299) · [Ürünler: iki sütun, sağ sütun yarım adım aşağıda](wwwroot/css/site.css#L1337) · [4. tur: 15 şablon](wwwroot/css/site.css#L1382) · [Ocakbaşı (ocakbasi): kömür karası, köz ışığı, fotoğraflı kategori…](wwwroot/css/site.css#L1386) · [Bahçe (bahce): yaprak biçimli fotoğraflar, altın dal süsleri, krem…](wwwroot/css/site.css#L1476) · [Büyük yaprak biçimli fotoğraf](wwwroot/css/site.css#L1490) · [Ürün: yaprak biçimli fotoğraf, yaprak yönü sırayla değişir](wwwroot/css/site.css#L1518) · [Meyhane (meyhane): şişe etiketi gibi oval madalyon kapak, oval…](wwwroot/css/site.css#L1551) · [Oval etiket](wwwroot/css/site.css#L1562) · [Ürün: oval fotoğraf, pirinç levha fiyat](wwwroot/css/site.css#L1595) · [Kahvehane (kahveci): dikey bölünmüş kapak (yan yatık isim + tam…](wwwroot/css/site.css#L1634) · [Kapak: solda yan yatık isim, sağda fotoğraf; altında yazılar.…](wwwroot/css/site.css#L1643) · [Ürün: solda fotoğraf, fiyat fotoğrafın köşesinde bakır para](wwwroot/css/site.css#L1680) · [Sinematik (sinema): siyah perde, sinema şeridi, sahne numaralı…](wwwroot/css/site.css#L1716) · [Atölye (atolye): kâğıt beyazı, iri numaralar, keskin ızgara,…](wwwroot/css/site.css#L1811) · [Bistro (bistro): krem zemin, tente çizgileri, Didone başlıklar](wwwroot/css/site.css#L1891) · [Lounge (lounge): plak kapağı ve dönen plak, A/B yüzlü numaralı…](wwwroot/css/site.css#L1980) · [Her kategori plağın bir yüzü: A, B, C ...](wwwroot/css/site.css#L2027) · [Kategori karoları: plak kapakları rafı](wwwroot/css/site.css#L2048) · [Sokak (sokak): beton gri, etiket ve bant detayları, blok yazılar](wwwroot/css/site.css#L2081) · [Saray (saray): ferman; bordo üstünde rulo parşömen, madalyon…](wwwroot/css/site.css#L2164) · [Madalyon fotoğraf, parşömenin üstüne biner](wwwroot/css/site.css#L2178) · [Rulo parşömen](wwwroot/css/site.css#L2183) · [Menü: tek uzun ferman](wwwroot/css/site.css#L2201) · [Gün Batımı (gunbatimi): hikâye ekranı; ilerleme çubukları, etiket…](wwwroot/css/site.css#L2261) · [Kategoriler: hikâye halkaları gibi yuvarlak sekmeler](wwwroot/css/site.css#L2296) · [Her kategori yana kayan bir hikâye şeridi](wwwroot/css/site.css#L2303) · [Kasap (kasap): çapraz kesilmiş fotoğraf, delikli asma fiyat…](wwwroot/css/site.css#L2353) · [Başlık: siyah kasap tabelası, sağ ucu çapraz kesik](wwwroot/css/site.css#L2391) · [Fiyat: delikli asma etiket](wwwroot/css/site.css#L2402) · [Çay Ocağı (cayocagi): adisyon fişi; tırtıklı kâğıt, daktilo yazı,…](wwwroot/css/site.css#L2440) · [Menü: tek uzun fiş](wwwroot/css/site.css#L2475) · [Otel (otel): oda servisi kartı; çift çizgili çerçeve, arma logo,…](wwwroot/css/site.css#L2557) · [Kart](wwwroot/css/site.css#L2569) · [Ürün: yazı odaklı satır; fotoğraf küçük yuvarlak vinyet](wwwroot/css/site.css#L2605) · [Trattoria (trattoria): kareli masa örtüsü, tabak kapak, fesleğen…](wwwroot/css/site.css#L2654) · [Garson ekranı](wwwroot/css/site.css#L2736) · [Paneller (yönetim, işletme, giriş, kayıt)](wwwroot/css/site.css#L2788) · [İşletme paneli: sekmeler, menü düzenleme, masalar](wwwroot/css/site.css#L2855) · [QR çıktı sayfası (A4)](wwwroot/css/site.css#L2908) · [Telefonda önizleme ekrana sığsın; yazdırılan A4 ölçüsü (print)…](wwwroot/css/site.css#L2921) · [Tanıtım (ana sayfa)](wwwroot/css/site.css#L2940) · [Sahne: telefon + garson tableti](wwwroot/css/site.css#L2961) · [Ana sayfa telefonu: menü şablonlarından bağımsız, sabit eski…](wwwroot/css/site.css#L2973) · [Ana sayfa telefonu: açılış kapağı](wwwroot/css/site.css#L3036) · [Parmak: dokunuş halkası](wwwroot/css/site.css#L3068) · [Alt bölümler](wwwroot/css/site.css#L3105) · [Kampanya bandı ve fiyat paketleri (yönetimden açılıp kapatılır)](wwwroot/css/site.css#L3121) · [Demo panel şeridi](wwwroot/css/site.css#L3156) · [Fotoğraf ve logo](wwwroot/css/site.css#L3188) · [Panel: Görünüm](wwwroot/css/site.css#L3200) · [Panel: ürün formu ekleri, kampanyalar](wwwroot/css/site.css#L3240) · [İngilizce çeviri kartı (Görünüm ve Menü sayfası)](wwwroot/css/site.css#L3260) · [Tanıtım sitesi: yönetimden eklenebilen bölümler ve renkler](wwwroot/css/site.css#L3268) · [İletişim bölümü ve sabit WhatsApp düğmesi](wwwroot/css/site.css#L3289) · [Sabit WhatsApp düğmesi alt bilgideki bağlantıların üstüne binmesin](wwwroot/css/site.css#L3302) · [Yönetim: site içeriği düzenleyicisi](wwwroot/css/site.css#L3306) · [Yüklenen logolar oranını korusun (CSP satır içi stile izin vermez)](wwwroot/css/site.css#L3345) · [Dar ekranda üst menü tek satır: sayfa içi bağlantılar gizlenir,…](wwwroot/css/site.css#L3349) · [KVKK ve gizlilik sayfaları](wwwroot/css/site.css#L3355) · [Panel ve yönetim: her ekranda kullanışlı düzen](wwwroot/css/site.css#L3363) · [Form alanları kartından taşmasın](wwwroot/css/site.css#L3364) · [Yönetim üst menüsünde kısa ad yalnızca telefonda; masaüstünde tam ad](wwwroot/css/site.css#L3437) · [Yönetim: otomatik alan adı kurulumunun adımları](wwwroot/css/site.css#L3441) · [Toplu ekle](wwwroot/css/site.css#L3455) · [Yönetim: hızlı işlemler, katlanır bölümler, liste](wwwroot/css/site.css#L3462) · [Panel · menü istatistikleri](wwwroot/css/site.css#L3512) · [Panel · ek menü dilleri](wwwroot/css/site.css#L3539) · [Menü · üç ve daha fazla dil: açılır dil seçici](wwwroot/css/site.css#L3546) · [Sağdan sola diller: düzen aynı kalır, metinler kendi yönünde akar](wwwroot/css/site.css#L3560) · [Deneme kaydı: botlar için tuzak alan (ekranda ve ekran okuyucuda yok)](wwwroot/css/site.css#L3563) · [Yönetim · işletme grupları](wwwroot/css/site.css#L3567) · [Karşılama: video kapak, kategori düğmeleri, rezervasyon, iletişim](wwwroot/css/site.css#L3577) · [Renkler kapağın yazı renginden türetilir: koyu kapakta açık, açık…](wwwroot/css/site.css#L3578) · [Menü sonunda: iletişim kartı](wwwroot/css/site.css#L3605) · [Wi-Fi penceresi (ürün detayının alttan açılan kabuğunu kullanır)](wwwroot/css/site.css#L3621) · [Şablon uyarlamaları: yeni kapak öğelerinin yerleşimi](wwwroot/css/site.css#L3633) · [Galeri / Atölye: fotoğraf satırı 1fr; içerik uzayınca sıfıra inmesin](wwwroot/css/site.css#L3634) · [Gazete: öğeler order ile dizilir; yenileri düğmenin altına](wwwroot/css/site.css#L3637) · [Kahveci: sağ sütunda, düğmenin altındaki satırlara](wwwroot/css/site.css#L3641) · [Köşeli şablonlarda düğmeler de köşeli](wwwroot/css/site.css#L3645) · [Kart: kalın siyah çerçeveli, beyaz etiketler (fotoğraf üstünde okunur)](wwwroot/css/site.css#L3652) · [Meyhane: oval çerçeveye sığsın](wwwroot/css/site.css#L3654) · [Masa kartında Wi-Fi: kamerayla okutulunca telefon "Ağa katıl" der](wwwroot/css/site.css#L3662) · [Kalori, "Yanında iyi gider", saate göre kategori (V21)](wwwroot/css/site.css#L3677) · [panel](wwwroot/css/site.css#L3688) · [Menüyü hızlı kur (Toplu ekle)](wwwroot/css/site.css#L3692) · [Paketim](wwwroot/css/site.css#L3700) · [Panel: siparişler](wwwroot/css/site.css#L3744) · [Misafir: masadan sipariş (sepet)](wwwroot/css/site.css#L3761) · [Garson ekranı: sipariş kartları](wwwroot/css/site.css#L3808) · [Görünüm: başlık yazı tipi ve özel renk (V25)](wwwroot/css/site.css#L3822) · [Ürün: hazır görsel havuzu](wwwroot/css/site.css#L3860) · [Tanıtım: kâğıt menü maliyet hesaplayıcısı (/hesapla)](wwwroot/css/site.css#L3885) · [Görselli ana sayfa](wwwroot/css/site.css#L3919) · [Kartlardaki gerçek panel ve menü görüntüleri](wwwroot/css/site.css#L4020) · [Görselli ana sayfa geniş ekranı doldurur: kenar payı küçük, içerik…](wwwroot/css/site.css#L4067) · [Kampanya duyurusu: pencere / şerit / kayan / köşe](wwwroot/css/site.css#L4106) · [Şerit ve kayan yazı: sayfanın en üstünde sabit bant](wwwroot/css/site.css#L4132) · [Kupon kutusu diğer alanlarla aynı görünsün](wwwroot/css/site.css#L4171) · [Yönetim → Site: küçük ↑ / Sil bağlantıları parmakla rahat basılsın](wwwroot/css/site.css#L4176) · [Örnek Kafe: ziyaretçinin tasarım denemesi (kaydedilmez)](wwwroot/css/site.css#L4179) · [Masa QR'ında garson/sepet çubuğunun üstünde dursun](wwwroot/css/site.css#L4187) · [Bugün tükendi: ürün soluk ve rozetli; sipariş verilemez](wwwroot/css/site.css#L4226) · [Pro panel](wwwroot/css/site.css#L4232) · [Başarı bildirimi: üstte belirir, birkaç saniyede kaybolur](wwwroot/css/site.css#L4233) · [Gönderilirken düğmede dönen gösterge](wwwroot/css/site.css#L4248) · [Özet](wwwroot/css/site.css#L4257) · [Menü: arama](wwwroot/css/site.css#L4312) · [Menü: toplu fiyat](wwwroot/css/site.css#L4320) · [Menü: bugün tükendi](wwwroot/css/site.css#L4347) · [Masalar: kart ızgarası](wwwroot/css/site.css#L4354) · [Yönetim: tıklanabilir göstergeler, yapılacaklar ve işletme baş…](wwwroot/css/site.css#L4366) · [Kasa entegrasyonu](wwwroot/css/site.css#L4379) |
| [uygulama.css](wwwroot/uygulama/uygulama.css#L1) | 48 | [Ana ekrana eklenen uygulama: açılış perdesi, yükleme tarifi,…](wwwroot/uygulama/uygulama.css#L1) · [iPhone/iPad için "Ana ekrana ekle" tarifi](wwwroot/uygulama/uygulama.css#L29) · [Çevrimdışı sayfası](wwwroot/uygulama/uygulama.css#L41) |

<!-- /otomatik -->

<!-- otomatik:betik wwwroot -->

| Dosya | Ne yapar | Satır | İşlemleri |
|---|---|---|---|
| [js/demo.js](wwwroot/js/demo.js#L1) | /demo: sayfa açılınca formu kendiliğinden gönder (tek tıkla değil, sıfır tıkla giriş) | 8 |  |
| [js/garson.js](wwwroot/js/garson.js#L1) | QR Menü — garson ekranı. Değişikliği sunucu anında bildirir (dinle); yeni işte ses + titreşim. | 315 | [el](wwwroot/js/garson.js#L40), [bipCal](wwwroot/js/garson.js#L52), [ekraniAcikTut](wwwroot/js/garson.js#L67), [sesGoster](wwwroot/js/garson.js#L75), [simdi](wwwroot/js/garson.js#L97), [dakika](wwwroot/js/garson.js#L98), [yap](wwwroot/js/garson.js#L102), [kart](wwwroot/js/garson.js#L109), [siparisKart](wwwroot/js/garson.js#L133), [gorunenSiparisler](wwwroot/js/garson.js#L177), [sesliSiparis](wwwroot/js/garson.js#L182), [siparisCiz](wwwroot/js/garson.js#L186), [siparisIslem](wwwroot/js/garson.js#L201), [ciz](wwwroot/js/garson.js#L207), [baglanti](wwwroot/js/garson.js#L224), [istek](wwwroot/js/garson.js#L230), [sor](wwwroot/js/garson.js#L240), [dinle](wwwroot/js/garson.js#L248), [listeyiSor](wwwroot/js/garson.js#L269), [ilerle](wwwroot/js/garson.js#L294), [anahtarYok](wwwroot/js/garson.js#L303) |
| [js/hesapla.js](wwwroot/js/hesapla.js#L1) | Kâğıt menü maliyet hesaplayıcısı (/hesapla): sunucuya hiçbir şey gönderilmez. | 19 | [tl](wwwroot/js/hesapla.js#L6), [hesapla](wwwroot/js/hesapla.js#L7) |
| [js/kampanya.js](wwwroot/js/kampanya.js#L1) | Kampanya duyurusu. Sıra: önce pencere / köşe kartı; kapatılıp sayfa kaydırılınca üst bant (şerit ya da kayan yazı). | 77 | [oku](wwwroot/js/kampanya.js#L9), [yaz](wwwroot/js/kampanya.js#L10), [goster](wwwroot/js/kampanya.js#L16), [gizle](wwwroot/js/kampanya.js#L22), [bantiKaydirinca](wwwroot/js/kampanya.js#L28), [ilkKapandi](wwwroot/js/kampanya.js#L37) |
| [js/kapak-hazir.js](wwwroot/js/kapak-hazir.js#L1) | Kapak fotoğrafının yakınlaşma animasyonu, fotoğraf tamamen indirilip çözüldükten sonra başlar ("hazir" sınıfı). | 13 | [hazir](wwwroot/js/kapak-hazir.js#L5), [coz](wwwroot/js/kapak-hazir.js#L10) |
| [js/menu.js](wwwroot/js/menu.js#L1) | QR Menü — misafir sayfası: arama, kategori vurgusu, garson / hesap çağrısı. | 551 | [dur](wwwroot/js/menu.js#L8), [canliBasla](wwwroot/js/menu.js#L9), [sirali](wwwroot/js/menu.js#L30), [t](wwwroot/js/menu.js#L42), [say](wwwroot/js/menu.js#L114), [anahtar](wwwroot/js/menu.js#L464), [mesajYaz](wwwroot/js/menu.js#L467), [goster](wwwroot/js/menu.js#L472), [bitir](wwwroot/js/menu.js#L481), [durumSor](wwwroot/js/menu.js#L490), [izle](wwwroot/js/menu.js#L514), [cagir](wwwroot/js/menu.js#L522) |
| [js/panel.js](wwwroot/js/panel.js#L1) | İşletme paneli: silme onayı, kaydedilmemiş fiyat uyarısı, kopyalama, yazdırma. | 298 | [blobYap](wwwroot/js/panel.js#L91), [kucult](wwwroot/js/panel.js#L92), [videoTuru](wwwroot/js/panel.js#L142), [videoKucult](wwwroot/js/panel.js#L145) |
| [js/tanitim.js](wwwroot/js/tanitim.js#L1) | Ana sayfadaki telefon canlandırması: biri menüyü kaydırıyor, kategori seçiyor, | 177 | [sifirla](wwwroot/js/tanitim.js#L17), [kartGeldi](wwwroot/js/tanitim.js#L38), [garsonYolda](wwwroot/js/tanitim.js#L44), [kare](wwwroot/js/tanitim.js#L68), [bekle](wwwroot/js/tanitim.js#L69), [yumusak](wwwroot/js/tanitim.js#L78), [kaydirTo](wwwroot/js/tanitim.js#L79), [parmakYer](wwwroot/js/tanitim.js#L92), [merkez](wwwroot/js/tanitim.js#L93), [dokun](wwwroot/js/tanitim.js#L99), [kaydirHareketi](wwwroot/js/tanitim.js#L107), [adim](wwwroot/js/tanitim.js#L121), [dongu](wwwroot/js/tanitim.js#L123) |
| [js/vitrin.js](wwwroot/js/vitrin.js#L1) | Ana sayfadaki tasarım vitrini: seçilen tasarımın kapağı ve menüsü telefonlarda görünür. | 29 | [yukle](wwwroot/js/vitrin.js#L9) |
| [js/yonetim.js](wwwroot/js/yonetim.js#L1) | Yönetim paneli: işletme adından kısa ad önerisi, kopyala düğmeleri. | 63 | [uret](wwwroot/js/yonetim.js#L14), [goster](wwwroot/js/yonetim.js#L17), [kucuk](wwwroot/js/yonetim.js#L39) |
| [wwwroot/sw.js](wwwroot/sw.js#L1) | Servis çalışanı: ana ekrana eklenen uygulamaların hızlı açılması ve bağlantı yokken düzgün bir sayfa. | 70 | [altinda](wwwroot/sw.js#L26) |
| [uygulama/uygulama.js](wwwroot/uygulama/uygulama.js#L1) | Ana ekrana eklenen uygulama (PWA): açılış perdesi, servis çalışanı, "Uygulamayı yükle" düğmesi. | 62 | [dugmeler](wwwroot/uygulama/uygulama.js#L36), [goster](wwwroot/uygulama/uygulama.js#L37) |

<!-- /otomatik -->

</details>

<details>
<summary><b>Testler</b></summary>

<!-- otomatik:siniflar tests -->

| Sınıf | Ne yapar | Yeri | İşlemleri |
|---|---|---|---|
| **AlanKurulumTestleri** |  | [AlanKurulumTestleri.cs:13](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L13) | [Alt_alan_adi_bastan_sona_kendiliginden_yayina_girer](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L47), [Dns_yonlenene_kadar_bekler_sonra_devam_eder](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L69), [Kok_alanin_www_si_yalnizca_DNS_yonlendiyse_sertifikaya_girer](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L90), [Alt_alan_adina_www_eklenmez](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L114), [Kok_alanda_DNS_talimati_www_kaydini_da_soyler](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L127), [Dns_uc_gunde_yonlenmezse_durur_ve_tekrar_denenebilir](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L137), [Ssl_yayindaki_adlari_korur_yonlenmeyeni_cikarir](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L154), [Plesk_hatasi_yeniden_denenir_sonunda_durur](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L179), [Baska_sitenin_adina_dokunulmaz](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L194), [Kendi_ekledigimiz_ad_yeniden_denemede_hazir_sayilir](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L214), [Sunucu_adlari_firmaya_verilmez](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L232), [Https_acilmazsa_yayina_alinmaz](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L245), [Plesk_bagli_degilse_baslamaz_elle_kurulum_surer](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L261), [Alan_degisince_kurulum_sifirlanir_eski_takma_ad_silinir](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L270), [Ayar_sifreli_saklanir](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L285), [Plesk_adresi_normallestirilir](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L303), [Sunucu_ipsi_girilince_once_guvenli_kapi_denenir](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L307), [Yalnizca_yerel_adreste_sertifika_hatasi_yok_sayilir](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L322), [Rest_istemcisi_dogru_istekleri_gonderir](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L332), [Bayi_hesabi_xml_api_ile_baglanir_ve_takma_ad_ekler](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L359), [Bayi_hesabinda_ssl_elle_alininca_kendiliginden_yayina_girer](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L394), [Dispose](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L417), [Baglan](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L431), [TakmaAdEkle](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L437), [TakmaAdSil](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L438), [DnsEkle](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L439), [SslAl](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L440), [Dns](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L448), [Https](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L449), [SendAsync](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L460) |
| **PleskSertifikaTestleri** |  | [AlanKurulumTestleri.cs:488](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L488) | [IpIleAcilanPanelde_SertifikaHatasiYokSayilir_AdlaAcilandaSayilmaz](tests/QrMenu.Testler/AlanKurulumTestleri.cs#L491) |
| **AlanTestleri** |  | [AlanTestleri.cs:9](tests/QrMenu.Testler/AlanTestleri.cs#L9) | [Alan_adi_normallestirilir](tests/QrMenu.Testler/AlanTestleri.cs#L45), [Turkce_alan_adi_punycode_olur](tests/QrMenu.Testler/AlanTestleri.cs#L49), [Kayit_cakisma_ve_sistem_adresi_reddedilir](tests/QrMenu.Testler/AlanTestleri.cs#L57), [Host_isletmeye_eslenir_ana_adres_eslenmez](tests/QrMenu.Testler/AlanTestleri.cs#L67), [Qr_adresi_yalnizca_yayindaki_alanla_uretilir](tests/QrMenu.Testler/AlanTestleri.cs#L83), [Demo_isletmeye_alan_adi_verilemez](tests/QrMenu.Testler/AlanTestleri.cs#L100), [Dns_kaydi_kok_alanda_A_alt_alanda_CNAME](tests/QrMenu.Testler/AlanTestleri.cs#L112), [Kok_alan_icin_www_kaydi_verilir](tests/QrMenu.Testler/AlanTestleri.cs#L124), [Www_ile_gelen_kok_alana_yonlenir](tests/QrMenu.Testler/AlanTestleri.cs#L133), [Dispose](tests/QrMenu.Testler/AlanTestleri.cs#L145) |
| **AltMenuTestleri** | Ayrı menü bağlantıları ve hazır görsel havuzu eşleştirmesi. | [AltMenuTestleri.cs:9](tests/QrMenu.Testler/AltMenuTestleri.cs#L9) | [Dispose](tests/QrMenu.Testler/AltMenuTestleri.cs#L28), [Alt_menu_kurallari](tests/QrMenu.Testler/AltMenuTestleri.cs#L35), [Havuz_urun_adina_gore_oner](tests/QrMenu.Testler/AltMenuTestleri.cs#L54), [Google_kimligi_denetlenir](tests/QrMenu.Testler/AltMenuTestleri.cs#L80), [Istasyon_ekrani_yalniz_kendi_kategorilerini_gorur](tests/QrMenu.Testler/AltMenuTestleri.cs#L94) |
| **CagriTestleri** |  | [CagriTestleri.cs:8](tests/QrMenu.Testler/CagriTestleri.cs#L8) | [Ayni_masada_acik_cagri_varken_yenisi_acilmaz](tests/QrMenu.Testler/CagriTestleri.cs#L33), [Tanitim_masasinda_her_cagri_yenidir_bekleme_yoktur](tests/QrMenu.Testler/CagriTestleri.cs#L44), [Kapanan_cagridan_sonra_60_sn_beklenir](tests/QrMenu.Testler/CagriTestleri.cs#L63), [Yanitsiz_cagri_10_dk_sonra_kendiliginden_kapanir](tests/QrMenu.Testler/CagriTestleri.cs#L78), [Baska_isletmenin_garsonu_cagriyi_ilerletemez](tests/QrMenu.Testler/CagriTestleri.cs#L95), [Kapali_isletmeye_cagri_yapilamaz](tests/QrMenu.Testler/CagriTestleri.cs#L103), [QR_anahtari_baska_isletmenin_adresiyle_kullanilamaz](tests/QrMenu.Testler/CagriTestleri.cs#L111), [Calisma_saati](tests/QrMenu.Testler/CagriTestleri.cs#L126), [Fiyat_bicimi](tests/QrMenu.Testler/CagriTestleri.cs#L133), [Dispose](tests/QrMenu.Testler/CagriTestleri.cs#L135) |
| **CeviriTestleri** |  | [CeviriTestleri.cs:9](tests/QrMenu.Testler/CeviriTestleri.cs#L9) | [Cevir](tests/QrMenu.Testler/CeviriTestleri.cs#L25), [Yalnizca_bos_alanlar_cevrilir_elle_girilen_korunur](tests/QrMenu.Testler/CeviriTestleri.cs#L59), [Turkcesi_degisen_yeniden_cevrilir_elle_duzeltilen_korunur](tests/QrMenu.Testler/CeviriTestleri.cs#L84), [Arka_plan_cevirisi_bekleme_kilidine_takilmaz](tests/QrMenu.Testler/CeviriTestleri.cs#L113), [Baska_isletmeye_dokunulmaz](tests/QrMenu.Testler/CeviriTestleri.cs#L123), [Uzun_ceviri_sinira_kisaltilir_bos_ve_bilinmeyen_atlanir](tests/QrMenu.Testler/CeviriTestleri.cs#L136), [Pes_pese_calistirma_engellenir_sonra_serbest](tests/QrMenu.Testler/CeviriTestleri.cs#L152), [Buyuk_menu_parca_parca_gonderilir](tests/QrMenu.Testler/CeviriTestleri.cs#L163), [Api_anahtari_diskte_sifreli_durur](tests/QrMenu.Testler/CeviriTestleri.cs#L175), [Dispose](tests/QrMenu.Testler/CeviriTestleri.cs#L191) |
| **ClaudeCevirmenTestleri** | Gerçek SDK ile, Claude API yerine yerel sahte sunucuya giden uçtan uca testler. | [ClaudeCevirmenTestleri.cs:13](tests/QrMenu.Testler/ClaudeCevirmenTestleri.cs#L13) | [Basarili_yanit_okunur_ve_istek_dogru_bicimdedir](tests/QrMenu.Testler/ClaudeCevirmenTestleri.cs#L65), [Api_hatalari_anlasilir_mesaja_doner](tests/QrMenu.Testler/ClaudeCevirmenTestleri.cs#L90), [Ret_ve_bozuk_yanit_hata_olarak_doner](tests/QrMenu.Testler/ClaudeCevirmenTestleri.cs#L99), [Sunucuya_ulasilamazsa_cokmeden_mesaj_verir](tests/QrMenu.Testler/ClaudeCevirmenTestleri.cs#L110), [Anahtar_yoksa_istek_gitmez](tests/QrMenu.Testler/ClaudeCevirmenTestleri.cs#L118), [Dispose](tests/QrMenu.Testler/ClaudeCevirmenTestleri.cs#L125) |
| **DegisimTestleri** | Anlık haber: değişiklik bekleyeni hemen uyandırır, başka işletme ve masa etkilenmez, kapanışta istek bırakılır. | [DegisimTestleri.cs:8](tests/QrMenu.Testler/DegisimTestleri.cs#L8) | [StopApplication](tests/QrMenu.Testler/DegisimTestleri.cs#L16), [Degisiklik_ekrani_ve_masadaki_misafiri_uyandirir](tests/QrMenu.Testler/DegisimTestleri.cs#L25), [Istekler_arasinda_olan_degisiklik_kacmaz](tests/QrMenu.Testler/DegisimTestleri.cs#L37), [Baska_isletme_ve_masa_uyanmaz_sure_dolunca_ayni_surum_doner](tests/QrMenu.Testler/DegisimTestleri.cs#L45), [Site_kapanirken_bekleyen_istek_birakilir](tests/QrMenu.Testler/DegisimTestleri.cs#L56) |
| **DemoTestleri** |  | [DemoTestleri.cs:8](tests/QrMenu.Testler/DemoTestleri.cs#L8) | [Kopya_menuyu_ve_masalari_yeni_kodlarla_kopyalar](tests/QrMenu.Testler/DemoTestleri.cs#L33), [Kopyadaki_degisiklik_asil_orneke_dokunmaz_ve_cikista_silinir](tests/QrMenu.Testler/DemoTestleri.cs#L57), [Sil_gercek_isletmeyi_silmez](tests/QrMenu.Testler/DemoTestleri.cs#L71), [Suresi_dolan_demo_temizlenir](tests/QrMenu.Testler/DemoTestleri.cs#L78), [Ip_basina_saatte_bes_demo](tests/QrMenu.Testler/DemoTestleri.cs#L92), [Demolar_yonetici_listesinde_gorunmez_ve_demo_oneki_ayrilmis](tests/QrMenu.Testler/DemoTestleri.cs#L102), [Demo_kullanicisi_sifreyle_giris_yapamaz](tests/QrMenu.Testler/DemoTestleri.cs#L111), [Dispose](tests/QrMenu.Testler/DemoTestleri.cs#L118) |
| **DenemeTestleri** | Ücretsiz deneme kaydı ve kullanım süresi. Süresiz (bugünkü) işletmeler hiç etkilenmemeli. | [DenemeTestleri.cs:9](tests/QrMenu.Testler/DenemeTestleri.cs#L9) | [Dispose](tests/QrMenu.Testler/DenemeTestleri.cs#L26), [Ayar_varsayilan_kapali_ve_kaydedilir](tests/QrMenu.Testler/DenemeTestleri.cs#L36), [Isletme_adindan_kisa_ad_uretilir](tests/QrMenu.Testler/DenemeTestleri.cs#L52), [Deneme_hesabi_acilir_suresi_ve_telefonu_yazilir](tests/QrMenu.Testler/DenemeTestleri.cs#L55), [Hatali_kayitta_yarim_isletme_kalmaz](tests/QrMenu.Testler/DenemeTestleri.cs#L72), [Sure_dolunca_ek_sureden_sonra_menu_kapanir_uzatma_ve_suresiz_calisir](tests/QrMenu.Testler/DenemeTestleri.cs#L83), [Yoneticinin_actigi_isletmenin_suresi_yoktur](tests/QrMenu.Testler/DenemeTestleri.cs#L108), [Ayni_eposta_buyuk_harfle_ya_da_bosluklu_da_ikinci_kez_kullanilamaz](tests/QrMenu.Testler/DenemeTestleri.cs#L120), [Basvuruda_isletme_acilmaz_eposta_onayi_ve_sifreyle_acilir](tests/QrMenu.Testler/DenemeTestleri.cs#L137), [Onay_baglantisi_24_saat_gecerli_yanlis_kod_ise_yaramaz](tests/QrMenu.Testler/DenemeTestleri.cs#L164), [Basvuru_kurallari_kayitli_eposta_ve_saatlik_sinir](tests/QrMenu.Testler/DenemeTestleri.cs#L176), [Deneme_kisa_adi_ayrilmistir](tests/QrMenu.Testler/DenemeTestleri.cs#L198), [Gecici_eposta_ve_ayni_telefonla_ikinci_deneme_acilmaz](tests/QrMenu.Testler/DenemeTestleri.cs#L205), [Tanitim_izni_kayit_ret_ve_kanit](tests/QrMenu.Testler/DenemeTestleri.cs#L218) |
| **EkCeviriTestleri** | İşletmenin seçtiği ek diller: İngilizceden ayrı, Türkçe değişince yenilenir. | [EkCeviriTestleri.cs:9](tests/QrMenu.Testler/EkCeviriTestleri.cs#L9) | [Cevir](tests/QrMenu.Testler/EkCeviriTestleri.cs#L23), [Dispose](tests/QrMenu.Testler/EkCeviriTestleri.cs#L45), [Ek_dil_cevrilir_ingilizceye_dokunulmaz_turkce_degisince_yenilenir](tests/QrMenu.Testler/EkCeviriTestleri.cs#L52), [Bilinmeyen_dil_cevrilmez_ve_dil_secimi_temizlenir](tests/QrMenu.Testler/EkCeviriTestleri.cs#L87) |
| **EkipTestleri** | Ekip (sahip/müdür) ve şubeler: mevcut hesaplar sahip olarak taşınır, son sahip korunur, çıkarılan oturumdan düşer. | [EkipTestleri.cs:9](tests/QrMenu.Testler/EkipTestleri.cs#L9) | [Dispose](tests/QrMenu.Testler/EkipTestleri.cs#L26), [Kayitla_sahip_olur_ve_ikinci_isletme_ayni_hesaba_eklenir](tests/QrMenu.Testler/EkipTestleri.cs#L39), [Davet_mudur_olarak_hesap_acar_son_sahip_korunur_cikarilan_duser](tests/QrMenu.Testler/EkipTestleri.cs#L61), [Kayitli_kisi_daveti_kabul_eder_ve_isletme_silinince_hesabi_kalir](tests/QrMenu.Testler/EkipTestleri.cs#L86) |
| **EntegrasyonTestleri** | Kasa (ÇevikPos) entegrasyonu: anahtar, menü senkronu, stok, sipariş ve çağrı akışı, webhook güvenliği. | [EntegrasyonTestleri.cs:10](tests/QrMenu.Testler/EntegrasyonTestleri.cs#L10) | [Dispose](tests/QrMenu.Testler/EntegrasyonTestleri.cs#L34), [Anahtar_olusturulur_dogrulanir_silinir_ve_sinirlidir](tests/QrMenu.Testler/EntegrasyonTestleri.cs#L51), [Senkron_mevcut_menuyu_adla_baglar_ekler_gunceller_ve_bilgileri_korur](tests/QrMenu.Testler/EntegrasyonTestleri.cs#L76), [Senkron_hatada_hicbir_sey_yazmaz_ve_eksikleri_gizleyebilir](tests/QrMenu.Testler/EntegrasyonTestleri.cs#L112), [Stok_ve_tek_urun_guncelleme_siparisi_etkiler](tests/QrMenu.Testler/EntegrasyonTestleri.cs#L137), [Kasa_siparisleri_sirayla_okur_durumu_gunceller_ve_cagrilari_kapatir](tests/QrMenu.Testler/EntegrasyonTestleri.cs#L160), [Webhook_adresi_ve_imza_guvenli](tests/QrMenu.Testler/EntegrasyonTestleri.cs#L198), [SendAsync](tests/QrMenu.Testler/EntegrasyonTestleri.cs#L229), [Webhook_yeni_siparisi_imzali_gonderir_basarisizsa_tekrar_dener](tests/QrMenu.Testler/EntegrasyonTestleri.cs#L244), [Fiyat_tl_den_kurusa_yuvarlanir](tests/QrMenu.Testler/EntegrasyonTestleri.cs#L296) |
| **GorselTestleri** |  | [GorselTestleri.cs:9](tests/QrMenu.Testler/GorselTestleri.cs#L9) | [Tur_icerikten_anlasilir_uzantiya_guvenilmez](tests/QrMenu.Testler/GorselTestleri.cs#L46), [Gecersiz_ad_dosya_bulmaz](tests/QrMenu.Testler/GorselTestleri.cs#L64), [Kaydedilen_dosya_bulunur](tests/QrMenu.Testler/GorselTestleri.cs#L67), [Urun_gorseli_yalnizca_kendi_isletmesinde_degisir](tests/QrMenu.Testler/GorselTestleri.cs#L74), [Kullanilmayan_eski_dosyalar_temizlenir](tests/QrMenu.Testler/GorselTestleri.cs#L84), [Saatte_en_fazla_60_yukleme](tests/QrMenu.Testler/GorselTestleri.cs#L104), [Menu_ve_demo_kopyasi_fotograflari_tasir](tests/QrMenu.Testler/GorselTestleri.cs#L112), [Ornek_kafe_illustrasyonlari_bir_kez_eklenir](tests/QrMenu.Testler/GorselTestleri.cs#L136), [Illustrasyonlu_eski_kurulum_fotograflarla_guncellenir](tests/QrMenu.Testler/GorselTestleri.cs#L157), [Dispose](tests/QrMenu.Testler/GorselTestleri.cs#L175) |
| **HesapTestleri** |  | [HesapTestleri.cs:8](tests/QrMenu.Testler/HesapTestleri.cs#L8) | [Yonetici_kurulumu_dosyadaki_kodla_yapilir_ve_kod_silinir](tests/QrMenu.Testler/HesapTestleri.cs#L29), [Kayit_anahtari_bir_kez_kullanilir_ve_isletmeyi_aktif_eder](tests/QrMenu.Testler/HesapTestleri.cs#L43), [Suresi_dolan_anahtar_gecersizdir_yenisi_eskisini_iptal_eder](tests/QrMenu.Testler/HesapTestleri.cs#L60), [Kullanilan_eposta_anahtari_harcamaz](tests/QrMenu.Testler/HesapTestleri.cs#L73), [Askidaki_isletme_giris_yapamaz_ve_oturumu_duser](tests/QrMenu.Testler/HesapTestleri.cs#L85), [Gecersiz_kisa_ad_reddedilir](tests/QrMenu.Testler/HesapTestleri.cs#L109), [Ayni_kisa_ad_ikinci_kez_eklenemez](tests/QrMenu.Testler/HesapTestleri.cs#L116), [Donus_adresi_yalnizca_site_ici](tests/QrMenu.Testler/HesapTestleri.cs#L129), [Yonetici_sifresi_dosyadaki_kodla_sifirlanir](tests/QrMenu.Testler/HesapTestleri.cs#L133), [Yonetici_sifirlama_kodu_suresi_dolunca_gecmez_ve_kullanici_adi_degisebilir](tests/QrMenu.Testler/HesapTestleri.cs#L154), [Isletme_kullanicisi_baglantiyla_sifresini_yeniler_bir_kez](tests/QrMenu.Testler/HesapTestleri.cs#L170), [Isletme_sifirlama_baglantisi_24_saatte_doner](tests/QrMenu.Testler/HesapTestleri.cs#L192), [Sifremi_unuttum_kayitli_aktif_eposta_icin_bir_saatlik_tek_kullanimlik_kod_uretir](tests/QrMenu.Testler/HesapTestleri.cs#L203), [Eposta_ayari_dogrulanir_sifresi_diskte_sifreli_durur](tests/QrMenu.Testler/HesapTestleri.cs#L226), [Sifre_epostasi_kullanici_adini_kacislar_baglantiyi_icerir](tests/QrMenu.Testler/HesapTestleri.cs#L245), [Eposta_ayarli_degilken_sifre_talebi_yoneticiye_duser_baglanti_uretilince_kapanir](tests/QrMenu.Testler/HesapTestleri.cs#L254), [Yonetici_kurtarma_epostasi_kaydedilir_yeni_kod_bir_kez_doner](tests/QrMenu.Testler/HesapTestleri.cs#L268), [Isletme_adi_degisince_kisa_ad_ve_QR_adresi_ayni_kalir](tests/QrMenu.Testler/HesapTestleri.cs#L283), [Kisa_ad_degisince_eski_ad_yeniye_yonlenir_ve_baskasina_verilmez](tests/QrMenu.Testler/HesapTestleri.cs#L295), [Gecersiz_ya_da_ayrilmis_kisa_ad_reddedilir](tests/QrMenu.Testler/HesapTestleri.cs#L332), [Ornek_kafenin_kisa_adi_degistirilemez](tests/QrMenu.Testler/HesapTestleri.cs#L340), [Masa_QR_adresi_ozel_alan_adi_olsa_da_ana_adresle_uretilir](tests/QrMenu.Testler/HesapTestleri.cs#L348), [Dispose](tests/QrMenu.Testler/HesapTestleri.cs#L357) |
| **KampanyaDuyurusuTestleri** | Kampanya duyurusu: geçerli kodla yayınlanır, görünümler birlikte seçilir, kod durdurulunca kendiliğinden kalkar. | [KampanyaDuyurusuTestleri.cs:9](tests/QrMenu.Testler/KampanyaDuyurusuTestleri.cs#L9) | [Dispose](tests/QrMenu.Testler/KampanyaDuyurusuTestleri.cs#L25), [Kodsuz_yayinlanmaz_gecerli_kodla_sirali_gorunumler_gelir](tests/QrMenu.Testler/KampanyaDuyurusuTestleri.cs#L35), [Kod_durdurulunca_ve_yer_disinda_gosterilmez](tests/QrMenu.Testler/KampanyaDuyurusuTestleri.cs#L53) |
| **KarsilamaTestleri** | Karşılama ekranı: iletişim / sosyal medya bilgileri, kapak videosu, kapakta kategori düğmeleri. | [KarsilamaTestleri.cs:9](tests/QrMenu.Testler/KarsilamaTestleri.cs#L9) | [Dispose](tests/QrMenu.Testler/KarsilamaTestleri.cs#L29), [Instagram_kullanici_adina_indirgenir](tests/QrMenu.Testler/KarsilamaTestleri.cs#L53), [Gecersiz_instagram_reddedilir](tests/QrMenu.Testler/KarsilamaTestleri.cs#L61), [Numaralar_uluslararasi_bicime_cevrilir](tests/QrMenu.Testler/KarsilamaTestleri.cs#L70), [Gecersiz_numara_reddedilir](tests/QrMenu.Testler/KarsilamaTestleri.cs#L80), [Harita_baglantilari_kabul_edilir](tests/QrMenu.Testler/KarsilamaTestleri.cs#L91), [Harita_disi_ya_da_guvensiz_baglanti_reddedilir](tests/QrMenu.Testler/KarsilamaTestleri.cs#L98), [Wifi_ve_rezervasyon_kurallari](tests/QrMenu.Testler/KarsilamaTestleri.cs#L101), [Adresler_ve_gosterim_dogru_kurulur](tests/QrMenu.Testler/KarsilamaTestleri.cs#L112), [Json_gidip_gelir_bos_bilgi_bos_yazilir_bozuk_json_bos_okunur](tests/QrMenu.Testler/KarsilamaTestleri.cs#L125), [Yeni_isletmede_karsilama_alanlari_bos_gelir](tests/QrMenu.Testler/KarsilamaTestleri.cs#L136), [Panelden_kaydedilenler_menude_okunur](tests/QrMenu.Testler/KarsilamaTestleri.cs#L145), [Video_turu_dosya_basligindan_anlasilir](tests/QrMenu.Testler/KarsilamaTestleri.cs#L168), [Video_adi_gorsel_alanlarina_yazilamaz](tests/QrMenu.Testler/KarsilamaTestleri.cs#L180), [Yeni_menu_metinleri_her_dilde_var](tests/QrMenu.Testler/KarsilamaTestleri.cs#L189), [Wifi_qr_metni_standart_bicimde_ve_kacirilmis](tests/QrMenu.Testler/KarsilamaTestleri.cs#L202) |
| **MarkaTestleri** |  | [MarkaTestleri.cs:8](tests/QrMenu.Testler/MarkaTestleri.cs#L8) | [Dispose](tests/QrMenu.Testler/MarkaTestleri.cs#L17), [Acilista_varsayilan_guncelleme_sayfasi_yazilir](tests/QrMenu.Testler/MarkaTestleri.cs#L24), [Kaydedilen_metinler_kodlanarak_sayfaya_yazilir](tests/QrMenu.Testler/MarkaTestleri.cs#L31), [Bos_ya_da_uzun_metin_reddedilir](tests/QrMenu.Testler/MarkaTestleri.cs#L41), [Logo_sayfaya_gomulur_ve_kaldirilinca_varsayilana_doner](tests/QrMenu.Testler/MarkaTestleri.cs#L49), [Gorsel_olmayan_ya_da_buyuk_logo_reddedilir](tests/QrMenu.Testler/MarkaTestleri.cs#L61) |
| **MenuGelistirmeTestleri** | V21: kalori, "yanında iyi gider" önerileri, saate göre kategori, hazır menüler, fotoğraftan aktarma. | [MenuGelistirmeTestleri.cs:14](tests/QrMenu.Testler/MenuGelistirmeTestleri.cs#L14) | [Dispose](tests/QrMenu.Testler/MenuGelistirmeTestleri.cs#L35), [Sema_surumu_21_ve_yeni_sutunlar_varsayilanla_gelir](tests/QrMenu.Testler/MenuGelistirmeTestleri.cs#L44), [Kalori_ve_oneriler_kaydedilir_menude_okunur](tests/QrMenu.Testler/MenuGelistirmeTestleri.cs#L57), [Kalori_siniri_ve_en_fazla_uc_oneri](tests/QrMenu.Testler/MenuGelistirmeTestleri.cs#L70), [Baska_isletmenin_urunune_ek_bilgi_yazilamaz](tests/QrMenu.Testler/MenuGelistirmeTestleri.cs#L82), [Oneri_kaydi_bozuksa_guvenle_cozulur](tests/QrMenu.Testler/MenuGelistirmeTestleri.cs#L88), [Kategori_servis_saati](tests/QrMenu.Testler/MenuGelistirmeTestleri.cs#L103), [Kategori_saati_kaydedilir_ve_dogrulanir](tests/QrMenu.Testler/MenuGelistirmeTestleri.cs#L107), [Demo_kopyasinda_oneriler_ve_saatler_yeni_urunlere_esler](tests/QrMenu.Testler/MenuGelistirmeTestleri.cs#L122), [Hazir_menulerin_hepsi_hatasiz_cozulur](tests/QrMenu.Testler/MenuGelistirmeTestleri.cs#L140), [Hazir_menu_bos_isletmeye_eklenebilir](tests/QrMenu.Testler/MenuGelistirmeTestleri.cs#L154), [Yapay_zeka_ciktisi_toplu_ekle_bicimine_cevrilir](tests/QrMenu.Testler/MenuGelistirmeTestleri.cs#L164), [Dosya_turu_icerikten_taninir](tests/QrMenu.Testler/MenuGelistirmeTestleri.cs#L203), [Yeni_menu_metinleri_butun_dillerde_var](tests/QrMenu.Testler/MenuGelistirmeTestleri.cs#L206), [Fotograftan_aktarma_istegi_dogru_gider_ve_liste_doner](tests/QrMenu.Testler/MenuGelistirmeTestleri.cs#L254), [Fotograftan_aktarma_hatalari_anlasilir](tests/QrMenu.Testler/MenuGelistirmeTestleri.cs#L278) |
| **OdemeTestleri** | Paketim: havale bilgileri, ödeme bildirimi, onay → süre uzar, ret. | [OdemeTestleri.cs:9](tests/QrMenu.Testler/OdemeTestleri.cs#L9) | [Dispose](tests/QrMenu.Testler/OdemeTestleri.cs#L31), [Varsayilan_kapali_ve_fiyatlar_hazir](tests/QrMenu.Testler/OdemeTestleri.cs#L40), [Iban_dogrulanir](tests/QrMenu.Testler/OdemeTestleri.cs#L55), [Satis_acilirken_iban_ve_alici_zorunlu](tests/QrMenu.Testler/OdemeTestleri.cs#L62), [Gelir_onaylananlari_ay_ve_30_gun_olarak_toplar](tests/QrMenu.Testler/OdemeTestleri.cs#L79), [Kapaliyken_bildirim_yapilamaz](tests/QrMenu.Testler/OdemeTestleri.cs#L98), [Bildirim_onaylaninca_sure_uzar_ve_ikinci_onay_etkisiz](tests/QrMenu.Testler/OdemeTestleri.cs#L104), [Ret_sebebi_saklanir_ve_sure_degismez](tests/QrMenu.Testler/OdemeTestleri.cs#L132), [Demo_kopyasi_odeme_bildiremez](tests/QrMenu.Testler/OdemeTestleri.cs#L147), [Kupon_dogrulanir_ve_eklenir](tests/QrMenu.Testler/OdemeTestleri.cs#L155), [Kuponla_bildirim_indirimli_tutar_ve_sinir](tests/QrMenu.Testler/OdemeTestleri.cs#L169), [Kupon_suresi_dolunca_gecersiz](tests/QrMenu.Testler/OdemeTestleri.cs#L189) |
| **OrnekMenuTestleri** |  | [OrnekMenuTestleri.cs:8](tests/QrMenu.Testler/OrnekMenuTestleri.cs#L8) | [Dispose](tests/QrMenu.Testler/OrnekMenuTestleri.cs#L13), [Ornek_kafe_bir_kez_zenginlesir_panelde_degistirilen_alana_dokunulmaz](tests/QrMenu.Testler/OrnekMenuTestleri.cs#L16) |
| **OtomatikCeviriTestleri** |  | [OtomatikCeviriTestleri.cs:11](tests/QrMenu.Testler/OtomatikCeviriTestleri.cs#L11) | [SendAsync](tests/QrMenu.Testler/OtomatikCeviriTestleri.cs#L30), [MyMemory_cevirir_html_kacislarini_cozer_ve_sayar](tests/QrMenu.Testler/OtomatikCeviriTestleri.cs#L46), [MyMemory_gunluk_sinir_dolunca_hata_verir_ve_bekletir](tests/QrMenu.Testler/OtomatikCeviriTestleri.cs#L63), [MyMemory_uzun_metni_500_bayti_asmayan_parcalara_boler](tests/QrMenu.Testler/OtomatikCeviriTestleri.cs#L72), [Azure_toplu_cevirir_anahtar_ve_bolge_basliklariyla](tests/QrMenu.Testler/OtomatikCeviriTestleri.cs#L83), [Azure_hatalari_anlasilir_ve_bekletir](tests/QrMenu.Testler/OtomatikCeviriTestleri.cs#L100), [Ayarlar_sifreli_saklanir_ve_dogrulanir](tests/QrMenu.Testler/OtomatikCeviriTestleri.cs#L110), [Cevir](tests/QrMenu.Testler/OtomatikCeviriTestleri.cs#L130), [Zincir_sinir_dolan_servisi_atlar_ve_bir_sure_denemez](tests/QrMenu.Testler/OtomatikCeviriTestleri.cs#L140), [Zincir_eksik_kalanlari_sonraki_servise_verir_kapali_servisi_atlar](tests/QrMenu.Testler/OtomatikCeviriTestleri.cs#L158), [Zincir_hicbiri_cevirmezse_anlasilir_hata_verir](tests/QrMenu.Testler/OtomatikCeviriTestleri.cs#L169), [Zincir_ceviriyi_menuye_uygun_duzeltir](tests/QrMenu.Testler/OtomatikCeviriTestleri.cs#L183), [MyMemory_varsa_makine_cevirisini_tercih_eder](tests/QrMenu.Testler/OtomatikCeviriTestleri.cs#L187), [Dispose](tests/QrMenu.Testler/OtomatikCeviriTestleri.cs#L194), [Ek_dillerde_servislere_dogru_dil_kodu_gider](tests/QrMenu.Testler/OtomatikCeviriTestleri.cs#L201), [Zincir_hedef_dili_iletir_yalnizca_ingilizce_bilen_servisi_atlar](tests/QrMenu.Testler/OtomatikCeviriTestleri.cs#L221) |
| **PaketFiyatiTestleri** | Ana sayfadaki paket kartları fiyatı Ödemeler'deki fiyattan alır; elle yazılmış fiyat olduğu gibi kalır. | [PaketFiyatiTestleri.cs:7](tests/QrMenu.Testler/PaketFiyatiTestleri.cs#L7) | [Isaret_ve_eski_hazir_yazilar_odeme_fiyatini_gosterir](tests/QrMenu.Testler/PaketFiyatiTestleri.cs#L12), [Kazanc_satiri_gercek_fiyattan_hesaplanir_yoksa_gizlenir](tests/QrMenu.Testler/PaketFiyatiTestleri.cs#L22) |
| **PanelTestleri** |  | [PanelTestleri.cs:8](tests/QrMenu.Testler/PanelTestleri.cs#L8) | [Fiyat_okuma](tests/QrMenu.Testler/PanelTestleri.cs#L52), [Gecersiz_fiyat](tests/QrMenu.Testler/PanelTestleri.cs#L61), [Toplu_ekle_kategori_acar_urun_ekler_ayni_adliyi_gunceller_hata_varsa_hicbirini_eklemez](tests/QrMenu.Testler/PanelTestleri.cs#L64), [Isletme_baska_isletmenin_verisine_dokunamaz](tests/QrMenu.Testler/PanelTestleri.cs#L85), [Masalar_baska_isletmeden_degistirilemez](tests/QrMenu.Testler/PanelTestleri.cs#L112), [Masalar_numarayla_devam_eder_ve_QR_yenilenince_eskisi_calismaz](tests/QrMenu.Testler/PanelTestleri.cs#L123), [Gizli_urun_misafir_menusunde_gorunmez_ve_siralama_calisir](tests/QrMenu.Testler/PanelTestleri.cs#L138), [Calisma_saati_dogrulanir](tests/QrMenu.Testler/PanelTestleri.cs#L151), [Garson_cagrisi_isletmeye_ozel_acilip_kapanir](tests/QrMenu.Testler/PanelTestleri.cs#L161), [Dispose](tests/QrMenu.Testler/PanelTestleri.cs#L175), [Gorunum_varsayilanla_baslar_ve_yalniz_kendi_isletmesini_degistirir](tests/QrMenu.Testler/PanelTestleri.cs#L182), [Ozel_renk_ve_yazi_tipi_kaydedilir](tests/QrMenu.Testler/PanelTestleri.cs#L191), [Ozel_renk_her_zeminde_okunur](tests/QrMenu.Testler/PanelTestleri.cs#L210), [Gecersiz_gorunum_reddedilir](tests/QrMenu.Testler/PanelTestleri.cs#L225), [Tema_bilinmeyen_degerde_varsayilana_doner](tests/QrMenu.Testler/PanelTestleri.cs#L232), [Karsilama_ve_kapak_kaydedilir_sinir_asilinca_reddedilir](tests/QrMenu.Testler/PanelTestleri.cs#L240), [Kampanya_eklenir_siralanir_baska_isletme_dokunamaz](tests/QrMenu.Testler/PanelTestleri.cs#L253), [Kampanya_siniri_uygulanir](tests/QrMenu.Testler/PanelTestleri.cs#L271), [Alerjen_secenek_ve_ingilizce_kaydedilir_gecersizler_temizlenir](tests/QrMenu.Testler/PanelTestleri.cs#L279), [Dil_ayari_ve_ceviri_yedegi](tests/QrMenu.Testler/PanelTestleri.cs#L298) |
| **TopluMenuTestleri** |  | [PanelTestleri.cs:312](tests/QrMenu.Testler/PanelTestleri.cs#L312) | [ListeCozulur_KategoriUrunSecenekAciklama](tests/QrMenu.Testler/PanelTestleri.cs#L315), [HataliSatirlar_NumarasiylaBildirilir](tests/QrMenu.Testler/PanelTestleri.cs#L338) |
| **IcerikPaketiTestleri** |  | [PanelTestleri.cs:348](tests/QrMenu.Testler/PanelTestleri.cs#L348) | [Dispose](tests/QrMenu.Testler/PanelTestleri.cs#L351), [Paket_bir_kez_uygulanir_fotografli_urune_dokunmaz](tests/QrMenu.Testler/PanelTestleri.cs#L354), [Sil_listesi_yalnizca_adi_gecen_urunleri_o_kategoride_kaldirir](tests/QrMenu.Testler/PanelTestleri.cs#L391) |
| **SecenekCeviriTestleri** |  | [PanelTestleri.cs:417](tests/QrMenu.Testler/PanelTestleri.cs#L417) | [Ingilizce](tests/QrMenu.Testler/PanelTestleri.cs#L428), [Turkcede_aynen](tests/QrMenu.Testler/PanelTestleri.cs#L431) |
| **ProPanelTestleri** | Pro panel: "bugün tükendi" (menü, sipariş, ertesi gün) ve toplu fiyat. | [ProPanelTestleri.cs:9](tests/QrMenu.Testler/ProPanelTestleri.cs#L9) | [Dispose](tests/QrMenu.Testler/ProPanelTestleri.cs#L34), [Bugun_tukendi_siparisi_engeller_ertesi_gun_kendiliginden_kalkar](tests/QrMenu.Testler/ProPanelTestleri.cs#L43), [Toplu_fiyat_yuzde_tutar_yuvarlama_ve_secenekler](tests/QrMenu.Testler/ProPanelTestleri.cs#L67) |
| **SeoTestleri** |  | [SeoTestleri.cs:8](tests/QrMenu.Testler/SeoTestleri.cs#L8) | [Menu_yapisal_verisi_fiyat_ve_kanonik_icerir_az_urunlu_menu_gizlenir](tests/QrMenu.Testler/SeoTestleri.cs#L24), [Surum7_derin_icerik_ve_yeni_sayfalar_bir_kez_eklenir_yoneticinin_silgisi_geri_gelmez](tests/QrMenu.Testler/SeoTestleri.cs#L45) |
| **SiparisTestleri** | Masadan sipariş: fiyat sunucudan, kurallar, durum akışı, servis saati, özet. | [SiparisTestleri.cs:9](tests/QrMenu.Testler/SiparisTestleri.cs#L9) | [Dispose](tests/QrMenu.Testler/SiparisTestleri.cs#L32), [Tanitim_menusunde_siparis_acik_yeni_isletmede_kapali](tests/QrMenu.Testler/SiparisTestleri.cs#L48), [Fiyat_ve_ad_sunucudan_okunur_ayni_urun_birlesir](tests/QrMenu.Testler/SiparisTestleri.cs#L57), [Secenekli_urunde_porsiyon_zorunlu_ve_fiyati_secenekten](tests/QrMenu.Testler/SiparisTestleri.cs#L72), [Gecersiz_sepetler_reddedilir](tests/QrMenu.Testler/SiparisTestleri.cs#L96), [Ayni_masa_art_arda_siparis_bekler_ve_acik_siparis_siniri_var](tests/QrMenu.Testler/SiparisTestleri.cs#L119), [Durum_akisi_iptal_ve_baska_masa_goremez](tests/QrMenu.Testler/SiparisTestleri.cs#L134), [Eski_acik_siparis_alti_saatte_duser_ve_ozet_iptali_saymaz](tests/QrMenu.Testler/SiparisTestleri.cs#L158), [Servis_disi_kategoriden_siparis_verilmez](tests/QrMenu.Testler/SiparisTestleri.cs#L177), [Tanitim_masasinda_bekleme_yok](tests/QrMenu.Testler/SiparisTestleri.cs#L193), [Demo_kopyasi_siparis_ayarini_tasir](tests/QrMenu.Testler/SiparisTestleri.cs#L202), [Ceviri_anahtarlari_tum_dillerde_var](tests/QrMenu.Testler/SiparisTestleri.cs#L209) |
| **SiteTestleri** |  | [SiteTestleri.cs:6](tests/QrMenu.Testler/SiteTestleri.cs#L6) | [Kayit_yoksa_varsayilan_icerik_gelir_ve_gecerlidir](tests/QrMenu.Testler/SiteTestleri.cs#L20), [Kampanya_ve_fiyat_bolumleri_pasif_eklenir_ve_eski_icerige_bir_kez_gelir](tests/QrMenu.Testler/SiteTestleri.cs#L30), [Veri_sorumlusu_bos_kaydedilirse_varsayilan_kullanilir](tests/QrMenu.Testler/SiteTestleri.cs#L56), [Kaydedilen_icerik_okunur_kopya_bagimsizdir_sifirla_doner](tests/QrMenu.Testler/SiteTestleri.cs#L70), [Yalnizca_guvenli_adresler_kabul_edilir](tests/QrMenu.Testler/SiteTestleri.cs#L97), [Kotu_adresli_icerik_kaydedilmez](tests/QrMenu.Testler/SiteTestleri.cs#L101), [Denetim_bos_satirlari_atar_sinirlari_ve_kurallari_uygular](tests/QrMenu.Testler/SiteTestleri.cs#L110), [Ayni_capa_ve_gecersiz_capa_hata_verir](tests/QrMenu.Testler/SiteTestleri.cs#L135), [Uzun_metin_kirpilir_ve_hata_soylenir](tests/QrMenu.Testler/SiteTestleri.cs#L146), [Site_gorselleri_temizlikte_korunur](tests/QrMenu.Testler/SiteTestleri.cs#L159), [Numara_uluslararasi_bicime_cevrilir](tests/QrMenu.Testler/SiteTestleri.cs#L174), [Whatsapp_belireci_numaraya_ya_da_iletisim_bolumune_gider](tests/QrMenu.Testler/SiteTestleri.cs#L178), [Iletisim_ve_google_alanlari_denetlenir](tests/QrMenu.Testler/SiteTestleri.cs#L191), [Varsayilan_rehber_sayfalari_gecerli_ve_cevikpos_baglantisi_yok](tests/QrMenu.Testler/SiteTestleri.cs#L208), [Rehber_sayfasi_adresi_denetlenir](tests/QrMenu.Testler/SiteTestleri.cs#L223), [Eski_kayit_yukseltilir_cevikpos_iletisimi_kendi_bolumune_doner](tests/QrMenu.Testler/SiteTestleri.cs#L236), [Yeni_hazir_sayfalar_bir_kez_eklenir_silinen_geri_gelmez](tests/QrMenu.Testler/SiteTestleri.cs#L264), [Surum5_yirmi_dil_yeni_kartlar_ve_yazilar_bir_kez](tests/QrMenu.Testler/SiteTestleri.cs#L282), [Surum4_bir_kez_uygulanir_yoneticinin_metnine_dokunmaz](tests/QrMenu.Testler/SiteTestleri.cs#L307), [Surum6_gorselli_bolumler_bir_kez_eklenir_eski_yazi_bolumleri_gizlenir](tests/QrMenu.Testler/SiteTestleri.cs#L339), [Surum6_yoneticinin_duzenledigi_bolume_ve_metne_dokunmaz](tests/QrMenu.Testler/SiteTestleri.cs#L357), [Vitrindeki_her_tasarimin_ve_kartin_goruntusu_var](tests/QrMenu.Testler/SiteTestleri.cs#L378), [Dispose](tests/QrMenu.Testler/SiteTestleri.cs#L389) |
| **TelefonGirisiTestleri** | SMS koduyla giriş: kod yalnız doğrulanmış numaraya gider, 5 dk geçerli, 5 deneme; sınırlar bakiyeyi korur. | [TelefonGirisiTestleri.cs:10](tests/QrMenu.Testler/TelefonGirisiTestleri.cs#L10) | [Gonder](tests/QrMenu.Testler/TelefonGirisiTestleri.cs#L16), [Dispose](tests/QrMenu.Testler/TelefonGirisiTestleri.cs#L37), [Numara_temizlenir](tests/QrMenu.Testler/TelefonGirisiTestleri.cs#L50), [Cep_olmayan_reddedilir](tests/QrMenu.Testler/TelefonGirisiTestleri.cs#L60), [Dogrula_bagla_ve_telefonla_gir](tests/QrMenu.Testler/TelefonGirisiTestleri.cs#L63), [Kayitsiz_numaraya_sms_gitmez_ama_basarili_gorunur](tests/QrMenu.Testler/TelefonGirisiTestleri.cs#L86), [Sure_deneme_ve_gonderim_sinirlari](tests/QrMenu.Testler/TelefonGirisiTestleri.cs#L93) |
| **UygulamaTestleri** |  | [UygulamaTestleri.cs:8](tests/QrMenu.Testler/UygulamaTestleri.cs#L8) | [Panel_ve_yonetim_sayfalari_kendi_uygulamasina_aittir](tests/QrMenu.Testler/UygulamaTestleri.cs#L18), [Tanitim_ve_menu_sayfalari_uygulama_degildir](tests/QrMenu.Testler/UygulamaTestleri.cs#L27), [Panel_bildirimi_marka_adini_ve_simgeleri_tasir](tests/QrMenu.Testler/UygulamaTestleri.cs#L31), [Garson_bildirimi_gecerli_anahtari_acilis_adresine_ekler_gecersizi_eklemez](tests/QrMenu.Testler/UygulamaTestleri.cs#L42), [Her_acilis_gorseli_dosya_olarak_vardir](tests/QrMenu.Testler/UygulamaTestleri.cs#L57) |
| **YedekAnligiTestleri** |  | [YedekAnligiTestleri.cs:9](tests/QrMenu.Testler/YedekAnligiTestleri.cs#L9) | [Tutarli_kopya_yazilir_ve_yenilenir](tests/QrMenu.Testler/YedekAnligiTestleri.cs#L14), [Dispose](tests/QrMenu.Testler/YedekAnligiTestleri.cs#L37) |
| **YeniOzellikTestleri** | İstatistik, Google yorum bağlantısı ve ek diller. | [YeniOzellikTestleri.cs:10](tests/QrMenu.Testler/YeniOzellikTestleri.cs#L10) | [Dispose](tests/QrMenu.Testler/YeniOzellikTestleri.cs#L29), [Istatistik_ziyaretleri_ve_urun_bakislarini_raporlar](tests/QrMenu.Testler/YeniOzellikTestleri.cs#L38), [Istatistik_baska_isletmeye_karismaz_ve_bos_rapor_sifirdir](tests/QrMenu.Testler/YeniOzellikTestleri.cs#L71), [Botlar_ve_on_yuklemeler_sayilmaz](tests/QrMenu.Testler/YeniOzellikTestleri.cs#L89), [Google_yorum_adresi_kabul_edilir](tests/QrMenu.Testler/YeniOzellikTestleri.cs#L103), [Google_disi_yorum_adresi_reddedilir](tests/QrMenu.Testler/YeniOzellikTestleri.cs#L114), [Google_yorum_adresi_kaydedilir_ve_bos_birakilinca_kalkar](tests/QrMenu.Testler/YeniOzellikTestleri.cs#L118), [Ek_dil_listesi_gecersizleri_atar_ve_sirayi_sabitler](tests/QrMenu.Testler/YeniOzellikTestleri.cs#L128), [Ingilizce_ceviriler_degismedi_ek_diller_sozlukten_gelir](tests/QrMenu.Testler/YeniOzellikTestleri.cs#L138) |

<!-- /otomatik -->

</details>

## Son değişiklikler

En yenisi üstte. Her yenilikte bir satır eklenir.

| Tarih | Ne değişti | Nerede |
|---|---|---|
| 2 Ocak 2027 | README’ye satır numaralı harita ve “Nereyi değiştireceğim?” tablosu eklendi | `araclar/rehber.py` |
| 1 Ocak 2027 | Ana sayfadaki canlı demoya rezervasyon, iletişim, Wi-Fi ve dil seçici eklendi | `Pages/Shared/_DemoSahne.cshtml` |
