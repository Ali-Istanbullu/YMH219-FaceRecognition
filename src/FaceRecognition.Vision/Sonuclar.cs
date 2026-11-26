using OpenCvSharp;

namespace FaceRecognition.Vision;

// Bulunan bir yuz: goruntudeki dikdortgen ve YuNet'in "bu bir yuz" skoru (0-1).
public sealed record YuzBolgesi(Rect Kutu, float AlgilamaSkoru);

// Tanima sonucu. Uzaklik: LBPH'nin olcusu; 0 = ornekle birebir ayni, buyudukce benzerlik azalir.
// Bilinmiyor: uzaklik esigin ustunde (bu kisi/etiket orneklerde yok sayilir).
public sealed record Tahmin(string Etiket, double Uzaklik, double Esik, bool Bilinmiyor);

// Bir goruntudeki bir yuz ve (model egitildiyse) tahmini.
public sealed record YuzSonucu(YuzBolgesi Yuz, Tahmin? Tahmin);

// Ornek deposundaki bir etiket ve ornek sayisi.
public sealed record EtiketBilgisi(string Ad, int OrnekSayisi);
