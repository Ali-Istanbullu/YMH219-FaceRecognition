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

    // Hizalamada gozlerin 160x160 yuzdeki yeri: soldan/ustten %35. Gozler arasi = 160 * (1 - 2*0.35) = 48 piksel.
    private const double GozOrani = 0.35;

    // Yuzu tanima icin hazirlar. Gozler biliniyorsa HIZALAR: kafa egikse dondurur, gozler hep ayni yere ve ayni
    // uzakliga gelecek sekilde olcekler (yuz kameraya yakin/uzak, sola/saga egik olsa da ornekler ayni duzende olur).
    // Sonra gri 160x160 + histogram esitleme. Ornek eklerken ve tanirken AYNI islem yapilir.
    public static Mat YuzuHazirla(Mat bgr, YuzBolgesi yuz)
    {
        if (yuz.SagGoz is not { } sag || yuz.SolGoz is not { } sol)
        {
            return YuzuHazirla(bgr, yuz.Kutu);
        }
        double dx = sol.X - sag.X;
        double dy = sol.Y - sag.Y;
        double gozArasi = Math.Sqrt(dx * dx + dy * dy);
        if (gozArasi < 1)
        {
            return YuzuHazirla(bgr, yuz.Kutu);   // gozler ust uste: hizalanamaz, kutu kullanilir
        }

        int boyut = YuzTanici.YuzBoyutu;
        double aci = Math.Atan2(dy, dx) * 180 / Math.PI;
        double olcek = boyut * (1 - 2 * GozOrani) / gozArasi;
        var merkez = new Point2f((sag.X + sol.X) / 2, (sag.Y + sol.Y) / 2);
        using Mat donusum = Cv2.GetRotationMatrix2D(merkez, aci, olcek);
        // Goz merkezi cikti resminde (yatay orta, ustten %35) noktasina tasinir.
        donusum.Set(0, 2, donusum.At<double>(0, 2) + (boyut / 2.0 - merkez.X));
        donusum.Set(1, 2, donusum.At<double>(1, 2) + (boyut * GozOrani - merkez.Y));

        using var gri = new Mat();
        if (bgr.Channels() == 1)
        {
            bgr.CopyTo(gri);
        }
        else
        {
            Cv2.CvtColor(bgr, gri, ColorConversionCodes.BGR2GRAY);
        }
        using var hizali = new Mat();
        Cv2.WarpAffine(gri, hizali, donusum, new Size(boyut, boyut), InterpolationFlags.Linear, BorderTypes.Replicate);
        var sonuc = new Mat();
        Cv2.EqualizeHist(hizali, sonuc);
        return sonuc;
    }

    // Goz bilgisi yoksa: kutuyu kirpar (tasan kismi atar), gri 160x160 + histogram esitleme.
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
