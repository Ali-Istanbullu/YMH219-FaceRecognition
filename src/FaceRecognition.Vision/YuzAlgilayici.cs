using FaceRecognition.Vision.Hatalar;
using OpenCvSharp;

namespace FaceRecognition.Vision;

// YuNet (OpenCV'nin derin ogrenme tabanli yuz algilayicisi) ile goruntudeki TUM yuzleri bulur.
// Bu OpenCvSharp surumunde algilayicinin giris boyutu sonradan degistirilemiyor: goruntu uzun kenari en fazla
// EnBuyukKenar olacak sekilde kucultulur; boyut degisirse algilayici yeniden olusturulur (model 232 KB, hizli).
// Model ilk kullanimda yuklenir; dosya yok/bozuksa ModelHatasi. Tek thread'den kullanilir (kamera dongusu).
public sealed class YuzAlgilayici : IDisposable
{
    public const int EnBuyukKenar = 640;
    private const float SkorEsigi = 0.8f;   // YuNet'in "yuz" demesi icin en az skor
    private const float CakismaEsigi = 0.3f;
    private const int EnFazlaYuz = 20;

    private readonly string _modelYolu;
    private FaceDetectorYN? _algilayici;
    private Size _boyut;

    public YuzAlgilayici(string modelYolu)
    {
        _modelYolu = modelYolu;
    }

    public IReadOnlyList<YuzBolgesi> Algila(Mat bgr)
    {
        double olcek = Math.Min(1.0, (double)EnBuyukKenar / Math.Max(bgr.Width, bgr.Height));
        var boyut = new Size((int)Math.Round(bgr.Width * olcek), (int)Math.Round(bgr.Height * olcek));
        FaceDetectorYN algilayici = AlgilayiciyiHazirla(boyut);

        using var kucuk = new Mat();
        if (olcek < 1.0)
        {
            Cv2.Resize(bgr, kucuk, boyut, interpolation: InterpolationFlags.Area);
        }
        else
        {
            bgr.CopyTo(kucuk);
        }

        // Her satir bir yuz: x, y, genislik, yukseklik, 5 yuz noktasi (sag goz, sol goz, burun, agiz sag/sol: 10 deger),
        // skor (15. sutun).
        using var yuzler = new Mat();
        algilayici.Detect(kucuk, yuzler);
        var sonuc = new List<YuzBolgesi>();
        var tumGoruntu = new Rect(0, 0, bgr.Width, bgr.Height);
        int satirSayisi = yuzler.Rows;
        for (int i = 0; i < satirSayisi; i++)
        {
            var kutu = new Rect(
                (int)(yuzler.At<float>(i, 0) / olcek), (int)(yuzler.At<float>(i, 1) / olcek),
                (int)(yuzler.At<float>(i, 2) / olcek), (int)(yuzler.At<float>(i, 3) / olcek)) & tumGoruntu;
            if (kutu.Width > 0 && kutu.Height > 0)
            {
                // Sutun 4-13: 5 yuz noktasi (x, y), orijinal goruntu olcegine geri cevrilir.
                var noktalar = new Point2f[5];
                for (int n = 0; n < 5; n++)
                {
                    noktalar[n] = new Point2f((float)(yuzler.At<float>(i, 4 + 2 * n) / olcek), (float)(yuzler.At<float>(i, 5 + 2 * n) / olcek));
                }
                sonuc.Add(new YuzBolgesi(kutu, yuzler.At<float>(i, 14), noktalar));
            }
        }
        return sonuc;
    }

    public void Dispose() => _algilayici?.Dispose();

    private FaceDetectorYN AlgilayiciyiHazirla(Size boyut)
    {
        if (_algilayici is not null && _boyut == boyut)
        {
            return _algilayici;
        }
        if (!File.Exists(_modelYolu))
        {
            throw new ModelHatasi($"Yüz algılama modeli bulunamadı ({Path.GetFileName(_modelYolu)}). " +
                "FaceRecognition'ı yeniden kurun.");
        }
        _algilayici?.Dispose();
        _algilayici = null;
        try
        {
            _algilayici = FaceDetectorYN.Create(_modelYolu, "", boyut, SkorEsigi, CakismaEsigi, EnFazlaYuz);
        }
        catch (OpenCVException hata)
        {
            throw new ModelHatasi("Yüz algılama modeli bozuk ya da okunamadı. FaceRecognition'ı yeniden kurun.", hata);
        }
        _boyut = boyut;
        return _algilayici;
    }
}
