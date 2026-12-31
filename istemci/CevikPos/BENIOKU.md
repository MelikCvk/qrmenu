# ÇevikPos – QR Menü bağlantısı (C#)

İki dosyayı ÇevikPos projesine kopyalamanız yeterli; ek NuGet paketi gerekmez.

| Dosya | Ne yapar |
|---|---|
| `QrMenuIstemcisi.cs` | API çağrıları: bağlantı, menü gönderme, fiyat, tükendi, sipariş durumu, çağrı kapatma, webhook imzası |
| `QrMenuDinleyici.cs` | Arka planda çalışır; yeni sipariş, durum değişikliği ve garson çağrısını anında verir, kaldığı yeri dosyada saklar |

**Uyumluluk:** .NET Framework 4.6.2+ (WinForms/WPF) ve .NET 6/8/10. C# 7.3 ile derlenir.
.NET Framework projesinde **System.Net.Http** ve **System.Runtime.Serialization** başvuruları ekli olmalı
(Proje › Başvuru Ekle › Derlemeler).

API belgesi: `docs/CEVIKPOS-API.md`.

## 1. Ayarlar

İşletme panelinde **ÇevikPos** sayfasından anahtar oluşturulur (`qrm_...`). ÇevikPos ayarlarına iki alan ekleyin:

- QR Menü API anahtarı (şifre gibi saklayın)
- QR Menü açık/kapalı

```csharp
using CevikPos.QrMenu;

// Uygulama boyunca tek örnek
QrMenuIstemcisi qr = new QrMenuIstemcisi(ayarlar.QrMenuAnahtari);

// "Bağlantıyı dene" düğmesi
var isletme = await qr.IsletmeAsync();
MessageBox.Show($"Bağlandı: {isletme.Ad}\nMasalar: {string.Join(", ", isletme.Masalar)}");
```

## 2. Menüyü gönderme (kasa → QR)

Açılışta ve menü değişince bütün menüyü gönderin. Ürünler stok koduyla eşlenir; QR menüde aynı adla elle girilmiş ürün
varsa ona bağlanır (kopya açılmaz). Fotoğraf, alerjen, açıklama QR menüde kalır.

```csharp
var kategoriler = db.StokGruplari
    .Select(g => new QrKategori(g.Kod, g.Ad));

var urunler = db.Stoklar
    .Where(s => s.Aktif && s.QrMenudeGoster)
    .Select(s => new QrUrun(s.Kod, s.GrupKod, s.Ad, s.SatisFiyati)
    {
        // Porsiyonlu ürün (isteğe bağlı; en çok 6)
        Secenekler = s.Porsiyonlar.Count == 0 ? null
            : s.Porsiyonlar.Select(p => new QrSecenek(p.Ad, p.Fiyat)).ToList()
    });

try
{
    var sonuc = await qr.MenuGonderAsync(kategoriler, urunler);
    log.Bilgi("QR menü: " + sonuc);              // "3 eklendi, 120 güncellendi, ..."
}
catch (QrMenuHatasi h)
{
    // Tek hata varsa hiçbir şey değişmez; h.Hatalar: "urunler[12]: ad 1–60 karakter olmalı." gibi
    MessageBox.Show(h.Message, "QR Menü");
}
```

Fiyat ya da stok değiştiğinde tek ürün yeterli:

```csharp
await qr.FiyatDegistirAsync(stok.Kod, stok.SatisFiyati);
await qr.TukendiAsync(stok.Kod, true);   // "Bugün tükendi"; ertesi gün kendiliğinden kalkar
await qr.TukendiAsync(stok.Kod, false);  // yeniden satışta
```

## 3. Siparişleri ve çağrıları alma (QR → kasa)

```csharp
QrMenuDinleyici dinleyici = new QrMenuDinleyici(qr)   // kaldığı yer: %ProgramData%\CevikPos\qrmenu-imlec.txt
{
    YeniSiparis = async s =>
    {
        // Aynı sipariş iki kez gelebilir (ör. elektrik kesildi): numarayla tekilleştirin
        if (db.AdisyonVarMi(kaynak: "QR", disNo: s.Id)) return;

        var masa = db.MasaBul(s.Masa);           // QR menüdeki masa adı = ÇevikPos masa adı
        var adisyon = db.AcikAdisyon(masa) ?? db.AdisyonAc(masa);
        foreach (var k in s.Kalemler)
        {
            var stok = k.UrunKod != "" ? db.StokBul(k.UrunKod) : db.StokBulAdla(k.Ad);
            db.SatirEkle(adisyon, stok, k.Adet, k.BirimFiyat, aciklama: k.Secenek);
        }
        if (s.Not != "") db.NotEkle(adisyon, s.Not);
        db.DisNoKaydet(adisyon, "QR", s.Id);

        ekran.BeginInvoke(() => ekran.Uyari($"Masa {s.Masa}: QR sipariş ({s.Toplam:N2} ₺)"));
        await qr.DurumBildirAsync(s.Id, QrDurum.Hazirlaniyor);   // misafir "hazırlanıyor" görür
    },

    SiparisDegisti = async s =>
    {
        // Garson ekranından iptal edildiyse adisyondan düşün
        if (s.Durum == QrDurum.Iptal) db.QrSiparisIptal(s.Id);
    },

    YeniCagri = async c =>
    {
        ekran.BeginInvoke(() => ekran.Uyari(c.HesapIstiyor ? $"Masa {c.Masa} hesap istiyor" : $"Masa {c.Masa} garson çağırıyor"));
    },

    BaglantiDegisti = bagli => ekran.BeginInvoke(() => durumCubugu.QrMenu = bagli ? "QR Menü: bağlı" : "QR Menü: bağlantı yok"),
    Hata = e => log.Hata("QR Menü", e)
};

dinleyici.Baslat();             // program açılışında
// ...
await dinleyici.DurdurAsync();  // program kapanırken
```

Mutfak / garson tarafında durum değişince bildirin:

```csharp
await qr.DurumBildirAsync(qrSiparisNo, QrDurum.Hazir);    // misafirin telefonunda "hazır"
await qr.DurumBildirAsync(qrSiparisNo, QrDurum.Teslim);
await qr.CagriKapatAsync(cagriNo);                         // misafir "garson geliyor" görür
```

## Önemli notlar

- **Olaylar arka plan iş parçacığında** çalışır: ekrana yazarken `BeginInvoke` / `Dispatcher` kullanın.
- Olay işleyicisi hata fırlatırsa o kayıt işlenmemiş sayılır, birkaç saniye sonra yeniden verilir.
- İlk kurulumda QR menüdeki eski siparişler aktarılmaz (`IlkAcilistaEskileriAtla = true`).
- İnternet kesilirse dinleyici 2, 4, 8 … 60 saniye arayla yeniden dener; geri gelince kaçanları alır.
- Anahtar silinirse (`401`) dinleyici durur ve `Hata` olayına `QrMenuHatasi` (AnahtarGecersiz = true) gelir.
- Masa eşlemesi adla yapılır: QR menüdeki masa adlarını (`isletme.Masalar`) ÇevikPos'taki adlarla aynı yapın.
- Webhook kullanacaksanız: `QrMenuIstemcisi.ImzaDogruMu(govde, imzaBasligi, gizli)` ile doğrulayın,
  `QrMenuIstemcisi.WebhookSiparisi(govde)` ile okuyun. Çoğu kurulumda dinleyici yeterlidir, webhook gerekmez.
