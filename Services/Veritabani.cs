using Microsoft.Data.Sqlite;

namespace QrMenu.Services;

/// <summary>App_Data klasörü ve içindeki dosyaların yolları.</summary>
public sealed class VeriYollari
{
    public VeriYollari(string kok)
    {
        Kok = kok;
        Directory.CreateDirectory(Kok);
    }

    public string Kok { get; }
    public string VeritabaniDosyasi => Path.Combine(Kok, "qrmenu.db");
    public string DemoBaglantilariDosyasi => Path.Combine(Kok, "demo-baglantilar.txt");
    public string KurulumKoduDosyasi => Path.Combine(Kok, "kurulum-kodu.txt");
    public string SifirlamaKoduDosyasi => Path.Combine(Kok, "sifre-sifirlama-kodu.txt");
    public string AnahtarKlasoru => Path.Combine(Kok, "anahtarlar");
    public string GorselKlasoru => Path.Combine(Kok, "gorseller");

    /// <summary>Sunucuda App_Data yazma izni yoksa burada hata verir.</summary>
    public void YazmaDene()
    {
        var deneme = Path.Combine(Kok, ".yazma-denemesi");
        File.WriteAllText(deneme, DateTime.UtcNow.ToString("O"));
        File.Delete(deneme);
    }
}

/// <summary>
/// SQLite bağlantıları ve şema. Uygulama tek süreçte çalışır (IIS in-process);
/// yazma çakışmalarına karşı bağlantılar meşgulse 5 sn bekler.
/// </summary>
public sealed class Veritabani
{
    private const int SemaSurumu = 2;
    private readonly string _baglanti;

    public Veritabani(VeriYollari yollar)
    {
        _baglanti = new SqliteConnectionStringBuilder
        {
            DataSource = yollar.VeritabaniDosyasi,
            Mode = SqliteOpenMode.ReadWriteCreate,
            DefaultTimeout = 5
        }.ToString();
    }

    public SqliteConnection Ac()
    {
        var b = new SqliteConnection(_baglanti);
        b.Open();
        using var k = b.CreateCommand();
        k.CommandText = "PRAGMA foreign_keys = ON;";
        k.ExecuteNonQuery();
        return b;
    }

    /// <summary>Tabloları oluşturur; şema sürümü ileride yükseldikçe buraya adımlar eklenir.</summary>
    public void Hazirla()
    {
        using var b = Ac();
        using (var k = b.CreateCommand())
        {
            k.CommandText = "PRAGMA journal_mode = WAL;";
            k.ExecuteNonQuery();
        }

        var surum = Convert.ToInt32(Calistir(b, "PRAGMA user_version;"));
        if (surum < 1) Adim(b, 1, V1);
        if (surum < 2) Adim(b, 2, V2);
        if (surum < 3) Adim(b, 3, V3);
        if (surum < 4) Adim(b, 4, V4);
        if (surum < 5) Adim(b, 5, V5);
        if (surum < 6) Adim(b, 6, V6);
        if (surum < 7) Adim(b, 7, V7);
        if (surum < 8) Adim(b, 8, V8);
        if (surum < 9) Adim(b, 9, V9);
        if (surum < 10) Adim(b, 10, V10);
        if (surum < 11) Adim(b, 11, V11);
        if (surum < 12) Adim(b, 12, V12);
        if (surum < 13) Adim(b, 13, V13);
        if (surum < 14) Adim(b, 14, V14);
        if (surum < 15) Adim(b, 15, V15);
        if (surum < 16) Adim(b, 16, V16);
        if (surum < 17) Adim(b, 17, V17);
        if (surum < 18) Adim(b, 18, V18);
        if (surum < 19) Adim(b, 19, V19);
        if (surum < 20) Adim(b, 20, V20);
        if (surum < 21) Adim(b, 21, V21);
        if (surum < 22) Adim(b, 22, V22);
        if (surum < 23) Adim(b, 23, V23);
        if (surum < 24) Adim(b, 24, V24);
        if (surum < 25) Adim(b, 25, V25);
        if (surum < 26) Adim(b, 26, V26);
        if (surum < 27) Adim(b, 27, V27);
        if (surum < 28) Adim(b, 28, V28);
        if (surum < 29) Adim(b, 29, V29);
        if (surum < 30) Adim(b, 30, V30);
        if (surum < 31) Adim(b, 31, V31);
        if (surum < 32) Adim(b, 32, V32);
    }

    /// <summary>Bir şema adımını tek işlemde uygular; yarıda kalırsa hiçbir şey değişmez.</summary>
    private static void Adim(SqliteConnection b, int surum, string sql)
    {
        using var islem = b.BeginTransaction();
        Calistir(b, sql);
        Calistir(b, $"PRAGMA user_version = {surum};");
        islem.Commit();
    }

    private const string V1 = """
            CREATE TABLE Isletme (
                Id             INTEGER PRIMARY KEY,
                Slug           TEXT    NOT NULL UNIQUE,
                Ad             TEXT    NOT NULL,
                GarsonAnahtari TEXT    NOT NULL,
                Acilis         TEXT    NULL,   -- "08:00"; boşsa her zaman açık
                Kapanis        TEXT    NULL,   -- "23:00"; gece yarısını geçebilir ("02:00")
                Olusturma      INTEGER NOT NULL
            );
            CREATE TABLE Masa (
                Id        INTEGER PRIMARY KEY,
                IsletmeId INTEGER NOT NULL REFERENCES Isletme(Id) ON DELETE CASCADE,
                Ad        TEXT    NOT NULL,           -- misafire görünen ad: "7", "Bahçe 3"
                Anahtar   TEXT    NOT NULL UNIQUE,     -- QR adresindeki tahmin edilemeyen kod
                Sira      INTEGER NOT NULL DEFAULT 0,
                Aktif     INTEGER NOT NULL DEFAULT 1
            );
            CREATE TABLE Kategori (
                Id        INTEGER PRIMARY KEY,
                IsletmeId INTEGER NOT NULL REFERENCES Isletme(Id) ON DELETE CASCADE,
                Ad        TEXT    NOT NULL,
                Sira      INTEGER NOT NULL DEFAULT 0
            );
            CREATE TABLE Urun (
                Id         INTEGER PRIMARY KEY,
                KategoriId INTEGER NOT NULL REFERENCES Kategori(Id) ON DELETE CASCADE,
                Ad         TEXT    NOT NULL,
                Aciklama   TEXT    NOT NULL DEFAULT '',
                Fiyat      INTEGER NOT NULL,           -- kuruş
                Rozet      TEXT    NOT NULL DEFAULT '', -- "Yeni", "Popüler"
                Not_       TEXT    NOT NULL DEFAULT '', -- "2 kişilik", "15 dk"
                Sira       INTEGER NOT NULL DEFAULT 0,
                Gorunur    INTEGER NOT NULL DEFAULT 1
            );
            CREATE TABLE Cagri (
                Id         INTEGER PRIMARY KEY,
                IsletmeId  INTEGER NOT NULL REFERENCES Isletme(Id) ON DELETE CASCADE,
                MasaId     INTEGER NOT NULL REFERENCES Masa(Id) ON DELETE CASCADE,
                Tur        TEXT    NOT NULL,   -- garson | hesap
                Durum      TEXT    NOT NULL,   -- bekliyor | yolda | tamam | zamanasimi
                Olusturma  INTEGER NOT NULL,   -- UTC, Unix milisaniye
                Guncelleme INTEGER NOT NULL
            );
            CREATE INDEX IX_Masa_Isletme     ON Masa(IsletmeId, Sira);
            CREATE INDEX IX_Kategori_Isletme ON Kategori(IsletmeId, Sira);
            CREATE INDEX IX_Urun_Kategori    ON Urun(KategoriId, Sira);
            CREATE INDEX IX_Cagri_Isletme    ON Cagri(IsletmeId, Durum, Olusturma);
            CREATE INDEX IX_Cagri_Masa       ON Cagri(MasaId, Tur, Olusturma);
            """;

    /// <summary>Müşteri hesapları, kayıt anahtarı, yönetici hesabı.</summary>
    private const string V2 = """
        ALTER TABLE Isletme ADD COLUMN Durum TEXT NOT NULL DEFAULT 'aktif';  -- kayit-bekliyor | aktif | askida
        ALTER TABLE Isletme ADD COLUMN KayitAnahtariOzet TEXT NULL;           -- SHA-256; anahtarın kendisi saklanmaz
        ALTER TABLE Isletme ADD COLUMN KayitAnahtariSonu INTEGER NULL;        -- UTC ms
        CREATE TABLE Kullanici (
            Id         INTEGER PRIMARY KEY,
            IsletmeId  INTEGER NOT NULL REFERENCES Isletme(Id) ON DELETE CASCADE,
            AdSoyad    TEXT    NOT NULL,
            Eposta     TEXT    NOT NULL UNIQUE COLLATE NOCASE,
            SifreOzet  TEXT    NOT NULL,
            Damga      TEXT    NOT NULL,   -- şifre değişince eski oturumlar kapansın
            Olusturma  INTEGER NOT NULL,
            SonGiris   INTEGER NULL
        );
        CREATE INDEX IX_Kullanici_Isletme ON Kullanici(IsletmeId);
        CREATE TABLE Yonetici (
            Id           INTEGER PRIMARY KEY CHECK (Id = 1),
            KullaniciAdi TEXT    NOT NULL,
            SifreOzet    TEXT    NOT NULL,
            Damga        TEXT    NOT NULL
        );
        """;

    /// <summary>Demo panel kopyaları: dolu ise işletme bu zamanda (UTC ms) silinir.</summary>
    private const string V3 = """
        ALTER TABLE Isletme ADD COLUMN DemoBitis INTEGER NULL;
        CREATE INDEX IX_Isletme_Demo ON Isletme(DemoBitis) WHERE DemoBitis IS NOT NULL;
        """;

    /// <summary>Müşterinin kendi alan adı (menu.ornekkafe.com). Aktif olana kadar QR'lar ana adresle üretilir.</summary>
    private const string V4 = """
        ALTER TABLE Isletme ADD COLUMN OzelAlan TEXT NULL;
        ALTER TABLE Isletme ADD COLUMN OzelAlanAktif INTEGER NOT NULL DEFAULT 0;
        CREATE UNIQUE INDEX UX_Isletme_OzelAlan ON Isletme(OzelAlan) WHERE OzelAlan IS NOT NULL;
        """;

    /// <summary>İşletme logosu ve ürün fotoğrafı: App_Data/gorseller içindeki dosya adı.</summary>
    private const string V5 = """
        ALTER TABLE Isletme ADD COLUMN Logo TEXT NULL;
        ALTER TABLE Urun ADD COLUMN Gorsel TEXT NULL;
        """;

    /// <summary>Misafir menüsü görünümü: şablon ve vurgu rengi (bkz. Tema).</summary>
    private const string V6 = """
        ALTER TABLE Isletme ADD COLUMN Sablon TEXT NOT NULL DEFAULT 'sade';
        ALTER TABLE Isletme ADD COLUMN Renk TEXT NOT NULL DEFAULT 'turuncu';
        """;

    /// <summary>Açılış kapağı: kapak fotoğrafı ve kısa karşılama yazısı.</summary>
    private const string V7 = """
        ALTER TABLE Isletme ADD COLUMN Kapak TEXT NULL;
        ALTER TABLE Isletme ADD COLUMN Karsilama TEXT NOT NULL DEFAULT '';
        """;

    /// <summary>Kampanyalar, alerjen / porsiyon seçenekleri ve İngilizce menü.</summary>
    // Tanıtım sitesinin yönetimden düzenlenen içeriği (tek JSON belgesi)
    private const string V9 = """
        CREATE TABLE SiteIcerik (
            Ad   TEXT PRIMARY KEY,
            Json TEXT NOT NULL
        );
        """;

    /// <summary>Otomatik alan adı kurulumu (Plesk → DNS → SSL → yayın); bkz. AlanKurulumu.</summary>
    private const string V10 = """
        ALTER TABLE Isletme ADD COLUMN OzelAlanDurum TEXT NULL;
        ALTER TABLE Isletme ADD COLUMN OzelAlanMesaj TEXT NULL;
        ALTER TABLE Isletme ADD COLUMN OzelAlanSira INTEGER NULL;      -- sonraki deneme (UTC ms)
        ALTER TABLE Isletme ADD COLUMN OzelAlanDeneme INTEGER NOT NULL DEFAULT 0;
        ALTER TABLE Isletme ADD COLUMN OzelAlanBaslangic INTEGER NULL;
        UPDATE Isletme SET OzelAlanDurum = 'tamam' WHERE OzelAlanAktif = 1;
        """;

    /// <summary>Takma adı bu uygulama mı ekledi: yalnızca öyleyse silinir (başka sitenin adına dokunulmaz).</summary>
    private const string V11 = """
        ALTER TABLE Isletme ADD COLUMN OzelAlanPlesk INTEGER NOT NULL DEFAULT 0;
        """;

    private const string V12 = """
        ALTER TABLE Kullanici ADD COLUMN SifirlamaOzet TEXT NULL;     -- SHA-256; bağlantının kendisi saklanmaz
        ALTER TABLE Kullanici ADD COLUMN SifirlamaSonu INTEGER NULL;  -- UTC ms
        """;

    /// <summary>İşletme masadaki "Garson çağır / Hesap iste" düğmelerini kapatabilir.</summary>
    private const string V13 = """
        ALTER TABLE Isletme ADD COLUMN CagriAcik INTEGER NOT NULL DEFAULT 1;
        """;

    /// <summary>Ücretsiz çeviri servislerinin günlük kullanım sayacı.</summary>
    private const string V14 = """
        CREATE TABLE CeviriSayac (
            Gun      TEXT    NOT NULL,
            Servis   TEXT    NOT NULL,
            Karakter INTEGER NOT NULL DEFAULT 0,
            PRIMARY KEY (Gun, Servis)
        );
        """;

    /// <summary>E-posta gönderimi ayarlı değilken "Şifremi unuttum" talebi: yönetim panelinde görünür.</summary>
    private const string V15 = """
        ALTER TABLE Kullanici ADD COLUMN SifreTalebi INTEGER NULL; -- UTC ms
        """;

    /// <summary>Yönetici kurtarma e-postası: şifre sıfırlama kodu buraya da gönderilir.</summary>
    private const string V16 = """
        ALTER TABLE Yonetici ADD COLUMN Eposta TEXT NOT NULL DEFAULT '';
        """;

    /// <summary>
    /// Kısa adı değişen işletmenin eski adları: basılı QR'lar ve paylaşılan bağlantılar yeni adrese yönlenir.
    /// Eski ad başka işletmeye asla verilmez (yoksa eski QR'lar başkasının menüsünü açardı).
    /// </summary>
    private const string V17 = """
        CREATE TABLE EskiSlug (
            Slug      TEXT    PRIMARY KEY COLLATE NOCASE,
            IsletmeId INTEGER NOT NULL REFERENCES Isletme(Id) ON DELETE CASCADE,
            Tarih     INTEGER NOT NULL
        );
        """;

    /// <summary>
    /// Büyüme özellikleri (hepsi boş/kapalı başlar, mevcut işletmeler etkilenmez):
    /// Google yorum bağlantısı, ek menü dilleri ve çevirileri, ziyaret istatistikleri,
    /// deneme/abonelik süresi (Bitis NULL = süresiz) ve sistem ayarları.
    /// </summary>
    private const string V18 = """
        ALTER TABLE Isletme ADD COLUMN GoogleYorum TEXT NOT NULL DEFAULT '';
        ALTER TABLE Isletme ADD COLUMN EkDiller TEXT NOT NULL DEFAULT '';
        ALTER TABLE Isletme ADD COLUMN Bitis INTEGER;
        ALTER TABLE Isletme ADD COLUMN Deneme INTEGER NOT NULL DEFAULT 0;
        ALTER TABLE Isletme ADD COLUMN Telefon TEXT NOT NULL DEFAULT '';
        CREATE TABLE EkCeviri (
            IsletmeId INTEGER NOT NULL REFERENCES Isletme(Id) ON DELETE CASCADE,
            Dil       TEXT    NOT NULL,
            Kimlik    TEXT    NOT NULL,   -- u12.a (ürün adı), u12.d (açıklama), k3, c5.b, c5.d, i.karsilama
            Kaynak    TEXT    NOT NULL,   -- çevrildiği andaki Türkçe metin: değişince yeniden çevrilir
            Metin     TEXT    NOT NULL,
            PRIMARY KEY (IsletmeId, Dil, Kimlik)
        ) WITHOUT ROWID;
        CREATE TABLE Ziyaret (
            IsletmeId INTEGER NOT NULL REFERENCES Isletme(Id) ON DELETE CASCADE,
            Gun       TEXT    NOT NULL,   -- yerel gün: 2026-12-18
            Saat      INTEGER NOT NULL,   -- yerel saat 0-23
            Masali    INTEGER NOT NULL,   -- 1: masa QR'ı, 0: genel bağlantı
            Sayi      INTEGER NOT NULL,
            PRIMARY KEY (IsletmeId, Gun, Saat, Masali)
        ) WITHOUT ROWID;
        CREATE TABLE Olay (
            IsletmeId INTEGER NOT NULL REFERENCES Isletme(Id) ON DELETE CASCADE,
            Gun       TEXT    NOT NULL,
            Tur       TEXT    NOT NULL,   -- urun (ürün detayı açıldı), yorum (Google yorum düğmesi)
            Hedef     INTEGER NOT NULL,   -- ürün Id'si; yorumda 0
            Sayi      INTEGER NOT NULL,
            PRIMARY KEY (IsletmeId, Gun, Tur, Hedef)
        ) WITHOUT ROWID;
        CREATE TABLE SistemAyari (
            Ad    TEXT PRIMARY KEY,
            Deger TEXT NOT NULL
        );
        """;

    /// <summary>Ücretsiz deneme başvurusu: e-posta onaylanıp şifre belirlenene kadar işletme açılmaz.</summary>
    private const string V19 = """
        CREATE TABLE DenemeBasvuru (
            Id         INTEGER PRIMARY KEY,
            KodOzet    TEXT    NOT NULL UNIQUE,   -- onay bağlantısındaki kodun özeti (kodun kendisi saklanmaz)
            IsletmeAdi TEXT    NOT NULL,
            AdSoyad    TEXT    NOT NULL,
            Eposta     TEXT    NOT NULL COLLATE NOCASE,
            Telefon    TEXT    NOT NULL,
            Olusturma  INTEGER NOT NULL,
            Son        INTEGER NOT NULL
        );
        CREATE INDEX IX_DenemeBasvuru_Eposta ON DenemeBasvuru (Eposta);
        """;

    /// <summary>Karşılama ekranı: iletişim / sosyal medya düğmeleri, video kapak ve kapakta kategori düğmeleri.</summary>
    private const string V20 = """
        ALTER TABLE Isletme ADD COLUMN Iletisim TEXT NOT NULL DEFAULT '';      -- JSON: ig, wa, tel, harita, wifi, wifiSifre, rez
        ALTER TABLE Isletme ADD COLUMN KapakVideo TEXT NULL;                  -- App_Data/gorseller içindeki .mp4 / .webm
        ALTER TABLE Isletme ADD COLUMN KapakAfis TEXT NULL;                   -- videonun ilk karesi (video yüklenene kadar görünür)
        ALTER TABLE Isletme ADD COLUMN KapakKategori INTEGER NOT NULL DEFAULT 0;
        """;

    /// <summary>Kalori, "yanında iyi gider" önerileri ve saate göre kategori (kahvaltı 08–12 gibi).</summary>
    private const string V21 = """
        ALTER TABLE Urun ADD COLUMN Kalori INTEGER NULL;                       -- kcal; NULL = girilmedi
        ALTER TABLE Urun ADD COLUMN Oneri TEXT NOT NULL DEFAULT '';            -- önerilen ürün kimlikleri: "12,15,31" (en fazla 3)
        ALTER TABLE Kategori ADD COLUMN Saat TEXT NOT NULL DEFAULT '';         -- "08:00-12:00"; boş = her saat
        """;

    /// <summary>Paketim: işletmenin havale/EFT ödeme bildirimi; yönetici onaylayınca süre uzar.</summary>
    private const string V22 = """
        CREATE TABLE OdemeBildirimi (
            Id         INTEGER PRIMARY KEY,
            IsletmeId  INTEGER NOT NULL REFERENCES Isletme(Id) ON DELETE CASCADE,
            Paket      TEXT    NOT NULL,                 -- aylik | yillik
            Tutar      INTEGER NOT NULL,                 -- kuruş (bildirim anındaki fiyat)
            Gonderen   TEXT    NOT NULL,                 -- havaleyi gönderen ad soyad / firma
            Not_       TEXT    NOT NULL DEFAULT '',
            Olusturma  INTEGER NOT NULL,
            Durum      TEXT    NOT NULL DEFAULT 'bekliyor', -- bekliyor | onaylandi | reddedildi
            Sonuc      TEXT    NOT NULL DEFAULT '',      -- ret sebebi
            Islem      INTEGER NULL                      -- onay / ret zamanı
        );
        CREATE INDEX IX_OdemeBildirimi_Isletme ON OdemeBildirimi (IsletmeId, Olusturma);
        CREATE INDEX IX_OdemeBildirimi_Durum ON OdemeBildirimi (Durum);
        """;

    /// <summary>Masadan sipariş: işletme açarsa misafir masa QR'ından sepetle sipariş verir; garson/mutfak ekranına düşer.</summary>
    private const string V23 = """
        ALTER TABLE Isletme ADD COLUMN SiparisAcik INTEGER NOT NULL DEFAULT 0;
        CREATE TABLE Siparis (
            Id         INTEGER PRIMARY KEY,
            IsletmeId  INTEGER NOT NULL REFERENCES Isletme(Id) ON DELETE CASCADE,
            MasaId     INTEGER NOT NULL REFERENCES Masa(Id) ON DELETE CASCADE,
            Durum      TEXT    NOT NULL DEFAULT 'yeni',  -- yeni → hazirlaniyor → hazir → teslim | iptal
            Not_       TEXT    NOT NULL DEFAULT '',
            Toplam     INTEGER NOT NULL,                 -- kuruş
            Olusturma  INTEGER NOT NULL,
            Guncelleme INTEGER NOT NULL
        );
        CREATE INDEX IX_Siparis_Isletme ON Siparis (IsletmeId, Durum, Olusturma);
        CREATE INDEX IX_Siparis_Masa ON Siparis (MasaId, Olusturma);
        CREATE TABLE SiparisKalem (
            Id         INTEGER PRIMARY KEY,
            SiparisId  INTEGER NOT NULL REFERENCES Siparis(Id) ON DELETE CASCADE,
            UrunId     INTEGER NULL,                     -- ürün sonradan silinse de sipariş kaydı kalır
            Ad         TEXT    NOT NULL,                 -- sipariş anındaki ürün adı
            Secenek    TEXT    NOT NULL DEFAULT '',      -- seçilen porsiyon / boy
            Adet       INTEGER NOT NULL,
            BirimFiyat INTEGER NOT NULL                  -- kuruş, sipariş anındaki fiyat
        );
        CREATE INDEX IX_SiparisKalem_Siparis ON SiparisKalem (SiparisId);
        UPDATE Isletme SET SiparisAcik = 1 WHERE Slug = 'ornek-kafe';  -- tanıtım menüsünde özellik görünsün
        """;

    /// <summary>İndirim kuponu: yönetici kod tanımlar, işletme Paketim'de girer; bildirim tutarı indirimli kaydedilir.</summary>
    private const string V24 = """
        CREATE TABLE Kupon (
            Id         INTEGER PRIMARY KEY,
            Kod        TEXT    NOT NULL UNIQUE COLLATE NOCASE,
            Tur        TEXT    NOT NULL DEFAULT 'yuzde',  -- yuzde | tutar
            Deger      INTEGER NOT NULL,                  -- yüzde (1–90) ya da kuruş
            Paket      TEXT    NOT NULL DEFAULT '',       -- '' = hepsi, aylik, yillik
            SonTarih   INTEGER NULL,                      -- ms; NULL = süresiz
            Sinir      INTEGER NULL,                      -- en fazla kaç kez; NULL = sınırsız
            Aktif      INTEGER NOT NULL DEFAULT 1,
            Olusturma  INTEGER NOT NULL
        );
        ALTER TABLE OdemeBildirimi ADD COLUMN Kupon TEXT NOT NULL DEFAULT '';
        ALTER TABLE OdemeBildirimi ADD COLUMN Indirim INTEGER NOT NULL DEFAULT 0;
        """;

    /// <summary>Görünüm: serbest marka rengi (Renk = 'ozel' iken) ve başlık yazı tipi ('' = şablonun kendi yazısı).</summary>
    private const string V25 = """
        ALTER TABLE Isletme ADD COLUMN OzelRenk TEXT NOT NULL DEFAULT '';
        ALTER TABLE Isletme ADD COLUMN Yazi TEXT NOT NULL DEFAULT '';
        """;

    /// <summary>Hazır görsel havuzundan seçilen fotoğrafın kaynak satırı (yazar · lisans); menüde küçük yazıyla görünür.</summary>
    private const string V26 = """
        ALTER TABLE Urun ADD COLUMN GorselKaynak TEXT NOT NULL DEFAULT '';
        """;

    /// <summary>Ayrı menü bağlantıları: "Paket servis", "Bar menüsü" gibi seçili kategorilerden oluşan ayrı adres ve QR.</summary>
    private const string V27 = """
        CREATE TABLE AltMenu (
            Id          INTEGER PRIMARY KEY,
            IsletmeId   INTEGER NOT NULL REFERENCES Isletme(Id) ON DELETE CASCADE,
            Ad          TEXT    NOT NULL,
            Kod         TEXT    NOT NULL,                -- adres: /{slug}/menu/{Kod}
            Kategoriler TEXT    NOT NULL DEFAULT '',     -- virgüllü kategori Id'leri
            Olusturma   INTEGER NOT NULL,
            UNIQUE (IsletmeId, Kod)
        );
        """;

    // Tanıtım e-postası izni (ticari elektronik ileti onayı) ve onay/ret geçmişi (kanıt)
    private const string V28 = """
        ALTER TABLE Kullanici ADD COLUMN Ileti INTEGER NOT NULL DEFAULT 0;
        ALTER TABLE Kullanici ADD COLUMN IletiTarih INTEGER NULL;
        ALTER TABLE Kullanici ADD COLUMN IletiKaynak TEXT NOT NULL DEFAULT '';
        ALTER TABLE DenemeBasvuru ADD COLUMN Ileti INTEGER NOT NULL DEFAULT 0;
        CREATE TABLE IletiIzniKaydi (
            Id          INTEGER PRIMARY KEY,
            KullaniciId INTEGER NOT NULL,
            Eposta      TEXT    NOT NULL,
            Onay        INTEGER NOT NULL,               -- 1 onay, 0 ret
            Kaynak      TEXT    NOT NULL,               -- kayit / deneme / panel / eposta
            Ip          TEXT    NOT NULL DEFAULT '',
            Tarih       INTEGER NOT NULL
        );
        CREATE INDEX IX_IletiIzniKaydi_Kullanici ON IletiIzniKaydi (KullaniciId);
        """;

    // İşletme sahibinin doğrulanmış cep telefonu (SMS koduyla giriş) ve tek kullanımlık SMS kodları
    private const string V29 = """
        ALTER TABLE Kullanici ADD COLUMN Telefon TEXT NULL;           -- 10 hane, 5XXXXXXXXX; yalnız SMS koduyla doğrulandıktan sonra yazılır
        CREATE UNIQUE INDEX IX_Kullanici_Telefon ON Kullanici (Telefon) WHERE Telefon IS NOT NULL;
        CREATE TABLE SmsKod (
            Id          INTEGER PRIMARY KEY,
            Amac        TEXT    NOT NULL,               -- dogrula / giris
            Telefon     TEXT    NOT NULL,
            KullaniciId INTEGER NULL,
            KodOzet     TEXT    NOT NULL,               -- SHA-256; kodun kendisi saklanmaz
            Son         INTEGER NOT NULL,               -- UTC ms
            Deneme      INTEGER NOT NULL DEFAULT 0,
            Kullanildi  INTEGER NOT NULL DEFAULT 0,
            Ip          TEXT    NOT NULL DEFAULT '',
            Olusturma   INTEGER NOT NULL
        );
        CREATE INDEX IX_SmsKod_Telefon ON SmsKod (Telefon, Olusturma);
        """;

    // Kullanıcı ve işletme ayrı: bir işletmede birden çok kullanıcı (sahip / müdür), bir kullanıcının birden çok işletmesi (şube).
    // Kullanici.IsletmeId artık "varsayılan (son açılan) işletme"dir; yetki IsletmeUye'den okunur.
    // Tetikleyici: yeni kullanıcı ekleyen her kod yolu (kayıt, deneme, demo, Örnek Kafe) üyeliği kendiliğinden yazar.
    // İşletme silinirken başka işletmesi olan kullanıcının varsayılanı oraya taşınır; böylece kullanıcı silinmez.
    // "Bugün tükendi": ürünün tükendiği yerel gün (yyyy-MM-dd). Ertesi gün kendiliğinden yeniden satışta.
    // Kasa (ÇevikPos vb.) entegrasyonu: işletmeye özel API anahtarları (yalnız SHA-256 özeti saklanır),
    // ürün/kategori için kasadaki kod (DisKod) ve yeni sipariş/çağrı için isteğe bağlı webhook.
    private const string V32 = """
        ALTER TABLE Urun ADD COLUMN DisKod TEXT NOT NULL DEFAULT '';
        ALTER TABLE Kategori ADD COLUMN DisKod TEXT NOT NULL DEFAULT '';
        ALTER TABLE Isletme ADD COLUMN WebhookAdres TEXT NOT NULL DEFAULT '';
        ALTER TABLE Isletme ADD COLUMN WebhookGizli TEXT NOT NULL DEFAULT '';
        CREATE TABLE ApiAnahtari (
            Id          INTEGER PRIMARY KEY,
            IsletmeId   INTEGER NOT NULL REFERENCES Isletme(Id) ON DELETE CASCADE,
            Ad          TEXT    NOT NULL,
            Ozet        TEXT    NOT NULL UNIQUE,   -- SHA-256 (hex); anahtarın kendisi saklanmaz
            Onek        TEXT    NOT NULL,          -- ekranda tanımak için ilk karakterler: "qrm_ab12"
            Olusturma   INTEGER NOT NULL,
            SonKullanim INTEGER NULL
        );
        CREATE INDEX IX_ApiAnahtari_Isletme ON ApiAnahtari (IsletmeId);
        """;

    private const string V31 = """
        ALTER TABLE Urun ADD COLUMN TukendiGun TEXT NOT NULL DEFAULT '';
        """;

    private const string V30 = """
        CREATE TABLE IsletmeUye (
            KullaniciId INTEGER NOT NULL REFERENCES Kullanici(Id) ON DELETE CASCADE,
            IsletmeId   INTEGER NOT NULL REFERENCES Isletme(Id) ON DELETE CASCADE,
            Rol         TEXT    NOT NULL DEFAULT 'sahip',   -- sahip / mudur
            Olusturma   INTEGER NOT NULL,
            PRIMARY KEY (KullaniciId, IsletmeId)
        );
        CREATE INDEX IX_IsletmeUye_Isletme ON IsletmeUye (IsletmeId);
        INSERT INTO IsletmeUye (KullaniciId, IsletmeId, Rol, Olusturma) SELECT Id, IsletmeId, 'sahip', Olusturma FROM Kullanici;
        CREATE TRIGGER TR_Kullanici_Uyelik AFTER INSERT ON Kullanici BEGIN
            INSERT OR IGNORE INTO IsletmeUye (KullaniciId, IsletmeId, Rol, Olusturma) VALUES (NEW.Id, NEW.IsletmeId, 'sahip', NEW.Olusturma);
        END;
        CREATE TRIGGER TR_Isletme_Silinirken BEFORE DELETE ON Isletme BEGIN
            UPDATE Kullanici SET IsletmeId = (
                SELECT m.IsletmeId FROM IsletmeUye m WHERE m.KullaniciId = Kullanici.Id AND m.IsletmeId <> OLD.Id ORDER BY m.IsletmeId LIMIT 1)
            WHERE IsletmeId = OLD.Id AND EXISTS (SELECT 1 FROM IsletmeUye m WHERE m.KullaniciId = Kullanici.Id AND m.IsletmeId <> OLD.Id);
        END;
        CREATE TABLE Davet (
            Id        INTEGER PRIMARY KEY,
            IsletmeId INTEGER NOT NULL REFERENCES Isletme(Id) ON DELETE CASCADE,
            Eposta    TEXT    NOT NULL COLLATE NOCASE,
            Rol       TEXT    NOT NULL,
            KodOzet   TEXT    NOT NULL UNIQUE,            -- SHA-256; bağlantının kendisi saklanmaz
            Son       INTEGER NOT NULL,
            Olusturma INTEGER NOT NULL
        );
        CREATE INDEX IX_Davet_Isletme ON Davet (IsletmeId);
        """;

    private const string V8 = """
        CREATE TABLE Kampanya (
            Id         INTEGER PRIMARY KEY,
            IsletmeId  INTEGER NOT NULL REFERENCES Isletme(Id) ON DELETE CASCADE,
            Baslik     TEXT    NOT NULL,
            Aciklama   TEXT    NOT NULL DEFAULT '',
            BaslikEn   TEXT    NOT NULL DEFAULT '',
            AciklamaEn TEXT    NOT NULL DEFAULT '',
            Gorsel     TEXT    NULL,
            Aktif      INTEGER NOT NULL DEFAULT 1,
            Sira       INTEGER NOT NULL DEFAULT 0
        );
        CREATE INDEX IX_Kampanya_Isletme ON Kampanya (IsletmeId, Sira);
        ALTER TABLE Urun ADD COLUMN Alerjen TEXT NOT NULL DEFAULT '';     -- "gluten,sut,vejetaryen"
        ALTER TABLE Urun ADD COLUMN Secenek TEXT NOT NULL DEFAULT '';     -- satır başına "Ad<TAB>kuruş"
        ALTER TABLE Urun ADD COLUMN AdEn TEXT NOT NULL DEFAULT '';
        ALTER TABLE Urun ADD COLUMN AciklamaEn TEXT NOT NULL DEFAULT '';
        ALTER TABLE Kategori ADD COLUMN AdEn TEXT NOT NULL DEFAULT '';
        ALTER TABLE Isletme ADD COLUMN Ingilizce INTEGER NOT NULL DEFAULT 0;
        ALTER TABLE Isletme ADD COLUMN KarsilamaEn TEXT NOT NULL DEFAULT '';
        """;

    internal static object? Calistir(SqliteConnection b, string sql, params (string ad, object? deger)[] p)
    {
        using var k = b.CreateCommand();
        k.CommandText = sql;
        foreach (var (ad, deger) in p) k.Parameters.AddWithValue(ad, deger ?? DBNull.Value);
        return k.ExecuteScalar();
    }
}
