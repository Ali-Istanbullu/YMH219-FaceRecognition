using System.Diagnostics;
using FaceRecognition.Vision;
using FaceRecognition.Vision.Hatalar;
using FaceRecognition.WinForms.Platform;
using OpenCvSharp;
using OpenCvSharp.Extensions;

namespace FaceRecognition.WinForms.Forms;

// Ana pencere: solda goruntu (kamera ya da secilen resim), sagda kontroller ve sonuclar.
// Kamera: her kare hemen ekrana basilir, ustune SON analizin kutulari cizilir. Analiz (YuNet + SFace) ArkaPlanAnalizci'da,
// ayri thread'de, en son kare uzerinde calisir (Ali'nin denemesi: analiz her karede yapilinca goruntu akici degildi).
// Arayuz bir onceki kareyi gostermeden yenisi gelirse o kare atlanir (ekran donmaz, bellek birikmez).
public sealed class AnaForm : Form
{
    private static readonly Color Gri = Color.DimGray;
    private static readonly Color Yesil = Color.SeaGreen;
    private static readonly Color Kirmizi = Color.Firebrick;

    private readonly YuzServisi _servis;
    private readonly Kamera _kamera;
    private readonly ArkaPlanAnalizci _analizci;
    private readonly YuzKaydedici _kaydedici;
    private readonly IGunlukcu _gunlukcu;

    private readonly PictureBox _resimKutusu = new() { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.FromArgb(30, 30, 30) };
    private readonly Button _kameraBaslat = Buton("▶ Kamerayı Başlat");
    private readonly Button _kameraDurdur = Buton("■ Durdur");
    private readonly Button _goruntuSec = Buton("Görüntü Seç...");
    private readonly Button _ornekler = Buton("Örnekler...");
    private readonly Button _yuzleriKaydet = Buton("Yüzleri kaydet");
    private readonly Button _klasoruAc = Buton("Klasörü aç");
    private readonly Label _kaynakDurumu = new() { AutoSize = true, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), Margin = new Padding(3, 6, 3, 6) };
    private readonly Label _modelDurumu = new() { AutoSize = true, Margin = new Padding(3, 6, 3, 6) };
    private readonly ListBox _sonucListesi = new() { Dock = DockStyle.Fill, IntegralHeight = false, HorizontalScrollbar = true };
    private readonly TableLayoutPanel _sagPanel = new() { Dock = DockStyle.Right, Width = 390, ColumnCount = 1, Padding = new Padding(8), AutoScroll = true };

    private readonly Lock _kareKilidi = new();
    private Mat? _sonKare;                      // son goruntu (kamera ya da resim): O1 kaydetme ve O3 ornek ekleme icin
    private IReadOnlyList<YuzSonucu> _sonSonuclar = [];
    private int _ekranMesgul;                   // 1: arayuz bir onceki kareyi henuz gostermedi
    private int _kameraHatasiBildirildi;
    private double _toplamAnalizMs;   // olcum: ortalama analiz suresi loga yazilir
    private int _analizSayisi;

    public AnaForm(YuzServisi servis, Kamera kamera, ArkaPlanAnalizci analizci, YuzKaydedici kaydedici, IGunlukcu gunlukcu)
    {
        _servis = servis;
        _kamera = kamera;
        _analizci = analizci;
        _kaydedici = kaydedici;
        _gunlukcu = gunlukcu;

        Text = "FaceRecognition — OpenCV ile Yüz Algılama ve Tanıma";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        // Olculer 96 DPI'a gore yazildi; ekran olcegi %125/%150 ise WinForms hepsini buyutur (Ali'de sag panel sigmiyordu).
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 9.75f);
        MinimumSize = new System.Drawing.Size(760, 520);
        Size = new System.Drawing.Size(1180, 720);
        StartPosition = FormStartPosition.CenterScreen;

        // Sag panel (Ali'nin 2. bilgisayarinda yarim gorundu): genislik pencereye oranla (%34, en az 330 / en cok 480
        // mantiksal piksel); dugmeler esit sutunlara yayilir (tasamaz), yazilar panel genisliginde kaydirilir,
        // panel yine de sigmazsa kaydirma cubugu cikar.
        _sagPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _sagPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _sagPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _sagPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _sagPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _sagPanel.Controls.Add(Kutu("Görüntü kaynağı", DugmeSatiri(_kameraBaslat, _kameraDurdur, _goruntuSec), _kaynakDurumu), 0, 0);
        _sagPanel.Controls.Add(Kutu("Tanıma", DugmeSatiri(_ornekler), _modelDurumu), 0, 1);
        var sonucKutusu = new GroupBox { Text = "Algılanan yüzler", Dock = DockStyle.Fill, Padding = new Padding(6), MinimumSize = new System.Drawing.Size(0, 120) };
        sonucKutusu.Controls.Add(_sonucListesi);
        _sagPanel.Controls.Add(sonucKutusu, 0, 2);
        _sagPanel.Controls.Add(Kutu("Yüzleri kaydet (Resimler\\FaceRecognition)", DugmeSatiri(_yuzleriKaydet, _klasoruAc)), 0, 3);

        Controls.Add(_resimKutusu);
        Controls.Add(_sagPanel);
        Resize += (_, _) => SagPaneliBoyutla();
        _sagPanel.ClientSizeChanged += (_, _) => YazilariSigdir();

        _kameraBaslat.Click += (_, _) => KamerayiBaslat();
        _kameraDurdur.Click += (_, _) => KamerayiDurdur();
        _goruntuSec.Click += (_, _) => GoruntuSec();
        _ornekler.Click += (_, _) => OrnekleriAc();
        _yuzleriKaydet.Click += (_, _) => YuzleriKaydet();
        _klasoruAc.Click += (_, _) => KlasoruAc();
        _kamera.KareGeldi += KareGeldi;
        _kamera.Kesildi += hata => BeginInvoke(() => KameraKesildi(hata));
        _analizci.AnalizBitti += AnalizBitti;
        _analizci.Hata += AnalizHatasi;

        Load += (_, _) => { EkranaSigdir(this); SagPaneliBoyutla(); };
        Shown += (_, _) => { Egit(); DurumuGoster(); };
        FormClosing += (_, _) => { _kamera.Durdur(); _analizci.Durdur(); };
    }

    // ============================ Yerlesim yardimcilari ============================

    // Olcekleme sonrasi pencere ekrandan buyukse calisma alanina kucultulur ve ortalanir.
    internal static void EkranaSigdir(Form pencere)
    {
        Rectangle alan = Screen.FromControl(pencere).WorkingArea;
        pencere.MinimumSize = new System.Drawing.Size(Math.Min(pencere.MinimumSize.Width, alan.Width), Math.Min(pencere.MinimumSize.Height, alan.Height));
        pencere.Size = new System.Drawing.Size(Math.Min(pencere.Width, alan.Width), Math.Min(pencere.Height, alan.Height));
        pencere.Location = new System.Drawing.Point(alan.Left + (alan.Width - pencere.Width) / 2, alan.Top + (alan.Height - pencere.Height) / 2);
    }

    private static Button Buton(string metin) =>
        new() { Text = metin, AutoEllipsis = true, Dock = DockStyle.Fill, MinimumSize = new System.Drawing.Size(0, 32), Margin = new Padding(2) };

    // Dugmeler esit genislikte yan yana; panel daralirsa dugmeler de daralir (yazi sigmazsa "..." ile kisalir).
    private static TableLayoutPanel DugmeSatiri(params Button[] dugmeler)
    {
        var satir = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = dugmeler.Length, RowCount = 1, Margin = new Padding(0) };
        foreach (Button dugme in dugmeler)
        {
            satir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / dugmeler.Length));
            satir.Controls.Add(dugme);
        }
        return satir;
    }

    private static GroupBox Kutu(string baslik, params Control[] icerik)
    {
        var kutu = new GroupBox { Text = baslik, Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(6) };
        var duzen = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 1 };
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (Control kontrol in icerik)
        {
            duzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            duzen.Controls.Add(kontrol);
        }
        kutu.Controls.Add(duzen);
        return kutu;
    }

    // Sag panel pencerenin %34'u; en az 330, en cok 480 mantiksal piksel (ekran olcegiyle buyur).
    private void SagPaneliBoyutla()
    {
        int enAz = LogicalToDeviceUnits(330), enCok = LogicalToDeviceUnits(480);
        int istenen = Math.Clamp(ClientSize.Width * 34 / 100, enAz, enCok);
        _sagPanel.Width = Math.Min(istenen, Math.Max(enAz, ClientSize.Width - LogicalToDeviceUnits(200)));
    }

    // Durum yazilari panelin icinde alt satira kayar (sabit genislik yok).
    private void YazilariSigdir()
    {
        int genislik = Math.Max(LogicalToDeviceUnits(100), _sagPanel.ClientSize.Width - LogicalToDeviceUnits(40));
        _kaynakDurumu.MaximumSize = new System.Drawing.Size(genislik, 0);
        _modelDurumu.MaximumSize = new System.Drawing.Size(genislik, 0);
    }

    // ============================ Kamera ============================

    private void KamerayiBaslat()
    {
        try
        {
            lock (_kareKilidi)
            {
                _sonSonuclar = [];
            }
            _analizci.Baslat();
            _kamera.Baslat();
            Interlocked.Exchange(ref _kameraHatasiBildirildi, 0);
            _gunlukcu.Bilgi("Kamera açıldı.");
        }
        catch (KameraHatasi hata)
        {
            _analizci.Durdur();
            _gunlukcu.Hata(hata, "Kamera acilamadi.");
            HataGoster(hata.Message);
        }
        DurumuGoster();
    }

    private void KamerayiDurdur()
    {
        _kamera.Durdur();
        _analizci.Durdur();
        AnalizOlcumunuYaz();
        _gunlukcu.Bilgi("Kamera kapatıldı.");
        DurumuGoster();
    }

    // ARKA PLAN thread'i (kamera dongusu): kare analizciye verilir (beklenmez), son sonuclarla cizilip gosterilir.
    private void KareGeldi(Mat kare)
    {
        if (Volatile.Read(ref _kameraHatasiBildirildi) == 1)
        {
            return;
        }
        _analizci.Ver(kare);
        if (Volatile.Read(ref _ekranMesgul) == 1)
        {
            return;   // arayuz yetisemiyor: bu kare ekrana basilmaz
        }
        IReadOnlyList<YuzSonucu> sonuclar;
        lock (_kareKilidi)
        {
            sonuclar = _sonSonuclar;
        }
        GoruntuyuGoster(kare, sonuclar, listeyiGuncelle: false);
    }

    // ARKA PLAN thread'i (analiz): sonuclar saklanir, sag paneldeki liste guncellenir.
    private void AnalizBitti(IReadOnlyList<YuzSonucu> sonuclar, double ms)
    {
        lock (_kareKilidi)
        {
            _sonSonuclar = sonuclar;
            _toplamAnalizMs += ms;
            _analizSayisi++;
        }
        BeginInvoke(() =>
        {
            if (!_kamera.Acik)
            {
                return;   // kamera bu arada kapatildi: eski sonuc gosterilmez
            }
            ListeyiGoster(sonuclar);
            _kaynakDurumu.Text = $"● Kamera açık — analiz {ms:0} ms/kare";
        });
    }

    private void AnalizHatasi(ModelHatasi hata)
    {
        if (Interlocked.Exchange(ref _kameraHatasiBildirildi, 1) == 0)
        {
            _gunlukcu.Hata(hata, "Kamera karesi analiz edilemedi.");
            BeginInvoke(() => { KamerayiDurdur(); HataGoster(hata.Message); });
        }
    }

    // Olcum: kamera kapaninca ortalama analiz suresi loga yazilir.
    private void AnalizOlcumunuYaz()
    {
        lock (_kareKilidi)
        {
            if (_analizSayisi > 0)
            {
                _gunlukcu.Bilgi($"Yuz analizi: {_analizSayisi} kare, ortalama {_toplamAnalizMs / _analizSayisi:0} ms/kare, " +
                    $"cekirdek {Environment.ProcessorCount}.");
            }
            _toplamAnalizMs = 0;
            _analizSayisi = 0;
        }
    }

    private void KameraKesildi(Exception hata)
    {
        _gunlukcu.Hata(hata, "Kamera kesildi.");
        _kamera.Durdur();
        DurumuGoster();
        HataGoster(hata.Message);
    }

    // ============================ Resim ============================

    private void GoruntuSec()
    {
        using var pencere = new OpenFileDialog
        {
            Title = "Görüntü seç",
            Filter = "Resimler (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp"
        };
        if (pencere.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }
        if (_kamera.Acik)
        {
            KamerayiDurdur();
        }

        Mat? resim;
        try
        {
            resim = Goruntu.DosyadanOku(pencere.FileName);
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            HataGoster($"Dosya okunamadı: {hata.Message}");
            return;
        }
        if (resim is null)
        {
            HataGoster("Seçilen dosya bir resim değil ya da bozuk.");
            return;
        }
        using (resim)
        {
            try
            {
                GoruntuyuGoster(resim, _servis.Analiz(resim));
            }
            catch (ModelHatasi hata)
            {
                _gunlukcu.Hata(hata, "Resim analiz edilemedi.");
                HataGoster(hata.Message);
                return;
            }
        }
        _kaynakDurumu.Text = "● Resim: " + Path.GetFileName(pencere.FileName);
        _kaynakDurumu.ForeColor = Yesil;
    }

    // Herhangi bir thread'den: goruntuyu kopyalar, cizer ve arayuze gonderir.
    private void GoruntuyuGoster(Mat goruntu, IReadOnlyList<YuzSonucu> sonuclar, bool listeyiGuncelle = true)
    {
        Bitmap resim = goruntu.ToBitmap();
        SonucCizici.Ciz(resim, sonuclar);
        lock (_kareKilidi)
        {
            _sonKare?.Dispose();
            _sonKare = goruntu.Clone();
            _sonSonuclar = sonuclar;
        }

        Interlocked.Exchange(ref _ekranMesgul, 1);
        void Goster()
        {
            Image? eski = _resimKutusu.Image;
            _resimKutusu.Image = resim;
            eski?.Dispose();
            if (listeyiGuncelle)
            {
                ListeyiGoster(sonuclar);
            }
            Interlocked.Exchange(ref _ekranMesgul, 0);
        }

        if (InvokeRequired)
        {
            BeginInvoke(Goster);
        }
        else
        {
            Goster();
        }
    }

    private void ListeyiGoster(IReadOnlyList<YuzSonucu> sonuclar)
    {
        _sonucListesi.BeginUpdate();
        _sonucListesi.Items.Clear();
        if (sonuclar.Count == 0)
        {
            _sonucListesi.Items.Add("Yüz bulunamadı.");
        }
        for (int i = 0; i < sonuclar.Count; i++)
        {
            _sonucListesi.Items.Add(SonucCizici.Aciklama(i + 1, sonuclar[i]));
        }
        _sonucListesi.EndUpdate();
        _yuzleriKaydet.Enabled = sonuclar.Count > 0;
    }

    // O3 penceresi icin: ekrandaki son goruntunun kopyasi (yoksa null). Cagiran Dispose eder.
    private Mat? SonKareKopyasi()
    {
        lock (_kareKilidi)
        {
            return _sonKare?.Clone();
        }
    }

    // ============================ Tanima / ornekler ============================

    private void Egit()
    {
        int atlanan;
        try
        {
            atlanan = _servis.YenidenEgit();
        }
        catch (ModelHatasi hata)
        {
            _gunlukcu.Hata(hata, "Model egitilemedi.");
            HataGoster(hata.Message);
            return;
        }
        if (atlanan > 0)
        {
            _gunlukcu.Uyari($"{atlanan} ornek atlandi (bozuk ya da eski surumun ornegi).");
            HataGoster($"{atlanan} örnek kullanılamadı (bozuk ya da eski sürümde eklenmiş). " +
                "\"Örnekler...\" penceresinden o etiketleri silip yeniden ekleyin.");
        }
    }

    private void OrnekleriAc()
    {
        using var pencere = new OrnekFormu(_servis, SonKareKopyasi, _gunlukcu);
        pencere.ShowDialog(this);
        DurumuGoster();
    }

    // ============================ O1: yuzleri kaydet ============================

    private void YuzleriKaydet()
    {
        Mat? kare;
        IReadOnlyList<YuzSonucu> sonuclar;
        lock (_kareKilidi)
        {
            kare = _sonKare?.Clone();
            sonuclar = _sonSonuclar;
        }
        if (kare is null || sonuclar.Count == 0)
        {
            return;
        }
        using (kare)
        {
            try
            {
                int sayi = _kaydedici.Kaydet(kare, sonuclar.Select(s => s.Yuz));
                _gunlukcu.Bilgi($"{sayi} yuz kaydedildi.");
                MessageBox.Show(this, $"{sayi} yüz kaydedildi:\n{_kaydedici.Klasor}", GenelHataYakalayici.Baslik,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (OrnekHatasi hata)
            {
                _gunlukcu.Hata(hata, "Yuzler kaydedilemedi.");
                HataGoster(hata.Message);
            }
        }
    }

    private void KlasoruAc()
    {
        Directory.CreateDirectory(_kaydedici.Klasor);
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{_kaydedici.Klasor}\"") { UseShellExecute = true });
    }

    // ============================ Ortak ============================

    private void DurumuGoster()
    {
        if (_kamera.Acik)
        {
            _kaynakDurumu.Text = "● Kamera açık";
            _kaynakDurumu.ForeColor = Kirmizi;
        }
        else if (!_kaynakDurumu.Text.StartsWith("● Resim", StringComparison.Ordinal))
        {
            _kaynakDurumu.Text = "● Kamera kapalı";
            _kaynakDurumu.ForeColor = Gri;
        }
        _kameraBaslat.Enabled = !_kamera.Acik;
        _kameraDurdur.Enabled = _kamera.Acik;

        IReadOnlyList<EtiketBilgisi> etiketler = _servis.Etiketler();
        int ornek = etiketler.Sum(e => e.OrnekSayisi);
        _modelDurumu.Text = etiketler.Count == 0
            ? "Henüz örnek yok: sadece yüz algılama yapılır. Tanıma için \"Örnekler...\" ile en az 2 etiket ekleyin."
            : $"{etiketler.Count} etiket, {ornek} örnek. Eşik {_servis.Esik:0.00} (benzerlik bunun altındaysa \"Bilinmiyor\")." +
              (etiketler.Count < 2 ? "\nÖdev için en az 2 etiket gerekir." : "");
        _modelDurumu.ForeColor = etiketler.Count < 2 ? Color.DarkOrange : SystemColors.ControlText;
        _yuzleriKaydet.Enabled = _sonSonuclar.Count > 0;
    }

    private void HataGoster(string mesaj) =>
        MessageBox.Show(this, mesaj, GenelHataYakalayici.Baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning);
}
