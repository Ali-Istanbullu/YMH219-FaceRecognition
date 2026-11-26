using FaceRecognition.Vision;
using FaceRecognition.WinForms.Forms;
using FaceRecognition.WinForms.Platform;
using Microsoft.Extensions.DependencyInjection;

namespace FaceRecognition.WinForms;

// ================================================================================
//  FACERECOGNITION BASLANGIC NOKTASI ve "KOMPOZISYON KOKU"
//   1) Genel hata yakalayici ve log
//   2) Siniflar birbirine baglanir: DI container SADECE burada kurulur
//   3) Pencere acilir; kapaninca kamera ve OpenCV nesneleri duzgun kapatilir
// ================================================================================
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        var genelHataYakalayici = new GenelHataYakalayici();
        genelHataYakalayici.Kur();

        ApplicationConfiguration.Initialize();

        using var gunlukcu = new SerilogGunlukcu(LogDosyasi());
        genelHataYakalayici.GunlukcuyuAta(gunlukcu);
        gunlukcu.Bilgi($"FaceRecognition {Application.ProductVersion} açıldı.");

        if (!OrtamKontrolu.MediaFoundationVar())
        {
            gunlukcu.Uyari("Media Foundation yok (Windows N?).");
            MessageBox.Show(OrtamKontrolu.MediaFoundationMesaji, GenelHataYakalayici.Baslik, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        try
        {
            using ServiceProvider servisler = ServisleriKur(gunlukcu, UygulamaYollari.ModelKlasoru(),
                UygulamaYollari.OrnekKlasoru(), UygulamaYollari.YuzKlasoru());
            Application.Run(servisler.GetRequiredService<AnaForm>());
        }
        catch (Exception hata) when (!DerlemeModu.HataAyiklamaMi)   // Debug'da debugger dursun
        {
            gunlukcu.Hata(hata, "FaceRecognition baslatilamadi.");
            MessageBox.Show("FaceRecognition başlatılamadı. Ayrıntı log dosyasında.", GenelHataYakalayici.Baslik,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            gunlukcu.Bilgi("FaceRecognition kapandı.");
        }
    }

    // ================= DI KURULUMU (hepsi Singleton: tek pencere, tek kamera, tek model) =================
    // internal: smoke testleri ayni kayitlarla container'i kurabilsin.
    internal static ServiceProvider ServisleriKur(IGunlukcu gunlukcu, string modelKlasoru, string ornekKlasoru, string yuzKlasoru)
    {
        var servisler = new ServiceCollection();

        servisler.AddSingleton(gunlukcu);
        servisler.AddSingleton(_ => new YuzAlgilayici(Path.Combine(modelKlasoru, UygulamaYollari.AlgilamaModeli)));
        servisler.AddSingleton(_ => new YuzTanici(Path.Combine(modelKlasoru, UygulamaYollari.TanimaModeli)));
        servisler.AddSingleton(_ => new OrnekDeposu(ornekKlasoru));
        servisler.AddSingleton<YuzServisi>();
        servisler.AddSingleton(_ => new YuzKaydedici(yuzKlasoru));
        servisler.AddSingleton<Kamera>();
        servisler.AddSingleton<ArkaPlanAnalizci>();
        servisler.AddSingleton<AnaForm>();

        return servisler.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });
    }

    private static string LogDosyasi()
    {
        try
        {
            return UygulamaYollari.GunlukDosyasi();
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            return Path.Combine(Path.GetTempPath(), "FaceRecognition", "facerecognition.log");
        }
    }
}
