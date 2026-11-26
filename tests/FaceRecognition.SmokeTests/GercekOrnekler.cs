using FaceRecognition.Vision;

namespace FaceRecognition.SmokeTests;

// Gercek yuz ornekleri: FACEREC_GERCEK_ORNEKLER ya da uygulamanin kendi ornek klasoru
// (%LocalAppData%\FaceRecognition\ornekler). Sadece OKUNUR, hicbir sey yazilmaz/silinmez. Resimler repoya girmez,
// ciktiya sadece sayilar ve etiket adlari yazilir. En az 2 etiket, etiket basina en az 2 ornek yoksa test atlanir
// (GitHub'in sunucusunda ornek yok).
public static class GercekOrnekler
{
    public const string Degisken = "FACEREC_GERCEK_ORNEKLER";

    public static OrnekDeposu DepoYaDaAtla()
    {
        string? ozel = Environment.GetEnvironmentVariable(Degisken);
        string klasor = !string.IsNullOrWhiteSpace(ozel)
            ? ozel
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FaceRecognition", "ornekler");
        if (!Directory.Exists(klasor))
        {
            throw new AssertInconclusiveException($"Gercek ornek yok ({klasor}).");
        }
        var depo = new OrnekDeposu(klasor);
        if (depo.Etiketler().Count(e => e.OrnekSayisi >= 2) < 2)
        {
            throw new AssertInconclusiveException("En az 2 etikette en az 2'ser ornek gerekir.");
        }
        return depo;
    }

    public static string ModelKlasoru() => Path.Combine(AppContext.BaseDirectory, "models");
}
