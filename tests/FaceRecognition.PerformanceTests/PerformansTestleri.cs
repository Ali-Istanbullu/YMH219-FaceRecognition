using System.Diagnostics;
using FaceRecognition.Vision;
using OpenCvSharp;

namespace FaceRecognition.PerformanceTests;

// Kamera karesi basina analiz suresi: YuNet (algilama) + her yuz icin SFace (ozellik). Ilk cagri (model yukleme)
// olcume katilmaz, 20 tekrarin ortalamasi alinir.
// Esikler: Ali'nin bilgisayarinda (AMD Athlon Silver 7120U, 2 cekirdek, 26.11) olculenin ~1,5 kati:
// YuNet 45,3 ms, SFace 51,8 ms, model yukleme 291 ms (yukleme esigi soguk disk payi icin daha genis).
[TestClass]
[TestCategory("Performans")]
public sealed class PerformansTestleri
{
    private const int Tekrar = 20;

    public TestContext TestContext { get; set; } = null!;

    private static string Model(string ad) => Path.Combine(AppContext.BaseDirectory, "models", ad);

    [TestMethod]
    public void Algilama_640x480Kare()
    {
        const double EsikMs = 70;
        using var algilayici = new YuzAlgilayici(Model("face_detection_yunet_2023mar.onnx"));
        using var kare = new Mat(480, 640, MatType.CV_8UC3);
        Cv2.Randu(kare, Scalar.All(0), Scalar.All(255));
        algilayici.Algila(kare);   // model yukleme

        double ms = Ortalama(() => algilayici.Algila(kare));

        TestContext.WriteLine($"YuNet 640x480: {ms:0.0} ms/kare. Esik {EsikMs} ms. Cekirdek: {Environment.ProcessorCount}.");
        Assert.IsLessThan(EsikMs, ms);
    }

    [TestMethod]
    public void Tanima_TekYuzOzelligi()
    {
        const double EsikMs = 80;
        using var tanici = new YuzTanici(Model("face_recognition_sface_2021dec.onnx"));
        using var yuz = new Mat(112, 112, MatType.CV_8UC3);
        Cv2.Randu(yuz, Scalar.All(0), Scalar.All(255));
        tanici.Ozellik(yuz);   // model yukleme

        double ms = Ortalama(() => tanici.Ozellik(yuz));

        TestContext.WriteLine($"SFace 1 yuz: {ms:0.0} ms. Esik {EsikMs} ms. Cekirdek: {Environment.ProcessorCount}.");
        Assert.IsLessThan(EsikMs, ms);
    }

    // Model yukleme suresi (uygulama acilisinda/ilk karede bir kez).
    [TestMethod]
    public void ModelYukleme()
    {
        const double EsikMs = 1000;
        var sure = Stopwatch.StartNew();
        using var tanici = new YuzTanici(Model("face_recognition_sface_2021dec.onnx"));
        using var yuz = new Mat(112, 112, MatType.CV_8UC3, Scalar.All(100));
        tanici.Ozellik(yuz);
        using var algilayici = new YuzAlgilayici(Model("face_detection_yunet_2023mar.onnx"));
        using var kare = new Mat(480, 640, MatType.CV_8UC3, Scalar.All(100));
        algilayici.Algila(kare);
        sure.Stop();

        TestContext.WriteLine($"Iki model yukleme + ilk cagri: {sure.ElapsedMilliseconds} ms. Esik {EsikMs} ms.");
        Assert.IsLessThan(EsikMs, sure.ElapsedMilliseconds);
    }

    private static double Ortalama(Action is_)
    {
        var sure = Stopwatch.StartNew();
        for (int i = 0; i < Tekrar; i++)
        {
            is_();
        }
        return sure.Elapsed.TotalMilliseconds / Tekrar;
    }
}
