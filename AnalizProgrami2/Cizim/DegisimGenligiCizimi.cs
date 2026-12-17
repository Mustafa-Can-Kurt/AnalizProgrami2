using System;
using System.Linq;
using AnalizProgrami2.Hesap;
using AnalizProgrami2.Hesap.Grafikler;

namespace AnalizProgrami2.Cizim
{
    // Değişim genliği grafiğinin çizimi: hareketli aralık (MR) grafiği.
    // Kaynak: Istatistik_Formulleri.pdf madde 15; Kararlılık algoritmaları.pdf bölüm 5.
    //   seri   : MRᵢ = |xᵢ − xᵢ₋₁|  (i = 2..n), her nokta kendi ölçümünün sırasına konur
    //   merkez : MR̄
    //   sınır  : UCL = 3,267·MR̄ ; UCL'yi aşan noktalar kırmızı halkayla işaretlenir
    // Çizim hiçbir hesap yapmaz: bütün sayılar DegisimGenligiGrafigi'nden okunur.
    internal sealed class DegisimGenligiCizimi : GrafikCizimi
    {
        private const string BaslikAdi = "Değişim Genliği";

        public override GrafikTuru Tur { get { return GrafikTuru.DegisimGenligi; } }

        protected override void CizimiYap(ScottPlot.Plot plot, Palet p, AnalizSonucu s, bool isaretli)
        {
            // Hesap katmanı yoksa ya da bu grafik hesaplanmadıysa çizilecek bir şey yoktur
            if (s.Hesap == null || !s.Hesap.Var<DegisimGenligiGrafigi>())
            {
                Mesaj(plot, p, BaslikAdi, "Hesap yok");
                return;
            }

            var g = s.Hesap.Bul<DegisimGenligiGrafigi>();
            var mr = g.MR.Adres;
            if (mr.Count < 1)
            {
                Mesaj(plot, p, BaslikAdi, "En az 2 ölçüm gerekli");
                return;
            }

            // Çok büyük/küçük sayılarda seri, merkez ve sınır aynı 10'un üssüne bölünür
            int us = Us(mr.Concat(new[] { g.UCL }));
            double bolen = Math.Pow(10, us);
            double[] y = Olcekle(mr, us);
            double merkez = g.MRBar / bolen;
            double ucl = g.UCL / bolen;

            // MRⱼ, (j+2). ölçümün sırasına (2..n) konur; tarih/satır etiketleri YerEkseni'nden gelir
            double[] x = Sira(2, y.Length);
            Egri(plot, p, x, y, isaretli);

            // Merkez çizgisi MR̄ ve üst kontrol sınırı
            var cizgi = plot.Add.HorizontalLine(merkez, 1.8f, p.Referans, ScottPlot.LinePattern.Solid);
            cizgi.LegendText = "MR̄ = " + Katsayi(g.MRBar);
            var sinir = plot.Add.HorizontalLine(ucl, 1.8f, p.Sinir, ScottPlot.LinePattern.Dashed);
            sinir.LegendText = "UCL = " + Katsayi(g.UCL);

            // Sınırı aşan noktalar
            var ihlal = g.IhlalSirasi.Adres;
            if (ihlal.Count > 0)
            {
                double[] ix = ihlal.Select(i => (double)i).ToArray();
                double[] iy = ihlal.Select(i => y[i - 2]).ToArray();
                var halka = plot.Add.Scatter(ix, iy, p.Sinir);
                halka.LineWidth = 0;
                halka.MarkerShape = ScottPlot.MarkerShape.OpenCircle;
                halka.MarkerSize = 12;
                halka.MarkerLineWidth = 2;
                halka.LegendText = "UCL'yi aşan (" + ihlal.Count + ")";
            }

            // Başlıkta genlik ölçüleri (R, A, göreli genlik); birim varsa sayının yanına yazılır
            string birim = string.IsNullOrWhiteSpace(s.KisaBirim) ? "" : " " + s.KisaBirim;
            string baslik = BaslikAdi + " (MR): R = " + Katsayi(g.R) + birim + ", A = " + Katsayi(g.A) + birim;
            if (g.GoreliGenlikYuzde.HasValue)
                baslik += "\nGöreli genlik " + Bicim.Yuzde(g.GoreliGenlikYuzde) + ", IQR = " + Katsayi(g.IQR) + birim;
            Baslik(plot, baslik);

            SiraEksenleri(plot, 2, Math.Max(2, s.VeriSayisi), 0, Math.Max(y.Max(), ucl),
                EksenAdi("Ardışık fark |xᵢ − xᵢ₋₁|", s, us), true);
            YerEkseni(plot, s);
        }
    }
}
