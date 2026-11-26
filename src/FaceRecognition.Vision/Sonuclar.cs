using OpenCvSharp;

namespace FaceRecognition.Vision;

// Bulunan bir yuz: goruntudeki dikdortgen, YuNet'in "bu bir yuz" skoru (0-1) ve 5 yuz noktasi
// (sira: sag goz, sol goz, burun, agzin sag kosesi, sol kosesi; "sag" = kisinin sagi, goruntunun solu).
// Noktalar varsa yuz tanimadan once SFace'in bekledigi duzene hizalanir.
public sealed record YuzBolgesi(Rect Kutu, float AlgilamaSkoru, Point2f[]? Noktalar = null);

// Tanima sonucu. Benzerlik: SFace ozelliklerinin kosinus benzerligi (en benzer ornekle); 1 = ayni,
// 0 civari = ilgisiz, buyudukce daha benzer. Bilinmiyor: benzerlik esigin altinda (bu kisi orneklerde yok sayilir).
public sealed record Tahmin(string Etiket, double Benzerlik, double Esik, bool Bilinmiyor);

// Bir goruntudeki bir yuz ve (model egitildiyse) tahmini.
public sealed record YuzSonucu(YuzBolgesi Yuz, Tahmin? Tahmin);

// Bir ornek dosyasi (O3 penceresinde kucuk resim olarak gosterilir).
public sealed record OrnekDosyasi(string Etiket, string Yol, DateTime Zaman);

// Ornek deposundaki bir etiket ve ornek sayisi.
public sealed record EtiketBilgisi(string Ad, int OrnekSayisi);
