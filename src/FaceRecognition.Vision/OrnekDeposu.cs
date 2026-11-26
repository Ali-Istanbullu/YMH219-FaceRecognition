using System.Globalization;
using FaceRecognition.Vision.Hatalar;
using OpenCvSharp;

namespace FaceRecognition.Vision;

// Egitim ornekleri diskte: {kok}\<etiket>\<zaman>.png (hazirlanmis gri 160x160 yuz).
// Kok: %LocalAppData%\FaceRecognition\ornekler. Klasor silinirse yeniden olusturulur. Kaldirinca KALIR (Ali karari).
public sealed class OrnekDeposu
{
    public const int EtiketEnFazlaUzunluk = 30;

    private readonly string _kok;

    public OrnekDeposu(string kokKlasor)
    {
        _kok = kokKlasor;
    }

    // Etiket adi klasor adi olarak kullanilir: harf, rakam, bosluk, - ve _ ; 1-30 karakter.
    public static string? EtiketHatasi(string etiket)
    {
        string ad = etiket.Trim();
        if (ad.Length == 0)
        {
            return "Etiket adı boş olamaz.";
        }
        if (ad.Length > EtiketEnFazlaUzunluk)
        {
            return $"Etiket adı en fazla {EtiketEnFazlaUzunluk} karakter olabilir.";
        }
        if (!ad.All(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '_'))
        {
            return "Etiket adında sadece harf, rakam, boşluk, - ve _ olabilir.";
        }
        return null;
    }

    public IReadOnlyList<EtiketBilgisi> Etiketler()
    {
        return Klasor().EnumerateDirectories()
            .Select(d => new EtiketBilgisi(d.Name, d.EnumerateFiles("*.png").Count()))
            .OrderBy(e => e.Ad, StringComparer.CurrentCulture)
            .ToList();
    }

    // Hazirlanmis yuzu etiketin klasorune kaydeder.
    public void Ekle(string etiket, Mat hazirYuz)
    {
        if (EtiketHatasi(etiket) is { } gecersiz)
        {
            throw new OrnekHatasi(gecersiz);
        }
        try
        {
            DirectoryInfo klasor = Klasor().CreateSubdirectory(etiket.Trim());
            string ad = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture) + ".png";
            Goruntu.PngYaz(Path.Combine(klasor.FullName, ad), hazirYuz);
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            throw new OrnekHatasi($"Örnek kaydedilemedi: {hata.Message}", hata);
        }
    }

    // Bir etiketin ornek dosyalari (eskiden yeniye).
    public IReadOnlyList<OrnekDosyasi> Ornekler(string etiket)
    {
        var klasor = new DirectoryInfo(Path.Combine(Klasor().FullName, etiket));
        if (!klasor.Exists)
        {
            return [];
        }
        return klasor.EnumerateFiles("*.png")
            .OrderBy(d => d.Name, StringComparer.Ordinal)
            .Select(d => new OrnekDosyasi(etiket, d.FullName, d.LastWriteTime))
            .ToList();
    }

    // Tek bir ornegi siler (sadece bu deponun icindeki .png dosyalari silinebilir).
    public void OrnekSil(string yol)
    {
        string tamYol = Path.GetFullPath(yol);
        string kok = Path.GetFullPath(Klasor().FullName) + Path.DirectorySeparatorChar;
        if (!tamYol.StartsWith(kok, StringComparison.OrdinalIgnoreCase) || !tamYol.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Ornek deposu disinda dosya silinemez.", nameof(yol));   // bug: arayuz baska yol vermez
        }
        try
        {
            File.Delete(tamYol);
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            throw new OrnekHatasi($"Örnek silinemedi: {hata.Message}", hata);
        }
    }

    public void EtiketiSil(string etiket)
    {
        string yol = Path.Combine(Klasor().FullName, etiket);
        try
        {
            if (Directory.Exists(yol))
            {
                Directory.Delete(yol, recursive: true);
            }
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            throw new OrnekHatasi($"Etiket silinemedi: {hata.Message}", hata);
        }
    }

    // Tum ornekleri yukler (egitim icin). Okunamayan/bozuk dosyalar atlanir ve sayisi dondurulur.
    // Donen Mat'leri cagiran Dispose eder.
    public (Dictionary<string, IReadOnlyList<Mat>> Ornekler, int Atlanan) HepsiniYukle()
    {
        var ornekler = new Dictionary<string, IReadOnlyList<Mat>>();
        int atlanan = 0;
        foreach (DirectoryInfo etiket in Klasor().EnumerateDirectories())
        {
            var yuzler = new List<Mat>();
            foreach (FileInfo dosya in etiket.EnumerateFiles("*.png"))
            {
                Mat? yuz = null;
                try
                {
                    yuz = Goruntu.DosyadanOku(dosya.FullName, ImreadModes.Color);
                }
                catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
                {
                    // okunamayan dosya: atlanir
                }
                // Yanlis boyut: bozuk ya da eski surumun (LBPH, gri 160x160) ornegi -> atlanir.
                if (yuz is null || yuz.Width != YuzTanici.YuzBoyutu || yuz.Height != YuzTanici.YuzBoyutu)
                {
                    yuz?.Dispose();
                    atlanan++;
                    continue;
                }
                yuzler.Add(yuz);
            }
            ornekler[etiket.Name] = yuzler;
        }
        return (ornekler, atlanan);
    }

    private DirectoryInfo Klasor() => Directory.CreateDirectory(_kok);
}
