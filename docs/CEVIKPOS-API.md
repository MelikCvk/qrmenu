# QR Menü – Kasa (ÇevikPos) Entegrasyon API'si, sürüm 1

ÇevikPos'un (ya da başka bir kasa programının) QR menüye bağlanması için:

| Yön | Ne aktarılır | Uç |
|---|---|---|
| Kasa → QR | Menü, kategori, fiyat, porsiyon | `PUT /api/v1/menu` |
| Kasa → QR | Tek ürün fiyatı / görünürlüğü / tükendi | `PATCH /api/v1/urunler/{kod}` |
| Kasa → QR | Toplu "bugün tükendi" | `POST /api/v1/stok` |
| QR → Kasa | Masadan verilen siparişler | `GET /api/v1/siparisler` (+ webhook) |
| Kasa → QR | Sipariş durumu (hazır, teslim, iptal) | `POST /api/v1/siparisler/{id}/durum` |
| QR → Kasa | Garson çağır / hesap iste | `GET /api/v1/cagrilar` (+ webhook) |

Adres: `https://qrmenu.cevikpos.com/api/v1` (işletmenin kendi alan adı varsa o da olur).

## 1. Kimlik doğrulama

İşletme sahibi panelde **ÇevikPos** (Panel › üst menü › ÇevikPos) sayfasından anahtar oluşturur. Anahtar `qrm_` ile başlar,
yalnız bir kez gösterilir; QR Menü yalnız özetini saklar. İşletme anahtardan bulunur, adreste işletme bilgisi yoktur.

```
Authorization: Bearer qrm_xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx
```

(Alternatif başlık: `X-Api-Anahtari: qrm_...`)

| Kod | Anlamı |
|---|---|
| 401 | Anahtar yok, yanlış ya da silinmiş |
| 403 | İşletme askıda / kayıt bekliyor |
| 400 | Gövde hatalı (yanıtta `hata`, menüde ayrıca `hatalar` listesi) |
| 404 | Ürün / sipariş / çağrı bulunamadı |
| 409 | Sipariş zaten kapanmış |
| 429 | Çok fazla istek (anahtar başına dakikada 600) |

Bütün hata yanıtları: `{ "hata": "Türkçe açıklama" }`. Fiyatlar **TL** (ondalıklı sayı, örn. `120.5`), zamanlar **UTC Unix milisaniye**.

## 2. Bağlantı denemesi

`GET /api/v1/isletme`

```json
{ "id": 12, "ad": "Deniz Kafe", "slug": "deniz-kafe", "siparisAcik": true, "cagriAcik": true, "masalar": ["1", "2", "Bahçe 1"], "surum": 1 }
```

`masalar`: QR menüdeki masa adları. Siparişteki `masa` alanı bu adlardan biridir; ÇevikPos'taki masa ile adla eşleyin.

## 3. Menü senkronu (kasa → QR)

`PUT /api/v1/menu`

```json
{
  "kategoriler": [
    { "kod": "10", "ad": "Sıcak İçecekler" },
    { "kod": "20", "ad": "Tostlar" }
  ],
  "urunler": [
    { "kod": "1001", "kategori": "10", "ad": "Çay", "fiyat": 25 },
    { "kod": "1002", "kategori": "10", "ad": "Türk Kahvesi", "fiyat": 90, "aciklama": "Lokum ile" },
    { "kod": "2001", "kategori": "20", "ad": "Kaşarlı Tost", "fiyat": 120.5,
      "secenekler": [ { "ad": "Yarım", "fiyat": 70 }, { "ad": "Tam", "fiyat": 120.5 } ] }
  ],
  "eksikleriGizle": false
}
```

Yanıt: `{ "eklenen": 3, "guncellenen": 0, "gizlenen": 0, "yeniKategori": 2 }`

Kurallar:

- **Eşleme kasa koduyla** (`kod`, 1–50 karakter, işletme içinde benzersiz). Kod QR Menü'de ilk kez görülüyorsa ve
  menüde **aynı adlı, kodsuz** bir ürün/kategori varsa ona bağlanır; böylece panelden elle girilmiş menü kopyalanmaz.
- Zorunlu: `kod`, `kategori` (kategori kodu), `ad` (1–60), `fiyat` (0–1.000.000).
- İsteğe bağlı: `aciklama` (≤300), `gorunur` (true/false), `tukendi` (true/false), `secenekler` (en çok 6; ad 1–20).
  **Gönderilmeyen alan değişmez.** Fotoğraf, alerjen, kalori, rozet, İngilizce çeviri hiçbir zaman ezilmez
  (ad değişirse İngilizcesi otomatik yeniden çevrilir).
- `kategoriler` listesinde olmayan bir kategori kodu, daha önce gönderilmişse kullanılabilir.
- Hepsi önce doğrulanır: **tek bir hata varsa hiçbir değişiklik yapılmaz** (`400`, `hatalar` listesinde `urunler[3]: ...` gibi).
- Ürün **hiç silinmez**. `eksikleriGizle: true` gönderilirse listede olmayan ürünler menüde gizlenir (panelden geri açılabilir).
- Sınırlar: işletme başına 50 kategori, 500 ürün.

Önerilen kullanım: kasa açılışında ve menü değiştikçe tüm menüyü gönderin; fiyat değişikliğinde `PATCH` yeterli.

`GET /api/v1/menu`: QR Menü'deki güncel menü (kodsuz ürünler `kod: ""` ile gelir).

## 4. Tek ürün ve stok

`PATCH /api/v1/urunler/1001`

```json
{ "fiyat": 30, "gorunur": true, "tukendi": false }
```

Alanların hepsi isteğe bağlı. Yanıt: güncel ürün.

`POST /api/v1/stok`

```json
{ "urunler": [ { "kod": "1002", "tukendi": true }, { "kod": "2001", "tukendi": false } ] }
```

Yanıt: `{ "guncellenen": 2, "bulunamayan": [] }`

"Tükendi" o günle sınırlıdır: menüde "Bugün tükendi" görünür, sipariş verilemez; **ertesi gün kendiliğinden** yeniden satışa açılır.

## 5. Siparişler (QR → kasa)

`GET /api/v1/siparisler?sonra=0&adet=50`

```json
{
  "siparisler": [
    {
      "id": 418, "masa": "7", "durum": "yeni", "not": "Az pişmiş", "toplam": 1300,
      "olusturma": 1798663289010, "guncelleme": 1798663289010,
      "kalemler": [
        { "urunId": 1, "urunKod": "1001", "ad": "Çay", "secenek": "", "adet": 2, "birimFiyat": 25, "tutar": 50 }
      ]
    }
  ],
  "sonra": 418
}
```

- `sonra`: kasanın gördüğü son sipariş numarası. Yanıttaki `sonra` değerini saklayıp bir sonraki istekte gönderin;
  kasa kapalıyken gelen siparişler kaybolmaz, açılınca kaldığı yerden alınır.
- `urunKod`: ürünün kasa kodu (kasadan gelmemiş ürünse `""`, o zaman `ad` ile eşleyin).
- `ad` ve `birimFiyat` sipariş anındaki değerlerdir.
- Durumu değişen siparişler (ör. garson ekranından iptal): `GET /api/v1/siparisler?degisen=<ms>` → `guncelleme` değeri bu
  zamandan büyük olanlar; yanıttaki `degisen` değerini saklayın.

`POST /api/v1/siparisler/418/durum`

```json
{ "durum": "hazir" }
```

`durum`: `hazirlaniyor`, `hazir`, `teslim`, `iptal`. Garson/mutfak ekranı ve misafirin telefonu anında güncellenir.
Aynı durumu tekrar göndermek sorun değildir; kapanmış (teslim/iptal) sipariş açılamaz (`409`).

## 6. Garson çağrıları

`GET /api/v1/cagrilar?sonra=0`

```json
{ "cagrilar": [ { "id": 77, "masa": "7", "tur": "hesap", "durum": "bekliyor", "olusturma": 1798663290182, "guncelleme": 1798663290182 } ], "sonra": 77 }
```

`tur`: `garson` | `hesap`. `POST /api/v1/cagrilar/77/kapat` → çağrı kapanır (misafir "garson geliyor" görür).

## 7. Anında haber alma

İki yol var, ikisi birlikte de kullanılabilir.

**a) Uzun sorgu (önerilen, kurulum gerektirmez):** `GET /api/v1/bekle?surum=<son sürüm>` yeni sipariş/çağrı olana kadar
(en çok 20 sn) açık bekler ve `{ "surum": 123 }` döner. Sürüm değiştiyse siparişleri/çağrıları okuyun, sonra yeni sürümle
tekrar bekleyin. Restoran bilgisayarı dışarıdan erişilemese de çalışır; sipariş birkaç yüz milisaniyede kasaya düşer.

**b) Webhook:** panelde webhook adresi girilirse yeni sipariş ve çağrı o adrese `POST` edilir:

```
POST https://kasa.isletmem.com/qrmenu
Content-Type: application/json
X-QrMenu-Olay: siparis.yeni          (siparis.yeni | cagri.yeni | deneme)
X-QrMenu-Imza: sha256=<hex>

{ "olay": "siparis.yeni", "isletme": 12, "zaman": 1798663289100, "veri": { ...siparişlerdeki biçim... } }
```

- İmza: gövdenin, paneldeki imza anahtarıyla (`whsec_...`) HMAC-SHA256'sı. Doğrulamadan işlemeyin.
- 2xx dışı yanıt ya da zaman aşımında (10 sn) 5 sn ve 30 sn sonra tekrar denenir. Yerel ağ adreslerine (192.168.x.x vb.) gönderilmez.
- Webhook kaçırılsa da kayıt kaybolmaz: kasa `GET /siparisler?sonra=` ile tamamlar. Aynı sipariş iki kez gelebilir, `id` ile tekilleştirin.

## 8. C# örnek istemci (ÇevikPos için)

> Hazır, test edilmiş istemci: [`istemci/CevikPos`](../istemci/CevikPos/BENIOKU.md) (`QrMenuIstemcisi.cs` + `QrMenuDinleyici.cs`). Aşağıdaki kısa örnek yalnızca fikir vermek içindir.

```csharp
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;

public sealed class QrMenuIstemcisi : IDisposable
{
    private readonly HttpClient _http;

    public QrMenuIstemcisi(string anahtar, string adres = "https://qrmenu.cevikpos.com/api/v1/")
    {
        _http = new HttpClient { BaseAddress = new Uri(adres), Timeout = TimeSpan.FromSeconds(30) };
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", anahtar);
    }

    public record Secenek(string Ad, decimal Fiyat);
    public record Urun(string Kod, string Kategori, string Ad, decimal Fiyat, string? Aciklama = null, List<Secenek>? Secenekler = null);
    public record Kategori(string Kod, string Ad);
    public record Kalem(long? UrunId, string UrunKod, string Ad, string Secenek, int Adet, decimal BirimFiyat, decimal Tutar);
    public record Siparis(long Id, string Masa, string Durum, string Not, decimal Toplam, long Olusturma, List<Kalem> Kalemler);
    public record SiparisListesi(List<Siparis> Siparisler, long Sonra);
    public record Cagri(long Id, string Masa, string Tur, string Durum);
    public record CagriListesi(List<Cagri> Cagrilar, long Sonra);
    record Surum(long surum);

    public async Task MenuGonder(IEnumerable<Kategori> kategoriler, IEnumerable<Urun> urunler, bool eksikleriGizle = false)
    {
        var y = await _http.PutAsJsonAsync("menu", new { kategoriler, urunler, eksikleriGizle });
        if (!y.IsSuccessStatusCode) throw new Exception(await y.Content.ReadAsStringAsync());
    }

    public Task<HttpResponseMessage> FiyatDegistir(string kod, decimal fiyat) =>
        _http.PatchAsJsonAsync($"urunler/{Uri.EscapeDataString(kod)}", new { fiyat });

    public Task<HttpResponseMessage> Tukendi(string kod, bool tukendi) =>
        _http.PostAsJsonAsync("stok", new { urunler = new[] { new { kod, tukendi } } });

    public Task<HttpResponseMessage> DurumBildir(long siparisId, string durum) =>   // hazirlaniyor | hazir | teslim | iptal
        _http.PostAsJsonAsync($"siparisler/{siparisId}/durum", new { durum });

    /// <summary>Kasa açık olduğu sürece çalışır; yeni sipariş ve çağrıları anında verir. sonSiparis/sonCagri'yi kalıcı saklayın.</summary>
    public async Task Dinle(Func<Siparis, Task> yeniSiparis, Func<Cagri, Task> yeniCagri,
        long sonSiparis, long sonCagri, Action<long, long> imlecKaydet, CancellationToken iptal)
    {
        long? surum = null;
        while (!iptal.IsCancellationRequested)
        {
            try
            {
                var s = await _http.GetFromJsonAsync<SiparisListesi>($"siparisler?sonra={sonSiparis}", iptal);
                foreach (var x in s!.Siparisler) await yeniSiparis(x);
                sonSiparis = s.Sonra;
                var c = await _http.GetFromJsonAsync<CagriListesi>($"cagrilar?sonra={sonCagri}", iptal);
                foreach (var x in c!.Cagrilar) await yeniCagri(x);
                sonCagri = c.Sonra;
                imlecKaydet(sonSiparis, sonCagri);
                // Yeni bir şey olana kadar (en çok 20 sn) bekle
                surum = (await _http.GetFromJsonAsync<Surum>($"bekle?surum={surum}", iptal))!.surum;
            }
            catch (Exception) when (!iptal.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromSeconds(5), iptal); // internet kesildi: biraz sonra tekrar
            }
        }
    }

    /// <summary>Webhook kullanıyorsanız gelen isteği böyle doğrulayın.</summary>
    public static bool ImzaDogruMu(string govde, string imzaBasligi, string gizli)
    {
        var beklenen = "sha256=" + Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(gizli), Encoding.UTF8.GetBytes(govde))).ToLowerInvariant();
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(beklenen), Encoding.UTF8.GetBytes(imzaBasligi));
    }

    public void Dispose() => _http.Dispose();
}
```

Kullanım:

```csharp
using var qr = new QrMenuIstemcisi(ayarlar.QrMenuAnahtari);
await qr.MenuGonder(
    kategoriler: db.Gruplar.Select(g => new QrMenuIstemcisi.Kategori(g.Kod, g.Ad)),
    urunler: db.Stoklar.Where(s => s.QrMenudeGoster)
        .Select(s => new QrMenuIstemcisi.Urun(s.Kod, s.GrupKod, s.Ad, s.SatisFiyati)));

_ = qr.Dinle(
    yeniSiparis: async s => adisyonlar.MasayaEkle(s.Masa, s.Kalemler, s.Not, kaynak: "QR " + s.Id),
    yeniCagri: async c => ekran.Uyari($"Masa {c.Masa}: {(c.Tur == "hesap" ? "hesap istiyor" : "garson çağırıyor")}"),
    sonSiparis: ayarlar.QrSonSiparis, sonCagri: ayarlar.QrSonCagri,
    imlecKaydet: (s, c) => ayarlar.Kaydet(s, c),
    iptal: kapanis.Token);
```
