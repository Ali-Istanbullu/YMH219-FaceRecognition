using OpenCvSharp;

namespace FaceRecognition.UnitTests;

// Gercek yuz resmi kullanmadan test (kisisel veri repoya girmez): her "kisi" icin sabit tohumlu rastgele renkli doku,
// ornekleri bu dokunun hafif gurultulu kopyalari (112x112, SFace girdisi boyutunda). Amac egitim/tahmin hattinin
// calistigini dogrulamak; tanima dogrulugu gercek yuzlerle Ali'nin denemesinde olculur.
public static class YapayGoruntu
{
    public const int Boyut = 112;

    public static Mat Doku(int kisi, int ornek)
    {
        var dizi = new byte[Boyut * Boyut * 3];
        new Random(kisi * 1000).NextBytes(dizi);
        using var kisiDokusu = Mat.FromPixelData(Boyut, Boyut, MatType.CV_8UC3, dizi);
        using var blur = new Mat();
        Cv2.GaussianBlur(kisiDokusu, blur, new Size(7, 7), 0);   // dokuya yapi kazandir

        var gurultuDizi = new byte[Boyut * Boyut * 3];
        new Random(kisi * 1000 + ornek + 1).NextBytes(gurultuDizi);
        using var gurultu = Mat.FromPixelData(Boyut, Boyut, MatType.CV_8UC3, gurultuDizi);
        using var kucukGurultu = new Mat();
        Cv2.Multiply(gurultu, new Scalar(0.08, 0.08, 0.08), kucukGurultu);
        var sonuc = new Mat();
        Cv2.Add(blur, kucukGurultu, sonuc);
        return sonuc;
    }

    public static string TanimaModeli() => Path.Combine(AppContext.BaseDirectory, "models", "face_recognition_sface_2021dec.onnx");

    public static string AlgilamaModeli() => Path.Combine(AppContext.BaseDirectory, "models", "face_detection_yunet_2023mar.onnx");

    public static string GeciciKlasor() => Path.Combine(Path.GetTempPath(), "face-test-" + Guid.NewGuid().ToString("N"));
}
