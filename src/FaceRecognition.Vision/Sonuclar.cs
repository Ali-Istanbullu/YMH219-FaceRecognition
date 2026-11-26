using OpenCvSharp;

namespace FaceRecognition.Vision;

// Bulunan bir yuz: goruntudeki dikdortgen, YuNet'in "bu bir yuz" skoru (0-1) ve goz merkezleri.
// SagGoz: kisinin sag gozu (goruntunun solunda kalan). Gozler biliniyorsa yuz tanimadan once hizalanir.
public sealed record YuzBolgesi(Rect Kutu, float AlgilamaSkoru, Point2f? SagGoz = null, Point2f? SolGoz = null);

// Tanima sonucu. Uzaklik: LBPH'nin olcusu; 0 = ornekle birebir ayni, buyudukce benzerlik azalir.
// Bilinmiyor: uzaklik esigin ustunde (bu kisi/etiket orneklerde yok sayilir).
public sealed record Tahmin(string Etiket, double Uzaklik, double Esik, bool Bilinmiyor);

// Bir goruntudeki bir yuz ve (model egitildiyse) tahmini.
public sealed record YuzSonucu(YuzBolgesi Yuz, Tahmin? Tahmin);

// Bir ornek dosyasi (O3 penceresinde kucuk resim olarak gosterilir).
public sealed record OrnekDosyasi(string Etiket, string Yol, DateTime Zaman);

// Ornek deposundaki bir etiket ve ornek sayisi.
public sealed record EtiketBilgisi(string Ad, int OrnekSayisi);
