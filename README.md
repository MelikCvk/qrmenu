# ÇevikPos QR Menü — A'dan Z'ye teknik kılavuz

> **Adres:** https://qrmenu.cevikpos.com · **Depo:** `MelikCvk/qrmenu` (dal: `main`)
> **Teknoloji:** ASP.NET Core 10 (Razor Pages) + SQLite · Windows / IIS (Plesk) · GitHub Actions ile FTP yayını
>
> Bu belge bir şey bozulduğunda **"nereye bakayım?"** sorusunu nokta atışı cevaplamak için yazıldı.
> Kod değiştikçe güncel tutulur: yeni tablo, sayfa veya ayar eklendiğinde ilgili bölüm de güncellenir.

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
