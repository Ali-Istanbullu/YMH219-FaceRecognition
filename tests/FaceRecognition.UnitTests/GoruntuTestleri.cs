using FaceRecognition.Vision;
using FaceRecognition.Vision.Hatalar;
using OpenCvSharp;

namespace FaceRecognition.UnitTests;

[TestClass]
public sealed class GoruntuTestleri
{
    private static string ModelYolu() => Path.Combine(AppContext.BaseDirectory, "models", "face_detection_yunet_2023mar.onnx");

    [TestMethod]
    public void YuzuHazirla_TasanKutuyuKirpar_Gri160Yapar()
    {
        using var renkli = new Mat(300, 400, MatType.CV_8UC3, new Scalar(10, 120, 240));

        using Mat hazir = Goruntu.YuzuHazirla(renkli, new Rect(350, 250, 200, 200));   // sag alttan tasiyor

        Assert.AreEqual(1, hazir.Channels());
        Assert.AreEqual(new Size(YuzTanici.YuzBoyutu, YuzTanici.YuzBoyutu), hazir.Size());
    }

    // Kafa 30 derece egik: hizalamadan sonra iki goz ayni satirda, beklenen yerlerde (ustten %35, gozler arasi 48 px).
    [TestMethod]
    public void YuzuHazirla_GozlereGoreHizalar()
    {
        using var resim = new Mat(400, 400, MatType.CV_8UC1, Scalar.All(0));
        var sag = new Point2f(150, 200);
        double aci = 30 * Math.PI / 180;
        var sol = new Point2f((float)(150 + 80 * Math.Cos(aci)), (float)(200 + 80 * Math.Sin(aci)));
        Cv2.Circle(resim, new Point((int)sag.X, (int)sag.Y), 4, Scalar.All(255), -1);
        Cv2.Circle(resim, new Point((int)sol.X, (int)sol.Y), 4, Scalar.All(255), -1);

        using Mat hizali = Goruntu.YuzuHazirla(resim, new YuzBolgesi(new Rect(100, 120, 200, 200), 0.9f, sag, sol));

        Assert.AreEqual(new Size(160, 160), hizali.Size());
        // En parlak iki bolgenin merkezleri: (56, 56) ve (104, 56) civari olmali.
        using var esik = new Mat();
        Cv2.Threshold(hizali, esik, 200, 255, ThresholdTypes.Binary);
        Cv2.FindContours(esik, out Point[][] konturlar, out _, RetrievalModes.External, ContourApproximationModes.ApproxSimple);
        Point2f[] merkezler = konturlar.Select(k => { Moments m = Cv2.Moments(k); return new Point2f((float)(m.M10 / m.M00), (float)(m.M01 / m.M00)); })
            .OrderBy(p => p.X).ToArray();
        Assert.HasCount(2, merkezler);
        Assert.AreEqual(56, merkezler[0].X, 3);
        Assert.AreEqual(104, merkezler[1].X, 3);
        Assert.AreEqual(56, merkezler[0].Y, 3);
        Assert.AreEqual(56, merkezler[1].Y, 3);
    }

    [TestMethod]
    public void ArkaPlanAnalizci_HepsiniDegil_EnSonKareyiIsler()
    {
        string klasor = YapayGoruntu.GeciciKlasor();
        try
        {
            using var algilayici = new YuzAlgilayici(ModelYolu());
            using var tanici = new YuzTanici();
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
            using var tanici = new YuzTanici();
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
            using var tanici = new YuzTanici();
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
