// QR Menü kasa entegrasyonu – sipariş ve çağrı dinleyici
// Kasa açık olduğu sürece arka planda çalışır; yeni sipariş/çağrıyı birkaç yüz milisaniyede verir.
// Kasa kapalıyken gelenler kaybolmaz: kaldığı yer (imleç) dosyada saklanır, açılınca oradan devam eder.

using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace CevikPos.QrMenu
{
    /// <summary>Dinleyicinin kaldığı yer. Kendi veritabanınızda saklamak isterseniz bu arayüzü uygulayın.</summary>
    public interface IQrImlecDeposu
    {
        /// <summary>Hiç kayıt yoksa null döner (ilk kurulum).</summary>
        QrImlec Oku();
        void Yaz(QrImlec imlec);
    }

    public sealed class QrImlec
    {
        /// <summary>İşlenen son sipariş numarası.</summary>
        public long SonSiparis { get; set; }
        /// <summary>İşlenen son çağrı numarası.</summary>
        public long SonCagri { get; set; }
        /// <summary>Durum değişikliklerinde görülen son güncelleme zamanı (UTC ms).</summary>
        public long SonDegisen { get; set; }
    }

    /// <summary>İmleci küçük bir metin dosyasında saklar (varsayılan: %ProgramData%\CevikPos\qrmenu-imlec.txt).</summary>
    public sealed class DosyaImlecDeposu : IQrImlecDeposu
    {
        private readonly string _dosya;
        private readonly object _kilit = new object();

        public DosyaImlecDeposu(string dosya = null)
        {
            _dosya = dosya ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "CevikPos", "qrmenu-imlec.txt");
        }

        public QrImlec Oku()
        {
            lock (_kilit)
            {
                if (!File.Exists(_dosya)) return null;
                var p = File.ReadAllText(_dosya).Trim().Split(';');
                if (p.Length < 3) return null;
                return new QrImlec
                {
                    SonSiparis = long.Parse(p[0], CultureInfo.InvariantCulture),
                    SonCagri = long.Parse(p[1], CultureInfo.InvariantCulture),
                    SonDegisen = long.Parse(p[2], CultureInfo.InvariantCulture)
                };
            }
        }

        public void Yaz(QrImlec i)
        {
            lock (_kilit)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_dosya));
                var gecici = _dosya + ".tmp";
                File.WriteAllText(gecici, string.Format(CultureInfo.InvariantCulture, "{0};{1};{2}", i.SonSiparis, i.SonCagri, i.SonDegisen));
                if (File.Exists(_dosya)) File.Replace(gecici, _dosya, null);
                else File.Move(gecici, _dosya);
            }
        }
    }

    /// <summary>
    /// Yeni siparişleri, durum değişikliklerini ve garson çağrılarını dinler.
    /// Olaylar arka plan iş parçacığında çağrılır: ekrana yazacaksanız Control.BeginInvoke / Dispatcher kullanın.
    /// Bir olay işleyicisi hata fırlatırsa o kayıt "işlenmedi" sayılır ve birkaç saniye sonra yeniden verilir (en az bir kez teslim).
    /// Aynı sipariş iki kez gelebilir (ör. işleyici yarıda kesildiyse): sipariş numarasıyla tekilleştirin.
    /// </summary>
    public sealed class QrMenuDinleyici : IDisposable
    {
        private readonly QrMenuIstemcisi _istemci;
        private readonly IQrImlecDeposu _depo;
        private CancellationTokenSource _iptal;
        private Task _gorev;
        private QrImlec _imlec;

        public QrMenuDinleyici(QrMenuIstemcisi istemci, IQrImlecDeposu depo = null)
        {
            _istemci = istemci ?? throw new ArgumentNullException(nameof(istemci));
            _depo = depo ?? new DosyaImlecDeposu();
        }

        /// <summary>Yeni sipariş: adisyona ekleyin. Bitince Task döndürün; hata fırlatırsanız tekrar verilir.</summary>
        public Func<QrSiparis, Task> YeniSiparis { get; set; }
        /// <summary>Durumu değişen sipariş (garson ekranından iptal/teslim vb.). İsteğe bağlı.</summary>
        public Func<QrSiparis, Task> SiparisDegisti { get; set; }
        /// <summary>Garson çağır / hesap iste.</summary>
        public Func<QrCagri, Task> YeniCagri { get; set; }
        /// <summary>Bağlantı koptu / düzeldi (ekranda "QR Menü bağlı" göstergesi için).</summary>
        public Action<bool> BaglantiDegisti { get; set; }
        /// <summary>Hata günlüğü. 401 (anahtar geçersiz) gelirse dinleyici durur.</summary>
        public Action<Exception> Hata { get; set; }

        /// <summary>İlk kurulumda (imleç dosyası yokken) QR menüdeki eski siparişler adisyona aktarılmasın. Varsayılan: true.</summary>
        public bool IlkAcilistaEskileriAtla { get; set; } = true;

        public bool Calisiyor => _gorev != null && !_gorev.IsCompleted;
        public bool Bagli { get; private set; }

        public void Baslat()
        {
            if (Calisiyor) return;
            _iptal = new CancellationTokenSource();
            var iptal = _iptal.Token;
            _gorev = Task.Run(() => Dongu(iptal));
        }

        public async Task DurdurAsync()
        {
            if (_iptal == null) return;
            _iptal.Cancel();
            try { if (_gorev != null) await _gorev.ConfigureAwait(false); }
            catch (OperationCanceledException) { }
        }

        private async Task Dongu(CancellationToken iptal)
        {
            long? surum = null;
            var bekleme = 2;
            while (!iptal.IsCancellationRequested)
            {
                try
                {
                    if (_imlec == null) _imlec = _depo.Oku() ?? await IlkImlec(iptal).ConfigureAwait(false);
                    await Isle(iptal).ConfigureAwait(false);
                    BaglantiDurumu(true);
                    bekleme = 2;
                    // Yeni bir şey olana kadar (en çok 20 sn) bekle; olunca hemen döner
                    surum = await _istemci.BekleAsync(surum, iptal).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (iptal.IsCancellationRequested)
                {
                    break;
                }
                catch (QrMenuHatasi h) when (h.AnahtarGecersiz)
                {
                    BaglantiDurumu(false);
                    Hata?.Invoke(h);
                    break; // anahtar silinmiş / yanlış: boşuna denemeyelim
                }
                catch (Exception e)
                {
                    BaglantiDurumu(false);
                    Hata?.Invoke(e);
                    try { await Task.Delay(TimeSpan.FromSeconds(bekleme), iptal).ConfigureAwait(false); }
                    catch (OperationCanceledException) { break; }
                    bekleme = Math.Min(bekleme * 2, 60); // internet kesikse 2, 4, 8 … 60 sn
                    surum = null;
                }
            }
        }

        private async Task<QrImlec> IlkImlec(CancellationToken iptal)
        {
            var i = new QrImlec { SonDegisen = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() };
            if (IlkAcilistaEskileriAtla)
            {
                // Mevcut siparişlerin ve çağrıların sonuna git; yalnız bundan sonra gelenler aktarılır
                while (true)
                {
                    var s = await _istemci.SiparislerAsync(i.SonSiparis, 200, iptal).ConfigureAwait(false);
                    if (s.Siparisler == null || s.Siparisler.Count == 0) break;
                    i.SonSiparis = s.Sonra;
                    if (s.Siparisler.Count < 200) break;
                }
                while (true)
                {
                    var c = await _istemci.CagrilarAsync(i.SonCagri, 200, iptal).ConfigureAwait(false);
                    if (c.Cagrilar == null || c.Cagrilar.Count == 0) break;
                    i.SonCagri = c.Sonra;
                    if (c.Cagrilar.Count < 200) break;
                }
            }
            _depo.Yaz(i);
            return i;
        }

        private async Task Isle(CancellationToken iptal)
        {
            // 1) Yeni siparişler
            while (true)
            {
                var s = await _istemci.SiparislerAsync(_imlec.SonSiparis, 50, iptal).ConfigureAwait(false);
                if (s.Siparisler == null || s.Siparisler.Count == 0) break;
                foreach (var x in s.Siparisler)
                {
                    if (YeniSiparis != null) await YeniSiparis(x).ConfigureAwait(false);
                    _imlec.SonSiparis = x.Id;
                    _depo.Yaz(_imlec);
                }
                if (s.Siparisler.Count < 50) break;
            }

            // 2) Durumu değişenler (kasanın kendi bildirdiği değişiklikler de gelir; aynı durumsa yok sayabilirsiniz)
            if (SiparisDegisti != null)
                while (true)
                {
                    var d = await _istemci.DegisenSiparislerAsync(_imlec.SonDegisen, 50, iptal).ConfigureAwait(false);
                    if (d.Siparisler == null || d.Siparisler.Count == 0) break;
                    foreach (var x in d.Siparisler)
                    {
                        // Yeni gelenler YeniSiparis ile verildi; burada yalnız sonradan değişenler (oluşturulduğundan beri güncellenmiş)
                        if (x.Id <= _imlec.SonSiparis && x.Guncelleme > x.Olusturma) await SiparisDegisti(x).ConfigureAwait(false);
                        _imlec.SonDegisen = Math.Max(_imlec.SonDegisen, x.Guncelleme);
                        _depo.Yaz(_imlec);
                    }
                    if (d.Siparisler.Count < 50) break;
                }

            // 3) Garson çağrıları
            while (true)
            {
                var c = await _istemci.CagrilarAsync(_imlec.SonCagri, 50, iptal).ConfigureAwait(false);
                if (c.Cagrilar == null || c.Cagrilar.Count == 0) break;
                foreach (var x in c.Cagrilar)
                {
                    if (YeniCagri != null) await YeniCagri(x).ConfigureAwait(false);
                    _imlec.SonCagri = x.Id;
                    _depo.Yaz(_imlec);
                }
                if (c.Cagrilar.Count < 50) break;
            }
        }

        private void BaglantiDurumu(bool bagli)
        {
            if (Bagli == bagli) return;
            Bagli = bagli;
            BaglantiDegisti?.Invoke(bagli);
        }

        public void Dispose()
        {
            _iptal?.Cancel();
            _iptal?.Dispose();
        }
    }
}
