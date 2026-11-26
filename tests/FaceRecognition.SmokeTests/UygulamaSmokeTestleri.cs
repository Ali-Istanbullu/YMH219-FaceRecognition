using System.Diagnostics;
using FaceRecognition.Vision;
using FaceRecognition.WinForms.Forms;
using FaceRecognition.WinForms.Platform;
using Microsoft.Extensions.DependencyInjection;
using OpenCvSharp;
using FaceRecognitionProgram = FaceRecognition.WinForms.Program;

namespace FaceRecognition.SmokeTests;

[TestClass]
[TestCategory("Smoke")]
public sealed class UygulamaSmokeTestleri
{
    private string _klasor = null!;

    public TestContext TestContext { get; set; } = null!;

    [TestInitialize]
    public void Hazirla()
    {
        _klasor = Path.Combine(Path.GetTempPath(), "facerec-smoke-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_klasor);
    }

    [TestCleanup]
    public void Temizle()
    {
        try { Directory.Delete(_klasor, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    // OpenCV'nin DLL'i Media Foundation ister; yoksa uygulama acilista mesaj verip kapanir.
    [TestMethod]
    public void MediaFoundation_Var()
    {
        Assert.IsTrue(OrtamKontrolu.MediaFoundationVar(), OrtamKontrolu.MediaFoundationMesaji);
    }

    // FaceRecognition.exe'deki GERCEK DI kayitlari eksiksiz mi (ValidateOnBuild), pencere olusuyor mu,
    // iki model de cikti klasorunde calisiyor mu? Kamera gerekmez.
    [TestMethod]
    public void DI_GercekKayitlarlaKurulur_ModellerCalisir()
    {
        string modeller = Path.Combine(AppContext.BaseDirectory, "models");
        using ServiceProvider servisler = FaceRecognitionProgram.ServisleriKur(new BosGunlukcu(), modeller,
            Path.Combine(_klasor, "ornekler"), Path.Combine(_klasor, "yuzler"));

        using AnaForm form = servisler.GetRequiredService<AnaForm>();
        YuzServisi servis = servisler.GetRequiredService<YuzServisi>();
        using var bos = new Mat(480, 640, MatType.CV_8UC3, Scalar.All(40));
        Assert.IsEmpty(servis.Analiz(bos));                       // YuNet yuklendi, yuz yok
        using var yuz = new Mat(112, 112, MatType.CV_8UC3, Scalar.All(128));
        Assert.HasCount(128, servisler.GetRequiredService<YuzTanici>().Ozellik(yuz));   // SFace yuklendi
    }

    // Exe acilir, kapat denince duzgun kapanir. Kamera ve ornek olmasa da acilista mesaj kutusu cikmaz.
    [TestMethod]
    public void Exe_AcilirVeDuzgunKapanir()
    {
        string exe = Path.Combine(AppContext.BaseDirectory, "FaceRecognition.exe");
        if (!File.Exists(exe))
        {
            Assert.Inconclusive($"Exe bulunamadi: {exe}");
        }

        var bilgi = new ProcessStartInfo(exe) { UseShellExecute = false };
        bilgi.Environment[UygulamaYollari.TestKlasoruDegiskeni] = _klasor;
        using Process surec = Process.Start(bilgi)!;
        try
        {
            var sayac = Stopwatch.StartNew();
            while (surec.MainWindowHandle == IntPtr.Zero && !surec.HasExited && sayac.ElapsedMilliseconds < 15000)
            {
                Thread.Sleep(100);
                surec.Refresh();
            }
            Assert.IsFalse(surec.HasExited, $"FaceRecognition acilir acilmaz kapandi. Log: {_klasor}\\logs");
            Assert.AreNotEqual(IntPtr.Zero, surec.MainWindowHandle, "Ana pencere 15 sn icinde acilmadi.");
            Thread.Sleep(1500);   // acilis isleri (egitim, durum) bitsin

            surec.Refresh();
            StringAssert.StartsWith(surec.MainWindowTitle, "FaceRecognition", "ana pencere yerine bir mesaj kutusu acik olmamali");
            Assert.IsTrue(surec.CloseMainWindow(), "Kapat mesaji gonderilemedi.");
            Assert.IsTrue(surec.WaitForExit(15000), "FaceRecognition 15 sn icinde kapanmadi.");
            Assert.AreEqual(0, surec.ExitCode);
            Assert.IsTrue(File.Exists(Path.Combine(_klasor, "logs", "facerecognition.log")), "log gecici klasore yazilmali");
        }
        finally
        {
            if (!surec.HasExited)
            {
                surec.Kill();
            }
        }
    }

    // Gercek orneklerle "birini disarida birak": her ornek cikarilir, kalanlarla egitilip o ornek tahmin edilir.
    // Olculen: dogru etiket orani; ayni etiketteki en dusuk ve farkli etiketteki en yuksek benzerlik (esigin yeri).
    // Esik: en az %90 dogru (ayni kisinin iki etiketi varsa -gozluklu/gozluksuz- karisma beklenir, ciktida gorunur).
    [TestMethod]
    public void GercekOrnekler_BiriniDisaridaBirak_Dogruluk()
    {
        OrnekDeposu depo = GercekOrnekler.DepoYaDaAtla();
        (Dictionary<string, IReadOnlyList<Mat>> ornekler, int atlanan) = depo.HepsiniYukle();
        try
        {
            using var tanici = new YuzTanici(Path.Combine(GercekOrnekler.ModelKlasoru(), UygulamaYollari.TanimaModeli));
            var hepsi = ornekler.SelectMany(e => e.Value.Select(m => (Etiket: e.Key, Yuz: m))).ToList();
            var ozellikler = hepsi.Select(o => tanici.Ozellik(o.Yuz)).ToList();

            int dogru = 0;
            double ayniEnDusuk = 1, farkliEnYuksek = -1;
            for (int i = 0; i < hepsi.Count; i++)
            {
                string? enIyiEtiket = null;
                double enIyi = double.MinValue;
                for (int j = 0; j < hepsi.Count; j++)
                {
                    if (i == j)
                    {
                        continue;
                    }
                    double b = ozellikler[i].Zip(ozellikler[j], (x, y) => (double)x * y).Sum();
                    if (hepsi[i].Etiket == hepsi[j].Etiket)
                    {
                        ayniEnDusuk = Math.Min(ayniEnDusuk, b);
                    }
                    else
                    {
                        farkliEnYuksek = Math.Max(farkliEnYuksek, b);
                    }
                    if (b > enIyi)
                    {
                        enIyi = b;
                        enIyiEtiket = hepsi[j].Etiket;
                    }
                }
                if (enIyiEtiket == hepsi[i].Etiket)
                {
                    dogru++;
                }
            }
            double oran = (double)dogru / hepsi.Count;
            TestContext.WriteLine($"{ornekler.Count} etiket, {hepsi.Count} ornek ({atlanan} atlandi). Dogru: {dogru}/{hepsi.Count} ({oran:P0}).");
            TestContext.WriteLine($"Ayni etiket en dusuk benzerlik {ayniEnDusuk:0.00}; farkli etiket en yuksek {farkliEnYuksek:0.00}; " +
                $"esik {YuzTanici.VarsayilanEsik:0.000}.");
            Assert.IsGreaterThanOrEqualTo(0.9, oran);
        }
        finally
        {
            foreach (Mat m in ornekler.Values.SelectMany(l => l))
            {
                m.Dispose();
            }
        }
    }
}
