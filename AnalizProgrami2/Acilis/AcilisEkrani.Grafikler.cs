using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace AnalizProgrami2.Acilis
{
    // Açılış sahnesinin durağan kısmı: dört süs grafiği ve başlık (düz renkler; gradyan ve parlama yok).
    // Buradaki sayılar yalnız görünüm içindir, hesap sonucu değildir.
    public sealed partial class AcilisEkrani
    {
        private static readonly Color Dolgu = Color.FromArgb(49, 92, 163);       // histogram ve alan dolgusu
        private static readonly Color IkinciSeri = Color.FromArgb(245, 158, 11);
        private static readonly Color UcuncuSeri = Color.FromArgb(52, 211, 153);

        private static Bitmap SahneCiz(Size boyut)
        {
            var bitmap = new Bitmap(boyut.Width, boyut.Height, PixelFormat.Format32bppPArgb);
            float w = boyut.Width, h = boyut.Height;
            float s = h / 540f;                        // çizgi/nokta ölçeği (tasarım yüksekliği 540)

            using (var g = Graphics.FromImage(bitmap))
            using (var yaziFont = new Font("Segoe UI", Math.Max(7f, h * 0.020f), FontStyle.Regular, GraphicsUnit.Pixel))
            {
                g.Clear(Tema.Zemin);
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                NormalEgrisiCiz(g, new RectangleF(w * 0.025f, h * 0.07f, w * 0.275f, h * 0.40f), yaziFont, s);
                SacilimCiz(g, new RectangleF(w * 0.70f, h * 0.07f, w * 0.275f, h * 0.40f), yaziFont, s);
                HistogramCiz(g, new RectangleF(w * 0.025f, h * 0.53f, w * 0.275f, h * 0.40f), yaziFont, s);
                CokluCizgiCiz(g, new RectangleF(w * 0.70f, h * 0.53f, w * 0.275f, h * 0.40f), yaziFont, s);
                BaslikCiz(g, w, h);
            }
            return bitmap;
        }

        // Başlık, soldaki ve sağdaki kartların arasına sığana kadar küçültülür
        private static void BaslikCiz(Graphics g, float w, float h)
        {
            const string baslik = "ANALİZ PROGRAMI";
            float px = Math.Max(10f, h * 0.075f);
            float enGenis = w * 0.36f;

            float olculen;
            using (var deneme = new Font("Segoe UI", px, FontStyle.Bold, GraphicsUnit.Pixel))
                olculen = g.MeasureString(baslik, deneme).Width;
            if (olculen > enGenis) px *= enGenis / olculen;

            using (var font = new Font("Segoe UI", px, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var firca = new SolidBrush(Tema.Metin))
            using (var bicim = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString(baslik, font, firca, new RectangleF(0, h * 0.40f, w, h * 0.20f), bicim);
        }

        // Kart + ızgara + eksenler + eksen yazıları; veri koordinatını piksele çeviren işlevi döndürür
        private static Func<double, double, PointF> EksenCiz(Graphics g, RectangleF kart, Font font, float s,
            double xMin, double xMax, double[] xIsaretleri, string[] xYazilari,
            double yMax, double[] yIsaretleri, string[] yYazilari)
        {
            var k = Rectangle.Round(kart);
            var alan = RectangleF.FromLTRB(k.Left + 32 * s, k.Top + 12 * s, k.Right - 14 * s, k.Bottom - 24 * s);
            Func<double, double, PointF> nokta = (x, y) => new PointF(
                (float)(alan.Left + (x - xMin) / (xMax - xMin) * alan.Width),
                (float)(alan.Bottom - y / yMax * alan.Height));

            g.SmoothingMode = SmoothingMode.None;      // yatay/dikey çizgiler keskin kalsın
            using (var zemin = new SolidBrush(Tema.Kart))
            using (var cizgi = new Pen(Tema.Kenarlik, 1f))
            using (var yazi = new SolidBrush(Tema.MetinSoluk))
            using (var sagda = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center })
            using (var ortada = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near })
            {
                g.FillRectangle(zemin, k);
                g.DrawRectangle(cizgi, k.X, k.Y, k.Width - 1, k.Height - 1);

                for (int i = 0; i < yIsaretleri.Length; i++)
                {
                    float y = nokta(xMin, yIsaretleri[i]).Y;
                    g.DrawLine(cizgi, alan.Left - 3 * s, y, alan.Right, y);
                    g.DrawString(yYazilari[i], font, yazi,
                        new RectangleF(k.Left, y - font.Size, alan.Left - k.Left - 4 * s, font.Size * 2), sagda);
                }
                for (int i = 0; i < xIsaretleri.Length; i++)
                {
                    float x = nokta(xIsaretleri[i], 0).X;
                    g.DrawLine(cizgi, x, alan.Top, x, alan.Bottom + 3 * s);
                    g.DrawString(xYazilari[i], font, yazi,
                        new RectangleF(x - font.Size * 2, alan.Bottom + 4 * s, font.Size * 4, font.Size * 1.8f), ortada);
                }
                g.DrawLine(cizgi, alan.Left, alan.Top, alan.Left, alan.Bottom);
                g.DrawLine(cizgi, alan.Left, alan.Bottom, alan.Right, alan.Bottom);
            }
            g.SmoothingMode = SmoothingMode.AntiAlias;
            return nokta;
        }

        private static string[] Yazilar(double[] degerler)
        {
            return Array.ConvertAll(degerler, d => d.ToString());
        }

        private static void NoktaCiz(Graphics g, Brush firca, PointF p, float yaricap)
        {
            g.FillEllipse(firca, p.X - yaricap, p.Y - yaricap, 2 * yaricap, 2 * yaricap);
        }

        // Sol üst: normal dağılım eğrisi
        private static void NormalEgrisiCiz(Graphics g, RectangleF kart, Font font, float s)
        {
            var nokta = EksenCiz(g, kart, font, s,
                -3, 3, new double[] { -2, -1, 0, 1, 2 }, new[] { "-2σ", "-1σ", "μ", "1σ", "2σ" },
                1.08, new[] { 0, 0.2, 0.4, 0.6, 0.8, 1.0 }, new[] { "0", "0.2", "0.4", "0.6", "0.8", "1.0" });

            var egri = new PointF[121];
            for (int i = 0; i < egri.Length; i++)
            {
                double x = -3 + i * 0.05;
                egri[i] = nokta(x, Math.Exp(-x * x / 2));
            }

            using (var yol = new GraphicsPath())
            using (var dolgu = new SolidBrush(Dolgu))
            using (var kesik = new Pen(Tema.MetinSoluk, 1f) { DashStyle = DashStyle.Dash })
            using (var kalem = new Pen(Tema.Vurgu, 2.5f * s))
            {
                yol.AddLines(egri);
                yol.AddLine(nokta(3, 0), nokta(-3, 0));
                yol.CloseFigure();
                g.FillPath(dolgu, yol);
                for (int x = -2; x <= 2; x++) g.DrawLine(kesik, nokta(x, 0), nokta(x, Math.Exp(-x * x / 2.0)));
                g.DrawLines(kalem, egri);
            }
        }

        // Sağ üst: saçılım noktaları + regresyon doğrusu
        private static void SacilimCiz(Graphics g, RectangleF kart, Font font, float s)
        {
            var isaretler = new double[] { 0, 5, 10, 15, 20, 25, 30 };
            var nokta = EksenCiz(g, kart, font, s,
                0, 31, isaretler, Yazilar(isaretler), 31, isaretler, Yazilar(isaretler));

            double[,] veri =
            {
                { 1.5, 3.3 }, { 3.6, 7.3 }, { 5.2, 8.3 }, { 8, 6.6 }, { 8, 12 }, { 9.2, 8.9 }, { 9.3, 11.1 },
                { 10, 7.7 }, { 11.3, 9.8 }, { 11.4, 17 }, { 12.6, 14.5 }, { 12.7, 15.8 }, { 13.6, 15.2 },
                { 13.7, 14.1 }, { 15.1, 12.3 }, { 16.9, 13.4 }, { 18.2, 20 }, { 18.4, 16 }, { 19.9, 18.6 },
                { 21, 21.9 }, { 22.6, 16.9 }, { 25, 21.4 }, { 30, 24 }
            };

            using (var kalem = new Pen(Tema.Vurgu, 2.5f * s))
            using (var firca = new SolidBrush(Tema.Vurgu))
            using (var yazi = new SolidBrush(Tema.MetinSoluk))
            {
                g.DrawLine(kalem, nokta(1.5, 4.2), nokta(30, 25.8));
                for (int i = 0; i < veri.GetLength(0); i++)
                    NoktaCiz(g, firca, nokta(veri[i, 0], veri[i, 1]), 3.2f * s);
                var p = nokta(21, 29.5);
                g.DrawString("R² = 0.89", font, yazi, p.X, p.Y);
            }
        }

        // Sol alt: histogram + eğri
        private static void HistogramCiz(Graphics g, RectangleF kart, Font font, float s)
        {
            var isaretler = new double[] { 0, 10, 20, 30, 40, 50, 60 };
            var nokta = EksenCiz(g, kart, font, s,
                -2, 62, isaretler, Yazilar(isaretler), 62, isaretler, Yazilar(isaretler));

            double[] sutunlar = { 1, 2, 6, 10, 21, 35, 56, 38, 45, 25, 12, 14, 4, 6, 1, 1 };
            double[,] egriVerisi =
            {
                { 1, 2 }, { 7, 4.5 }, { 12, 11 }, { 18, 29 }, { 23, 43 }, { 26, 46 }, { 30, 42 },
                { 34, 31 }, { 39, 18 }, { 45, 9 }, { 51, 4 }, { 59, 1.8 }
            };
            var egri = new PointF[egriVerisi.GetLength(0)];
            for (int i = 0; i < egri.Length; i++) egri[i] = nokta(egriVerisi[i, 0], egriVerisi[i, 1]);

            using (var dolgu = new SolidBrush(Dolgu))
            using (var kalem = new Pen(Tema.Vurgu, 2.5f * s))
            {
                for (int i = 0; i < sutunlar.Length; i++)
                {
                    double x = 1.8 + i * 3.7;
                    var sol = nokta(x - 1.4, sutunlar[i]);
                    var sag = nokta(x + 1.4, 0);
                    g.FillRectangle(dolgu, sol.X, sol.Y, sag.X - sol.X, sag.Y - sol.Y);
                }
                g.DrawCurve(kalem, egri, 0.4f);
            }
        }

        // Sağ alt: üç çoklu çizgi (işaretçili)
        private static void CokluCizgiCiz(Graphics g, RectangleF kart, Font font, float s)
        {
            var xler = new double[] { 0, 5, 10, 15, 20, 25, 30 };
            var yler = new double[] { 0, 10, 20, 30, 40, 50, 60 };
            var nokta = EksenCiz(g, kart, font, s,
                -2, 32, xler, Yazilar(xler), 62, yler, Yazilar(yler));

            double[][] seriler =
            {
                new double[] { 14, 23, 17, 25, 40, 38, 51 },
                new double[] { 10, 15, 27, 25, 35, 35, 44 },
                new double[] { 6, 12, 10, 16, 25, 23, 32 }
            };
            Color[] renkler = { Tema.Vurgu, IkinciSeri, UcuncuSeri };

            for (int k = 0; k < seriler.Length; k++)
            {
                var cizgi = new PointF[xler.Length];
                for (int i = 0; i < cizgi.Length; i++) cizgi[i] = nokta(xler[i], seriler[k][i]);

                using (var kalem = new Pen(renkler[k], 2f * s))
                using (var firca = new SolidBrush(renkler[k]))
                {
                    g.DrawLines(kalem, cizgi);
                    foreach (var p in cizgi) NoktaCiz(g, firca, p, 3.2f * s);
                }
            }
        }
    }
}
