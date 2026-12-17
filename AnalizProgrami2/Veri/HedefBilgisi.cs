using System;

namespace AnalizProgrami2.Veri
{
    // Çözülmüş ideal değer T ve tolerans Δ. Oluşturulduktan sonra değişmez.
    //
    //   T  = ideal değer; girilmemişse aritmetik ortalama   (uyarı: "ideal değer = ortalama")
    //   Δ  = girilen tolerans; girilmemişse %10 × |T|       (T = 0 ise Δ = 3s)
    //   p0 = hedef uygunluk oranı (varsayılan 0,95)
    public sealed class HedefBilgisi
    {
        public readonly double T;
        public readonly double Delta;
        public readonly double P0;

        // true: T kullanıcının girdiği ideal değer; false: T aritmetik ortalama
        public readonly bool TIdealMi;

        public HedefBilgisi(double t, double delta, bool tIdealMi, double p0)
        {
            T = t;
            Delta = delta;
            TIdealMi = tIdealMi;
            P0 = p0;
        }

        // Üst ve alt tolerans sınırları (USL, LSL)
        public double UstSinir { get { return T + Delta; } }
        public double AltSinir { get { return T - Delta; } }

        // |x − T| ≤ Δ  (küçük yuvarlama hataları sınırdaki ölçümü dışarıda bırakmasın)
        public bool ToleransIcinde(double x)
        {
            return Math.Abs(x - T) <= Delta * (1 + 1e-9);
        }

        // ortalama ve s (örneklem standart sapması; n = 1 ise null) bilindikten sonra T ve Δ çözülür
        public static HedefBilgisi Coz(double? ideal, double? tolerans, double ortalama, double? s, double p0)
        {
            double t = ideal ?? ortalama;

            double delta;
            if (tolerans.HasValue && tolerans.Value > 0)
                delta = tolerans.Value;
            else
                delta = 0.10 * Math.Abs(t);

            // T = 0 ise Δ = 3s; o da 0 ise 1
            if (delta <= 0)
                delta = s.HasValue && s.Value > 0 ? 3 * s.Value : 1;

            return new HedefBilgisi(t, delta, ideal.HasValue, p0);
        }
    }
}
