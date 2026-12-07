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
    private const int SemaSurumu = 1;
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
        if (surum >= SemaSurumu) return;

        using var islem = b.BeginTransaction();
        Calistir(b, """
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
            """);
        Calistir(b, $"PRAGMA user_version = {SemaSurumu};");
        islem.Commit();
    }

    internal static object? Calistir(SqliteConnection b, string sql, params (string ad, object? deger)[] p)
    {
        using var k = b.CreateCommand();
        k.CommandText = sql;
        foreach (var (ad, deger) in p) k.Parameters.AddWithValue(ad, deger ?? DBNull.Value);
        return k.ExecuteScalar();
    }
}
