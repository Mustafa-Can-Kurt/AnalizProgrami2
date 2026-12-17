using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AnalizProgrami2
{
    public partial class Raporlama : UserControl, ISonucSayfasi
    {
        private const int OnizlemeDpi = 110;
        private const int BaskiDpi = 200;
        private const int SayfaBoslugu = 10;

        // Rapor üretimi aynı anda yalnızca bir iş parçacığında çalışır
        private readonly object uretimKilidi = new object();
        private readonly Dictionary<CheckBox, TestTuru> testKutulari = new Dictionary<CheckBox, TestTuru>();
        private readonly Dictionary<CheckBox, GrafikTuru> grafikKutulari = new Dictionary<CheckBox, GrafikTuru>();
        private readonly List<PictureBox> sayfaKutulari = new List<PictureBox>();

        private AnalizSonucu sonSonuc;
        private string onerilenBaslik;
        private volatile int onizlemeSurumu;   // eski üretimin sonucu yenisini ezmesin
        private int temizlemeSayisi;           // süren yazdırma hazırlığını iptal etmek için
        private bool onizlemeBekliyor;         // sayfa görünmezken istenen önizleme, ilk görününce üretilir (UI iş parçacığı)

        public Raporlama()
        {
            InitializeComponent();

            Tema.KartUygula(groupBox1, groupBox2);
            Tema.KoyuKaydirmaCubugu(textBox3, onizlemePaneli);

            KutulariEsle();

            textBox1.TextChanged += (s, e) => BasligiOner();

            // Sayfa açılışta gösterilmeden oluşturulabilir: yerleşim yokken genişlik yanlış çıkar.
            // Bu yüzden bekleyen önizleme sayfa görününce planlanır.
            VisibleChanged += (s, e) =>
            {
                if (onizlemeBekliyor && GorunurMu())
                    OnizlemeyiPlanla();
            };

            foreach (var kutu in new[] { textBox1, textBox2, textBox3, textBox4, textBox5 })
                kutu.TextChanged += GirdiDegisti;
            dateTimePicker1.ValueChanged += GirdiDegisti;
            foreach (var kutu in testKutulari.Keys.Concat(grafikKutulari.Keys))
                kutu.CheckedChanged += GirdiDegisti;

            Disposed += (s, e) =>
            {
                onizlemeSurumu++;
                foreach (var kutu in sayfaKutulari)
                    kutu.Image?.Dispose();
            };
        }

        // Onay kutuları yazılarına göre test ve grafik türleriyle eşlenir
        private void KutulariEsle()
        {
            foreach (var kutu in groupBox1.Controls.OfType<CheckBox>())
                foreach (TestTuru t in Enum.GetValues(typeof(TestTuru)))
                    if (kutu.Text == Adlar.Test(t))
                        testKutulari[kutu] = t;

            foreach (var kutu in groupBox2.Controls.OfType<CheckBox>())
                foreach (GrafikTuru g in Enum.GetValues(typeof(GrafikTuru)))
                    if (kutu.Text == Adlar.Grafik(g))
                        grafikKutulari[kutu] = g;
        }

        public void SonuclariGoster(AnalizSonucu sonuc)
        {
            sonSonuc = sonuc;

            textBox1.Text = sonuc.ProjeAdi;
            textBox2.Text = (sonuc.OlcuBirimi ?? "").TrimStart('•', ' ');   // birim listesindeki madde işareti
            textBox3.Text = sonuc.Aciklama;
            textBox5.Text = sonuc.Sorumlu;
            dateTimePicker1.Value =
                sonuc.BitisTarihi >= dateTimePicker1.MinDate && sonuc.BitisTarihi <= dateTimePicker1.MaxDate
                    ? sonuc.BitisTarihi
                    : DateTime.Today;

            // Proje adı aynı kalsa da boşaltılmış başlık yeniden dolsun
            BasligiOner();

            foreach (var es in testKutulari)
                es.Key.Checked = sonuc.SeciliTestler.Contains(es.Value);
            foreach (var es in grafikKutulari)
                es.Key.Checked = sonuc.SeciliGrafikler.Contains(es.Value);

            // Alanlar aynı kalsa bile yeni analizin değerleri yansımalı
            OnizlemeyiPlanla();
        }

        // Kullanıcının yazdığı başlığa dokunulmaz; boşsa veya önceki öneriyse proje adını izler
        private void BasligiOner()
        {
            if (!string.IsNullOrWhiteSpace(textBox4.Text) && textBox4.Text != onerilenBaslik)
                return;

            string ad = textBox1.Text.Trim();
            onerilenBaslik = ad.Length == 0 ? "" : ad + " Analiz Raporu";
            textBox4.Text = onerilenBaslik;
        }

        public void Temizle()
        {
            sonSonuc = null;
            temizlemeSayisi++;

            foreach (var kutu in new[] { textBox1, textBox2, textBox3, textBox4, textBox5 })
                kutu.Clear();
            onerilenBaslik = null;
            dateTimePicker1.Value = DateTime.Today;
            foreach (var kutu in testKutulari.Keys.Concat(grafikKutulari.Keys))
                kutu.Checked = false;

            // Yukarıdaki değişikliklerin planladığı ve süren üretimler iptal edilir
            onizlemeZamanlayici.Stop();
            onizlemeBekliyor = false;
            onizlemeSurumu++;
            SayfalariGoster(new List<Bitmap>());
        }

        private RaporGirdileri GirdileriTopla()
        {
            return new RaporGirdileri
            {
                RaporBasligi = textBox4.Text.Trim(),
                ProjeAdi = textBox1.Text.Trim(),
                OlcuBirimi = textBox2.Text.Trim(),
                Aciklama = textBox3.Text.Trim(),
                Sorumlu = textBox5.Text.Trim(),
                BitisTarihi = dateTimePicker1.Value.Date,
                Testler = new HashSet<TestTuru>(testKutulari.Where(e => e.Key.Checked).Select(e => e.Value)),
                Grafikler = new HashSet<GrafikTuru>(grafikKutulari.Where(e => e.Key.Checked).Select(e => e.Value)),
                Sonuc = sonSonuc
            };
        }

        // ---- Önizleme ----

        private void GirdiDegisti(object sender, EventArgs e) => OnizlemeyiPlanla();

        // Son değişiklikten 400 ms sonra bir kez üretilir
        private void OnizlemeyiPlanla()
        {
            onizlemeZamanlayici.Stop();
            if (!GorunurMu())
            {
                onizlemeBekliyor = true;   // görününce VisibleChanged yeniden planlar
                return;
            }
            onizlemeBekliyor = false;
            onizlemeZamanlayici.Start();
        }

        // Üretim yalnız sayfa gerçekten ekrandayken (handle var, yerleşim yapılmış) yapılır
        private bool GorunurMu() => IsHandleCreated && Visible;

        private async void onizlemeZamanlayici_Tick(object sender, EventArgs e)
        {
            onizlemeZamanlayici.Stop();
            if (!GorunurMu())
            {
                onizlemeBekliyor = true;   // zamanlayıcı beklerken sayfa gizlendi
                return;
            }
            int surum = ++onizlemeSurumu;

            // async void: dışarı kaçan her hata uygulamayı kapatır
            try
            {
                var girdi = GirdileriTopla();
                int genislik = SayfaGenisligi();
                var resimler = await Task.Run(() => OnizlemeResimleri(girdi, genislik, surum));

                if (surum != onizlemeSurumu || IsDisposed)
                {
                    resimler?.ForEach(r => r.Dispose());
                    return;
                }
                SayfalariGoster(resimler);
            }
            catch (Exception ex)
            {
                if (surum != onizlemeSurumu || IsDisposed)
                    return;
                SayfalariGoster(new List<Bitmap>());
                onizlemeHataEtiketi.Text = "Önizleme oluşturulamadı.\n\n" + HataMetni(ex);
                onizlemeHataEtiketi.Visible = true;
            }
        }

        private int SayfaGenisligi() =>
            onizlemePaneli.Width - SystemInformation.VerticalScrollBarWidth - 2 * SayfaBoslugu - 2;

        // Arka planda çalışır; sırası gelene kadar eskiyen istek hiç üretilmez
        private List<Bitmap> OnizlemeResimleri(RaporGirdileri girdi, int genislik, int surum)
        {
            List<byte[]> sayfalar;
            lock (uretimKilidi)
            {
                if (surum != onizlemeSurumu)
                    return null;
                sayfalar = RaporBelgesi.SayfaResimleri(girdi, OnizlemeDpi);
            }

            var resimler = new List<Bitmap>();
            foreach (var veri in sayfalar)
            {
                using (var akis = new MemoryStream(veri))
                using (var kaynak = Image.FromStream(akis))
                {
                    var resim = new Bitmap(genislik, (int)Math.Round(genislik * (double)kaynak.Height / kaynak.Width));
                    using (var g = Graphics.FromImage(resim))
                    {
                        g.Clear(Color.White);
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.DrawImage(kaynak, 0, 0, resim.Width, resim.Height);
                    }
                    resimler.Add(resim);
                }
            }
            return resimler;
        }

        // Var olan kutular yeniden kullanılır; böylece kaydırma konumu korunur
        private void SayfalariGoster(List<Bitmap> resimler)
        {
            onizlemeHataEtiketi.Visible = false;
            onizlemePaneli.SuspendLayout();

            while (sayfaKutulari.Count > resimler.Count)
            {
                var fazla = sayfaKutulari[sayfaKutulari.Count - 1];
                sayfaKutulari.Remove(fazla);
                fazla.Image?.Dispose();
                fazla.Dispose();
            }

            int ust = SayfaBoslugu;
            for (int i = 0; i < resimler.Count; i++)
            {
                if (i == sayfaKutulari.Count)
                {
                    var yeni = new PictureBox();
                    yeni.Click += (s, e) => onizlemePaneli.Focus();   // klavye / tekerlek ile kaydırma
                    sayfaKutulari.Add(yeni);
                    onizlemePaneli.Controls.Add(yeni);
                }

                var kutu = sayfaKutulari[i];
                var eski = kutu.Image;
                kutu.Image = resimler[i];
                eski?.Dispose();

                var kayma = onizlemePaneli.AutoScrollPosition;
                kutu.SetBounds(SayfaBoslugu + kayma.X, ust + kayma.Y, resimler[i].Width, resimler[i].Height);
                ust += resimler[i].Height + SayfaBoslugu;
            }

            onizlemePaneli.AutoScrollMargin = new Size(0, SayfaBoslugu);
            onizlemePaneli.ResumeLayout(true);
        }

        // ---- PDF ----

        // Analiz yapılmadıysa rapor indirilmez ve yazdırılmaz; kullanıcı Veri Girişi'ne yönlendirilir
        private bool VeriYoksaUyar()
        {
            if (sonSonuc != null && sonSonuc.VeriSayisi > 0)
                return false;

            MessageBox.Show("Henüz veri yüklenmedi. Lütfen önce Veri Girişi sayfasından bir tablo yükleyip analizi yapın.",
                "Veri Yok", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return true;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (VeriYoksaUyar())
                return;

            using (var pencere = new SaveFileDialog())
            {
                pencere.Filter = "PDF dosyası (*.pdf)|*.pdf";
                pencere.DefaultExt = "pdf";
                pencere.FileName = DosyaAdiOner(textBox1.Text);
                if (pencere.ShowDialog(this) != DialogResult.OK)
                    return;

                string hata;
                Cursor = Cursors.WaitCursor;
                try { hata = PdfKaydet(pencere.FileName); }
                finally { Cursor = Cursors.Default; }

                if (hata == null)
                    MessageBox.Show("Rapor indirildi:\n" + pencere.FileName, "Bilgi",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                else
                    MessageBox.Show(hata, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string DosyaAdiOner(string projeAdi)
        {
            var gecersiz = Path.GetInvalidFileNameChars();
            var ad = new string((projeAdi ?? "").Where(c => !gecersiz.Contains(c)).ToArray()).Trim(' ', '.');
            if (ad.Length > 100)
                ad = ad.Substring(0, 100).Trim(' ', '.');
            return ad.Length == 0 ? "Rapor.pdf" : ad + " Raporu.pdf";
        }

        // Başarılıysa null, değilse kullanıcıya gösterilecek hata metni döner
        private string PdfKaydet(string yol)
        {
            byte[] pdf;
            try
            {
                var girdi = GirdileriTopla();
                lock (uretimKilidi)
                    pdf = RaporBelgesi.PdfOlustur(girdi);
            }
            catch (Exception ex)
            {
                return "PDF oluşturulamadı.\n\n" + HataMetni(ex);
            }

            try
            {
                File.WriteAllBytes(yol, pdf);
                return null;
            }
            catch (DirectoryNotFoundException ex)
            {
                return "Klasör bulunamadı. Silinmiş veya taşınmış olabilir; başka bir klasör seçin.\n\n" + ex.Message;
            }
            catch (DriveNotFoundException ex)
            {
                return "Sürücü bulunamadı. Başka bir konum seçin.\n\n" + ex.Message;
            }
            catch (IOException ex)
            {
                return "Dosya yazılamadı. Aynı dosya başka bir programda açıksa kapatın, diskte yer olduğunu kontrol edip tekrar deneyin.\n\n" + ex.Message;
            }
            catch (UnauthorizedAccessException ex)
            {
                return "Bu konuma yazma izni yok veya dosya salt okunur. Başka bir klasör ya da ad seçin.\n\n" + ex.Message;
            }
            catch (Exception ex)
            {
                return "Dosya yazılamadı.\n\n" + ex.Message;
            }
        }

        // TypeInitializationException gibi sarmalayan hatalarda asıl neden gösterilir
        private static string HataMetni(Exception ex) => ex.GetBaseException().Message;

        // ---- Yazdırma ----

        private async void button2_Click(object sender, EventArgs e)
        {
            if (VeriYoksaUyar())
                return;

            // async void: dışarı kaçan her hata uygulamayı kapatır
            try
            {
                var sayfalar = await BaskiSayfalariniHazirla();
                if (sayfalar == null)
                    return;

                using (var belge = BaskiBelgesi(sayfalar, DosyaAdiOner(textBox1.Text)))
                using (var pencere = new PrintDialog())
                {
                    pencere.UseEXDialog = true;
                    pencere.AllowSomePages = true;
                    pencere.Document = belge;
                    if (pencere.ShowDialog(this) == DialogResult.OK)
                        belge.Print();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Yazdırılamadı.\n\n" + HataMetni(ex), "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Sayfaları arka planda üretir; bu sırada Temizle çağrıldıysa null döner (pencere açılmaz)
        private async Task<List<byte[]>> BaskiSayfalariniHazirla()
        {
            var girdi = GirdileriTopla();   // denetimler yalnızca UI iş parçacığında okunur
            int baslangic = temizlemeSayisi;

            button1.Enabled = button2.Enabled = false;
            UseWaitCursor = true;
            try
            {
                var sayfalar = await Task.Run(() =>
                {
                    lock (uretimKilidi)
                        return RaporBelgesi.SayfaResimleri(girdi, BaskiDpi);
                });
                return baslangic != temizlemeSayisi || IsDisposed ? null : sayfalar;
            }
            catch when (baslangic != temizlemeSayisi || IsDisposed)
            {
                return null;
            }
            finally
            {
                if (!IsDisposed)
                {
                    button1.Enabled = button2.Enabled = true;
                    UseWaitCursor = false;
                }
            }
        }

        private static PrintDocument BaskiBelgesi(List<byte[]> sayfalar, string ad)
        {
            var belge = new PrintDocument { DocumentName = ad };
            var ayar = belge.PrinterSettings;
            ayar.MinimumPage = 1;
            ayar.MaximumPage = sayfalar.Count;
            ayar.FromPage = 1;
            ayar.ToPage = sayfalar.Count;

            int sira = 0, son = 0;
            belge.BeginPrint += (s, e) =>
            {
                bool aralik = belge.PrinterSettings.PrintRange == PrintRange.SomePages;
                sira = aralik ? Math.Max(belge.PrinterSettings.FromPage, 1) - 1 : 0;
                son = aralik ? Math.Min(belge.PrinterSettings.ToPage, sayfalar.Count) - 1 : sayfalar.Count - 1;
                e.Cancel = sira > son;
            };
            belge.PrintPage += (s, e) =>
            {
                using (var akis = new MemoryStream(sayfalar[sira]))
                using (var resim = Image.FromStream(akis))
                {
                    // Sayfa görüntüsü kendi kenar boşluklarını içerir: kağıdın tamamına orantılı sığdırılır
                    var kagit = e.PageBounds;
                    float olcek = Math.Min((float)kagit.Width / resim.Width, (float)kagit.Height / resim.Height);
                    float genislik = resim.Width * olcek, yukseklik = resim.Height * olcek;

                    e.Graphics.TranslateTransform(-e.PageSettings.HardMarginX, -e.PageSettings.HardMarginY);
                    e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    e.Graphics.DrawImage(resim, (kagit.Width - genislik) / 2, (kagit.Height - yukseklik) / 2,
                        genislik, yukseklik);
                }
                sira++;
                e.HasMorePages = sira <= son;
            };
            return belge;
        }
    }
}
