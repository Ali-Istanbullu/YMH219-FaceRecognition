# FaceRecognition (OpenCV ile Yüz Algılama ve Tanıma)

[![CI](https://github.com/Ali-Istanbullu/YMH219-FaceRecognition/actions/workflows/ci.yml/badge.svg)](https://github.com/Ali-Istanbullu/YMH219-FaceRecognition/actions/workflows/ci.yml)

<p align="center"><img src="assets/facerecognition.png" width="96" alt="FaceRecognition ikonu"></p>

Kameradan ya da seçilen bir resimden yüzleri bulan ve tanıyan Windows Forms uygulaması. Yüzler dikdörtgenle
işaretlenir; örnek eklenmiş kişiler etiketi ve benzerlik skoruyla, tanınmayanlar "Bilinmiyor" olarak gösterilir.
Her şey bilgisayarda, **internetsiz** çalışır. **YMH219 Nesne Tabanlı Programlama**, 5. uygulama ödevi.

**Ali İstanbullu, 250542019**

## Ekran Görüntüleri

| Tanıma | Örnekler (eğitim verisi) |
|---|---|
| ![Tanıma](docs/screenshots/tanima.png) | ![Örnekler](docs/screenshots/ornekler.png) |

## Özellikler

**Görüntü kaynağı**
- Kamerayı Başlat / Durdur, Görüntü Seç (jpg, png, bmp).
- Kamera görüntüsü her karede akıcı gösterilir; yüz analizi ayrı bir iş parçacığında en son kare üzerinde yapılır.
  Durum satırında analiz süresi (ms/kare) görünür.

**Algılama ve tanıma**
- Karedeki **tüm** yüzler bulunur ve dikdörtgenle çizilir (YuNet).
- Renkler: yeşil = tanınan, turuncu = Bilinmiyor, mavi = henüz örnek yok (sadece algılama).
- Sağdaki listede her yüz için: `Ali — benzerlik 0.62 (eşik 0.36; büyük = daha benzer)`.
  Skor, modelin gerçek ölçüsüdür (kosinüs benzerliği); uydurma bir yüzde değildir.

**Örnekler penceresi (eğitim verisi)**
- Etiket yazılır ya da seçilir; "Ekrandaki yüzü ekle" ya da "Resimlerden ekle..." (çoklu seçim).
- Örnek eklerken karede tam olarak 1 yüz olmalı (yanlış kişi örnek olmasın).
- Seçili etiketin örnekleri küçük resim olarak görünür; tek örnek ya da bütün etiket silinebilir.

**Yüzleri kaydet**
- Ekrandaki yüzler ayrı png dosyaları olarak `Resimler\FaceRecognition` klasörüne kaydedilir; "Klasörü aç".

**Anlaşılır Türkçe hata mesajları** (her mesaj ne yapılacağını da söyler)
- kamera yok, başka uygulama kullanıyor ya da Windows kamera izni kapalı
- kamera bağlantısı kesildi
- model dosyası yok ya da bozuk
- resim okunamadı
- örnek eklerken yüz yok ya da birden fazla yüz var
- Media Foundation yok (Windows "N" sürümleri)

## Nasıl Çalışıyor

1. **Algılama:** YuNet (OpenCV Zoo) görüntüdeki yüzleri ve her yüzün 5 noktasını (gözler, burun, ağız köşeleri) bulur.
2. **Hizalama:** 5 nokta, modelin eğitildiği düzene oturtulur. Kafa eğik ya da kameraya yakın/uzak olsa da yüz
   112×112'lik aynı kalıba gelir.
3. **Tanıma:** SFace (OpenCV Zoo) hizalanmış yüzden 128 sayılık bir "yüz izi" çıkarır. Bu iz örneklerin izleriyle
   karşılaştırılır; en benzer örneğin etiketi seçilir. Benzerlik eşiğin (0.363, OpenCV Zoo'nun verdiği değer)
   altındaysa "Bilinmiyor".

İlk sürümde LBPH kullanıldı. Denemelerde aynı kişinin gözlüklü/gözlüksüz hâlini ve başka kişileri ayıramadı
(hepsine yakın uzaklık verdi), bu yüzden SFace'e geçildi.

## Kurulum

[Releases](https://github.com/Ali-Istanbullu/YMH219-FaceRecognition/releases) sayfasından
`FaceRecognition-Kurulum-1.0.0.exe` (62,5 MB) indirilip çalıştırılır. Modeller kurulumun içindedir.

| Gereksinim | Kurulum ne yapıyor |
|---|---|
| Windows 10/11 x64 | Windows 10 altı ve Arm64 Windows'ta kurulum başlamaz |
| .NET 10 Desktop Runtime (x64) | Yoksa indirip kurar (sadece bu adımda internet gerekir) |
| Media Foundation | Yoksa ne yapılacağını söyleyip başlamaz (Windows "N": Ayarlar → Uygulamalar → İsteğe bağlı özellikler → Medya Özellik Paketi) |
| Kamera izni | Ayarlar → Gizlilik ve güvenlik → Kamera → "Masaüstü uygulamalarının erişmesine izin ver" |

Kaldırınca program klasörü silinir; örnekler ve loglar (`%LocalAppData%\FaceRecognition`) ile kaydedilen yüzler
(`Resimler\FaceRecognition`) kalır.

### Kaynak koddan

Windows x64, .NET SDK 10.0.401. Modeller repoda (`models\`), derlemede çıktı klasörüne kopyalanır.

```powershell
dotnet build -c Release
dotnet run --project src/FaceRecognition.WinForms -c Release
```

Kurulum dosyası için: `installer\kurulum-olustur.ps1` (Inno Setup gerekir).

## Testler

| Proje | Ne test ediliyor | Sayı |
|---|---|---|
| `FaceRecognition.UnitTests` | Hizalama, SFace özelliği ve tahmin, eşik, örnek deposu (Türkçe yol/etiket, bozuk dosya), model yok/bozuk, arka plan analizci, yüz kaydedici | 25 |
| `FaceRecognition.SmokeTests` | Media Foundation, DI kayıtları + iki modelin yüklenmesi, exe açılıp kapanıyor mu, **gerçek örneklerle doğruluk** | 4 |
| `FaceRecognition.PerformanceTests` | YuNet kare süresi, SFace yüz başına süre, model yükleme | 3 |

Birim testleri gerçek yüz resmi kullanmaz (yapay desenler). Gerçek örneklerle doğruluk testi, bilgisayardaki
örnekleri (`%LocalAppData%\FaceRecognition\ornekler`, sadece okur) "birini dışarıda bırak" yöntemiyle ölçer:
her örnek çıkarılıp kalanlarla tahmin edilir. Örnek yoksa (GitHub'ın sunucusu) atlanır.

Ölçümler (geliştirici bilgisayarı: AMD Athlon Silver 7120U, 2 çekirdek, Release):

| Ölçüm | Sonuç | Eşik |
|---|---|---|
| YuNet, 640×480 kare | 45,3 ms | 70 ms |
| SFace, 1 yüz | 51,8 ms | 80 ms |
| İki model yükleme + ilk çağrı | 291 ms | 1000 ms |
| Uygulamada analiz, kamera açık, 1 yüz (durum satırı) | 120 ms/kare | — |
| Birini dışarıda bırak doğruluğu (3 etiket, 18 örnek) | 18/18 (%100) | %90 |
| Aynı etiket en düşük / farklı etiket en yüksek benzerlik | 0,67 / 0,84 | eşik 0,363 |

Farklı etiketler arasındaki en yüksek benzerliğin (0,84) yüksek olmasının sebebi, iki etiketin aynı kişi olması
(gözlüklü / gözlüksüz). Buna rağmen her örnek kendi etiketine gitti.

## Teknolojiler

C# / .NET 10, Windows Forms. NuGet paketleri:
- OpenCvSharp4, OpenCvSharp4.runtime.win, OpenCvSharp4.Extensions 4.13.0.20261107: OpenCV (YuNet algılayıcı, DNN ile SFace, kamera)
- Microsoft.Extensions.DependencyInjection 11.0.0
- Serilog 4.4.0 ve Serilog.Sinks.File 7.0.0
- MSTest 4.0.2

Modeller (OpenCV Zoo, Hugging Face `opencv/...`):

| Dosya | Boyut | Lisans | SHA-256 |
|---|---|---|---|
| `face_detection_yunet_2023mar.onnx` | 232 KB | MIT | `8f2383e4…2552fa4` |
| `face_recognition_sface_2021dec.onnx` | 38,7 MB | Apache 2.0 | `0ba9fbfa…87c34e79` |

Tam değerler ve lisans metinleri `models\YUNET-LISANS.txt` ve `models\SFACE-LISANS.txt` içinde.
Kurulum Inno Setup ile, CI/CD GitHub Actions ile.

## Proje Yapısı

```
src/FaceRecognition.Vision    Görüntü işleme (WinForms'suz): algılama, hizalama, tanıma, örnek deposu, kamera, arka plan analizci
src/FaceRecognition.WinForms  FaceRecognition.exe: pencereler, çizim, genel hata yakalayıcı, log, DI (sadece Program.cs)
models/                       YuNet ve SFace modelleri + lisansları
tests/...                     Birim, smoke, performans testleri
installer/                    Inno Setup betiği ve kurulum oluşturma betiği
.github/workflows             CI (her push'ta derle + test), Release (v* etiketiyle kurulum dosyası)
```

## Kod Sözlüğü

| Kod | Anlamı |
|---|---|
| `YuzAlgilayici` | YuNet ile görüntüdeki tüm yüzleri ve 5 yüz noktasını bulur |
| `Goruntu.YuzuHizala` | 5 noktayı SFace'in kalıbına oturtup 112×112 renkli yüz üretir |
| `YuzTanici` | SFace ile yüz izi (128 sayı) çıkarır, örneklerle kosinüs benzerliğiyle karşılaştırır |
| `YuzServisi` | Analiz, örnek ekleme/silme, yeniden eğitim; hepsi tek kilitle |
| `ArkaPlanAnalizci` | Kamera karelerini ayrı iş parçacığında analiz eder; sadece en son kare, birikme yok |
| `OrnekDeposu` | Örnekleri `ornekler\<etiket>\*.png` olarak saklar, okur, siler |
| `Kamera` | Kamerayı ayrı iş parçacığında okur; kopunca haber verir |
| `YuzKaydedici` | Yüzleri ayrı png dosyalarına kaydeder |
| `YuzBolgesi`, `Tahmin`, `YuzSonucu` | Bulunan yüz; etiket + benzerlik + eşik; ikisi birlikte |
| `KameraHatasi`, `ModelHatasi`, `OrnekHatasi` | Beklenen hatalar; mesajları kullanıcıya aynen gösterilir |
| `GenelHataYakalayici` | Beklenmeyen hatalar (bug): Debug'da debugger durur, Release'te log + tek mesaj |

## Sınırlamalar

- **Aynı kişinin iki hâli** (gözlüklü / gözlüksüz) yakın benzerlik alır: model kişiyi tanımak için eğitildi, gözlüğü
  değil. Farklı kişiler çok daha iyi ayrılır.
- Doğruluk ışığa ve örneklere bağlı: her etikete farklı açı ve ışıkta 5–10 örnek eklenmeli, etiketler benzer sayıda
  örnek içermeli.
- Sadece Windows 10/11 x64. Kurulum dosyası imzasız: SmartScreen uyarısında "Ek bilgi → Yine de çalıştır".
- **Gizlilik:** Sadece ders kapsamında, gönüllü kişilerin yüzleriyle kullanılır. Örnekler sadece bu bilgisayarda
  saklanır, hiçbir yere gönderilmez ve repoya girmez. Yüz görüntüleri ve etiket adları loga yazılmaz.
  Loglar `%LocalAppData%\FaceRecognition\logs` altında, 1 MB × 5 dosya.

## Lisans

[MIT](LICENSE) © 2026 Ali İstanbullu. YuNet modeli MIT, SFace modeli Apache 2.0 lisanslıdır (OpenCV Zoo).
