using System.Drawing.Drawing2D;
using FaceRecognition.Vision;

namespace FaceRecognition.WinForms.Forms;

// Yuz kutularini ve etiketleri goruntunun ustune GDI+ ile cizer (Turkce harfler dogru gorunsun diye OpenCV degil).
//   Yesil: taninan etiket   Turuncu: "Bilinmiyor" (uzaklik esigin ustunde)   Mavi: model egitilmedi (sadece algilama)
public static class SonucCizici
{
    private static readonly Color Taninan = Color.FromArgb(40, 200, 90);
    private static readonly Color Bilinmeyen = Color.FromArgb(255, 150, 0);
    private static readonly Color Egitimsiz = Color.FromArgb(60, 150, 255);

    public static void Ciz(Bitmap resim, IReadOnlyList<YuzSonucu> sonuclar)
    {
        using Graphics g = Graphics.FromImage(resim);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float olcek = Math.Max(1f, resim.Width / 640f);   // buyuk resimde kalin cizgi, buyuk yazi
        using var yazi = new Font("Segoe UI", 11f * olcek, FontStyle.Bold, GraphicsUnit.Pixel);
        for (int i = 0; i < sonuclar.Count; i++)
        {
            (Color renk, string baslik) = Etiket(i + 1, sonuclar[i]);
            OpenCvSharp.Rect k = sonuclar[i].Yuz.Kutu;
            using var kalem = new Pen(renk, 3f * olcek);
            g.DrawRectangle(kalem, k.X, k.Y, k.Width, k.Height);

            SizeF boyut = g.MeasureString(baslik, yazi);
            float y = k.Y - boyut.Height - 2 >= 0 ? k.Y - boyut.Height - 2 : k.Bottom + 2;
            using var zemin = new SolidBrush(Color.FromArgb(200, renk));
            g.FillRectangle(zemin, k.X, y, boyut.Width, boyut.Height);
            g.DrawString(baslik, yazi, Brushes.Black, k.X, y);
        }
    }

    // Kutunun ustundeki kisa yazi; ayrintisi (uzaklik, esik) sag paneldeki listede.
    public static (Color Renk, string Baslik) Etiket(int sira, YuzSonucu sonuc) => sonuc.Tahmin switch
    {
        null => (Egitimsiz, $"{sira}) Yüz"),
        { Bilinmiyor: true } t => (Bilinmeyen, $"{sira}) Bilinmiyor ({t.Benzerlik:0.00})"),
        { } t => (Taninan, $"{sira}) {t.Etiket} ({t.Benzerlik:0.00})")
    };

    // Sag panelde gosterilen tam aciklama (G4: etiket + guven skoru).
    public static string Aciklama(int sira, YuzSonucu sonuc) => sonuc.Tahmin switch
    {
        null => $"{sira}) Yüz bulundu (algılama skoru {sonuc.Yuz.AlgilamaSkoru:0.00}). Tanıma için önce örnek ekleyin.",
        { Bilinmiyor: true } t => $"{sira}) Bilinmiyor — en benzer: {t.Etiket}, benzerlik {t.Benzerlik:0.00} (eşik {t.Esik:0.00}; büyük = daha benzer)",
        { } t => $"{sira}) {t.Etiket} — benzerlik {t.Benzerlik:0.00} (eşik {t.Esik:0.00}; büyük = daha benzer)"
    };
}
