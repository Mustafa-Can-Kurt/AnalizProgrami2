using System;
using System.Drawing;
using System.Windows.Forms;

namespace AnalizProgrami2.Acilis
{
    // Kenarlıksız açılış penceresi: içinde yalnız AcilisEkrani bulunur.
    // Kapanırken Opacity 1 -> 0 yumuşakça düşer (solma), sonra pencere kapanır.
    public sealed class AcilisPenceresi : Form
    {
        // Karar: pencere 16:9 (960x540); açılış sahnesinin yerleşimi bu orana göre tasarlandı
        internal const int Genislik = 960;
        internal const int Yukseklik = 540;

        // Karar: solma süresi sabit (ms); kare sayısına değil geçen zamana bağlı, her makinede aynı sürer
        private const int SolmaSuresiMs = 450;
        private const int SolmaAraligiMs = 15;

        private readonly AcilisEkrani ekran;
        private Timer solmaZamanlayici;          // yalnız UI iş parçacığında kullanılır
        private DateTime solmaBaslangici;
        private Action solmaBitince;
        private bool solmaBasladi;

        public AcilisEkrani Ekran { get { return ekran; } }

        public AcilisPenceresi()
        {
            // Başlık çubuğu yok, görev çubuğunda görünmez, hep üstte değil
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = false;
            TopMost = false;
            BackColor = Tema.Zemin;
            ClientSize = new Size(Genislik, Yukseklik);
            DoubleBuffered = true;

            ekran = new AcilisEkrani { Dock = DockStyle.Fill };
            Controls.Add(ekran);
        }

        // Yumuşakça kaybolur, sonra kapanır ve bitince() çağrılır (null olabilir)
        public void SolarakKapat(Action bitince)
        {
            if (solmaBasladi) return;            // ikinci çağrı yok sayılır
            solmaBasladi = true;
            solmaBitince = bitince;

            if (IsDisposed) { Bitir(); return; }

            solmaBaslangici = DateTime.UtcNow;
            solmaZamanlayici = new Timer { Interval = SolmaAraligiMs };
            solmaZamanlayici.Tick += SolmaAdimi;
            solmaZamanlayici.Start();
        }

        private void SolmaAdimi(object gonderen, EventArgs e)
        {
            if (IsDisposed || solmaZamanlayici == null) return;   // dışarıdan kapatılmış olabilir
            double t = (DateTime.UtcNow - solmaBaslangici).TotalMilliseconds / SolmaSuresiMs;
            if (t >= 1.0)
            {
                solmaZamanlayici.Stop();
                Bitir();
                return;
            }
            // Yumuşak sönme: 1 - t^2 (başta yavaş, sonda hızlı)
            double kalan = 1.0 - t * t;
            Opacity = Math.Max(0.0, Math.Min(1.0, kalan));
        }

        // Dışarıdan kapanırsa (ör. Alt+F4) solma zamanlayıcısı da durdurulup yok edilir
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            ZamanlayiciyiYokEt();
            base.OnFormClosed(e);
        }

        private void ZamanlayiciyiYokEt()
        {
            if (solmaZamanlayici != null)
            {
                solmaZamanlayici.Stop();
                solmaZamanlayici.Tick -= SolmaAdimi;
                solmaZamanlayici.Dispose();
                solmaZamanlayici = null;
            }
        }

        private void Bitir()
        {
            ZamanlayiciyiYokEt();

            Action bitince = solmaBitince;
            solmaBitince = null;
            if (!IsDisposed) Close();
            if (bitince != null) bitince();
        }
    }
}
