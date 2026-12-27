namespace QrMenu.Services;

/// <summary>Sitede / panelde gösterilecek kampanya duyurusu (hazır, geçerli kuponla).</summary>
public sealed record KampanyaDuyurusu(IReadOnlyList<string> Bicimler, string Baslik, string Metin, string Kod, string KuponAciklama, string? SonGun,
    string DugmeMetni, string DugmeAdresi, string Surum);

/// <summary>
/// Yeni üyelere kampanya duyurusu (Yönetim → Ödemeler). Dört görünüm: açılır pencere, üst şerit, kayan yazı, köşe kartı; birden çoğu seçilebilir.
/// Sıra: önce pencere / köşe kartı; kapatılıp sayfa kaydırılınca üst bant (şerit ya da kayan yazı). Üst bandı kapatan bir daha hiçbirini görmez.
/// Yalnız aktif ve geçerli bir indirim koduyla gösterilir; kod durdurulur ya da süresi dolarsa duyuru kendiliğinden kalkar.
/// Ziyaretçi kapatınca o tarayıcıda bir daha çıkmaz; yönetici kaydettikçe sürüm değişir ve yeniden görünür.
/// </summary>
public sealed class KampanyaDuyurusuDeposu(Veritabani db, OdemeDeposu odemeler)
{
    public static readonly (string Kod, string Ad)[] Bicimler =
        [("pencere", "Açılır pencere (ortada)"), ("serit", "Üst şerit (sabit bant)"), ("kayan", "Kayan yazı (üstte akar)"), ("kose", "Köşe kartı (sağ altta)")];
    public static readonly (string Kod, string Ad)[] Yerler =
        [("ikisi", "Ana site ve panel"), ("site", "Yalnız ana site"), ("panel", "Yalnız panel")];

    public sealed record Ayar(bool Acik, string Bicim, string Yer, string Baslik, string Metin, string Kod, string DugmeMetni, string DugmeAdresi, string Surum);

    public Ayar Oku()
    {
        using var b = db.Ac();
        var d = new Dictionary<string, string>();
        using (var k = b.CreateCommand())
        {
            k.CommandText = "SELECT Ad, Deger FROM SistemAyari WHERE Ad LIKE 'kampanya.%'";
            using var r = k.ExecuteReader();
            while (r.Read()) d[r.GetString(0)] = r.GetString(1);
        }
        string O(string a, string v) => d.TryGetValue("kampanya." + a, out var x) ? x : v;
        return new Ayar(O("acik", "0") == "1", O("bicim", "pencere"), O("yer", "ikisi"),
            O("baslik", "Yeni üyelere özel %15 indirim"), O("metin", "Kodu kopyalayın, üyelik alırken Paketim sayfasında kullanın."),
            O("kod", ""), O("dugme", "Hemen üye ol"), O("adres", "/kayit/deneme"), O("surum", "1"));
    }

    public static IReadOnlyList<string> BicimListesi(string deger) =>
        deger.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(b => Bicimler.Any(x => x.Kod == b)).Distinct().ToList();

    public string? Kaydet(bool acik, string[]? bicimSecimi, string? yer, string? baslik, string? metin, string? kod, string? dugme, string? adres)
    {
        var secilen = BicimListesi(string.Join(',', bicimSecimi ?? []));
        if (secilen.Count == 0) return "En az bir görünüm seçin.";
        if (secilen.Contains("serit") && secilen.Contains("kayan")) return "Üst şerit ve kayan yazı ikisi de sayfanın üstünde durur; yalnız birini seçin.";
        var bicim = string.Join(',', Bicimler.Select(x => x.Kod).Where(secilen.Contains));
        yer = Yerler.Any(x => x.Kod == yer) ? yer : "ikisi";
        baslik = (baslik ?? "").Trim(); metin = (metin ?? "").Trim(); dugme = (dugme ?? "").Trim(); adres = (adres ?? "").Trim();
        var k = OdemeDeposu.KuponTemizle(kod);
        if (baslik.Length is < 3 or > 80) return "Başlık 3–80 karakter olmalı.";
        if (metin.Length > 200) return "Açıklama en fazla 200 karakter olabilir.";
        if (dugme.Length > 30) return "Düğme yazısı en fazla 30 karakter olabilir.";
        if (adres.Length > 0 && !(adres.StartsWith('/') && !adres.StartsWith("//")) && !adres.StartsWith("https://")) return "Düğme bağlantısı / ile ya da https:// ile başlamalı.";
        if (acik)
        {
            var kupon = odemeler.Kuponlar().FirstOrDefault(x => string.Equals(x.Kod, k, StringComparison.OrdinalIgnoreCase));
            if (kupon is null) return "Önce yukarıdaki “İndirim kodları” bölümünden bir kod ekleyip burada seçin.";
            if (!Gecerli(kupon)) return "Bu indirim kodu durdurulmuş, süresi ya da kullanım hakkı dolmuş.";
        }
        var eski = Oku();
        using var b = db.Ac();
        using var islem = b.BeginTransaction();
        foreach (var (a, v) in new[] { ("acik", acik ? "1" : "0"), ("bicim", bicim), ("yer", yer!), ("baslik", baslik), ("metin", metin), ("kod", k),
                     ("dugme", dugme), ("adres", adres), ("surum", (long.TryParse(eski.Surum, out var s) ? s + 1 : 1).ToString()) })
            Veritabani.Calistir(b, "INSERT INTO SistemAyari (Ad, Deger) VALUES ($a, $d) ON CONFLICT (Ad) DO UPDATE SET Deger = excluded.Deger",
                ("$a", "kampanya." + a), ("$d", v));
        islem.Commit();
        return null;
    }

    private bool Gecerli(Kupon k) => odemeler.KuponBul(k.Kod, k.Paket.Length > 0 ? k.Paket : OdemePaketi.Aylik, out _) is null
                                     || odemeler.KuponBul(k.Kod, OdemePaketi.Yillik, out _) is null;

    /// <summary>Gösterilecek duyuru; kapalıysa, bu yerde gösterilmiyorsa ya da kod geçersizse null.</summary>
    public KampanyaDuyurusu? Getir(string yer)
    {
        var a = Oku();
        if (!a.Acik || (a.Yer != "ikisi" && a.Yer != yer) || a.Kod.Length == 0) return null;
        var kupon = odemeler.Kuponlar().FirstOrDefault(x => string.Equals(x.Kod, a.Kod, StringComparison.OrdinalIgnoreCase));
        if (kupon is null || !Gecerli(kupon)) return null;
        return new KampanyaDuyurusu(BicimListesi(a.Bicim) is { Count: > 0 } l ? l : ["pencere"], a.Baslik, a.Metin, kupon.Kod, kupon.Aciklama,
            kupon.SonTarih is long t ? QrMenu.Pages.Panel.PaketimModel.Tarih(t) : null, a.DugmeMetni, a.DugmeAdresi, a.Surum);
    }

    /// <summary>Yönetimde gösterilen canlı durum: yayında mı, değilse neden.</summary>
    public (bool Yayinda, string Yazi) Durum()
    {
        var a = Oku();
        if (!a.Acik) return (false, "Yayında değil: “Duyuruyu yayınla” işaretli değil.");
        if (a.Kod.Length == 0) return (false, "Yayında değil: indirim kodu seçilmemiş.");
        var kupon = odemeler.Kuponlar().FirstOrDefault(x => string.Equals(x.Kod, a.Kod, StringComparison.OrdinalIgnoreCase));
        if (kupon is null) return (false, $"Yayında değil: {a.Kod} kodu bulunamadı.");
        if (!Gecerli(kupon)) return (false, $"Yayında değil: {kupon.Kod} kodu durdurulmuş, süresi ya da kullanım hakkı dolmuş.");
        var yer = Yerler.First(x => x.Kod == a.Yer).Ad.ToLowerInvariant();
        var bicim = string.Join(" → ", BicimListesi(a.Bicim).Select(b => Bicimler.First(x => x.Kod == b).Ad.Split(" (")[0].ToLowerInvariant()));
        return (true, $"Yayında: {yer} · {bicim} · kod {kupon.Kod}");
    }

    /// <summary>Panelde yalnız henüz ödemesi onaylanmamış (yeni) işletmelere gösterilir.</summary>
    public bool OdemesiVar(long isletmeId)
    {
        using var b = db.Ac();
        return Veritabani.Calistir(b, "SELECT 1 FROM OdemeBildirimi WHERE IsletmeId = $i AND Durum = 'onaylandi' LIMIT 1", ("$i", isletmeId)) is not null;
    }
}
