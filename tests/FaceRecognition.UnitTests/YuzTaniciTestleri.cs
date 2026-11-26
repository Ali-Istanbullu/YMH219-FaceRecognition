using FaceRecognition.Vision;
using FaceRecognition.Vision.Hatalar;
using OpenCvSharp;

namespace FaceRecognition.UnitTests;

[TestClass]
public sealed class YuzTaniciTestleri
{
    private static Dictionary<string, IReadOnlyList<Mat>> IkiKisi() => new()
    {
        ["Ali gözlüklü"] = [.. Enumerable.Range(0, 5).Select(i => YapayGoruntu.Doku(1, i))],
        ["Ali gözlüksüz"] = [.. Enumerable.Range(0, 5).Select(i => YapayGoruntu.Doku(2, i))]
    };

    [TestMethod]
    public void EgitilmemisModel_TahminVermez()
    {
        using var tanici = new YuzTanici(YapayGoruntu.TanimaModeli());
        using Mat yuz = YapayGoruntu.Doku(1, 0);

        Assert.IsNull(tanici.TahminEt(yuz));
        Assert.AreEqual(0, tanici.EtiketSayisi);
    }

    [TestMethod]
    public void Ozellik_128Sayi_BirimUzunluk_AyniResimAyniOzellik()
    {
        using var tanici = new YuzTanici(YapayGoruntu.TanimaModeli());
        using Mat yuz = YapayGoruntu.Doku(1, 0);

        float[] a = tanici.Ozellik(yuz);
        float[] b = tanici.Ozellik(yuz);

        Assert.HasCount(128, a);
        Assert.AreEqual(1.0, Math.Sqrt(a.Sum(x => (double)x * x)), 1e-4);
        CollectionAssert.AreEqual(a, b);
    }

    [TestMethod]
    public void IkiEtiket_YeniOrnekDogruEtiketeGider()
    {
        using var tanici = new YuzTanici(YapayGoruntu.TanimaModeli()) { Esik = -1 };
        tanici.Egit(IkiKisi());

        using Mat yeni1 = YapayGoruntu.Doku(1, 99);
        using Mat yeni2 = YapayGoruntu.Doku(2, 99);
        Tahmin t1 = tanici.TahminEt(yeni1)!;
        Tahmin t2 = tanici.TahminEt(yeni2)!;

        Assert.AreEqual(2, tanici.EtiketSayisi);
        Assert.AreEqual("Ali gözlüklü", t1.Etiket);
        Assert.AreEqual("Ali gözlüksüz", t2.Etiket);
        Assert.IsFalse(t1.Bilinmiyor);
    }

    [TestMethod]
    public void BenzerlikEsiginAltindaysa_Bilinmiyor_AyniResimdeBenzerlik1()
    {
        using var tanici = new YuzTanici(YapayGoruntu.TanimaModeli());
        tanici.Egit(IkiKisi());
        using Mat ornek = YapayGoruntu.Doku(1, 0);   // egitimdeki ornegin aynisi
        double benzerlik = tanici.TahminEt(ornek)!.Benzerlik;
        Assert.AreEqual(1.0, benzerlik, 1e-4);

        tanici.Esik = benzerlik + 0.001;
        Assert.IsTrue(tanici.TahminEt(ornek)!.Bilinmiyor);
        tanici.Esik = benzerlik - 0.001;
        Assert.IsFalse(tanici.TahminEt(ornek)!.Bilinmiyor);
    }

    [TestMethod]
    public void Ekle_YeniEtiketiEgitmedenEkler_BosEgitimSifirlar()
    {
        using var tanici = new YuzTanici(YapayGoruntu.TanimaModeli());
        tanici.Egit(IkiKisi());
        using Mat ucuncu = YapayGoruntu.Doku(3, 0);

        tanici.Ekle("Ayşe", ucuncu);
        Assert.AreEqual(3, tanici.EtiketSayisi);
        Assert.AreEqual("Ayşe", tanici.TahminEt(ucuncu)!.Etiket);

        tanici.Egit(new Dictionary<string, IReadOnlyList<Mat>> { ["bos"] = [] });
        Assert.AreEqual(0, tanici.EtiketSayisi);
        Assert.IsNull(tanici.TahminEt(ucuncu));
    }

    [TestMethod]
    public void TanimaModeliYoksaVeyaBozuksa_AnlasilirHata()
    {
        using Mat yuz = YapayGoruntu.Doku(1, 0);
        using var yok = new YuzTanici(Path.Combine(Path.GetTempPath(), "yok.onnx"));
        StringAssert.Contains(Assert.ThrowsExactly<ModelHatasi>(() => yok.Ozellik(yuz)).Message, "bulunamadı");

        string bozukYol = Path.Combine(Path.GetTempPath(), $"bozuk-{Guid.NewGuid():N}.onnx");
        File.WriteAllBytes(bozukYol, new byte[1000]);
        try
        {
            using var bozuk = new YuzTanici(bozukYol);
            StringAssert.Contains(Assert.ThrowsExactly<ModelHatasi>(() => bozuk.Ozellik(yuz)).Message, "bozuk");
        }
        finally
        {
            File.Delete(bozukYol);
        }
    }
}
