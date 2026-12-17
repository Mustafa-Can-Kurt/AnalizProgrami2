using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AnalizProgrami2
{
    public partial class Form1 : Form
    {
        // Sayfalar bir kez oluşturulur ve burada saklanır
        private GenelBakis genelBakisSayfasi;
        private VeriGİris veriGirisSayfasi;
        private istatikselHesaplama hesaplamaSayfasi;
        private GrafikDagilim grafikSayfasi;
        private Raporlama raporlamaSayfasi;
        private AnalizSonucu sonSonuc;

        public Form1()
        {
            InitializeComponent();

            // Üstteki beyaz başlık çubuğu kaldırıldı; küçültme ve kapatma düğmeleri sağ üste eklendi
            FormBorderStyle = FormBorderStyle.None;
            PencereDugmeleriniEkle();

            // Başlık çubuğu olmadığı için pencere her boş yerinden sürüklenir (sonradan eklenen sayfalar dahil)
            HerYerdenSurukleBagla(this);
        }

        // Sürükleme zaten bağlanmış kontroller (aynı sayfa yeniden eklenince tekrar bağlanmasın)
        private readonly HashSet<Control> surukleBagli = new HashSet<Control>();

        // Kontrole ve tüm alt kontrollerine sürüklemeyi bağlar; sonradan eklenenleri de yakalar.
        // Yalnızca boş alan oluşturan kontroller bağlanır: düğme, kutu, tablo, grafik gibi
        // etkileşimli kontroller kendi tıklamasını korur.
        private void HerYerdenSurukleBagla(Control kontrol)
        {
            if (!surukleBagli.Add(kontrol)) return;

            bool bosAlanMi = kontrol is Form || kontrol is Panel || kontrol is UserControl ||
                             kontrol is GroupBox || kontrol is TableLayoutPanel || kontrol is Label;
            if (!bosAlanMi) return;

            kontrol.MouseDown += PencereSurukle;
            kontrol.ControlAdded += (s, e) => HerYerdenSurukleBagla(e.Control);
            foreach (Control alt in kontrol.Controls)
                HerYerdenSurukleBagla(alt);
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        private void PencereSurukle(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            ReleaseCapture();
            SendMessage(Handle, 0xA1, 0x2, 0);   // WM_NCLBUTTONDOWN, HTCAPTION
        }

        // Sağ üstte "alta al" ve "kapat" ikonları; sayfaların üstünde durur
        private void PencereDugmeleriniEkle()
        {
            const int genislik = 40, yukseklik = 28;

            Button Dugme(string simge, int sagdanKonum, Color uzerineGelince, EventHandler tikla)
            {
                var d = new Button
                {
                    Text = simge,
                    Font = new Font("Segoe MDL2 Assets", 9F),
                    Size = new Size(genislik, yukseklik),
                    Location = new Point(ClientSize.Width - sagdanKonum, 0),
                    Anchor = AnchorStyles.Top | AnchorStyles.Right,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Tema.Kart,
                    ForeColor = Color.FromArgb(241, 245, 249),
                    Cursor = Cursors.Hand,
                    TabStop = false
                };
                d.FlatAppearance.BorderSize = 0;
                d.FlatAppearance.MouseOverBackColor = uzerineGelince;
                d.FlatAppearance.MouseDownBackColor = uzerineGelince;
                d.Click += tikla;
                return d;
            }

            var kapat = Dugme("", genislik, Color.FromArgb(220, 38, 38), (s, e) => Close());
            var kucult = Dugme("", genislik * 2, Tema.Yuzey, (s, e) => WindowState = FormWindowState.Minimized);

            Controls.Add(kapat);
            Controls.Add(kucult);
            kapat.BringToFront();
            kucult.BringToFront();
        }

        private void flowLayoutPanel1_Paint(object sender, PaintEventArgs e)
        {

        }

        private void statusStrip1_ItemClicked(object sender, ToolStripItemClickedEventArgs e)
        {

        }

        private void SayfaYukle(UserControl sayfa)
        {
            // Önceki sayfa sadece ekrandan kaldırılır, silinmez (Dispose yok)
            panel1.Controls.Clear();

            sayfa.Dock = DockStyle.Fill;
            panel1.Controls.Add(sayfa);
            sayfa.BringToFront();
        }

        // Yalnızca görsel: açık sayfanın menü butonu Vurgu rengiyle gösterilir
        private void SeciliButonuIsaretle(object secili)
        {
            foreach (Button buton in new[] { button2, button3, button4, button5, button6 })
            {
                bool seciliMi = buton == secili;

                buton.BackColor = seciliMi ? Tema.Vurgu : Tema.Kart;
                buton.FlatAppearance.MouseOverBackColor = seciliMi ? Color.FromArgb(37, 99, 235) : Tema.Yuzey;
                buton.FlatAppearance.MouseDownBackColor = seciliMi ? Color.FromArgb(29, 78, 216) : Tema.Kenarlik;
            }
        }

        // Genel Bakış
        private void button2_Click(object sender, EventArgs e)
        {
            SeciliButonuIsaretle(sender);
            SayfaYukle(SayfaGetir(ref genelBakisSayfasi));
        }

        // Veri Girişi
        private void button3_Click(object sender, EventArgs e)
        {
            SeciliButonuIsaretle(sender);
            SayfaYukle(VeriGirisiGetir());
        }

        // Veri Girişi sayfası ilk kez gerekince oluşturulur ve olaylara bağlanır
        private VeriGİris VeriGirisiGetir()
        {
            if (veriGirisSayfasi == null)
            {
                veriGirisSayfasi = new VeriGİris();
                veriGirisSayfasi.AnalizTamamlandi += AnalizSonucunuAl;
                veriGirisSayfasi.ProjeSilindi += ProjeyiTemizle;
            }
            return veriGirisSayfasi;
        }

        // ---- Açılış ekranı için: sayfaları ekrana koymadan önceden oluşturur (önbellek aynı kalır) ----
        // Sayfa sayısı; açılış her adımda bir sayfa hazırlar
        public const int HazirlanacakSayfaSayisi = 5;

        // sira: 0 Veri Girişi, 1 Genel Bakış, 2 İstatistiksel Hesaplama, 3 Grafik ve Dağılım, 4 Raporlama
        public void SayfaHazirla(int sira)
        {
            switch (sira)
            {
                case 0: VeriGirisiGetir(); break;
                case 1: SayfaGetir(ref genelBakisSayfasi); break;
                case 2: SayfaGetir(ref hesaplamaSayfasi); break;
                case 3: SayfaGetir(ref grafikSayfasi); break;
                case 4: SayfaGetir(ref raporlamaSayfasi); break;
            }
        }

        // Açılış bitince doğrudan Veri Girişi sayfasını açar (düğmeye tıklanmış gibi)
        public void VeriGirisiniAc()
        {
            button3_Click(button3, EventArgs.Empty);
        }

        // İstatistiksel Hesaplama
        private void button4_Click(object sender, EventArgs e)
        {
            SeciliButonuIsaretle(sender);
            SayfaYukle(SayfaGetir(ref hesaplamaSayfasi));
        }

        // Grafik ve Dağılım
        private void button5_Click(object sender, EventArgs e)
        {
            SeciliButonuIsaretle(sender);
            SayfaYukle(SayfaGetir(ref grafikSayfasi));
        }

        // Raporlama
        private void button6_Click(object sender, EventArgs e)
        {
            SeciliButonuIsaretle(sender);
            SayfaYukle(SayfaGetir(ref raporlamaSayfasi));
        }

        // Sayfa ilk kez oluşturuluyorsa son analiz sonucu da gösterilir
        private T SayfaGetir<T>(ref T sayfa) where T : UserControl, new()
        {
            if (sayfa == null)
            {
                sayfa = new T();
                if (sonSonuc != null)
                    (sayfa as ISonucSayfasi)?.SonuclariGoster(sonSonuc);
            }
            return sayfa;
        }

        private IEnumerable<ISonucSayfasi> SonucSayfalari() =>
            new object[] { genelBakisSayfasi, hesaplamaSayfasi, grafikSayfasi, raporlamaSayfasi }
                .OfType<ISonucSayfasi>();

        // VeriGİris sayfasında analiz bitince çalışır
        private void AnalizSonucunuAl(AnalizSonucu sonuc)
        {
            // Genel Bakış daha önce açılmadıysa arka planda oluşturulur
            SayfaGetir(ref genelBakisSayfasi);
            sonSonuc = sonuc;

            // Sonuçlar yazılır ama sayfa değiştirilmez
            foreach (var sayfa in SonucSayfalari())
                sayfa.SonuclariGoster(sonuc);

            MessageBox.Show("Analiz tamamlandı.", "Bilgi",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ProjeyiTemizle()
        {
            sonSonuc = null;
            foreach (var sayfa in SonucSayfalari())
                sayfa.Temizle();
        }
    }
}