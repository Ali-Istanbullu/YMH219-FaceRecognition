using OpenCvSharp;
using OpenCvSharp.Face;

namespace FaceRecognition.Vision;

// LBPH (Local Binary Patterns Histograms) ile yuz tanima.
// Nasil: yuz 8x8 bolgeye ayrilir; her bolgede her pikselin komsularindan parlak/koyu desen (LBP) cikarilir ve desenlerin
// histogrami tutulur. Tahminde yeni yuzun histogrami ornekleriyle karsilastirilir; en yakin ornegin etiketi ve
// UZAKLIGI doner (0 = ayni; buyudukce farkli). Uzaklik esigin ustundeyse "Bilinmiyor".
// Tek thread'den kullanilir (Egit ve TahminEt ayni anda cagrilmaz; WinForms tarafi kilitle korur).
public sealed class YuzTanici : IDisposable
{
    public const int YuzBoyutu = 160;

    // Varsayilan esik: Ali'nin orneklerinde olculup guncellenecek.
    public const double VarsayilanEsik = 80;

    private LBPHFaceRecognizer? _model;
    private string[] _etiketler = [];

    public double Esik { get; set; } = VarsayilanEsik;

    // Kac farkli etiketle egitildi (0 = egitilmedi).
    public int EtiketSayisi => _etiketler.Length;

    // Ornekler: etiket adi -> o etiketin hazirlanmis (gri 160x160) yuzleri. Bos sozluk: model sifirlanir.
    public void Egit(IReadOnlyDictionary<string, IReadOnlyList<Mat>> ornekler)
    {
        _model?.Dispose();
        _model = null;
        _etiketler = [];

        var etiketler = ornekler.Where(e => e.Value.Count > 0).Select(e => e.Key).Order(StringComparer.Ordinal).ToArray();
        if (etiketler.Length == 0)
        {
            return;
        }
        var yuzler = new List<Mat>();
        var numaralar = new List<int>();
        for (int numara = 0; numara < etiketler.Length; numara++)
        {
            foreach (Mat yuz in ornekler[etiketler[numara]])
            {
                yuzler.Add(yuz);
                numaralar.Add(numara);
            }
        }
        var model = LBPHFaceRecognizer.Create();   // OpenCV varsayilanlari: yaricap 1, 8 komsu, 8x8 bolge
        model.Train(yuzler, numaralar);
        _model = model;
        _etiketler = etiketler;
    }

    // Hazirlanmis yuz icin tahmin. Model egitilmediyse null.
    public Tahmin? TahminEt(Mat hazirYuz)
    {
        if (_model is null)
        {
            return null;
        }
        _model.Predict(hazirYuz, out int numara, out double uzaklik);
        string etiket = numara >= 0 && numara < _etiketler.Length ? _etiketler[numara] : "?";
        return new Tahmin(etiket, uzaklik, Esik, uzaklik > Esik);
    }

    public void Dispose() => _model?.Dispose();
}
