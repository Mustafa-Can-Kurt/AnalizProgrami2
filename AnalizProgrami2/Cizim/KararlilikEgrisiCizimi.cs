using System;
using System.Linq;
using AnalizProgrami2.Hesap.Grafikler;

namespace AnalizProgrami2.Cizim
{
    // Kararlılık eğrisi çizimi (Istatistik_Formulleri.pdf madde 14):
    //   kümülatif ortalama m_t + son ortalama m_n etrafında ±2s/√t hata bandı.
    // Çizim hiç hesap yapmaz; seriler Hesap katmanındaki KararlilikEgrisiGrafigi'nden okunur.
    // Eğri banda girip yatay seyrediyorsa ortalama oturmuştur.
    internal sealed class KararlilikEgrisiCizimi : GrafikCizimi
    {
        public override GrafikTuru Tur { get { return GrafikTuru.KararlilikEgrisi; } }

        protected override void CizimiYap(ScottPlot.Plot plot, Palet p, AnalizSonucu s, bool isaretli)
        {
            const string baslik = "Kararlılık Eğrisi";

            if (s.Hesap == null)
            {
                Mesaj(plot, p, baslik, "Hesap yok");
                return;
            }
            if (!s.Hesap.Var<KararlilikEgrisiGrafigi>())
            {
                Mesaj(plot, p, baslik, "Hesap yok");
                return;
            }

            var g = s.Hesap.Bul<KararlilikEgrisiGrafigi>();
            var m = g.KumulatifOrtalama.Adres;
            if (m.Count < 2)
            {
                Mesaj(plot, p, baslik, "En az 2 ölçüm gerekir");
                return;
            }

            var alt = g.BantAlt.Adres;
            var ust = g.BantUst.Adres;
            bool bantVar = alt.Count == m.Count && ust.Count == m.Count;

            // Çizilecek bütün değerler (eksen kaydırma ve ölçeği hepsine bakar)
            var tum = m.ToList();
            if (bantVar) { tum.AddRange(alt); tum.AddRange(ust); }

            double k = Kaydirma(tum);
            var kayik = tum.Select(v => v - k).ToList();
            int us = Us(kayik);
            double bolen = Math.Pow(10, us);

            int n = m.Count;
            var sira = Sira(1, n);
            var y = Olcekle(m.Select(v => v - k), us);

            // Hata bandı: m_n ± 2s/√t (huni biçimi), eğrinin altında kalır
            if (bantVar)
            {
                var ya = Olcekle(alt.Select(v => v - k), us);
                var yu = Olcekle(ust.Select(v => v - k), us);
                var bant = plot.Add.FillY(sira, ya, yu);
                bant.FillColor = p.Referans.WithAlpha(.15);
                bant.LineColor = p.Referans.WithAlpha(.0);
                bant.LegendText = "mₙ ± 2s/√t";

                var ustCizgi = plot.Add.ScatterLine(sira, yu, p.Referans);
                ustCizgi.LineWidth = 1.2f;
                var altCizgi = plot.Add.ScatterLine(sira, ya, p.Referans);
                altCizgi.LineWidth = 1.2f;
            }

            // Son ortalama m_n: eğrinin yerleşmesi gereken değer
            double sonY = y[n - 1];
            var son = plot.Add.HorizontalLine(sonY, 1.5f, p.Sinir, ScottPlot.LinePattern.Dashed);
            son.LegendText = "mₙ = " + Katsayi(g.SonOrtalama);

            // Kümülatif ortalama eğrisi m_t (Egri ile aynı çizgi / işaret kuralı)
            var egri = plot.Add.Scatter(sira, y, p.Veri);
            bool yakin = isaretli && n <= IsaretSiniri;
            egri.LineWidth = n <= 1000 || yakin ? 1.8f : 1f;
            egri.MarkerSize = n <= 100 || yakin ? 5 : 0;
            egri.LegendText = "Kümülatif ortalama mₜ";

            Baslik(plot, baslik);
            double enKucuk = y.Min(), enBuyuk = y.Max();
            if (bantVar)
            {
                enKucuk = Math.Min(enKucuk, Olcekle(alt.Select(v => v - k), us).Min());
                enBuyuk = Math.Max(enBuyuk, Olcekle(ust.Select(v => v - k), us).Max());
            }
            SiraEksenleri(plot, 1, s.VeriSayisi, enKucuk, enBuyuk, DegerEkseni(s, k, us), false);
            YerEkseni(plot, s);
        }
    }
}
