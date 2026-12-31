// QR Menü kasa entegrasyonu – ÇevikPos istemcisi (API sürüm 1)
// .NET Framework 4.6.2+ ve .NET 6+ ile derlenir; ek paket gerekmez (C# 7.3 uyumlu).
// Belge: docs/CEVIKPOS-API.md

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CevikPos.QrMenu
{
    // ---------------- Gönderilen veriler (kasa → QR) ----------------

    [DataContract]
    public sealed class QrKategori
    {
        public QrKategori() { }
        public QrKategori(string kod, string ad) { Kod = kod; Ad = ad; }

        /// <summary>Kasadaki grup kodu (1–50 karakter, işletmede benzersiz).</summary>
        [DataMember(Name = "kod")] public string Kod { get; set; }
        /// <summary>Menüde görünen ad (1–40 karakter).</summary>
        [DataMember(Name = "ad")] public string Ad { get; set; }
    }

    [DataContract]
    public sealed class QrSecenek
    {
        public QrSecenek() { }
        public QrSecenek(string ad, decimal fiyat) { Ad = ad; Fiyat = fiyat; }

        /// <summary>Porsiyon / boy adı (1–20 karakter): "Yarım", "Büyük".</summary>
        [DataMember(Name = "ad")] public string Ad { get; set; }
        [DataMember(Name = "fiyat")] public decimal Fiyat { get; set; }
    }

    /// <summary>Boş (null) bırakılan alanlar gönderilmez ve QR menüde değişmez.</summary>
    [DataContract]
    public sealed class QrUrun
    {
        public QrUrun() { }
        public QrUrun(string kod, string kategoriKod, string ad, decimal fiyat) { Kod = kod; Kategori = kategoriKod; Ad = ad; Fiyat = fiyat; }

        /// <summary>Kasadaki stok kodu (1–50 karakter, işletmede benzersiz). Eşleme bununla yapılır.</summary>
        [DataMember(Name = "kod")] public string Kod { get; set; }
        /// <summary>Kategori (grup) kodu.</summary>
        [DataMember(Name = "kategori")] public string Kategori { get; set; }
        /// <summary>Ürün adı (1–60 karakter).</summary>
        [DataMember(Name = "ad")] public string Ad { get; set; }
        /// <summary>TL, 0–1.000.000.</summary>
        [DataMember(Name = "fiyat")] public decimal Fiyat { get; set; }
        [DataMember(Name = "aciklama", EmitDefaultValue = false)] public string Aciklama { get; set; }
        [DataMember(Name = "gorunur", EmitDefaultValue = false)] public bool? Gorunur { get; set; }
        [DataMember(Name = "tukendi", EmitDefaultValue = false)] public bool? Tukendi { get; set; }
        /// <summary>En çok 6 porsiyon. Null: mevcut seçenekler korunur; boş liste: seçenekler kaldırılır.</summary>
        [DataMember(Name = "secenekler", EmitDefaultValue = false)] public List<QrSecenek> Secenekler { get; set; }
    }

    [DataContract]
    public sealed class QrStok
    {
        public QrStok() { }
        public QrStok(string kod, bool tukendi) { Kod = kod; Tukendi = tukendi; }
        [DataMember(Name = "kod")] public string Kod { get; set; }
        [DataMember(Name = "tukendi")] public bool Tukendi { get; set; }
    }

    [DataContract]
    public sealed class QrUrunGuncelleme
    {
        [DataMember(Name = "fiyat", EmitDefaultValue = false)] public decimal? Fiyat { get; set; }
        [DataMember(Name = "gorunur", EmitDefaultValue = false)] public bool? Gorunur { get; set; }
        [DataMember(Name = "tukendi", EmitDefaultValue = false)] public bool? Tukendi { get; set; }
    }

    // ---------------- Gelen veriler (QR → kasa) ----------------

    [DataContract]
    public sealed class QrIsletme
    {
        [DataMember(Name = "id")] public long Id { get; set; }
        [DataMember(Name = "ad")] public string Ad { get; set; }
        [DataMember(Name = "slug")] public string Slug { get; set; }
        [DataMember(Name = "siparisAcik")] public bool SiparisAcik { get; set; }
        [DataMember(Name = "cagriAcik")] public bool CagriAcik { get; set; }
        /// <summary>QR menüdeki masa adları; siparişin Masa alanı bunlardan biridir.</summary>
        [DataMember(Name = "masalar")] public List<string> Masalar { get; set; }
    }

    [DataContract]
    public sealed class QrSenkronSonucu
    {
        [DataMember(Name = "eklenen")] public int Eklenen { get; set; }
        [DataMember(Name = "guncellenen")] public int Guncellenen { get; set; }
        [DataMember(Name = "gizlenen")] public int Gizlenen { get; set; }
        [DataMember(Name = "yeniKategori")] public int YeniKategori { get; set; }
        public override string ToString() => $"{Eklenen} eklendi, {Guncellenen} güncellendi, {Gizlenen} gizlendi, {YeniKategori} yeni kategori";
    }

    [DataContract]
    public sealed class QrMenuUrunu
    {
        [DataMember(Name = "id")] public long Id { get; set; }
        /// <summary>Kasa kodu; panelden elle eklenmiş ürünlerde boş.</summary>
        [DataMember(Name = "kod")] public string Kod { get; set; }
        [DataMember(Name = "ad")] public string Ad { get; set; }
        [DataMember(Name = "aciklama")] public string Aciklama { get; set; }
        [DataMember(Name = "fiyat")] public decimal Fiyat { get; set; }
        [DataMember(Name = "gorunur")] public bool Gorunur { get; set; }
        [DataMember(Name = "tukendi")] public bool Tukendi { get; set; }
        [DataMember(Name = "secenekler")] public List<QrSecenek> Secenekler { get; set; }
    }

    [DataContract]
    public sealed class QrMenuKategorisi
    {
        [DataMember(Name = "id")] public long Id { get; set; }
        [DataMember(Name = "kod")] public string Kod { get; set; }
        [DataMember(Name = "ad")] public string Ad { get; set; }
        [DataMember(Name = "urunler")] public List<QrMenuUrunu> Urunler { get; set; }
    }

    [DataContract]
    public sealed class QrKalem
    {
        [DataMember(Name = "urunId")] public long? UrunId { get; set; }
        /// <summary>Ürünün kasa kodu; boşsa ürün kasadan gelmemiştir, Ad ile eşleyin.</summary>
        [DataMember(Name = "urunKod")] public string UrunKod { get; set; }
        [DataMember(Name = "ad")] public string Ad { get; set; }
        /// <summary>Seçilen porsiyon ("Büyük"); yoksa boş.</summary>
        [DataMember(Name = "secenek")] public string Secenek { get; set; }
        [DataMember(Name = "adet")] public int Adet { get; set; }
        [DataMember(Name = "birimFiyat")] public decimal BirimFiyat { get; set; }
        [DataMember(Name = "tutar")] public decimal Tutar { get; set; }
    }

    [DataContract]
    public sealed class QrSiparis
    {
        [DataMember(Name = "id")] public long Id { get; set; }
        [DataMember(Name = "masa")] public string Masa { get; set; }
        /// <summary>yeni | hazirlaniyor | hazir | teslim | iptal (bkz. <see cref="QrDurum"/>).</summary>
        [DataMember(Name = "durum")] public string Durum { get; set; }
        [DataMember(Name = "not")] public string Not { get; set; }
        [DataMember(Name = "toplam")] public decimal Toplam { get; set; }
        /// <summary>UTC Unix ms.</summary>
        [DataMember(Name = "olusturma")] public long Olusturma { get; set; }
        [DataMember(Name = "guncelleme")] public long Guncelleme { get; set; }
        [DataMember(Name = "kalemler")] public List<QrKalem> Kalemler { get; set; }

        public DateTime OlusturmaYerel => DateTimeOffset.FromUnixTimeMilliseconds(Olusturma).LocalDateTime;
    }

    [DataContract]
    public sealed class QrSiparisListesi
    {
        [DataMember(Name = "siparisler")] public List<QrSiparis> Siparisler { get; set; }
        [DataMember(Name = "sonra")] public long Sonra { get; set; }
        [DataMember(Name = "degisen")] public long? Degisen { get; set; }
    }

    [DataContract]
    public sealed class QrCagri
    {
        [DataMember(Name = "id")] public long Id { get; set; }
        [DataMember(Name = "masa")] public string Masa { get; set; }
        /// <summary>garson | hesap</summary>
        [DataMember(Name = "tur")] public string Tur { get; set; }
        /// <summary>bekliyor | yolda | tamam | zamanasimi</summary>
        [DataMember(Name = "durum")] public string Durum { get; set; }
        [DataMember(Name = "olusturma")] public long Olusturma { get; set; }
        [DataMember(Name = "guncelleme")] public long Guncelleme { get; set; }
        public bool HesapIstiyor => Tur == "hesap";
    }

    [DataContract]
    public sealed class QrCagriListesi
    {
        [DataMember(Name = "cagrilar")] public List<QrCagri> Cagrilar { get; set; }
        [DataMember(Name = "sonra")] public long Sonra { get; set; }
    }

    public static class QrDurum
    {
        public const string Yeni = "yeni";
        public const string Hazirlaniyor = "hazirlaniyor";
        public const string Hazir = "hazir";
        public const string Teslim = "teslim";
        public const string Iptal = "iptal";
        public static bool Acik(string durum) => durum == Yeni || durum == Hazirlaniyor || durum == Hazir;
    }

    /// <summary>API'nin döndürdüğü hata. Hatalar: menü gönderiminde satır satır sorunlar ("urunler[3]: ...").</summary>
    public sealed class QrMenuHatasi : Exception
    {
        public QrMenuHatasi(int durumKodu, string mesaj, IReadOnlyList<string> hatalar = null)
            : base(hatalar != null && hatalar.Count > 0 ? mesaj + Environment.NewLine + string.Join(Environment.NewLine, hatalar) : mesaj)
        {
            DurumKodu = durumKodu;
            Hatalar = hatalar ?? new List<string>();
        }

        /// <summary>HTTP kodu: 401 anahtar geçersiz, 403 işletme etkin değil, 400 hatalı veri, 404 bulunamadı, 409 sipariş kapanmış, 429 çok istek.</summary>
        public int DurumKodu { get; }
        public IReadOnlyList<string> Hatalar { get; }
        public bool AnahtarGecersiz => DurumKodu == 401;
    }

    // ---------------- İstemci ----------------

    /// <summary>
    /// QR Menü API istemcisi. Tek örnek oluşturup uygulama boyunca kullanın (iş parçacığı güvenli).
    /// </summary>
    public sealed class QrMenuIstemcisi : IDisposable
    {
        public const string VarsayilanAdres = "https://qrmenu.cevikpos.com/api/v1/";
        private readonly HttpClient _http;

        [DataContract] private sealed class HataYaniti { [DataMember(Name = "hata")] public string Hata { get; set; } [DataMember(Name = "hatalar")] public List<string> Hatalar { get; set; } }
        [DataContract] private sealed class SurumYaniti { [DataMember(Name = "surum")] public long Surum { get; set; } }
        [DataContract] private sealed class MenuYaniti { [DataMember(Name = "kategoriler")] public List<QrMenuKategorisi> Kategoriler { get; set; } }
        [DataContract] private sealed class MenuIstegi
        {
            [DataMember(Name = "kategoriler")] public List<QrKategori> Kategoriler { get; set; }
            [DataMember(Name = "urunler")] public List<QrUrun> Urunler { get; set; }
            [DataMember(Name = "eksikleriGizle")] public bool EksikleriGizle { get; set; }
        }
        [DataContract] private sealed class StokIstegi { [DataMember(Name = "urunler")] public List<QrStok> Urunler { get; set; } }
        [DataContract] private sealed class DurumIstegi { [DataMember(Name = "durum")] public string Durum { get; set; } }

        /// <param name="anahtar">Panel › ÇevikPos sayfasında oluşturulan "qrm_..." anahtarı.</param>
        /// <param name="adres">API adresi; boşsa qrmenu.cevikpos.com.</param>
        public QrMenuIstemcisi(string anahtar, string adres = null, HttpMessageHandler isleyici = null)
        {
            if (string.IsNullOrWhiteSpace(anahtar)) throw new ArgumentException("QR Menü API anahtarı boş.", nameof(anahtar));
            // Eski .NET Framework sürümlerinde TLS 1.2 kendiliğinden açık değildir
            try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch (NotSupportedException) { }

            var taban = string.IsNullOrWhiteSpace(adres) ? VarsayilanAdres : adres.Trim();
            if (!taban.EndsWith("/")) taban += "/";
            _http = isleyici == null ? new HttpClient() : new HttpClient(isleyici);
            _http.BaseAddress = new Uri(taban);
            _http.Timeout = TimeSpan.FromSeconds(45); // uzun sorgu 20 sn bekler
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", anahtar.Trim());
            _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("CevikPos-QrMenu/1.0");
        }

        /// <summary>Bağlantı denemesi: işletme adı ve masa adları.</summary>
        public Task<QrIsletme> IsletmeAsync(CancellationToken iptal = default(CancellationToken)) =>
            Gonder<QrIsletme>(HttpMethod.Get, "isletme", null, iptal);

        /// <summary>QR menüdeki güncel menü.</summary>
        public async Task<List<QrMenuKategorisi>> MenuAsync(CancellationToken iptal = default(CancellationToken)) =>
            (await Gonder<MenuYaniti>(HttpMethod.Get, "menu", null, iptal).ConfigureAwait(false)).Kategoriler ?? new List<QrMenuKategorisi>();

        /// <summary>
        /// Kasadaki menüyü QR menüye uygular (kodla eşler, ekler, günceller). Tek hata varsa hiçbir şey değişmez ve
        /// <see cref="QrMenuHatasi"/> fırlatılır (Hatalar listesinde satır satır). eksikleriGizle: listede olmayan ürünler menüde gizlenir.
        /// </summary>
        public Task<QrSenkronSonucu> MenuGonderAsync(IEnumerable<QrKategori> kategoriler, IEnumerable<QrUrun> urunler,
            bool eksikleriGizle = false, CancellationToken iptal = default(CancellationToken)) =>
            Gonder<QrSenkronSonucu>(HttpMethod.Put, "menu", new MenuIstegi
            {
                Kategoriler = (kategoriler ?? Enumerable.Empty<QrKategori>()).ToList(),
                Urunler = (urunler ?? Enumerable.Empty<QrUrun>()).ToList(),
                EksikleriGizle = eksikleriGizle
            }, iptal);

        /// <summary>Tek ürünü günceller (yalnız dolu alanlar). Ürün bulunamazsa 404.</summary>
        public Task<QrMenuUrunu> UrunGuncelleAsync(string kod, QrUrunGuncelleme degisiklik, CancellationToken iptal = default(CancellationToken)) =>
            Gonder<QrMenuUrunu>(new HttpMethod("PATCH"), "urunler/" + Uri.EscapeDataString(kod), degisiklik, iptal);

        public Task<QrMenuUrunu> FiyatDegistirAsync(string kod, decimal fiyat, CancellationToken iptal = default(CancellationToken)) =>
            UrunGuncelleAsync(kod, new QrUrunGuncelleme { Fiyat = fiyat }, iptal);

        /// <summary>"Bugün tükendi" (ertesi gün kendiliğinden kalkar) ya da yeniden satışta.</summary>
        public Task<QrMenuUrunu> TukendiAsync(string kod, bool tukendi, CancellationToken iptal = default(CancellationToken)) =>
            UrunGuncelleAsync(kod, new QrUrunGuncelleme { Tukendi = tukendi }, iptal);

        /// <summary>Toplu stok; QR menüde bulunamayan kodları döndürür.</summary>
        public async Task<List<string>> StokAsync(IEnumerable<QrStok> satirlar, CancellationToken iptal = default(CancellationToken))
        {
            var y = await Gonder<StokYaniti>(HttpMethod.Post, "stok", new StokIstegi { Urunler = satirlar.ToList() }, iptal).ConfigureAwait(false);
            return y.Bulunamayan ?? new List<string>();
        }
        [DataContract] private sealed class StokYaniti { [DataMember(Name = "bulunamayan")] public List<string> Bulunamayan { get; set; } }

        /// <summary>Numarası <paramref name="sonra"/>'dan büyük siparişler (eskiden yeniye). Yanıttaki Sonra'yı saklayın.</summary>
        public Task<QrSiparisListesi> SiparislerAsync(long sonra, int adet = 50, CancellationToken iptal = default(CancellationToken)) =>
            Gonder<QrSiparisListesi>(HttpMethod.Get, $"siparisler?sonra={sonra}&adet={adet}", null, iptal);

        /// <summary>Güncellemesi <paramref name="degisen"/> (UTC ms) sonrası olan siparişler (ör. garson ekranından iptal).</summary>
        public Task<QrSiparisListesi> DegisenSiparislerAsync(long degisen, int adet = 50, CancellationToken iptal = default(CancellationToken)) =>
            Gonder<QrSiparisListesi>(HttpMethod.Get, $"siparisler?degisen={degisen}&adet={adet}", null, iptal);

        /// <summary>Sipariş durumu: <see cref="QrDurum"/>.Hazirlaniyor / Hazir / Teslim / Iptal. Kapanmış siparişte 409.</summary>
        public Task<QrSiparis> DurumBildirAsync(long siparisId, string durum, CancellationToken iptal = default(CancellationToken)) =>
            Gonder<QrSiparis>(HttpMethod.Post, $"siparisler/{siparisId}/durum", new DurumIstegi { Durum = durum }, iptal);

        public Task<QrCagriListesi> CagrilarAsync(long sonra, int adet = 50, CancellationToken iptal = default(CancellationToken)) =>
            Gonder<QrCagriListesi>(HttpMethod.Get, $"cagrilar?sonra={sonra}&adet={adet}", null, iptal);

        public Task<QrCagri> CagriKapatAsync(long cagriId, CancellationToken iptal = default(CancellationToken)) =>
            Gonder<QrCagri>(HttpMethod.Post, $"cagrilar/{cagriId}/kapat", null, iptal);

        /// <summary>Yeni sipariş/çağrı olana kadar (en çok 20 sn) bekler; yeni sürümü döndürür.</summary>
        public async Task<long> BekleAsync(long? surum, CancellationToken iptal = default(CancellationToken)) =>
            (await Gonder<SurumYaniti>(HttpMethod.Get, "bekle" + (surum.HasValue ? "?surum=" + surum.Value : ""), null, iptal).ConfigureAwait(false)).Surum;

        /// <summary>Webhook kullanılıyorsa: gelen gövdenin "X-QrMenu-Imza" başlığını paneldeki imza anahtarıyla doğrular.</summary>
        public static bool ImzaDogruMu(string govde, string imzaBasligi, string gizli)
        {
            if (govde == null || imzaBasligi == null || string.IsNullOrEmpty(gizli)) return false;
            string beklenen;
            using (var h = new HMACSHA256(Encoding.UTF8.GetBytes(gizli)))
                beklenen = "sha256=" + BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(govde))).Replace("-", "").ToLowerInvariant();
            var a = Encoding.UTF8.GetBytes(beklenen);
            var b = Encoding.UTF8.GetBytes(imzaBasligi.Trim());
            if (a.Length != b.Length) return false;
            var fark = 0;
            for (var i = 0; i < a.Length; i++) fark |= a[i] ^ b[i];
            return fark == 0;
        }

        /// <summary>Webhook gövdesinden siparişi okur (olay "siparis.yeni" iken).</summary>
        public static QrSiparis WebhookSiparisi(string govde) => Oku<WebhookGovdesi<QrSiparis>>(govde)?.Veri;
        /// <summary>Webhook gövdesinden çağrıyı okur (olay "cagri.yeni" iken).</summary>
        public static QrCagri WebhookCagrisi(string govde) => Oku<WebhookGovdesi<QrCagri>>(govde)?.Veri;
        [DataContract] private sealed class WebhookGovdesi<T> { [DataMember(Name = "olay")] public string Olay { get; set; } [DataMember(Name = "veri")] public T Veri { get; set; } }

        private async Task<T> Gonder<T>(HttpMethod yontem, string yol, object govde, CancellationToken iptal) where T : class
        {
            using (var istek = new HttpRequestMessage(yontem, yol))
            {
                if (govde != null) istek.Content = new StringContent(Yaz(govde), Encoding.UTF8, "application/json");
                using (var yanit = await _http.SendAsync(istek, iptal).ConfigureAwait(false))
                {
                    var metin = await yanit.Content.ReadAsStringAsync().ConfigureAwait(false);
                    if (!yanit.IsSuccessStatusCode)
                    {
                        HataYaniti h = null;
                        try { h = Oku<HataYaniti>(metin); } catch (SerializationException) { }
                        throw new QrMenuHatasi((int)yanit.StatusCode, h?.Hata ?? $"QR Menü {(int)yanit.StatusCode} yanıtı verdi.", h?.Hatalar);
                    }
                    return Oku<T>(metin);
                }
            }
        }

        private static string Yaz(object nesne)
        {
            var s = new DataContractJsonSerializer(nesne.GetType());
            using (var m = new MemoryStream())
            {
                s.WriteObject(m, nesne);
                return Encoding.UTF8.GetString(m.ToArray());
            }
        }

        private static T Oku<T>(string json) where T : class
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            var s = new DataContractJsonSerializer(typeof(T));
            using (var m = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                return (T)s.ReadObject(m);
        }

        public void Dispose() => _http.Dispose();
    }
}
