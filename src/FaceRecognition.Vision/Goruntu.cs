using OpenCvSharp;

namespace FaceRecognition.Vision;

// Dosya <-> goruntu. OpenCV'nin kendi dosya acma/yazma fonksiyonlari yerine byte uzerinden:
// boylece Turkce karakterli klasor yollarinda da sorun cikmaz.
public static class Goruntu
{
    public static readonly string[] DesteklenenUzantilar = [".jpg", ".jpeg", ".png", ".bmp"];

    // Dosyayi renkli (BGR) okur. Okunamazsa ya da resim degilse null.
    public static Mat? DosyadanOku(string yol, ImreadModes mod = ImreadModes.Color)
    {
        byte[] baytlar = File.ReadAllBytes(yol);
        Mat goruntu = Cv2.ImDecode(baytlar, mod);
        if (goruntu.Empty())
        {
            goruntu.Dispose();
            return null;
        }
        return goruntu;
    }

    public static void PngYaz(string yol, Mat goruntu)
    {
        Cv2.ImEncode(".png", goruntu, out byte[] baytlar);
        File.WriteAllBytes(yol, baytlar);
    }

    // Yuz bolgesini tanima icin hazirlar: goruntu disina tasan kismi kirpar, griye cevirir, 160x160 yapar,
    // isik farklarini azaltmak icin histogrami esitler. Ornek eklerken ve tanirken AYNI islem yapilir.
    public static Mat YuzuHazirla(Mat bgr, Rect kutu)
    {
        Rect kirpilmis = kutu & new Rect(0, 0, bgr.Width, bgr.Height);
        if (kirpilmis.Width <= 0 || kirpilmis.Height <= 0)
        {
            throw new ArgumentException("Yuz kutusu goruntunun disinda.", nameof(kutu));   // bug: algilayici boyle kutu vermez
        }
        using var parca = new Mat(bgr, kirpilmis);
        using var gri = new Mat();
        if (parca.Channels() == 1)
        {
            parca.CopyTo(gri);
        }
        else
        {
            Cv2.CvtColor(parca, gri, ColorConversionCodes.BGR2GRAY);
        }
        using var kucuk = new Mat();
        Cv2.Resize(gri, kucuk, new Size(YuzTanici.YuzBoyutu, YuzTanici.YuzBoyutu));
        var sonuc = new Mat();
        Cv2.EqualizeHist(kucuk, sonuc);
        return sonuc;
    }
}
