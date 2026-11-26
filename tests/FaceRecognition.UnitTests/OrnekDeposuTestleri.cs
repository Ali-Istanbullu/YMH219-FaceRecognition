using FaceRecognition.Vision;
using FaceRecognition.Vision.Hatalar;
using OpenCvSharp;

namespace FaceRecognition.UnitTests;

[TestClass]
public sealed class OrnekDeposuTestleri
{
    private string _klasor = null!;

    [TestInitialize]
    public void Hazirla() => _klasor = Path.Combine(YapayGoruntu.GeciciKlasor(), "örnekler çğışöü");   // Turkce yol

    [TestCleanup]
    public void Temizle()
    {
        string ust = Path.GetDirectoryName(_klasor)!;
        if (Directory.Exists(ust))
        {
            Directory.Delete(ust, recursive: true);
        }
    }

    [TestMethod]
    public void Ekle_Listele_Yukle_TurkceYolVeEtiket()
    {
        var depo = new OrnekDeposu(_klasor);
        using Mat yuz = YapayGoruntu.Doku(1, 0);

        depo.Ekle("Ali gözlüklü", yuz);
        Thread.Sleep(2);   // dosya adlari milisaniyeli zamandan
        depo.Ekle("Ali gözlüklü", yuz);
        depo.Ekle("Ali_şapkalı", yuz);

        CollectionAssert.AreEqual(
            new[] { new EtiketBilgisi("Ali gözlüklü", 2), new EtiketBilgisi("Ali_şapkalı", 1) }, depo.Etiketler().ToArray());

        (Dictionary<string, IReadOnlyList<Mat>> ornekler, int atlanan) = depo.HepsiniYukle();
        Assert.AreEqual(0, atlanan);
        Assert.HasCount(2, ornekler["Ali gözlüklü"]);
        Assert.AreEqual(0, Cv2.Norm(yuz, ornekler["Ali gözlüklü"][0]), "png kayipsiz: okunan = yazilan");
        foreach (Mat m in ornekler.Values.SelectMany(l => l))
        {
            m.Dispose();
        }
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("..\\disari")]
    [DataRow("a/b")]
    [DataRow("çok uzun bir etiket adı otuz karakteri geçiyor")]
    public void GecersizEtiket_Reddedilir(string etiket)
    {
        var depo = new OrnekDeposu(_klasor);
        using Mat yuz = YapayGoruntu.Doku(1, 0);

        Assert.IsNotNull(OrnekDeposu.EtiketHatasi(etiket));
        Assert.ThrowsExactly<OrnekHatasi>(() => depo.Ekle(etiket, yuz));
        Assert.IsEmpty(depo.Etiketler());
    }

    [TestMethod]
    public void EtiketSil_VeKlasorSilinirseYenidenOlusur()
    {
        var depo = new OrnekDeposu(_klasor);
        using Mat yuz = YapayGoruntu.Doku(1, 0);
        depo.Ekle("A", yuz);
        depo.Ekle("B", yuz);

        depo.EtiketiSil("A");
        Assert.AreEqual("B", depo.Etiketler().Single().Ad);

        Directory.Delete(_klasor, recursive: true);   // kullanici klasoru silerse
        Assert.IsEmpty(depo.Etiketler());
        depo.Ekle("C", yuz);
        Assert.AreEqual("C", depo.Etiketler().Single().Ad);
    }

    [TestMethod]
    public void Ornekler_Listelenir_TekOrnekSilinir_DisaridakiDosyaSilinemez()
    {
        var depo = new OrnekDeposu(_klasor);
        using Mat yuz = YapayGoruntu.Doku(1, 0);
        depo.Ekle("A", yuz);
        Thread.Sleep(2);
        depo.Ekle("A", yuz);

        IReadOnlyList<OrnekDosyasi> ornekler = depo.Ornekler("A");
        Assert.HasCount(2, ornekler);
        Assert.IsEmpty(depo.Ornekler("yok"));

        depo.OrnekSil(ornekler[0].Yol);
        Assert.HasCount(1, depo.Ornekler("A"));

        string disarida = Path.Combine(Path.GetTempPath(), $"disarida-{Guid.NewGuid():N}.png");
        File.WriteAllText(disarida, "x");
        try
        {
            Assert.ThrowsExactly<ArgumentException>(() => depo.OrnekSil(disarida));
            Assert.IsTrue(File.Exists(disarida));
        }
        finally
        {
            File.Delete(disarida);
        }
    }

    [TestMethod]
    public void BozukVeYanlisBoyutluDosyalar_AtlanirVeSayilir()
    {
        var depo = new OrnekDeposu(_klasor);
        using Mat yuz = YapayGoruntu.Doku(1, 0);
        depo.Ekle("A", yuz);
        string etiketKlasoru = Path.Combine(_klasor, "A");
        File.WriteAllText(Path.Combine(etiketKlasoru, "bozuk.png"), "resim degil");
        using var kucuk = new Mat(160, 160, MatType.CV_8UC1, Scalar.All(128));   // eski surumun (LBPH) ornegi gibi
        Goruntu.PngYaz(Path.Combine(etiketKlasoru, "kucuk.png"), kucuk);

        (Dictionary<string, IReadOnlyList<Mat>> ornekler, int atlanan) = depo.HepsiniYukle();

        Assert.AreEqual(2, atlanan);
        Assert.HasCount(1, ornekler["A"]);
        ornekler["A"][0].Dispose();
    }
}
