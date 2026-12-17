using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AnalizProgrami2
{
    // Uygulamanın ortak renkleri. Designer dosyalarında da aynı değerler kullanılır.
    internal static class Tema
    {
        public static readonly Color Zemin = Color.FromArgb(26, 32, 44);          // sayfa arka planı
        public static readonly Color Kart = Color.FromArgb(36, 45, 61);           // panel, kart, kenar çubuğu
        public static readonly Color Yuzey = Color.FromArgb(46, 57, 76);          // karttaki kutu, giriş alanı, ikincil buton
        public static readonly Color Kenarlik = Color.FromArgb(61, 74, 96);       // ince çizgi, ızgara
        public static readonly Color Metin = Color.FromArgb(241, 245, 249);
        public static readonly Color MetinSoluk = Color.FromArgb(160, 174, 192);
        public static readonly Color Vurgu = Color.FromArgb(59, 130, 246);        // ana buton, seçili sayfa, değerler

        // ScottPlot grafikleri tasarımcıda renklendirilemediği için burada ayarlanır
        public static void GrafikUygula(ScottPlot.WinForms.FormsPlot grafik)
        {
            var plot = grafik.Plot;
            plot.FigureBackground.Color = ScottPlot.Color.FromColor(Kart);
            plot.DataBackground.Color = ScottPlot.Color.FromColor(Kart);
            plot.Axes.Color(ScottPlot.Color.FromColor(MetinSoluk));
            plot.Grid.MajorLineColor = ScottPlot.Color.FromColor(Kenarlik);
            grafik.BackColor = Kart;
            grafik.Refresh();
        }

        // GroupBox'ın açık renkli çerçevesi tasarımcıdan ayarlanamıyor;
        // üzeri boyanıp düz kart yapılır, varsa başlık yeniden yazılır
        public static void KartUygula(params GroupBox[] kutular)
        {
            foreach (var kutu in kutular)
            {
                kutu.Paint += (s, e) =>
                {
                    e.Graphics.Clear(kutu.BackColor);
                    TextRenderer.DrawText(e.Graphics, kutu.Text, kutu.Font, new Point(8, 1), kutu.ForeColor);
                };
            }
        }

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        public static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);

        // Kaydırma çubuklarını koyu yapar (DataGridView verilirse kendi çubukları)
        public static void KoyuKaydirmaCubugu(params Control[] kontroller)
        {
            var cubuklar = kontroller.SelectMany(k => k is DataGridView
                ? k.Controls.OfType<ScrollBar>().Cast<Control>()
                : new[] { k });

            foreach (var cubuk in cubuklar)
                cubuk.HandleCreated += (s, e) => SetWindowTheme(cubuk.Handle, "DarkMode_Explorer", null);
        }
    }
}
