using System;
using System.Collections.Generic;
using System.Linq;
using AnalizProgrami2.Hesap.Grafikler;

namespace AnalizProgrami2.Cizim
{
    // Sapma eğrisinin çizimi (Istatistik_Formulleri.pdf madde 13; Kararlılık algoritmaları.pdf bölüm 3).
    //   - eᵢ = xᵢ − T noktaları; her noktadan merkez 0'a inen dikey çubuk (sapmanın büyüklüğü)
    //   - merkez çizgisi 0, kontrol sınırları ±3σ̂ (kesikli)
    //   - EWMA çizgisi ve ±L bandı (L = 3σ̂ √(λ/(2−λ)))
    //   - çalışma kuralı ihlali olan noktalar ayrıca işaretlenir
    // Bu sınıf hiç hesap yapmaz; bütün seriler SapmaEgrisiGrafigi'nden okunur.
    internal sealed class SapmaEgrisiCizimi : GrafikCizimi
    {
        public override GrafikTuru Tur { get { return GrafikTuru.SapmaEgrisi; } }

        protected override void CizimiYap(ScottPlot.Plot plot, Palet p, AnalizSonucu s, bool isaretli)
        {
            const string baslik = "Sapma Eğrisi";
            if (s.Hesap == null) { Mesaj(plot, p, baslik, "Hesap yok"); return; }
            if (!s.Hesap.Var<SapmaEgrisiGrafigi>()) { Mesaj(plot, p, baslik, "Hesap yok"); return; }

            var g = s.Hesap.Bul<SapmaEgrisiGrafigi>();
            IReadOnlyList<double> e = g.Sapma.Adres;
            if (e.Count < 2) { Mesaj(plot, p, baslik, "En az 2 ölçüm gerekli"); return; }

            // Çok büyük/küçük sayılarda 10'un üssüne bölünür (eksen adına yazılır)
            var olcekAdaylari = new List<double>(e);
            if (g.SinirVar) { olcekAdaylari.Add(g.UstSinir); olcekAdaylari.Add(g.AltSinir); }
            int us = Us(olcekAdaylari);
            double bolen = Math.Pow(10, us);

            double[] y = Olcekle(e, us);
            double[] ewma = Olcekle(g.EwmaSerisi.Adres, us);
            double[] sira = Sira(1, y.Length);

            // Bütün dikey çubuklar tek nesnedir; aralarındaki NaN noktalar çizgiyi koparır
            var dx = new double[y.Length * 3];
            var dy = new double[y.Length * 3];
            for (int i = 0; i < y.Length; i++)
            {
                dx[3 * i] = dx[3 * i + 1] = sira[i];
                dy[3 * i] = 0;
                dy[3 * i + 1] = y[i];
                dx[3 * i + 2] = dy[3 * i + 2] = double.NaN;
            }
            var cubuk = plot.Add.ScatterLine(dx, dy, p.Cubuk);
            cubuk.LineWidth = 1;

            // EWMA bandı ±L, çizgilerin altında kalsın diye önce eklenir
            double alt = y.Min(), ust = y.Max();
            alt = Math.Min(alt, ewma.Min());
            ust = Math.Max(ust, ewma.Max());
            if (g.SinirVar)
            {
                double l = g.EwmaSiniri / bolen;
                var bant = plot.Add.VerticalSpan(-l, l);
                bant.FillColor = p.Ikinci.WithAlpha(.10);
                bant.LineWidth = 0;
                bant.LegendText = "EWMA bandı ±L";
                alt = Math.Min(alt, -l);
                ust = Math.Max(ust, l);
            }

            // e noktaları (çizgi + işaret); legend adı sapma
            var egri = plot.Add.Scatter(sira, y, p.Veri);
            bool yakin = isaretli && y.Length <= IsaretSiniri;
            egri.LineWidth = y.Length <= 1000 || yakin ? 1.8f : 1f;
            egri.MarkerSize = y.Length <= 100 || yakin ? 6 : 0;
            egri.LegendText = "Sapma (x − T)";

            // İhlalli noktalar (kural 1, 2, 3, 4, 5) kırmızı işaretle
            var ihlal = g.Kurallar.IhlalliNokta;
            var ix = new List<double>();
            var iy = new List<double>();
            for (int i = 0; i < y.Length; i++)
                if (ihlal[i]) { ix.Add(sira[i]); iy.Add(y[i]); }
            if (ix.Count > 0 && ix.Count <= IsaretSiniri)
            {
                var isaret = plot.Add.Scatter(ix.ToArray(), iy.ToArray(), p.Sinir);
                isaret.LineWidth = 0;
                isaret.MarkerSize = 8;
                isaret.MarkerShape = ScottPlot.MarkerShape.OpenCircle;
                isaret.LegendText = "Kural ihlali";
            }

            // EWMA çizgisi
            var ew = plot.Add.Scatter(sira, ewma, p.Ikinci);
            ew.LineWidth = 2f;
            ew.MarkerSize = 0;
            ew.LegendText = "EWMA (λ = " + Katsayi(SapmaEgrisiGrafigi.Lambda) + ")";

            // Merkez 0 ve ±3σ̂
            var merkez = plot.Add.HorizontalLine(0, 1.5f, p.Referans, ScottPlot.LinePattern.Solid);
            merkez.LegendText = "Merkez (T)";
            if (g.SinirVar)
            {
                double u = g.UstSinir / bolen;
                var ustSinir = plot.Add.HorizontalLine(u, 1.5f, p.Sinir, ScottPlot.LinePattern.Dashed);
                ustSinir.LegendText = "±3σ̂";
                plot.Add.HorizontalLine(-u, 1.5f, p.Sinir, ScottPlot.LinePattern.Dashed);
                alt = Math.Min(alt, -u);
                ust = Math.Max(ust, u);
            }

            // Başlık: tüm veri göstergeleri (ē, OMS, T)
            Baslik(plot, baslik + "  (T = " + Katsayi(g.T) + ",  ē = " + Katsayi(g.OrtalamaSapma) +
                         ",  OMS = " + Katsayi(g.OrtalamaMutlakSapma) + ")");

            SiraEksenleri(plot, 1, s.VeriSayisi, alt, ust, EksenAdi("Sapma (x − T)", s, us), false);
            YerEkseni(plot, s);
        }
    }
}

