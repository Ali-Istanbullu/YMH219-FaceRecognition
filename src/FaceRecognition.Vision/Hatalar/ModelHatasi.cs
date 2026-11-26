namespace FaceRecognition.Vision.Hatalar;

// BEKLENEN hata: Yuz algilama modeli dosyasi yok ya da bozuk.
// Message kullaniciya aynen gosterilir, bu yuzden Turkce ve ne yapilacagini soyler.
public sealed class ModelHatasi : Exception
{
    public ModelHatasi(string mesaj) : base(mesaj)
    {
    }

    public ModelHatasi(string mesaj, Exception ic) : base(mesaj, ic)
    {
    }
}
