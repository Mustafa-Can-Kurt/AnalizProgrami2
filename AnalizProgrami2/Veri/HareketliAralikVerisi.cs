using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace AnalizProgrami2.Veri
{
    // Hareketli aralık (I-MR) verisi: MRi = |xi − xi−1|, MR̄ = ortalama(MR), σ̂ = MR̄ / 1,128.
    // Kısa dönem sigma; kontrol sınırları uzun dönem s ile değil σ̂ ile kurulur, böylece kayma
    // sınırları genişletip kendini gizleyemez (Kararlılık algoritmaları.pdf, "Temel istatistikler").
    // Bir kez hesaplanır, Sapma/Kararlılık/Değişim grafikleri ve SPC adımları aynı nesneyi paylaşır.
    public sealed class HareketliAralikVerisi
    {
        public const double D2 = 1.128;     // d2 sabiti (n = 2)
        public const double D4 = 3.267;     // MR grafiği üst sınır katsayısı

        // MR1..MRn-1 (n < 2 ise boş)
        public readonly AkilliIsaretci<IReadOnlyList<double>> MR;

        public readonly double MRBar;       // MR̄
        public readonly double SigmaSapka;  // σ̂ = MR̄ / 1,128

        public HareketliAralikVerisi(IReadOnlyList<double> x)
        {
            int n = x.Count;
            var mr = new double[Math.Max(0, n - 1)];
            double toplam = 0;
            for (int i = 1; i < n; i++)
            {
                mr[i - 1] = Math.Abs(x[i] - x[i - 1]);
                toplam += mr[i - 1];
            }

            MR = AkilliIsaretci<IReadOnlyList<double>>.Olustur(new ReadOnlyCollection<double>(mr));
            MRBar = mr.Length > 0 ? toplam / mr.Length : 0;
            SigmaSapka = MRBar / D2;
        }

        // σ̂ hesaplanabilir mi (en az 2 ölçüm)
        public bool Gecerli
        {
            get { return MR.Adres.Count > 0; }
        }

        // MR grafiği üst kontrol sınırı UCL = 3,267 · MR̄
        public double UstKontrolSiniri
        {
            get { return D4 * MRBar; }
        }
    }
}
