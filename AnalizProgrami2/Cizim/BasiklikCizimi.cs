using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AnalizProgrami2.Hesap.Grafikler;

namespace AnalizProgrami2.Cizim
{
    // Basıklık katsayısı grafiğinin çizimi: blok bazında G2 kontrol grafiği.
    // Kaynak: Kararlılık algoritmaları.pdf "1. Basıklık katsayısı grafiğinin kararlılığı".
    //   - Her nokta bir bloğun G2 değeri; merkez çizgisi 0; kontrol sınırları ±3·SE_G2(bs).
    //   - Tüm verinin G2 değeri ve z = G2 / SE_G2(n) lejantta gösterilir.
    // Bu sınıf HİÇ hesap yapmaz; değerleri BasiklikGrafigi'nden (s.Hesap.Bul) okur.
    // Blok sayısı en çok 6 olduğundan sürüklenebilir pencere gerekmez.
    internal sealed class BasiklikCizimi : GrafikCizimi
    {
        public override GrafikTuru Tur { get { return GrafikTuru.Basiklik; } }

        protected override void CizimiYap(ScottPlot.Plot plot, Palet p, AnalizSonucu s, bool isaretli)
        {
            if (s.Hesap == null || !s.Hesap.Var<BasiklikGrafigi>())
            {
                Mesaj(plot, p, Adlar.Grafik(Tur), "Hesap yok");
                return;
            }
            BasiklikGrafigi g = s.Hesap.Bul<BasiklikGrafigi>();

            // ---- Blok yoksa (n < 16): yalnızca tüm-veri G2 yazılır ----
            if (!g.BlokVar)
            {
                string tum = g.TumG2.HasValue
                    ? "Tüm veri G2 = " + Katsayi(g.TumG2) + (g.TumZ.HasValue ? "  (z = " + Katsayi(g.TumZ) + ")" : "")
                    : "G2 hesaplanamadı (en az 4 ölçüm gerekli)";
                Mesaj(plot, p, "Basıklık katsayısı", "Blok grafiği için en az 16 ölçüm gerekli\n" + tum);
                return;
            }

            IReadOnlyList<double> blokG2 = g.BlokG2.Adres;
            int k = blokG2.Count;
            double sinir = g.SinirDeger ?? 0;
            double merkez = BasiklikGrafigi.Merkez;

            // X konumları 1..k blok sırasıdır
            double[] xs = Sira(1, k);
            double[] ys = blokG2.ToArray();

            // Sınır dışındaki bloklar ayrıca kırmızı işaretlenir
            var disX = new List<double>();
            var disY = new List<double>();
            for (int b = 0; b < k; b++)
                if (Math.Abs(ys[b] - merkez) > sinir)
                {
                    disX.Add(xs[b]);
                    disY.Add(ys[b]);
                }

            // Merkez ve sınır çizgileri (lejantta tek kayıt)
            var orta = plot.Add.HorizontalLine(merkez, 1.5f, p.Referans);
            orta.LegendText = "Merkez 0";

            var ust = plot.Add.HorizontalLine(merkez + sinir, 1.5f, p.Sinir);
            ust.LinePattern = ScottPlot.LinePattern.Dashed;
            ust.LegendText = "±3·SE = ±" + Katsayi(sinir);
            var alt = plot.Add.HorizontalLine(merkez - sinir, 1.5f, p.Sinir);
            alt.LinePattern = ScottPlot.LinePattern.Dashed;

            // Tüm verinin G2 değeri (kesikli çizgi); z lejantta yazar
            if (g.TumG2.HasValue)
            {
                var tumCizgi = plot.Add.HorizontalLine(g.TumG2.Value, 1.5f, p.Ikinci);
                tumCizgi.LinePattern = ScottPlot.LinePattern.Dotted;
                tumCizgi.LegendText = "Tüm veri G2 = " + Katsayi(g.TumG2);
            }

            // Blok G2 noktaları
            var seri = plot.Add.Scatter(xs, ys, p.Veri);
            seri.LineWidth = 1.8f;
            seri.MarkerSize = 8;
            // Karar: mavi çizgi blok G2 serisidir (eksen adı açıklar); dar görüntüde lejant kesilmesin diye lejanta yazılmaz

            if (disX.Count > 0)
            {
                var ihlal = plot.Add.Scatter(disX.ToArray(), disY.ToArray(), p.Sinir);
                ihlal.LineWidth = 0;
                ihlal.MarkerSize = 11;
                ihlal.LegendText = "Sınır dışı";
            }

            Baslik(plot, "Basıklık katsayısı: G2 = " + Katsayi(g.TumG2) + (g.TumZ.HasValue ? "  (z = " + Katsayi(g.TumZ) + ")" : ""));
            BlokEtiketleri(plot, s, g);
            plot.YLabel("G2 (fazla basıklık)");

            // Y aralığı: sınırlar, noktalar ve tüm-veri G2 görünsün
            double enKucuk = Math.Min(merkez - sinir, ys.Min());
            double enBuyuk = Math.Max(merkez + sinir, ys.Max());
            if (g.TumG2.HasValue)
            {
                enKucuk = Math.Min(enKucuk, g.TumG2.Value);
                enBuyuk = Math.Max(enBuyuk, g.TumG2.Value);
            }
            Genislet(ref enKucuk, ref enBuyuk);
            double pay = (enBuyuk - enKucuk) * 0.08;
            plot.Axes.SetLimits(0.5, k + 0.5, enKucuk - pay, enBuyuk + pay);
            Lejant(plot);
        }

        // X ekseni: her blok için başlangıç tarihi (tarih sütunu varsa) ve ölçüm aralığı
        private static void BlokEtiketleri(ScottPlot.Plot plot, AnalizSonucu s, BasiklikGrafigi g)
        {
            IReadOnlyList<double> bas = g.BlokBaslangic.Adres;
            int n = s.VeriSayisi;
            var tarihler = s.Tarihler != null && s.Tarihler.Count == n ? s.Tarihler : null;
            bool saatli = tarihler != null && tarihler.Any(d => d.HasValue && d.Value.TimeOfDay != TimeSpan.Zero);
            bool hepsiTarihli = tarihler != null;

            var uretec = new ScottPlot.TickGenerators.NumericManual();
            for (int b = 0; b < bas.Count; b++)
            {
                int ilk = (int)bas[b];
                int son = ilk + g.Bs - 1;
                string aralik = (ilk + 1) + "–" + (son + 1);
                string etiket = aralik;
                if (tarihler != null && tarihler[ilk].HasValue)
                {
                    // saat alt satıra; ölçüm aralığı en alta
                    string gun = tarihler[ilk].Value.ToString(saatli ? "dd.MM.yyyy'\n'HH:mm" : "dd.MM.yyyy",
                        CultureInfo.InvariantCulture);
                    etiket = gun + "\n(" + aralik + ")";
                }
                else if (hepsiTarihli)
                {
                    etiket = "Satır " + aralik;
                }
                uretec.AddMajor(b + 1, etiket);
            }
            plot.Axes.Bottom.TickGenerator = uretec;
            plot.XLabel(tarihler != null ? "Blok başlangıç tarihi (ölçüm sırası), k = " + g.K + ", bs = " + g.Bs : "Blok (ölçüm sırası aralığı), k = " + g.K + ", bs = " + g.Bs);
            // en sağdaki etiketin yarısı veri alanından taşar; kesilmesin diye sağda yer bırakılır
            plot.Axes.Right.MinimumSize = tarihler != null ? 34 : 18;
        }
    }
}
