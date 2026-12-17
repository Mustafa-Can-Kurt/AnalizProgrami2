using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AnalizProgrami2.Hesap.Grafikler;

namespace AnalizProgrami2.Cizim
{
    // Çarpıklık grafiği: blok bazında G1 kontrol grafiği.
    // Kaynak: Kararlılık algoritmaları.pdf, "2. Çarpıklık katsayısı grafiğinin kararlılığı".
    // Merkez 0, sınırlar ±3·SE_G1(bs); tüm-veri G1 ve z lejantta. Çizim hiç hesap yapmaz:
    // her şey CarpiklikGrafigi'nden okunur (n < 16 ise blok yoktur, yalnızca mesaj ve tüm-veri G1 gösterilir).
    internal sealed class CarpiklikCizimi : GrafikCizimi
    {
        public override GrafikTuru Tur { get { return GrafikTuru.Carpiklik; } }

        protected override void CizimiYap(ScottPlot.Plot plot, Palet p, AnalizSonucu s, bool isaretli)
        {
            if (s.Hesap == null || !s.Hesap.Var<CarpiklikGrafigi>())
            {
                Mesaj(plot, p, Adlar.Grafik(Tur), "Hesap yok");
                return;
            }
            var g = s.Hesap.Bul<CarpiklikGrafigi>();

            // Blok testi için yeterli ölçüm yok: Mesaj + tüm-veri G1
            if (!g.BlokVar)
            {
                string metin = "Blok grafiği için en az 16 ölçüm gerekli (n = " + g.N + ").";
                if (g.G1Tum.HasValue)
                    metin += "\nTüm veri G1 = " + Katsayi(g.G1Tum) + (g.Z.HasValue ? "  (z = " + Katsayi(g.Z) + ")" : "");
                Mesaj(plot, p, "Çarpıklık katsayısı", metin);
                return;
            }

            IReadOnlyList<double> gb = g.BlokG1.Adres;
            int k = gb.Count;
            double sinir = g.Sinir.Value;

            // X: blok numarası 1..k; etiket bloğun ilk ölçümünün tarihi, yoksa satır aralığı
            var xs = Sira(1, k);
            var ys = gb.ToArray();

            // Merkez ve kontrol sınırları
            var merkez = plot.Add.HorizontalLine(0, 1.5f, p.Referans, ScottPlot.LinePattern.Solid);
            merkez.LegendText = "Merkez 0";
            var ust = plot.Add.HorizontalLine(sinir, 1.5f, p.Sinir, ScottPlot.LinePattern.Dashed);
            ust.LegendText = "±3·SE = " + Katsayi(sinir) + DisaridaMetni(ys, sinir);
            plot.Add.HorizontalLine(-sinir, 1.5f, p.Sinir, ScottPlot.LinePattern.Dashed);

            // Tüm-veri G1 çizgisi
            if (g.G1Tum.HasValue)
            {
                var tum = plot.Add.HorizontalLine(g.G1Tum.Value, 1.5f, p.Ikinci, ScottPlot.LinePattern.Dotted);
                tum.LegendText = "Tüm G1 = " + Katsayi(g.G1Tum)
                    + (g.Z.HasValue ? " (z=" + Katsayi(g.Z) + ")" : "");
            }

            // Blok G1 noktaları
            var egri = plot.Add.Scatter(xs, ys, p.Veri);
            egri.LineWidth = 1.8f;
            egri.MarkerSize = 8;

            // Sınır dışına çıkan bloklar kırmızı vurgulanır
            var dx = new List<double>();
            var dy = new List<double>();
            for (int i = 0; i < k; i++)
                if (Math.Abs(ys[i]) > sinir) { dx.Add(xs[i]); dy.Add(ys[i]); }
            if (dx.Count > 0)
            {
                var disari = plot.Add.Scatter(dx.ToArray(), dy.ToArray(), p.Sinir);
                disari.LineStyle.IsVisible = false;
                disari.MarkerSize = 12;
            }

            // Eksen sınırları: noktalar, sınırlar ve tüm-veri G1 görünsün
            double alt = Math.Min(ys.Min(), -sinir), ustY = Math.Max(ys.Max(), sinir);
            if (g.G1Tum.HasValue) { alt = Math.Min(alt, g.G1Tum.Value); ustY = Math.Max(ustY, g.G1Tum.Value); }

            Baslik(plot, "Çarpıklık katsayısı G1" + (g.G1Tum.HasValue ? " = " + Katsayi(g.G1Tum) : "")
                + "   SE(n) = " + Katsayi(g.SeTum));
            SiraEksenleri(plot, 1, k, alt, ustY, "G1 (blok)", false);
            plot.Axes.Bottom.Label.Text = BlokEksenAdi(s);
            plot.Axes.Right.MinimumSize = 34;

            // X ekseni: her bloğun başlangıç etiketi
            var etiket = new string[k];
            for (int b = 0; b < k; b++)
                etiket[b] = BlokEtiketi(s, (int)g.BlokBaslangic.Adres[b], (int)g.BlokBitis.Adres[b]);
            plot.Axes.Bottom.TickGenerator = new ScottPlot.TickGenerators.NumericAutomatic
            {
                IntegerTicksOnly = true,
                LabelFormatter = konum =>
                {
                    double sira = Math.Round(konum);
                    if (!(sira >= 1 && sira <= k && Math.Abs(konum - sira) < 1e-6)) return string.Empty;
                    return etiket[(int)sira - 1];
                }
            };
        }

        // Sınır dışı blok sayısı lejant metnine eklenir (ayrı lejant girdisi dar görüntüde sığmıyor);
        // bloklar ayrıca kırmızı işaretle de vurgulanır
        private static string DisaridaMetni(double[] ys, double sinir)
        {
            int say = ys.Count(v => Math.Abs(v) > sinir);
            return say == 0 ? "" : " (" + say + " blok dışarıda)";
        }

        // Tarih varsa blok başlangıç tarihi, yoksa "ilk–son" satır / sütun aralığı
        private static string BlokEtiketi(AnalizSonucu s, int ilk, int son)
        {
            int n = s.VeriSayisi;
            var tarihler = s.Tarihler != null && s.Tarihler.Count == n ? s.Tarihler : null;
            if (tarihler != null && ilk < n && tarihler[ilk].HasValue)
            {
                bool saatli = tarihler[ilk].Value.TimeOfDay != TimeSpan.Zero;
                return tarihler[ilk].Value.ToString(saatli ? "dd.MM.yyyy'\n'HH:mm" : "dd.MM.yyyy", CultureInfo.InvariantCulture);
            }
            var e = s.Etiketler;
            string a = e != null && ilk < e.Count ? e[ilk] : (ilk + 1).ToString();
            string b = e != null && son < e.Count ? e[son] : (son + 1).ToString();
            return Kisalt(a, 10) + "–\n" + Kisalt(b, 10);
        }

        private static string BlokEksenAdi(AnalizSonucu s)
        {
            int n = s.VeriSayisi;
            bool tarihli = s.Tarihler != null && s.Tarihler.Count == n && s.Tarihler.Any(d => d.HasValue);
            if (tarihli) return "Blok başlangıç tarihi";
            return s.SatirSecimi ? "Blok (sütun aralığı)" : "Blok (satır aralığı)";
        }
    }
}
