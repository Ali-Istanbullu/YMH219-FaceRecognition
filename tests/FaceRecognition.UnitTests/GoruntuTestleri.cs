using FaceRecognition.Vision;
using FaceRecognition.Vision.Hatalar;
using OpenCvSharp;

namespace FaceRecognition.UnitTests;

[TestClass]
public sealed class GoruntuTestleri
{
    private static string ModelYolu() => YapayGoruntu.AlgilamaModeli();

    [TestMethod]
    public void YuzuHizala_NoktaYoksa_TasanKutuyuKirpar_Renkli112Yapar()
    {
        using var gri = new Mat(300, 400, MatType.CV_8UC1, Scalar.All(120));

        using Mat hizali = Goruntu.YuzuHizala(gri, new YuzBolgesi(new Rect(350, 250, 200, 200), 0.9f));   // sag alttan tasiyor

        Assert.AreEqual(3, hizali.Channels());
        Assert.AreEqual(new Size(YuzTanici.YuzBoyutu, YuzTanici.YuzBoyutu), hizali.Size());
    }

    // Kafa 30 derece egik, 2 kat buyuk, kaymis bir yuzun 5 noktasi: hizalamadan sonra SFace sablonundaki yerlere gelmeli.
    [TestMethod]
    public void YuzuHizala_BesNoktayiSablonaOturtur()
    {
        Point2f[] sablon = [new(38.2946f, 51.6963f), new(73.5318f, 51.5014f), new(56.0252f, 71.7366f), new(41.5493f, 92.3655f), new(70.7299f, 92.2041f)];
        double aci = 30 * Math.PI / 180, olcek = 2;
        Point2f[] noktalar = sablon.Select(p => new Point2f(
            (float)(olcek * (Math.Cos(aci) * p.X - Math.Sin(aci) * p.Y) + 150),
            (float)(olcek * (Math.Sin(aci) * p.X + Math.Cos(aci) * p.Y) + 60))).ToArray();
        using var resim = new Mat(500, 500, MatType.CV_8UC3, Scalar.All(0));
        foreach (Point2f p in noktalar)
        {
            Cv2.Circle(resim, new Point((int)Math.Round(p.X), (int)Math.Round(p.Y)), 4, Scalar.All(255), -1);
        }

        using Mat hizali = Goruntu.YuzuHizala(resim, new YuzBolgesi(new Rect(100, 50, 250, 300), 0.9f, noktalar));

        Assert.AreEqual(new Size(112, 112), hizali.Size());
        using var gri = new Mat();
        Cv2.CvtColor(hizali, gri, ColorConversionCodes.BGR2GRAY);
        using var esik = new Mat();
        Cv2.Threshold(gri, esik, 100, 255, ThresholdTypes.Binary);
        Cv2.FindContours(esik, out Point[][] konturlar, out _, RetrievalModes.External, ContourApproximationModes.ApproxSimple);
        Point2f[] merkezler = konturlar.Select(k => { Moments m = Cv2.Moments(k); return new Point2f((float)(m.M10 / m.M00), (float)(m.M01 / m.M00)); }).ToArray();
        Assert.HasCount(5, merkezler);
        foreach (Point2f beklenen in sablon)
        {
            double enYakin = merkezler.Min(m => Math.Sqrt((m.X - beklenen.X) * (m.X - beklenen.X) + (m.Y - beklenen.Y) * (m.Y - beklenen.Y)));
            Assert.IsLessThan(1.5, enYakin, $"{beklenen} noktasina en yakin {enYakin:0.00} px");
        }
    }

    [TestMethod]
    public void ArkaPlanAnalizci_HepsiniDegil_EnSonKareyiIsler()
    {
        string klasor = YapayGoruntu.GeciciKlasor();
        try
        {
            using var algilayici = new YuzAlgilayici(ModelYolu());
            using var tanici = new YuzTanici(YapayGoruntu.TanimaModeli());
            var servis = new YuzServisi(algilayici, tanici, new OrnekDeposu(klasor));
            using var analizci = new ArkaPlanAnalizci(servis);
            int analizSayisi = 0;
            using var bitti = new ManualResetEventSlim();
            analizci.AnalizBitti += (_, _) => { Interlocked.Increment(ref analizSayisi); bitti.Set(); };
            analizci.Baslat();

            using var kare = new Mat(480, 640, MatType.CV_8UC3, Scalar.All(40));
            for (int i = 0; i < 30; i++)
            {
                analizci.Ver(kare);   // analizden cok daha hizli kare ver
            }
            Assert.IsTrue(bitti.Wait(TimeSpan.FromSeconds(10)));
            Thread.Sleep(500);
            analizci.Durdur();

            Assert.IsTrue(analizSayisi is >= 1 and < 30, $"kareler birikmemeli; analiz sayisi {analizSayisi}");
        }
        finally
        {
            if (Directory.Exists(klasor))
            {
                Directory.Delete(klasor, recursive: true);
            }
        }
    }

    [TestMethod]
    public void DosyadanOku_TurkceYol_VeResimOlmayanDosya()
    {
        string klasor = Path.Combine(YapayGoruntu.GeciciKlasor(), "Masaüstü çğış");
        Directory.CreateDirectory(klasor);
        try
        {
            using var resim = new Mat(40, 60, MatType.CV_8UC3, new Scalar(1, 2, 3));
            string yol = Path.Combine(klasor, "resim.png");
            Goruntu.PngYaz(yol, resim);
            File.WriteAllText(Path.Combine(klasor, "metin.png"), "resim degil");

            using Mat? okunan = Goruntu.DosyadanOku(yol);
            Assert.IsNotNull(okunan);
            Assert.AreEqual(new Size(60, 40), okunan.Size());
            Assert.IsNull(Goruntu.DosyadanOku(Path.Combine(klasor, "metin.png")));
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(klasor)!, recursive: true);
        }
    }

    [TestMethod]
    public void ModelYoksa_AnlasilirHata()
    {
        using var algilayici = new YuzAlgilayici(Path.Combine(Path.GetTempPath(), "yok.onnx"));
        using var bos = new Mat(240, 320, MatType.CV_8UC3, Scalar.All(0));

        ModelHatasi hata = Assert.ThrowsExactly<ModelHatasi>(() => algilayici.Algila(bos));
        StringAssert.Contains(hata.Message, "bulunamadı");
    }

    [TestMethod]
    public void BozukModel_AnlasilirHata()
    {
        string bozuk = Path.Combine(Path.GetTempPath(), $"bozuk-{Guid.NewGuid():N}.onnx");
        File.WriteAllBytes(bozuk, new byte[1000]);
        try
        {
            using var algilayici = new YuzAlgilayici(bozuk);
            using var bos = new Mat(240, 320, MatType.CV_8UC3, Scalar.All(0));

            ModelHatasi hata = Assert.ThrowsExactly<ModelHatasi>(() => algilayici.Algila(bos));
            StringAssert.Contains(hata.Message, "bozuk");
        }
        finally
        {
            File.Delete(bozuk);
        }
    }

    [TestMethod]
    public void GercekModel_YuzOlmayanGoruntude_YuzBulmaz_BuyukGoruntuyuKucultur()
    {
        using var algilayici = new YuzAlgilayici(ModelYolu());
        using var duz = new Mat(1080, 1920, MatType.CV_8UC3, new Scalar(90, 140, 200));
        using var gurultu = new Mat(480, 640, MatType.CV_8UC3);
        Cv2.Randu(gurultu, Scalar.All(0), Scalar.All(255));

        Assert.IsEmpty(algilayici.Algila(duz));
        Assert.IsEmpty(algilayici.Algila(gurultu));   // boyut degisti: algilayici yeniden olusur
    }

    [TestMethod]
    public void Servis_YuzYoksa_AnalizBos_OrnekEklenmez()
    {
        string klasor = YapayGoruntu.GeciciKlasor();
        try
        {
            using var algilayici = new YuzAlgilayici(ModelYolu());
            using var tanici = new YuzTanici(YapayGoruntu.TanimaModeli());
            var servis = new YuzServisi(algilayici, tanici, new OrnekDeposu(klasor));
            using var bos = new Mat(480, 640, MatType.CV_8UC3, Scalar.All(30));

            Assert.IsEmpty(servis.Analiz(bos));
            OrnekHatasi hata = Assert.ThrowsExactly<OrnekHatasi>(() => servis.OrnekEkle("Ali", bos));
            StringAssert.Contains(hata.Message, "yüz bulunamadı");
            Assert.IsEmpty(servis.Etiketler());
        }
        finally
        {
            Directory.Delete(klasor, recursive: true);
        }
    }

    [TestMethod]
    public void Servis_DiskteOrnekVarsa_YenidenEgitir_EtiketSilinceAzalir()
    {
        string klasor = YapayGoruntu.GeciciKlasor();
        try
        {
            var depo = new OrnekDeposu(klasor);
            foreach ((string etiket, int kisi) in new[] { ("A", 1), ("B", 2) })
            {
                for (int i = 0; i < 3; i++)
                {
                    using Mat ornek = YapayGoruntu.Doku(kisi, i);
                    depo.Ekle(etiket, ornek);
                    Thread.Sleep(2);
                }
            }
            using var algilayici = new YuzAlgilayici(ModelYolu());
            using var tanici = new YuzTanici(YapayGoruntu.TanimaModeli());
            var servis = new YuzServisi(algilayici, tanici, depo);

            Assert.AreEqual(0, servis.YenidenEgit());
            Assert.AreEqual(2, servis.EgitilenEtiketSayisi);

            servis.EtiketiSil("A");
            Assert.AreEqual(1, servis.EgitilenEtiketSayisi);
            Assert.AreEqual("B", servis.Etiketler().Single().Ad);
        }
        finally
        {
            Directory.Delete(klasor, recursive: true);
        }
    }

    [TestMethod]
    public void YuzKaydedici_KutulariAyriDosyalaraYazar()
    {
        string klasor = YapayGoruntu.GeciciKlasor();
        try
        {
            var kaydedici = new YuzKaydedici(klasor);
            using var resim = new Mat(200, 300, MatType.CV_8UC3, Scalar.All(77));

            int sayi = kaydedici.Kaydet(resim, [new YuzBolgesi(new Rect(0, 0, 50, 60), 0.9f), new YuzBolgesi(new Rect(100, 50, 80, 80), 0.95f)]);

            Assert.AreEqual(2, sayi);
            string[] dosyalar = Directory.GetFiles(klasor, "yuz-*.png");
            Assert.HasCount(2, dosyalar);
            using Mat? ilk = Goruntu.DosyadanOku(dosyalar.Order().First());
            Assert.AreEqual(new Size(50, 60), ilk!.Size());
        }
        finally
        {
            Directory.Delete(klasor, recursive: true);
        }
    }
}
