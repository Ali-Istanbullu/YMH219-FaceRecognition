using FaceRecognition.Vision;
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
        using var tanici = new YuzTanici();
        using Mat yuz = YapayGoruntu.Doku(1, 0);

        Assert.IsNull(tanici.TahminEt(yuz));
        Assert.AreEqual(0, tanici.EtiketSayisi);
    }

    [TestMethod]
    public void IkiEtiket_YeniOrnekDogruEtiketeGider()
    {
        using var tanici = new YuzTanici { Esik = 1000 };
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
    public void UzaklikEsiginUstundeyse_Bilinmiyor()
    {
        using var tanici = new YuzTanici();
        tanici.Egit(IkiKisi());
        using Mat ornek = YapayGoruntu.Doku(1, 99);
        double uzaklik = tanici.TahminEt(ornek)!.Uzaklik;

        tanici.Esik = uzaklik - 0.001;
        Assert.IsTrue(tanici.TahminEt(ornek)!.Bilinmiyor);
        tanici.Esik = uzaklik + 0.001;
        Assert.IsFalse(tanici.TahminEt(ornek)!.Bilinmiyor);
    }

    [TestMethod]
    public void BosOrneklerleEgitim_ModeliSifirlar()
    {
        using var tanici = new YuzTanici();
        tanici.Egit(IkiKisi());

        tanici.Egit(new Dictionary<string, IReadOnlyList<Mat>> { ["bos"] = [] });

        Assert.AreEqual(0, tanici.EtiketSayisi);
        using Mat yuz = YapayGoruntu.Doku(1, 0);
        Assert.IsNull(tanici.TahminEt(yuz));
    }
}
