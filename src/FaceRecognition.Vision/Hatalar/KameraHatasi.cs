namespace FaceRecognition.Vision.Hatalar;

// BEKLENEN hata: Kamera acilamadi ya da goruntu gelmiyor (yok, izin kapali, baska uygulama kullaniyor).
// Message kullaniciya aynen gosterilir, bu yuzden Turkce ve ne yapilacagini soyler.
public sealed class KameraHatasi : Exception
{
    public KameraHatasi(string mesaj) : base(mesaj)
    {
    }

    public KameraHatasi(string mesaj, Exception ic) : base(mesaj, ic)
    {
    }
}
