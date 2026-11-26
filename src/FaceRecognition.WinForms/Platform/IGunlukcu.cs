namespace FaceRecognition.WinForms.Platform;

// Log yazma sozlesmesi (uygulamasi SerilogGunlukcu). Yuz goruntuleri ve etiket adlari loglanmaz.
public interface IGunlukcu
{
    void Bilgi(string mesaj);
    void Uyari(string mesaj);
    void Hata(Exception hata, string mesaj);
}
