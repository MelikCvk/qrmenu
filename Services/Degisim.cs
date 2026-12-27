using System.Collections.Concurrent;

namespace QrMenu.Services;

/// <summary>
/// Sipariş ve çağrı değişince bekleyen ekranlara anında haber verir. Ekran son gördüğü sürümle sorar;
/// yeni bir şey yoksa istek açık bekler, değişiklik olduğu an yanıtlanır. Veri taşımaz: ekran asıl listeyi kendi ucundan okur.
/// </summary>
public sealed class Degisim(IHostApplicationLifetime omur)
{
    public static readonly TimeSpan Sure = TimeSpan.FromSeconds(20);
    private const int EnCokBekleyen = 5000;

    private sealed class Kanal
    {
        // Açılış anından başlar: site yeniden başlayınca eski sürümle soran ekran hemen yanıt alır
        public long Surum = DateTime.UtcNow.Ticks / TimeSpan.TicksPerMillisecond;
        public TaskCompletionSource Haber = Yeni();
        public static TaskCompletionSource Yeni() => new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private readonly ConcurrentDictionary<string, Kanal> _kanallar = new();
    private int _bekleyen;

    public static string Isletme(long isletmeId) => $"{isletmeId}";
    public static string Masa(long isletmeId, string masa) => $"{isletmeId}|{masa}";

    /// <summary>İşletmenin ekranlarını ve o masadaki misafiri uyandırır. Kayıt veritabanına yazıldıktan sonra çağrılır.</summary>
    public void Bildir(long isletmeId, string masa)
    {
        Uyandir(Isletme(isletmeId));
        Uyandir(Masa(isletmeId, masa));
    }

    private void Uyandir(string anahtar)
    {
        var k = _kanallar.GetOrAdd(anahtar, _ => new());
        TaskCompletionSource eski;
        lock (k) (k.Surum, eski, k.Haber) = (k.Surum + 1, k.Haber, Kanal.Yeni());
        eski.SetResult();
    }

    /// <summary>Sürüm değişince ya da süre dolunca güncel sürümü döndürür.</summary>
    public async Task<long> Bekle(string anahtar, long? surum, CancellationToken iptal, TimeSpan? sure = null)
    {
        var k = _kanallar.GetOrAdd(anahtar, _ => new());
        Task haber;
        lock (k)
        {
            if (k.Surum != surum) return k.Surum;
            haber = k.Haber.Task;
        }

        try
        {
            if (Interlocked.Increment(ref _bekleyen) <= EnCokBekleyen)
            {
                // Site kapanırken (yeni yayın) bekleyen istekler kapanışı geciktirmesin
                using var bag = CancellationTokenSource.CreateLinkedTokenSource(iptal, omur.ApplicationStopping);
                await haber.WaitAsync(sure ?? Sure, bag.Token);
            }
        }
        catch (Exception e) when (e is TimeoutException or OperationCanceledException) { }
        finally { Interlocked.Decrement(ref _bekleyen); }

        lock (k) return k.Surum;
    }
}
