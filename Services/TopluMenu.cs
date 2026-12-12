using System.Text.RegularExpressions;

namespace QrMenu.Services;

/// <summary>Toplu eklenecek bir ürün: adı, fiyatı (kuruş), açıklaması ve porsiyon seçenekleri.</summary>
public sealed record TopluUrun(int Satir, string Kategori, string Ad, long Fiyat, string Aciklama, IReadOnlyList<Secenek> Secenekler);

/// <summary>
/// Yapıştırılan menü listesini çözer. Biçim:
/// <code>
/// # Pilavlar
/// Sade Pilav | Yarım 100 | 1 Porsiyon 130 | 1,5 Porsiyon 160
/// Sütlaç 120
/// Ayran | 30 | 300 ml
/// </code>
/// "#" ile başlayan ya da ":" ile biten satır kategoridir. Ürün satırında "|" ile ayrılan parçalar:
/// yalnızca fiyat → fiyat, "Ad fiyat" → porsiyon seçeneği, fiyatsız yazı → açıklama.
/// "|" yoksa satırın son sayısı fiyattır.
/// </summary>
public static partial class TopluMenu
{
    public const int AzamiSatir = 600;

    [GeneratedRegex(@"^(?<ad>.*?)[\s:=\-–]*(?<fiyat>\d[\d.,]*)\s*(?:₺|tl|TL|Tl|try|TRY)?\.?$")]
    private static partial Regex SonundaFiyat();

    public static (List<TopluUrun> Urunler, List<string> Hatalar) Coz(string? metin)
    {
        var urunler = new List<TopluUrun>();
        var hatalar = new List<string>();
        var satirlar = (metin ?? "").Replace("\r", "").Split('\n');
        if (satirlar.Length > AzamiSatir) { hatalar.Add($"En fazla {AzamiSatir} satır yapıştırılabilir."); return (urunler, hatalar); }

        string? kategori = null;
        for (var n = 0; n < satirlar.Length; n++)
        {
            var satir = satirlar[n].Trim().Trim('•', '*', '·').Trim();
            if (satir.Length == 0) continue;
            var no = n + 1;

            if (satir.StartsWith('#') || (satir.EndsWith(':') && !satir.Contains('|')))
            {
                kategori = satir.TrimStart('#').TrimEnd(':').Trim();
                if (kategori.Length is < 1 or > 40) { hatalar.Add($"{no}. satır: kategori adı 1–40 karakter olmalı."); kategori = null; }
                continue;
            }
            if (kategori is null) { hatalar.Add($"{no}. satır: önce bir kategori yazın (ör. \"# Pilavlar\")."); continue; }

            string ad;
            long? fiyat = null;
            var aciklama = new List<string>();
            var secenekler = new List<Secenek>();
            if (satir.Contains('|'))
            {
                var parcalar = satir.Split('|').Select(p => p.Trim()).Where(p => p.Length > 0).ToList();
                ad = parcalar.Count > 0 ? parcalar[0] : "";
                foreach (var p in parcalar.Skip(1))
                {
                    if (TlMi(p, out var f))
                    {
                        fiyat = f;
                        continue;
                    }
                    var m = SonundaFiyat().Match(p);
                    if (m.Success && m.Groups["ad"].Value.Trim().Length > 0 && PanelDeposu.FiyatOku(m.Groups["fiyat"].Value) is { } sf)
                        secenekler.Add(new Secenek(m.Groups["ad"].Value.Trim(), sf));
                    else
                        aciklama.Add(p);
                }
            }
            else
            {
                var m = SonundaFiyat().Match(satir);
                if (m.Success && m.Groups["ad"].Value.Trim().Length > 0 && PanelDeposu.FiyatOku(m.Groups["fiyat"].Value) is { } f)
                {
                    ad = m.Groups["ad"].Value.Trim();
                    fiyat = f;
                }
                else ad = satir;
            }

            if (ad.Length is < 1 or > 60) { hatalar.Add($"{no}. satır: ürün adı 1–60 karakter olmalı."); continue; }
            if (secenekler.Count > Secenekler.Azami) { hatalar.Add($"{no}. satır ({ad}): en fazla {Secenekler.Azami} porsiyon seçeneği olabilir."); continue; }
            if (secenekler.FirstOrDefault(s => s.Ad.Length > 20) is { } uzun) { hatalar.Add($"{no}. satır ({ad}): \"{uzun.Ad}\" seçenek adı en fazla 20 karakter olabilir."); continue; }
            if (fiyat is null && secenekler.Count == 0) { hatalar.Add($"{no}. satır ({ad}): fiyat bulunamadı. Ör. \"{ad} 120\""); continue; }
            var acik = string.Join(" · ", aciklama);
            if (acik.Length > 300) { hatalar.Add($"{no}. satır ({ad}): açıklama en fazla 300 karakter olabilir."); continue; }
            // Seçenekli üründe ana fiyat en ucuz seçenektir (menüde "…'den başlayan" olarak görünür)
            urunler.Add(new TopluUrun(no, kategori, ad, fiyat ?? secenekler.Min(s => s.Fiyat), acik, secenekler));
        }
        return (urunler, hatalar);
    }

    /// <summary>"130 TL", "130₺" gibi yalnızca fiyat olan parça.</summary>
    private static bool TlMi(string p, out long fiyat)
    {
        fiyat = 0;
        var m = SonundaFiyat().Match(p);
        if (!m.Success || m.Groups["ad"].Value.Trim().Length > 0 || PanelDeposu.FiyatOku(m.Groups["fiyat"].Value) is not { } f) return false;
        fiyat = f;
        return true;
    }
}
