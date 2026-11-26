namespace FaceRecognition.Vision.Hatalar;

// BEKLENEN hata: Ornek eklenemedi/okunamadi (gecersiz etiket adi, yuz yok, dosya hatasi).
// Message kullaniciya aynen gosterilir, bu yuzden Turkce ve ne yapilacagini soyler.
public sealed class OrnekHatasi : Exception
{
    public OrnekHatasi(string mesaj) : base(mesaj)
    {
    }

    public OrnekHatasi(string mesaj, Exception ic) : base(mesaj, ic)
    {
    }
}
