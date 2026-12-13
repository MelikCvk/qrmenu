using System.Text.Json;

namespace QrMenu.Services;

/// <summary>
/// Hazırlanmış menü içeriğini (Assets/paketler/&lt;ad&gt;/paket.json) bir işletmeye BİR KEZ uygular:
/// adıyla verilen yanlış ürünleri kaldırır, listeyi toplu ekler (açıklama ve fiyatlar), boş İngilizce adları doldurur, logoyu koyar, fotoğrafı OLMAYAN ürünlere fotoğraf ekler.
/// Paketin "sil" listesinde adı geçenler dışında hiçbir şey silinmez; panelden sonradan yapılan değişikliğin üzerine tekrar yazılmaz (işaret dosyası).
/// </summary>
public static class IcerikPaketi
{
    private sealed record Paket(string Slug, string? Logo, string? Liste, Dictionary<string, string>? Gorseller,
        Dictionary<string, string>? KategorilerEn = null, Dictionary<string, string[]>? UrunlerEn = null, Dictionary<string, string[]>? KampanyalarEn = null, string? Kapak = null,
        Dictionary<string, string[]>? Sil = null);

    public static void Uygula(Veritabani db, VeriYollari yollar, PanelDeposu panel, GorselDeposu gorseller, string kok, ILogger log)
    {
        if (!Directory.Exists(kok)) return;
        foreach (var klasor in Directory.EnumerateDirectories(kok).Order())
        {
            var ad = Path.GetFileName(klasor);
            var isaret = Path.Combine(yollar.Kok, $"paket-{ad}.v1");
            var dosya = Path.Combine(klasor, "paket.json");
            if (File.Exists(isaret) || !File.Exists(dosya)) continue;
            try
            {
                var p = JsonSerializer.Deserialize<Paket>(File.ReadAllText(dosya), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (p is null) continue;
                long id;
                using (var b = db.Ac())
                    if (Veritabani.Calistir(b, "SELECT Id FROM Isletme WHERE Slug = $s AND Durum = 'aktif'", ("$s", p.Slug)) is long bulunan) id = bulunan;
                    else { log.LogWarning("İçerik paketi {Ad}: {Slug} işletmesi yok ya da aktif değil, atlandı.", ad, p.Slug); continue; }

                // Yanlış eklenmiş ürünleri kaldır: yalnızca paketin adıyla saydığı ürünler, yalnızca o kategoride
                var silinen = 0L;
                foreach (var (kat, adlar) in p.Sil ?? [])
                    foreach (var urunAd in adlar)
                    {
                        using var b = db.Ac();
                        const string kosul = "Ad = $a AND KategoriId IN (SELECT Id FROM Kategori WHERE IsletmeId = $i AND Ad = $k)";
                        silinen += Convert.ToInt64(Veritabani.Calistir(b, $"SELECT COUNT(*) FROM Urun WHERE {kosul}", ("$i", id), ("$k", kat), ("$a", urunAd)) ?? 0L);
                        Veritabani.Calistir(b, $"DELETE FROM Urun WHERE {kosul}", ("$i", id), ("$k", kat), ("$a", urunAd));
                    }
                if (silinen > 0) log.LogInformation("İçerik paketi {Ad}: {S} ürün kaldırıldı.", ad, silinen);

                if (p.Liste is { } liste && File.Exists(Path.Combine(klasor, liste)))
                {
                    var (hatalar, eklenen, guncellenen, _) = panel.TopluEkle(id, File.ReadAllText(Path.Combine(klasor, liste)));
                    if (hatalar.Count > 0) { log.LogError("İçerik paketi {Ad} uygulanmadı: {Hata}", ad, string.Join(" | ", hatalar)); continue; }
                    log.LogInformation("İçerik paketi {Ad}: {E} ürün eklendi, {G} güncellendi.", ad, eklenen, guncellenen);
                }

                string? Aktar(string f) => File.Exists(Path.Combine(klasor, f)) ? gorseller.IceAktar(File.ReadAllBytes(Path.Combine(klasor, f))) : null;
                if (p.Logo is { } logo && Aktar(logo) is { } logoAd) panel.LogoKaydet(id, logoAd);
                if (p.Kapak is { } kapak && Aktar(kapak) is { } kapakAd) panel.KapakKaydet(id, kapakAd);

                var foto = 0;
                foreach (var (urun, f) in p.Gorseller ?? [])
                {
                    using var b = db.Ac();
                    var urunId = Veritabani.Calistir(b, """
                        SELECT u.Id FROM Urun u JOIN Kategori c ON c.Id = u.KategoriId
                        WHERE c.IsletmeId = $i AND u.Ad = $a AND u.Gorsel IS NULL ORDER BY u.Id LIMIT 1
                        """, ("$i", id), ("$a", urun)) as long?;
                    if (urunId is { } u && Aktar(f) is { } g && panel.UrunGorseli(id, u, g)) foto++;
                }
                // İngilizce: yalnızca boş olanlar doldurulur (panelden yazılmış çeviriye dokunulmaz)
                var ceviri = 0;
                using (var b = db.Ac())
                {
                    foreach (var (kat, en) in p.KategorilerEn ?? [])
                        ceviri += Convert.ToInt32(Veritabani.Calistir(b, "UPDATE Kategori SET AdEn = $e WHERE IsletmeId = $i AND Ad = $a AND AdEn = '' RETURNING 1",
                            ("$e", en), ("$i", id), ("$a", kat)) ?? 0);
                    foreach (var (urun, en) in p.UrunlerEn ?? [])
                    {
                        if (en.Length == 0) continue;
                        ceviri += Convert.ToInt32(Veritabani.Calistir(b, """
                            UPDATE Urun SET AdEn = CASE WHEN AdEn = '' THEN $e ELSE AdEn END,
                                AciklamaEn = CASE WHEN AciklamaEn = '' THEN $c ELSE AciklamaEn END
                            WHERE Ad = $a AND KategoriId IN (SELECT Id FROM Kategori WHERE IsletmeId = $i) RETURNING 1
                            """, ("$e", en[0]), ("$c", en.Length > 1 ? en[1] : ""), ("$a", urun), ("$i", id)) ?? 0);
                    }
                }
                using (var b = db.Ac())
                    foreach (var (baslik, en) in p.KampanyalarEn ?? [])
                        if (en.Length > 0)
                            ceviri += Convert.ToInt32(Veritabani.Calistir(b, """
                                UPDATE Kampanya SET BaslikEn = CASE WHEN BaslikEn = '' THEN $e ELSE BaslikEn END,
                                    AciklamaEn = CASE WHEN AciklamaEn = '' THEN $c ELSE AciklamaEn END
                                WHERE IsletmeId = $i AND Baslik = $b RETURNING 1
                                """, ("$e", en[0]), ("$c", en.Length > 1 ? en[1] : ""), ("$i", id), ("$b", baslik)) ?? 0);
                log.LogInformation("İçerik paketi {Ad}: {Ceviri} İngilizce kayıt.", ad, ceviri);
                File.WriteAllText(isaret, DateTime.UtcNow.ToString("O"));
                log.LogInformation("İçerik paketi {Ad} uygulandı ({Foto} fotoğraf).", ad, foto);
            }
            catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
            {
                log.LogError(e, "İçerik paketi {Ad} okunamadı.", ad);
            }
        }
    }
}
