using System;
using System.Collections.Generic;

namespace AnalizProgrami2.Veri
{
    // Seriyi örtüşmeyen bloklara böler: k = min(6, max(3, ⌊n/8⌋)), bs = ⌊n/k⌋.
    // Kayan pencere yerine örtüşmeyen blok kullanılır, çünkü kayan pencere değerleri birbirine bağımlıdır
    // (Kararlılık algoritmaları.pdf, "1. Basıklık katsayısı grafiğinin kararlılığı").
    //
    // Karar (belgede belirtilmemiş): n, k'nın katı değilse artan son ölçümler blok dışında kalır;
    // bloklar serinin ilk k·bs ölçümünü kapsar.
    // n < 16 iken blok testleri hesaplanmaz ("Eksik bileşen").
    public sealed class BlokVerisi
    {
        public const int EnAzOlcumSayisi = 16;

        public readonly int N;
        public readonly int K;      // blok sayısı
        public readonly int Bs;     // blok boyu

        public BlokVerisi(int n)
        {
            N = n;
            K = Math.Min(6, Math.Max(3, n / 8));
            Bs = n / K;
        }

        // Blok testleri yapılabilir mi
        public bool Gecerli
        {
            get { return N >= EnAzOlcumSayisi; }
        }

        // b. bloğun (0 tabanlı) ölçümleri; x dizisinin kopyası alınır
        public double[] Dilim(IReadOnlyList<double> x, int b)
        {
            if (b < 0 || b >= K) throw new ArgumentOutOfRangeException("b");
            var dilim = new double[Bs];
            for (int i = 0; i < Bs; i++)
                dilim[i] = x[b * Bs + i];
            return dilim;
        }
    }
}
