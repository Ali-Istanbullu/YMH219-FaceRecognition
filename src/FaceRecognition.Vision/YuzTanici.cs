using System.Runtime.InteropServices;
using FaceRecognition.Vision.Hatalar;
using OpenCvSharp;
using OpenCvSharp.Dnn;

namespace FaceRecognition.Vision;

// SFace (OpenCV Zoo'nun yuz tanima modeli, MobileFaceNet) ile yuz tanima. LBPH'nin yerine (Ali karari 26.11:
// LBPH gozluklu/gozluksuz ve baska kisileri ayiramiyordu).
// Nasil: hizalanmis 112x112 yuzden derin ag 128 sayilik bir "yuz ozelligi" cikarir; ayni kisinin ozellikleri birbirine
// yakindir. Tahminde yeni yuzun ozelligi her ornekle KOSINUS BENZERLIGI ile karsilastirilir (1 = ayni yon, 0 = ilgisiz);
// en benzer ornegin etiketi ve benzerligi doner. Benzerlik esigin altindaysa "Bilinmiyor".
// Bu OpenCvSharp surumunde FaceRecognizerSF yok: ag OpenCV DNN ile calistirilir, on isleme FaceRecognizerSF'in aynisi
// (blobFromImage, olcek 1, ortalama 0, BGR->RGB).
// Model ilk kullanimda yuklenir; dosya yok/bozuksa ModelHatasi. Tek kilit altinda kullanilir (YuzServisi).
public sealed class YuzTanici : IDisposable
{
    public const int YuzBoyutu = 112;

    // OpenCV Zoo'nun SFace icin verdigi kosinus esigi (sface.py: _threshold_cosine = 0.363).
    public const double VarsayilanEsik = 0.363;

    private readonly string _modelYolu;
    private Net? _ag;
    private readonly List<string> _etiketler = [];
    private readonly List<(int Etiket, float[] Ozellik)> _ornekler = [];

    public YuzTanici(string modelYolu)
    {
        _modelYolu = modelYolu;
    }

    public double Esik { get; set; } = VarsayilanEsik;

    // Kac farkli etiketle egitildi (0 = egitilmedi).
    public int EtiketSayisi => _etiketler.Count;

    // Hizalanmis 112x112 BGR yuzun ozelligi: 128 sayi, uzunlugu 1'e normalize.
    public float[] Ozellik(Mat hizaliYuz)
    {
        Net ag = AgiHazirla();
        using Mat girdi = CvDnn.BlobFromImage(hizaliYuz, 1, new Size(YuzBoyutu, YuzBoyutu), new Scalar(0, 0, 0), swapRB: true, crop: false);
        ag.SetInput(girdi);
        using Mat cikti = ag.Forward();
        var ozellik = new float[(int)cikti.Total()];
        Marshal.Copy(cikti.Data, ozellik, 0, ozellik.Length);
        double uzunluk = Math.Sqrt(ozellik.Sum(x => (double)x * x));
        if (uzunluk > 0)
        {
            for (int i = 0; i < ozellik.Length; i++)
            {
                ozellik[i] = (float)(ozellik[i] / uzunluk);
            }
        }
        return ozellik;
    }

    // Ornekler: etiket adi -> o etiketin hizalanmis yuzleri. Bos sozluk: model sifirlanir.
    public void Egit(IReadOnlyDictionary<string, IReadOnlyList<Mat>> ornekler)
    {
        _etiketler.Clear();
        _ornekler.Clear();
        foreach (string etiket in ornekler.Where(e => e.Value.Count > 0).Select(e => e.Key).Order(StringComparer.Ordinal))
        {
            foreach (Mat yuz in ornekler[etiket])
            {
                Ekle(etiket, yuz);
            }
        }
    }

    // Tek ornek ekler (yeniden egitim gerekmez: ozellik listeye eklenir).
    public void Ekle(string etiket, Mat hizaliYuz)
    {
        float[] ozellik = Ozellik(hizaliYuz);
        int numara = _etiketler.IndexOf(etiket);
        if (numara < 0)
        {
            _etiketler.Add(etiket);
            numara = _etiketler.Count - 1;
        }
        _ornekler.Add((numara, ozellik));
    }

    // Hizalanmis yuz icin tahmin. Model egitilmediyse null.
    public Tahmin? TahminEt(Mat hizaliYuz)
    {
        if (_ornekler.Count == 0)
        {
            return null;
        }
        float[] ozellik = Ozellik(hizaliYuz);
        int enIyi = -1;
        double enYuksek = double.MinValue;
        foreach ((int etiket, float[] ornek) in _ornekler)
        {
            double benzerlik = 0;
            for (int i = 0; i < ornek.Length; i++)
            {
                benzerlik += ozellik[i] * ornek[i];
            }
            if (benzerlik > enYuksek)
            {
                enYuksek = benzerlik;
                enIyi = etiket;
            }
        }
        return new Tahmin(_etiketler[enIyi], enYuksek, Esik, enYuksek < Esik);
    }

    public void Dispose() => _ag?.Dispose();

    private Net AgiHazirla()
    {
        if (_ag is not null)
        {
            return _ag;
        }
        if (!File.Exists(_modelYolu))
        {
            throw new ModelHatasi($"Yüz tanıma modeli bulunamadı ({Path.GetFileName(_modelYolu)}). FaceRecognition'ı yeniden kurun.");
        }
        Net? ag;
        try
        {
            ag = CvDnn.ReadNetFromOnnx(_modelYolu);
        }
        catch (OpenCVException hata)
        {
            throw new ModelHatasi("Yüz tanıma modeli bozuk ya da okunamadı. FaceRecognition'ı yeniden kurun.", hata);
        }
        if (ag is null || ag.Empty())
        {
            ag?.Dispose();
            throw new ModelHatasi("Yüz tanıma modeli bozuk ya da okunamadı. FaceRecognition'ı yeniden kurun.");
        }
        _ag = ag;
        return ag;
    }
}
