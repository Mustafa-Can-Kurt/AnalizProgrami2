using System;
using MathNet.Numerics.Distributions;

namespace AnalizProgrami2.Hesap
{
    // "İstenebilirlik" (desirability) dönüşümleri: her ölçüyü 0..1 skoruna çevirir.
    // Kaynak: Kararlılık algoritmaları.pdf, "Amaç ve genel yaklaşım" (Derringer ve Suich, 1980).
    // Ayrıca birkaç sınıfın ortak kullandığı olasılık dağılımı sarmalayıcıları burada durur.
    public static class Istenebilirlik
    {
        // Hedef-en-iyi: |z| ≤ a ise 1, |z| ≥ b ise 0, arası doğrusal azalır
        //   D(z; a, b)
        public static double D(double z, double a, double b)
        {
            double m = Math.Abs(z);
            if (double.IsNaN(m)) return 0;
            if (m <= a) return 1;
            if (m >= b) return 0;
            return (b - m) / (b - a);
        }

        // Büyük-daha-iyi: y ≤ L ise 0, y ≥ U ise 1, arası doğrusal artar
        //   D↑(y; L, U)
        public static double DYukari(double y, double l, double u)
        {
            if (double.IsNaN(y)) return 0;
            if (y <= l) return 0;
            if (y >= u) return 1;
            return (y - l) / (u - l);
        }

        // Test tabanlı: p ≥ 0,05 ise 1, sıfıra yaklaştıkça 0
        //   Dp(p) = min(1, p / 0,05)
        public static double Dp(double p)
        {
            if (double.IsNaN(p)) return 0;
            return Math.Min(1, Math.Max(0, p / 0.05));
        }

        // Khi-kare sağ kuyruk olasılığı P(χ²_df ≥ x)
        public static double KhiKareSagKuyruk(double x, double serbestlik)
        {
            if (serbestlik <= 0) return 1;
            if (x <= 0) return 1;
            return 1 - ChiSquared.CDF(serbestlik, x);
        }

        // Standart normal dağılımın ters birikimli dağılımı Φ⁻¹(p)
        public static double NormalTers(double p)
        {
            return Normal.InvCDF(0, 1, p);
        }

        // Standart normal birikimli dağılım Φ(z)
        public static double NormalBirikimli(double z)
        {
            return Normal.CDF(0, 1, z);
        }
    }
}
