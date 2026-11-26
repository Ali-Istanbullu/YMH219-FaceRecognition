using OpenCvSharp;

namespace FaceRecognition.UnitTests;

// Gercek yuz resmi kullanmadan test: her "kisi" icin sabit tohumlu rastgele bir doku, ornekleri bu dokunun
// hafif gurultulu kopyalari. LBPH dokulari ayirt eder; boylece egitim/tahmin hattinin calistigi dogrulanir.
public static class YapayGoruntu
{
    public static Mat Doku(int kisi, int ornek)
    {
        var temel = new Mat(160, 160, MatType.CV_8UC1);
        var rastgele = new Random(kisi * 1000);
        var dizi = new byte[160 * 160];
        rastgele.NextBytes(dizi);
        using var kisiDokusu = Mat.FromPixelData(160, 160, MatType.CV_8UC1, dizi);
        kisiDokusu.CopyTo(temel);
        using var blur = new Mat();
        Cv2.GaussianBlur(temel, blur, new Size(5, 5), 0);   // dokuya yapi kazandir

        var gurultuDizi = new byte[160 * 160];
        new Random(kisi * 1000 + ornek + 1).NextBytes(gurultuDizi);
        using var gurultu = Mat.FromPixelData(160, 160, MatType.CV_8UC1, gurultuDizi);
        using var kucukGurultu = new Mat();
        Cv2.Multiply(gurultu, new Scalar(0.08), kucukGurultu);
        var sonuc = new Mat();
        Cv2.Add(blur, kucukGurultu, sonuc);
        temel.Dispose();
        return sonuc;
    }

    public static string GeciciKlasor() => Path.Combine(Path.GetTempPath(), "face-test-" + Guid.NewGuid().ToString("N"));
}
