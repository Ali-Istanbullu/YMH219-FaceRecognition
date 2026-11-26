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
    public void Analizci_YuzYoksa_BosSonuc()
    {
        using var algilayici = new YuzAlgilayici(ModelYolu());
        using var tanici = new YuzTanici();
        var analizci = new GoruntuAnalizcisi(algilayici, tanici);
        using var bos = new Mat(480, 640, MatType.CV_8UC3, Scalar.All(30));

        Assert.IsEmpty(analizci.Analiz(bos));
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
