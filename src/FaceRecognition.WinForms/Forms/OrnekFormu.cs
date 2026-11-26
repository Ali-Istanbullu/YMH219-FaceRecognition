using FaceRecognition.Vision;
using FaceRecognition.Vision.Hatalar;
using FaceRecognition.WinForms.Platform;
using OpenCvSharp;

namespace FaceRecognition.WinForms.Forms;

// O3: egitim / veri ekleme penceresi. Etiket adi yazilir (ya da listeden secilir), ornek kameradaki ya da ekrandaki
// goruntuden veya resim dosyalarindan eklenir. Her eklemeden sonra model yeniden egitilir.
// Gorulen yuz sayisi 1 degilse ornek eklenmez (yanlis kisi ornek olmasin).
// Secilen etiketin ornekleri kucuk resimler olarak gorunur; kotu bir ornek tek tek silinebilir (Ali istegi).
public sealed class OrnekFormu : Form
{
    private readonly YuzServisi _servis;
    private readonly Func<Mat?> _sonKare;
    private readonly IGunlukcu _gunlukcu;

    private readonly ComboBox _etiketKutusu = new() { DropDownStyle = ComboBoxStyle.DropDown, Width = 260, MaxLength = OrnekDeposu.EtiketEnFazlaUzunluk };
    private readonly Button _ekrandanEkle = new() { Text = "Ekrandaki yüzü ekle", AutoSize = true, MinimumSize = new System.Drawing.Size(150, 32) };
    private readonly Button _dosyadanEkle = new() { Text = "Resimlerden ekle...", AutoSize = true, MinimumSize = new System.Drawing.Size(150, 32) };
    private readonly Button _sil = new() { Text = "Seçili etiketi sil", AutoSize = true, MinimumSize = new System.Drawing.Size(150, 32) };
    private readonly ListView _liste = new() { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, MultiSelect = false, HeaderStyle = ColumnHeaderStyle.Nonclickable };
    private readonly Label _sonuc = new() { AutoSize = true, MaximumSize = new System.Drawing.Size(560, 0), Margin = new Padding(3, 6, 3, 6) };
    private readonly ImageList _kucukResimler = new() { ImageSize = new System.Drawing.Size(80, 80), ColorDepth = ColorDepth.Depth24Bit };
    private readonly ListView _ornekResimleri = new() { Dock = DockStyle.Fill, View = View.LargeIcon, MultiSelect = false };
    private readonly Button _ornekSil = new() { Text = "Seçili örneği sil", AutoSize = true, MinimumSize = new System.Drawing.Size(150, 32), Enabled = false };

    public OrnekFormu(YuzServisi servis, Func<Mat?> sonKare, IGunlukcu gunlukcu)
    {
        _servis = servis;
        _sonKare = sonKare;
        _gunlukcu = gunlukcu;

        Text = "Örnekler — eğitim verisi";
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 9.75f);
        Size = new System.Drawing.Size(980, 600);
        MinimumSize = new System.Drawing.Size(820, 480);
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MinimizeBox = false;

        _liste.Columns.Add("Etiket", 300);
        _liste.Columns.Add("Örnek sayısı", 120);

        var bilgi = new Label
        {
            AutoSize = true,
            MaximumSize = new System.Drawing.Size(570, 0),
            ForeColor = Color.DimGray,
            Text = "Her etiket için farklı açı ve ışıkta birkaç örnek ekleyin; ödev için en az 2 etiket gerekir " +
                   "(örn. \"Ali gözlüklü\" ve \"Ali gözlüksüz\"). Örnek eklerken karede sadece bir yüz olmalı.\n" +
                   "Örnekler sadece bu bilgisayarda saklanır: %LocalAppData%\\FaceRecognition\\ornekler"
        };
        var etiketSatiri = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top };
        etiketSatiri.Controls.AddRange([new Label { Text = "Etiket:", AutoSize = true, Margin = new Padding(3, 8, 3, 3) }, _etiketKutusu]);
        var butonlar = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top };
        butonlar.Controls.AddRange([_ekrandanEkle, _dosyadanEkle, _sil]);

        var duzen = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(10) };
        foreach (Control parca in new Control[] { bilgi, etiketSatiri, butonlar, _sonuc })
        {
            duzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            duzen.Controls.Add(parca);
        }
        duzen.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        duzen.Controls.Add(_liste);

        // Sag: secili etiketin ornekleri
        _ornekResimleri.LargeImageList = _kucukResimler;
        var ornekKutusu = new GroupBox { Text = "Seçili etiketin örnekleri", Dock = DockStyle.Right, Width = 360, Padding = new Padding(6) };
        var ornekDuzeni = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1 };
        ornekDuzeni.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        ornekDuzeni.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        ornekDuzeni.Controls.Add(_ornekResimleri);
        ornekDuzeni.Controls.Add(_ornekSil);
        ornekKutusu.Controls.Add(ornekDuzeni);

        Controls.Add(duzen);
        Controls.Add(ornekKutusu);

        _ekrandanEkle.Click += (_, _) => EkrandanEkle();
        _dosyadanEkle.Click += (_, _) => DosyalardanEkle();
        _sil.Click += (_, _) => SeciliyiSil();
        _ornekSil.Click += (_, _) => SeciliOrnegiSil();
        _ornekResimleri.SelectedIndexChanged += (_, _) => _ornekSil.Enabled = _ornekResimleri.SelectedItems.Count == 1;
        _liste.SelectedIndexChanged += (_, _) =>
        {
            if (_liste.SelectedItems.Count == 1)
            {
                _etiketKutusu.Text = _liste.SelectedItems[0].Text;
            }
            _sil.Enabled = _liste.SelectedItems.Count == 1;
            OrnekleriGoster();
        };
        Load += (_, _) => AnaForm.EkranaSigdir(this);
        Shown += (_, _) => Listele();
        FormClosed += (_, _) => ResimleriBirak();
    }

    // Secili etiketin orneklerini kucuk resim olarak gosterir (dosyalar kilitlenmesin diye bellekten okunur).
    private void OrnekleriGoster()
    {
        _ornekResimleri.BeginUpdate();
        _ornekResimleri.Items.Clear();
        ResimleriBirak();
        if (_liste.SelectedItems.Count == 1)
        {
            int sira = 0;
            foreach (OrnekDosyasi ornek in _servis.Ornekler(_liste.SelectedItems[0].Text))
            {
                try
                {
                    using var akis = new MemoryStream(File.ReadAllBytes(ornek.Yol));
                    using var resim = Image.FromStream(akis);
                    _kucukResimler.Images.Add(new Bitmap(resim));
                }
                catch (Exception hata) when (hata is IOException or UnauthorizedAccessException or ArgumentException)
                {
                    continue;   // okunamayan dosya: gosterilmez (egitimde de atlanir)
                }
                _ornekResimleri.Items.Add(new ListViewItem(ornek.Zaman.ToString("dd.MM HH:mm:ss"), sira++) { Tag = ornek });
            }
        }
        _ornekResimleri.EndUpdate();
        _ornekSil.Enabled = false;
    }

    private void ResimleriBirak()
    {
        foreach (Image resim in _kucukResimler.Images)
        {
            resim.Dispose();
        }
        _kucukResimler.Images.Clear();
    }

    private void SeciliOrnegiSil()
    {
        if (_ornekResimleri.SelectedItems.Count != 1 || _ornekResimleri.SelectedItems[0].Tag is not OrnekDosyasi ornek)
        {
            return;
        }
        try
        {
            _servis.OrnekSil(ornek.Yol);
            Bildir("Örnek silindi, model yeniden eğitildi.", basarili: true);
        }
        catch (Exception hata) when (hata is OrnekHatasi or ModelHatasi)
        {
            Bildir(hata.Message, basarili: false);
        }
        string etiket = ornek.Etiket;
        Listele();
        SeciliEtiketiYap(etiket);
    }

    private void SeciliEtiketiYap(string etiket)
    {
        foreach (ListViewItem satir in _liste.Items)
        {
            if (satir.Text == etiket)
            {
                satir.Selected = true;
                satir.EnsureVisible();
                return;
            }
        }
    }

    private void Listele()
    {
        IReadOnlyList<EtiketBilgisi> etiketler = _servis.Etiketler();
        _liste.Items.Clear();
        _etiketKutusu.Items.Clear();
        foreach (EtiketBilgisi etiket in etiketler)
        {
            _liste.Items.Add(new ListViewItem([etiket.Ad, etiket.OrnekSayisi.ToString()]));
            _etiketKutusu.Items.Add(etiket.Ad);
        }
        _sil.Enabled = false;
    }

    private string? GecerliEtiket()
    {
        string etiket = _etiketKutusu.Text.Trim();
        if (OrnekDeposu.EtiketHatasi(etiket) is { } hata)
        {
            Bildir(hata, basarili: false);
            _etiketKutusu.Focus();
            return null;
        }
        return etiket;
    }

    private void EkrandanEkle()
    {
        if (GecerliEtiket() is not { } etiket)
        {
            return;
        }
        using Mat? kare = _sonKare();
        if (kare is null)
        {
            Bildir("Ekranda görüntü yok. Önce ana pencerede kamerayı başlatın ya da bir resim seçin.", basarili: false);
            return;
        }
        try
        {
            _servis.OrnekEkle(etiket, kare);
            _gunlukcu.Bilgi("Ekrandan ornek eklendi.");
            Bildir($"\"{etiket}\" etiketine 1 örnek eklendi, model yeniden eğitildi.", basarili: true);
        }
        catch (Exception hata) when (hata is OrnekHatasi or ModelHatasi)
        {
            Bildir(hata.Message, basarili: false);
        }
        Listele();
        SeciliEtiketiYap(etiket);
        _etiketKutusu.Text = etiket;
    }

    private void DosyalardanEkle()
    {
        if (GecerliEtiket() is not { } etiket)
        {
            return;
        }
        using var pencere = new OpenFileDialog
        {
            Title = $"\"{etiket}\" için resimler",
            Filter = "Resimler (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp",
            Multiselect = true
        };
        if (pencere.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        int eklenen = 0;
        var sorunlar = new List<string>();
        Cursor = Cursors.WaitCursor;
        try
        {
            foreach (string dosya in pencere.FileNames)
            {
                try
                {
                    using Mat? resim = Goruntu.DosyadanOku(dosya);
                    if (resim is null)
                    {
                        sorunlar.Add($"{Path.GetFileName(dosya)}: resim değil ya da bozuk");
                        continue;
                    }
                    _servis.OrnekEkle(etiket, resim);
                    eklenen++;
                }
                catch (Exception hata) when (hata is OrnekHatasi or IOException or UnauthorizedAccessException)
                {
                    sorunlar.Add($"{Path.GetFileName(dosya)}: {hata.Message}");
                }
                catch (ModelHatasi hata)
                {
                    Bildir(hata.Message, basarili: false);
                    return;
                }
            }
        }
        finally
        {
            Cursor = Cursors.Default;
            Listele();
            SeciliEtiketiYap(etiket);
            _etiketKutusu.Text = etiket;
        }

        _gunlukcu.Bilgi($"Dosyalardan {eklenen} ornek eklendi, {sorunlar.Count} atlandi.");
        string ozet = $"\"{etiket}\": {eklenen} örnek eklendi" + (sorunlar.Count > 0 ? $", {sorunlar.Count} dosya atlandı:" : ".");
        Bildir(string.Join("\n", [ozet, .. sorunlar.Take(5)]) + (sorunlar.Count > 5 ? "\n..." : ""), basarili: eklenen > 0);
    }

    private void SeciliyiSil()
    {
        if (_liste.SelectedItems.Count != 1)
        {
            return;
        }
        string etiket = _liste.SelectedItems[0].Text;
        if (MessageBox.Show(this, $"\"{etiket}\" etiketi ve tüm örnekleri silinsin mi?", "Etiketi sil",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }
        try
        {
            _servis.EtiketiSil(etiket);
            _gunlukcu.Bilgi("Bir etiket silindi.");
            Bildir($"\"{etiket}\" silindi, model yeniden eğitildi.", basarili: true);
        }
        catch (Exception hata) when (hata is OrnekHatasi or ModelHatasi)
        {
            Bildir(hata.Message, basarili: false);
        }
        Listele();
    }

    private void Bildir(string mesaj, bool basarili)
    {
        _sonuc.Text = mesaj;
        _sonuc.ForeColor = basarili ? Color.SeaGreen : Color.Firebrick;
    }
}
