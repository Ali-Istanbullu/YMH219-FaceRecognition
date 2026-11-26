using OpenCvSharp;

namespace FaceRecognition.Vision;

// Bir goruntu icin: yuzleri bul (YuNet) -> her yuzu hazirla -> tani (LBPH). Cizim WinForms tarafinda yapilir
// (OpenCV'nin yazi tipi Turkce harfleri cizemez).
public sealed class GoruntuAnalizcisi
{
    private readonly YuzAlgilayici _algilayici;
    private readonly YuzTanici _tanici;

    public GoruntuAnalizcisi(YuzAlgilayici algilayici, YuzTanici tanici)
    {
        _algilayici = algilayici;
        _tanici = tanici;
    }

    public IReadOnlyList<YuzSonucu> Analiz(Mat bgr)
    {
        var sonuclar = new List<YuzSonucu>();
        foreach (YuzBolgesi yuz in _algilayici.Algila(bgr))
        {
            Tahmin? tahmin = null;
            if (_tanici.EtiketSayisi > 0)
            {
                using Mat hazir = Goruntu.YuzuHazirla(bgr, yuz.Kutu);
                tahmin = _tanici.TahminEt(hazir);
            }
            sonuclar.Add(new YuzSonucu(yuz, tahmin));
        }
        return sonuclar;
    }
}
