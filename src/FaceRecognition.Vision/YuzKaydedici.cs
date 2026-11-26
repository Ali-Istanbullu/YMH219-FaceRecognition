using System.Globalization;
using FaceRecognition.Vision.Hatalar;
using OpenCvSharp;

namespace FaceRecognition.Vision;

// O1: goruntudeki yuzleri (renkli, kirpilmis) sabit bir klasore .png olarak kaydeder (Resimler\FaceRecognition).
public sealed class YuzKaydedici
{
    public YuzKaydedici(string klasor)
    {
        Klasor = klasor;
    }

    public string Klasor { get; }

    // Kaydedilen dosya sayisini dondurur.
    public int Kaydet(Mat bgr, IEnumerable<YuzBolgesi> yuzler)
    {
        try
        {
            Directory.CreateDirectory(Klasor);
            string zaman = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture);
            int sira = 0;
            foreach (YuzBolgesi yuz in yuzler)
            {
                using var parca = new Mat(bgr, yuz.Kutu);
                Goruntu.PngYaz(Path.Combine(Klasor, $"yuz-{zaman}-{++sira}.png"), parca);
            }
            return sira;
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            throw new OrnekHatasi($"Yüzler kaydedilemedi: {hata.Message}", hata);
        }
    }
}
