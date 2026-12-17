using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using AnalizProgrami2.Veri;

namespace AnalizProgrami2.Acilis
{
    // Açılış sahnesi (GDI+ ile düz tema renkleri: dört grafik kartı + başlık) + özel çizimli
    // ilerleme çubuğu (yüzde yazısı YOK) + durum metni.
    // Durağan sahne (grafikler: AcilisEkrani.Grafikler.cs) boyut değişince bir kez bitmap'e çizilir.
    public sealed partial class AcilisEkrani : UserControl
    {
        // ---- Sahne üzerindeki yerleşim (sahne genişliği/yüksekliği oranları) ----
        private const double CubukSol = 0.34, CubukSag = 0.66, CubukMerkezY = 0.847, CubukYuksek = 0.028;
        private const double DurumMerkezY = 0.804;

        // Karar: durağan sahne AkilliIsaretci ile tutulur; tek sahibi bu ekrandır, Dispose'ta bırakılır
        private AkilliIsaretci<Bitmap> sahne;
        private Size sahneBoyutu = Size.Empty;

        // Boyuta bağlı çizim araçları önbelleği: yalnız boyut değişince yenilenir
        private int aracBoyutu = -1;               // r.Height'e göre üretildi
        private Font durumFont;
        private readonly SolidBrush durumFircasi = new SolidBrush(Tema.MetinSoluk);
        private readonly SolidBrush yuvaFircasi = new SolidBrush(Tema.Yuzey);
        private readonly SolidBrush dolguFircasi = new SolidBrush(Tema.Vurgu);
        private readonly Pen cubukKenari = new Pen(Tema.Kenarlik, 1f);
        private readonly StringFormat ortaBicim = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        private readonly Timer zamanlayici = new Timer { Interval = 16 };
        private double hedef;                      // 0..1 istenen ilerleme
        private double gorunen;                    // 0..1 çizilen (yumuşakça hedefe yaklaşır)
        private bool dolduruldu;                   // olay bir kez tetiklensin
        private string durum = "";

        public event EventHandler Dolduruldu;

        public AcilisEkrani()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            DoubleBuffered = true;
            BackColor = Tema.Zemin;

            zamanlayici.Tick += (s, e) => Adimla();
        }

        // 0..1 HEDEF; çubuk bu değere yumuşakça yaklaşır
        public double Ilerleme
        {
            get { return hedef; }
            set
            {
                hedef = Math.Max(0, Math.Min(1, value));
                if (!DesignMode && gorunen < hedef) zamanlayici.Start();
                else if (gorunen > hedef) { gorunen = hedef; Invalidate(); }   // geri gitmeye yumuşatma yok
            }
        }

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Durum
        {
            get { return durum; }
            set { value = value ?? ""; if (value != durum) { durum = value; Invalidate(); } }
        }

        // Görünen çubuk %100'e ulaştı mı (animasyon bitti)
        public bool CubukDoldu
        {
            get { return gorunen >= 1.0; }
        }

        // ---- Animasyon ----
        private void Adimla()
        {
            // Yumuşak ama sonlu: oransal yaklaşım + en az adım, böylece hedef kesin yakalanır
            double fark = hedef - gorunen;
            if (fark > 0)
            {
                double adim = Math.Max(fark * 0.09, 0.0035);
                gorunen = adim >= fark ? hedef : gorunen + adim;
            }
            if (gorunen >= hedef)
            {
                gorunen = hedef;
                zamanlayici.Stop();
            }
            Invalidate();

            if (gorunen >= 1.0 && !dolduruldu)
            {
                dolduruldu = true;
                var olay = Dolduruldu;
                if (olay != null) olay(this, EventArgs.Empty);
            }
        }

        // ---- Çizim ----
        // Sahnenin kontrol içindeki yeri (pencerenin en/boy oranıyla sığdırılmış, ortalanmış)
        private Rectangle SahneAlani()
        {
            var alan = ClientRectangle;
            if (alan.Width <= 0 || alan.Height <= 0) return alan;
            double oran = Math.Min((double)alan.Width / AcilisPenceresi.Genislik,
                                   (double)alan.Height / AcilisPenceresi.Yukseklik);
            int w = (int)Math.Round(AcilisPenceresi.Genislik * oran), h = (int)Math.Round(AcilisPenceresi.Yukseklik * oran);
            return new Rectangle(alan.X + (alan.Width - w) / 2, alan.Y + (alan.Height - h) / 2, w, h);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Zemin OnPaint'te tek seferde çizilir (titreme olmasın)
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Tema.Zemin);
            var r = SahneAlani();
            if (r.Width < 2 || r.Height < 2) return;

            // Sahne yalnız boyut değişince yeniden çizilir (çubuk animasyonu her karede onu kopyalar)
            if (sahne == null || !sahne.Gecerli || sahneBoyutu != r.Size)
            {
                if (sahne != null) sahne.Dispose();
                sahne = AkilliIsaretci<Bitmap>.Olustur(SahneCiz(r.Size));
                sahneBoyutu = r.Size;
            }
            g.DrawImage(sahne.Adres, new Rectangle(r.Location, r.Size));

            AraclariHazirla(r.Height);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

            DurumMetniCiz(g, r);
            CubukCiz(g, r);
        }

        // Boyuta bağlı Font yalnız yükseklik değişince yenilenir (her karede yaratılmaz)
        private void AraclariHazirla(int yukseklik)
        {
            if (aracBoyutu == yukseklik) return;
            aracBoyutu = yukseklik;
            if (durumFont != null) durumFont.Dispose();
            durumFont = new Font("Segoe UI", Math.Max(10f, yukseklik * 0.026f), FontStyle.Regular, GraphicsUnit.Pixel);
        }

        private void DurumMetniCiz(Graphics g, Rectangle r)
        {
            if (string.IsNullOrEmpty(durum)) return;
            float px = durumFont.Size;
            var kutu = new RectangleF(r.X + r.Width * (float)CubukSol, r.Y + r.Height * (float)DurumMerkezY - px,
                                      r.Width * (float)(CubukSag - CubukSol), px * 2);
            g.DrawString(durum, durumFont, durumFircasi, kutu, ortaBicim);
        }

        private static GraphicsPath HapYolu(RectangleF k)
        {
            var y = new GraphicsPath();
            float d = k.Height;                       // uçlar tam yarım daire
            if (k.Width < d) d = Math.Max(1f, k.Width);
            y.AddArc(k.X, k.Y, d, k.Height, 90, 180);
            y.AddArc(k.Right - d, k.Y, d, k.Height, 270, 180);
            y.CloseFigure();
            return y;
        }

        private void CubukCiz(Graphics g, Rectangle r)
        {
            float cx = r.X + r.Width * (float)CubukSol;
            float cw = r.Width * (float)(CubukSag - CubukSol);
            float ch = Math.Max(10f, r.Height * (float)CubukYuksek);
            float cy = r.Y + r.Height * (float)CubukMerkezY - ch / 2f;
            var cubuk = new RectangleF(cx, cy, cw, ch);

            // Çubuk yuvası: düz iç + ince kenar
            using (var yol = HapYolu(cubuk))
            {
                g.FillPath(yuvaFircasi, yol);
                g.DrawPath(cubukKenari, yol);
            }

            // Dolgu: görünen oranla soldan sağa (yüzde yazısı YOK)
            float ic = Math.Max(2f, ch * 0.16f);
            var alan = new RectangleF(cx + ic, cy + ic, cw - 2 * ic, ch - 2 * ic);
            float dolgu = alan.Width * (float)gorunen;
            if (gorunen <= 0 || dolgu < 1f) return;
            dolgu = Math.Max(dolgu, alan.Height);          // en az tam yuvarlak uç görünsün
            dolgu = Math.Min(dolgu, alan.Width);

            using (var yol = HapYolu(new RectangleF(alan.X, alan.Y, dolgu, alan.Height)))
                g.FillPath(dolguFircasi, yol);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                zamanlayici.Stop();
                zamanlayici.Dispose();
                if (sahne != null) { sahne.Dispose(); sahne = null; }   // son sahip: Bitmap serbest kalır
                if (durumFont != null) durumFont.Dispose();
                durumFircasi.Dispose(); yuvaFircasi.Dispose(); dolguFircasi.Dispose(); cubukKenari.Dispose();
                ortaBicim.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
