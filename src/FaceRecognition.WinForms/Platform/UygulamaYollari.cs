namespace FaceRecognition.WinForms.Platform;

// FaceRecognition'in dosyalari:
//   {program}\models\face_detection_yunet_2023mar.onnx    YuNet modeli: yuz algilama (uygulamayla gelir)
//   {program}\models\face_recognition_sface_2021dec.onnx  SFace modeli: yuz tanima (uygulamayla gelir)
//   %LocalAppData%\FaceRecognition\ornekler\<etiket>\      egitim ornekleri (kaldirinca KALIR, Ali karari)
//   %LocalAppData%\FaceRecognition\logs\                  log (1 MB x 5)
//   Resimler\FaceRecognition\                              O1: kaydedilen yuzler (sabit klasor, Ali karari)
// Klasorler silinirse ilk kullanimda yeniden olusturulur.
public static class UygulamaYollari
{
    public const string AlgilamaModeli = "face_detection_yunet_2023mar.onnx";
    public const string TanimaModeli = "face_recognition_sface_2021dec.onnx";

    // Testler exe'yi gecici klasorlerle calistirir; gercek orneklere/loglara/resimlere dokunulmaz.
    public const string TestKlasoruDegiskeni = "FACEREC_VERI_KLASORU";
    public const string ModelDegiskeni = "FACEREC_MODEL_KLASORU";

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

    // Iki modelin klasoru (testler bozuk/eksik model klasoru verebilir).
    public static string ModelKlasoru()
    {
        string? ozel = Environment.GetEnvironmentVariable(ModelDegiskeni);
        return !string.IsNullOrWhiteSpace(ozel) ? ozel : Path.Combine(AppContext.BaseDirectory, "models");
    }
}
