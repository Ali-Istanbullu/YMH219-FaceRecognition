using FaceRecognition.Vision.Hatalar;
using OpenCvSharp;

namespace FaceRecognition.Vision;

// Uygulamanin yuz islemleri tek yerde: analiz (bul + tani), ornek ekleme, etiket silme, yeniden egitim.
// Kamera thread'i (Analiz) ile arayuz (ornek ekleme/egitim) ayni anda calisabildigi icin hepsi tek kilitle korunur.
public sealed class YuzServisi
{
    private readonly YuzAlgilayici _algilayici;
    private readonly YuzTanici _tanici;
    private readonly OrnekDeposu _depo;
    private readonly Lock _kilit = new();

    public YuzServisi(YuzAlgilayici algilayici, YuzTanici tanici, OrnekDeposu depo)
    {
        _algilayici = algilayici;
        _tanici = tanici;
        _depo = depo;
    }

    public double Esik
    {
        get { lock (_kilit) { return _tanici.Esik; } }
    }

    public int EgitilenEtiketSayisi
    {
        get { lock (_kilit) { return _tanici.EtiketSayisi; } }
    }

    // Goruntudeki yuzler ve (model egitildiyse) tahminleri. Cizim WinForms'ta (OpenCV yazi tipi Turkce harf cizemez).
    public IReadOnlyList<YuzSonucu> Analiz(Mat bgr)
    {
        lock (_kilit)
        {
            var sonuclar = new List<YuzSonucu>();
            foreach (YuzBolgesi yuz in _algilayici.Algila(bgr))
            {
                Tahmin? tahmin = null;
                if (_tanici.EtiketSayisi > 0)
                {
                    using Mat hizali = Goruntu.YuzuHizala(bgr, yuz);
                    tahmin = _tanici.TahminEt(hizali);
                }
                sonuclar.Add(new YuzSonucu(yuz, tahmin));
            }
            return sonuclar;
        }
    }

    // Diskteki orneklerle modeli yeniden egitir. Atlanan (bozuk) ornek sayisini dondurur.
    public int YenidenEgit()
    {
        lock (_kilit)
        {
            (Dictionary<string, IReadOnlyList<Mat>> ornekler, int atlanan) = _depo.HepsiniYukle();
            try
            {
                _tanici.Egit(ornekler);
            }
            finally
            {
                foreach (Mat yuz in ornekler.Values.SelectMany(liste => liste))
                {
                    yuz.Dispose();
                }
            }
            return atlanan;
        }
    }

    // Goruntudeki TEK yuzu etikete ornek olarak ekler (hizalanmis 112x112 renkli yuz kaydedilir) ve modele ekler.
    // Yuz yoksa ya da birden fazlaysa OrnekHatasi (yanlis kisinin ornek olarak eklenmemesi icin).
    public void OrnekEkle(string etiket, Mat bgr)
    {
        lock (_kilit)
        {
            IReadOnlyList<YuzBolgesi> yuzler = _algilayici.Algila(bgr);
            if (yuzler.Count == 0)
            {
                throw new OrnekHatasi("Görüntüde yüz bulunamadı. Yüzünüz kameraya dönük ve iyi aydınlatılmış olmalı.");
            }
            if (yuzler.Count > 1)
            {
                throw new OrnekHatasi($"Görüntüde {yuzler.Count} yüz var. Örnek eklerken karede sadece bir kişi olmalı.");
            }
            using Mat hizali = Goruntu.YuzuHizala(bgr, yuzler[0]);
            _depo.Ekle(etiket, hizali);
            _tanici.Ekle(etiket.Trim(), hizali);
        }
    }

    public IReadOnlyList<EtiketBilgisi> Etiketler()
    {
        lock (_kilit)
        {
            return _depo.Etiketler();
        }
    }

    public IReadOnlyList<OrnekDosyasi> Ornekler(string etiket)
    {
        lock (_kilit)
        {
            return _depo.Ornekler(etiket);
        }
    }

    public void OrnekSil(string yol)
    {
        lock (_kilit)
        {
            _depo.OrnekSil(yol);
            YenidenEgit();
        }
    }

    public void EtiketiSil(string etiket)
    {
        lock (_kilit)
        {
            _depo.EtiketiSil(etiket);
            YenidenEgit();
        }
    }
}
