using FaceRecognition.Vision.Hatalar;
using OpenCvSharp;

namespace FaceRecognition.Vision;

// Kamerayi arka plan thread'inde okur. Her kare KareGeldi ile verilir; kare isleyen kod bitene kadar yeni kare
// okunmaz (yavas bilgisayarda kareler kendiliginden atlanir, kuyruk birikmez, ekran donmaz).
// SOZLESME: KareGeldi ve Kesildi ARKA PLAN thread'inden gelir; Mat sadece olay suresince gecerlidir.
// Task degil ayri Thread: kare isleyen koddaki beklenmeyen bir hata (bug) gorevin icinde sessizce kaybolmaz,
// uygulamanin genel hata yakalayicisina gider.
public sealed class Kamera : IDisposable
{
    private const int ArdArdaHataSiniri = 30;   // ~1 sn boyunca kare gelmezse kamera kesildi sayilir

    private VideoCapture? _kayit;
    private CancellationTokenSource? _iptal;
    private Thread? _dongu;

    public event Action<Mat>? KareGeldi;
    public event Action<Exception>? Kesildi;

    public bool Acik => _dongu is not null;

    public void Baslat(int cihazNo = 0)
    {
        if (Acik)
        {
            throw new InvalidOperationException("Kamera zaten acik.");   // bug: buton acik kalmis
        }
        var kayit = new VideoCapture(cihazNo, VideoCaptureAPIs.MSMF);
        if (!kayit.IsOpened())
        {
            kayit.Dispose();
            throw new KameraHatasi("Kamera açılamadı. Kamera takılı mı, başka bir uygulama (Teams, Zoom...) kullanıyor mu? " +
                "Windows Ayarlar → Gizlilik ve güvenlik → Kamera bölümünde \"Masaüstü uygulamalarının kameraya erişmesine " +
                "izin ver\" açık olmalı.");
        }
        _kayit = kayit;
        _iptal = new CancellationTokenSource();
        CancellationToken iptal = _iptal.Token;
        _dongu = new Thread(() => Oku(kayit, iptal)) { IsBackground = true, Name = "Kamera" };
        _dongu.Start();
    }

    // Donguyu bitirir ve kamerayi birakir (kare isleniyorsa onun bitmesini bekler).
    public void Durdur()
    {
        if (_dongu is null)
        {
            return;
        }
        _iptal!.Cancel();
        _dongu.Join();
        _dongu = null;
        _iptal.Dispose();
        _iptal = null;
        _kayit?.Dispose();
        _kayit = null;
    }

    public void Dispose() => Durdur();

    private void Oku(VideoCapture kayit, CancellationToken iptal)
    {
        using var kare = new Mat();
        int ardArdaHata = 0;
        while (!iptal.IsCancellationRequested)
        {
            if (!kayit.Read(kare) || kare.Empty())
            {
                if (++ardArdaHata >= ArdArdaHataSiniri)
                {
                    Kesildi?.Invoke(new KameraHatasi("Kameradan görüntü gelmiyor (kamera çıkarılmış ya da kapatılmış olabilir)."));
                    return;
                }
                Thread.Sleep(30);
                continue;
            }
            ardArdaHata = 0;
            KareGeldi?.Invoke(kare);
        }
    }
}
