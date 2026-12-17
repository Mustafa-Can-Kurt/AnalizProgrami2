using System;
using System.Collections.Generic;
using AnalizProgrami2.Cizim;

namespace AnalizProgrami2
{
    // Beş grafiğin tek giriş noktası: Genel Bakış, Grafik ve Dağılım ile rapor buradan kullanır.
    // Hangi grafiğin nasıl çizildiğini bilmez; türe karşılık gelen çizim sınıfını (GrafikCizimi alt sınıfı)
    // bulur ve çok biçimli olarak çağırır.
    internal static class GrafikCizici
    {
        private static readonly IReadOnlyDictionary<GrafikTuru, GrafikCizimi> cizimler =
            new Dictionary<GrafikTuru, GrafikCizimi>
            {
                { GrafikTuru.Basiklik, new BasiklikCizimi() },
                { GrafikTuru.Carpiklik, new CarpiklikCizimi() },
                { GrafikTuru.SapmaEgrisi, new SapmaEgrisiCizimi() },
                { GrafikTuru.KararlilikEgrisi, new KararlilikEgrisiCizimi() },
                { GrafikTuru.DegisimGenligi, new DegisimGenligiCizimi() }
            };

        public static void Ciz(ScottPlot.Plot plot, GrafikTuru tur, AnalizSonucu s, bool koyu, bool isaretli = false)
        {
            cizimler[tur].Ciz(plot, s, koyu, isaretli);
        }

        // Rapor için beyaz zeminli PNG
        public static byte[] Png(GrafikTuru tur, AnalizSonucu s, int genislik, int yukseklik)
        {
            using (var plot = new ScottPlot.Plot())
            {
                // büyük (yüksek çözünürlüklü) resimlerde yazı ve çizgiler de büyüsün
                plot.ScaleFactor = Math.Max(1, Math.Min(genislik / 600.0, yukseklik / 360.0));
                Ciz(plot, tur, s, false);
                return plot.GetImageBytes(genislik, yukseklik, ScottPlot.ImageFormat.Png);
            }
        }
    }
}
