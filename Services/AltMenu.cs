namespace QrMenu.Services;

/// <summary>Ayrı menü: işletmenin seçtiği kategorilerden oluşan, kendi adresi ve QR'ı olan menü.</summary>
public sealed record AltMenu(long Id, long IsletmeId, string Ad, string Kod, IReadOnlyList<long> Kategoriler);

/// <summary>"Paket servis menüsü", "Bar menüsü", "Kahvaltı" gibi ayrı QR'lar (Panel → Masalar ve QR → Ayrı menüler).</summary>
public sealed class AltMenuDeposu(Veritabani db, TimeProvider zaman)
{
    public const int Siniri = 10;

    public IReadOnlyList<AltMenu> Liste(long isletmeId)
    {
        using var b = db.Ac();
        using var k = b.CreateCommand();
        k.CommandText = "SELECT Id, IsletmeId, Ad, Kod, Kategoriler FROM AltMenu WHERE IsletmeId = $i ORDER BY Id";
        k.Parameters.AddWithValue("$i", isletmeId);
        using var r = k.ExecuteReader();
        var l = new List<AltMenu>();
        while (r.Read()) l.Add(new AltMenu(r.GetInt64(0), r.GetInt64(1), r.GetString(2), r.GetString(3), PanelDeposu.OneriCoz(r.GetString(4))));
        return l;
    }

    public AltMenu? Bul(long isletmeId, string? kod) => Liste(isletmeId).FirstOrDefault(m => m.Kod == kod);

    /// <summary>Yeni ya da güncelleme (id verilirse). Kategoriler yalnızca bu işletmeninkilerden süzülür.</summary>
    public string? Kaydet(long isletmeId, long? id, string? ad, IEnumerable<long>? kategoriler, out AltMenu? sonuc)
    {
        sonuc = null;
        var a = (ad ?? "").Trim();
        if (a.Length is < 2 or > 40) return "Menü adı 2–40 karakter olmalı (ör. Paket Servis).";
        using var b = db.Ac();
        var gecerli = new HashSet<long>();
        using (var k = b.CreateCommand())
        {
            k.CommandText = "SELECT Id FROM Kategori WHERE IsletmeId = $i";
            k.Parameters.AddWithValue("$i", isletmeId);
            using var r = k.ExecuteReader();
            while (r.Read()) gecerli.Add(r.GetInt64(0));
        }
        var secili = (kategoriler ?? []).Where(gecerli.Contains).Distinct().ToList();
        if (secili.Count == 0) return "En az bir kategori seçin.";
        var liste = Liste(isletmeId);
        var metin = string.Join(",", secili);
        if (id is { } mevcut)
        {
            if (liste.All(m => m.Id != mevcut)) return "Menü bulunamadı.";
            Veritabani.Calistir(b, "UPDATE AltMenu SET Ad = $a, Kategoriler = $k WHERE Id = $id AND IsletmeId = $i", ("$a", a), ("$k", metin), ("$id", mevcut), ("$i", isletmeId));
            sonuc = Liste(isletmeId).First(m => m.Id == mevcut);
            return null;
        }
        if (liste.Count >= Siniri) return $"En fazla {Siniri} ayrı menü oluşturabilirsiniz.";
        var temel = HesapDeposu.Slugla(a);
        var kod = temel;
        for (var n = 2; liste.Any(m => m.Kod == kod); n++) kod = $"{temel}-{n}";
        var yeniId = (long)Veritabani.Calistir(b, "INSERT INTO AltMenu (IsletmeId, Ad, Kod, Kategoriler, Olusturma) VALUES ($i, $a, $k, $c, $o) RETURNING Id",
            ("$i", isletmeId), ("$a", a), ("$k", kod), ("$c", metin), ("$o", Saat.SimdiMs(zaman)))!;
        sonuc = Liste(isletmeId).First(m => m.Id == yeniId);
        return null;
    }

    public bool Sil(long isletmeId, long id)
    {
        using var b = db.Ac();
        return Veritabani.Calistir(b, "DELETE FROM AltMenu WHERE Id = $id AND IsletmeId = $i RETURNING Id", ("$id", id), ("$i", isletmeId)) is not null;
    }
}
