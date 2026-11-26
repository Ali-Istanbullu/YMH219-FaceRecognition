namespace FaceRecognition.WinForms.Platform;

// OpenCV'nin Windows DLL'i (OpenCvSharpExtern.dll) Media Foundation DLL'lerini ister (MF, MFPlat, MFReadWrite).
// Windows'un "N" surumlerinde bunlar yoktur; DLL yuklenemez ve uygulama anlamsiz bir hatayla cokerdi.
// Acilista kontrol edilir; eksikse ne yapilacagini soyleyen mesaj gosterilir. Kurulum da ayni kontrolu yapar.
public static class OrtamKontrolu
{
    private static readonly string[] MediaFoundationDosyalari = ["mf.dll", "mfplat.dll", "mfreadwrite.dll"];

    public const string MediaFoundationMesaji =
        "Bu Windows'ta Media Foundation (Medya Özellik Paketi) yüklü değil; FaceRecognition'ın kullandığı OpenCV bunu ister.\n\n" +
        "Ayarlar → Uygulamalar → İsteğe bağlı özellikler → Özellik ekle → \"Medya Özellik Paketi\" kurulup " +
        "bilgisayar yeniden başlatılmalı.";

    public static bool MediaFoundationVar()
    {
        string sistem = Environment.GetFolderPath(Environment.SpecialFolder.System);
        return MediaFoundationDosyalari.All(dosya => File.Exists(Path.Combine(sistem, dosya)));
    }
}
