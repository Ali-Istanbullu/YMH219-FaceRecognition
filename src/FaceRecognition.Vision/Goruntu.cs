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

    // SFace'in egitildigi yuz duzeni: 112x112 resimde 5 noktanin yeri (sag goz, sol goz, burun, agiz sag/sol).
    // OpenCV'nin FaceRecognizerSF::alignCrop'undaki sablonun aynisi (modules/objdetect/src/face_recognize.cpp).
    private static readonly Point2f[] Sablon =
    [
        new(38.2946f, 51.6963f), new(73.5318f, 51.5014f), new(56.0252f, 71.7366f), new(41.5493f, 92.3655f), new(70.7299f, 92.2041f)
    ];

    // Yuzu tanima icin hizalar: 5 yuz noktasini sablona en iyi oturtan donusum (dondurme + olcek + kaydirma) bulunur,
    // yuz 112x112 RENKLI resme cevrilir. Kafa egik, kameraya yakin/uzak olsa da ornekler ayni duzende olur.
    // Nokta yoksa kutu kirpilip 112x112 yapilir. Ornek eklerken ve tanirken AYNI islem yapilir.
    public static Mat YuzuHizala(Mat bgr, YuzBolgesi yuz)
    {
        using Mat renkli = RenkliKopya(bgr);
        int boyut = YuzTanici.YuzBoyutu;
        var sonuc = new Mat();
        if (yuz.Noktalar is { Length: 5 } noktalar)
        {
            double[] d = BenzerlikDonusumu(noktalar, Sablon);
            using var donusum = new Mat(2, 3, MatType.CV_64FC1);
            donusum.Set(0, 0, d[0]); donusum.Set(0, 1, -d[1]); donusum.Set(0, 2, d[2]);
            donusum.Set(1, 0, d[1]); donusum.Set(1, 1, d[0]); donusum.Set(1, 2, d[3]);
            Cv2.WarpAffine(renkli, sonuc, donusum, new Size(boyut, boyut), InterpolationFlags.Linear);
            return sonuc;
        }
        Rect kirpilmis = yuz.Kutu & new Rect(0, 0, bgr.Width, bgr.Height);
        if (kirpilmis.Width <= 0 || kirpilmis.Height <= 0)
        {
            sonuc.Dispose();
            throw new ArgumentException("Yuz kutusu goruntunun disinda.", nameof(yuz));   // bug: algilayici boyle kutu vermez
        }
        using var parca = new Mat(renkli, kirpilmis);
        Cv2.Resize(parca, sonuc, new Size(boyut, boyut));
        return sonuc;
    }

    // En kucuk kareler benzerlik donusumu (Umeyama, 2B): hedef ~= [a -b; b a] * kaynak + t.
    // Donus: [a, b, tx, ty]. (a = olcek*cos(aci), b = olcek*sin(aci))
    internal static double[] BenzerlikDonusumu(Point2f[] kaynak, Point2f[] hedef)
    {
        double kx = kaynak.Average(p => p.X), ky = kaynak.Average(p => p.Y);
        double hx = hedef.Average(p => p.X), hy = hedef.Average(p => p.Y);
        double pay1 = 0, pay2 = 0, payda = 0;
        for (int i = 0; i < kaynak.Length; i++)
        {
            double px = kaynak[i].X - kx, py = kaynak[i].Y - ky;
            double qx = hedef[i].X - hx, qy = hedef[i].Y - hy;
            pay1 += px * qx + py * qy;
            pay2 += px * qy - py * qx;
            payda += px * px + py * py;
        }
        if (payda < 1e-9)
        {
            throw new ArgumentException("Yuz noktalari ust uste.", nameof(kaynak));   // bug: YuNet boyle nokta vermez
        }
        double a = pay1 / payda, b = pay2 / payda;
        return [a, b, hx - (a * kx - b * ky), hy - (b * kx + a * ky)];
    }

    private static Mat RenkliKopya(Mat goruntu)
    {
        var renkli = new Mat();
        if (goruntu.Channels() == 1)
        {
            Cv2.CvtColor(goruntu, renkli, ColorConversionCodes.GRAY2BGR);
        }
        else
        {
            goruntu.CopyTo(renkli);
        }
        return renkli;
    }
}
