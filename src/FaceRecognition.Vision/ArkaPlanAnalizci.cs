using System.Diagnostics;
using FaceRecognition.Vision.Hatalar;
using OpenCvSharp;

namespace FaceRecognition.Vision;

// Kamera kareleri her gelişte ekrana basilir; yuz analizi (YuNet + LBPH) ise bu sinifta, AYRI bir thread'de,
// sadece EN SON kare uzerinde yapilir. Analiz surerken gelen kareler bekletilmez: yenisi gelirse eskisinin yerini alir.
// Boylece yavas bilgisayarda goruntu akici kalir; kutular analiz hizinda guncellenir.
// SOZLESME: AnalizBitti ve Hata ARKA PLAN thread'inden gelir. Ayri Thread: bug sessizce kaybolmaz.
public sealed class ArkaPlanAnalizci : IDisposable
{
    private readonly YuzServisi _servis;
    private readonly Lock _kilit = new();
    private readonly AutoResetEvent _isVar = new(false);
    private Mat? _bekleyen;
    private Thread? _thread;
    private volatile bool _dur;

    public ArkaPlanAnalizci(YuzServisi servis)
    {
        _servis = servis;
    }

    // Sonuclar ve analiz suresi (ms).
    public event Action<IReadOnlyList<YuzSonucu>, double>? AnalizBitti;
    public event Action<ModelHatasi>? Hata;

    public void Baslat()
    {
        if (_thread is not null)
        {
            return;
        }
        _dur = false;
        _thread = new Thread(Dongu) { IsBackground = true, Name = "Yuz analizi" };
        _thread.Start();
    }

    // Karenin kopyasini alir; analizci mesgulse bekleyen kare bununla degisir.
    public void Ver(Mat kare)
    {
        Mat kopya = kare.Clone();
        lock (_kilit)
        {
            _bekleyen?.Dispose();
            _bekleyen = kopya;
        }
        _isVar.Set();
    }

    public void Durdur()
    {
        if (_thread is null)
        {
            return;
        }
        _dur = true;
        _isVar.Set();
        _thread.Join();
        _thread = null;
        lock (_kilit)
        {
            _bekleyen?.Dispose();
            _bekleyen = null;
        }
    }

    public void Dispose()
    {
        Durdur();
        _isVar.Dispose();
    }

    private void Dongu()
    {
        while (true)
        {
            _isVar.WaitOne();
            if (_dur)
            {
                return;
            }
            Mat? kare;
            lock (_kilit)
            {
                kare = _bekleyen;
                _bekleyen = null;
            }
            if (kare is null)
            {
                continue;
            }
            using (kare)
            {
                var sure = Stopwatch.StartNew();
                IReadOnlyList<YuzSonucu> sonuclar;
                try
                {
                    sonuclar = _servis.Analiz(kare);
                }
                catch (ModelHatasi hata)
                {
                    Hata?.Invoke(hata);
                    continue;
                }
                AnalizBitti?.Invoke(sonuclar, sure.Elapsed.TotalMilliseconds);
            }
        }
    }
}
