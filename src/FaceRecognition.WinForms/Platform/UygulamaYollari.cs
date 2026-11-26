namespace FaceRecognition.WinForms.Platform;

// FaceRecognition'in dosyalari:
//   {program}\models\face_detection_yunet_2023mar.onnx    YuNet modeli (uygulamayla gelir)
//   %LocalAppData%\FaceRecognition\ornekler\<etiket>\      egitim ornekleri (kaldirinca KALIR, Ali karari)
//   %LocalAppData%\FaceRecognition\logs\                  log (1 MB x 5)
//   Resimler\FaceRecognition\                              O1: kaydedilen yuzler (sabit klasor, Ali karari)
// Klasorler silinirse ilk kullanimda yeniden olusturulur.
public static class UygulamaYollari
{
    public const string ModelAdi = "face_detection_yunet_2023mar.onnx";

    // Testler exe'yi gecici klasorlerle calistirir; gercek orneklere/loglara/resimlere dokunulmaz.
    public const string TestKlasoruDegiskeni = "FACEREC_VERI_KLASORU";
    public const string ModelDegiskeni = "FACEREC_MODEL";

    public static string KokKlasor()
    {
        string? test = Environment.GetEnvironmentVariable(TestKlasoruDegiskeni);
        string klasor = !string.IsNullOrWhiteSpace(test)
            ? test
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FaceRecognition");
        Directory.CreateDirectory(klasor);
        return klasor;
    }

    public static string OrnekKlasoru() => Path.Combine(KokKlasor(), "ornekler");

    public static string GunlukDosyasi()
    {
        string klasor = Path.Combine(KokKlasor(), "logs");
        Directory.CreateDirectory(klasor);
        return Path.Combine(klasor, "facerecognition.log");
    }

    public static string YuzKlasoru()
    {
        string? test = Environment.GetEnvironmentVariable(TestKlasoruDegiskeni);
        return !string.IsNullOrWhiteSpace(test)
            ? Path.Combine(test, "kaydedilen-yuzler")
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "FaceRecognition");
    }

    public static string ModelYolu()
    {
        string? ozel = Environment.GetEnvironmentVariable(ModelDegiskeni);
        return !string.IsNullOrWhiteSpace(ozel) ? ozel : Path.Combine(AppContext.BaseDirectory, "models", ModelAdi);
    }
}
