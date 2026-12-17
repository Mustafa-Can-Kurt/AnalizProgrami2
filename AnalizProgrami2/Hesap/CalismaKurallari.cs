using System;
using System.Collections.Generic;

namespace AnalizProgrami2.Hesap
{
    // Western Electric / Nelson çalışma kuralları (rastgele olmayan desen kuralları).
    // Kaynak: Kararlılık_Istatistiksel_Analiz.pdf, 2.1. Hem I-MR adımı hem Sapma Eğrisi bileşeni kullanır.
    //
    // e[i] = ölçümün merkez çizgisinden farkı (xi − merkez), sigma = σ̂ (hareketli aralıktan).
    //   Kural 1: |e| > 3σ̂ olan nokta
    //   Kural 2: ardışık 3 noktadan 2'si aynı tarafta 2σ̂ ötesinde
    //   Kural 3: ardışık 5 noktadan 4'ü aynı tarafta 1σ̂ ötesinde
    //   Kural 4: ardışık 9 nokta merkezin aynı tarafında (Nelson; Western Electric'te 8)
    //   Kural 5: ardışık 6 nokta sürekli artan veya azalan (Nelson)
    // Bir noktanın ihlal sayılması için kuralın o noktada TAMAMLANMIŞ olması gerekir.
    // Pencereler Queue ile kayar: her yeni nokta kuyruğun sonuna girer, eskisi baştan çıkar.
    public sealed class CalismaKurallari
    {
        // Kural başına ihlal eden nokta sayısı (dizin 0 → Kural 1)
        public readonly IReadOnlyList<int> KuralIhlalleri;

        // Her nokta herhangi bir kuralı ihlal ediyor mu
        public readonly IReadOnlyList<bool> IhlalliNokta;

        public int Toplam
        {
            get
            {
                int t = 0;
                foreach (var k in KuralIhlalleri) t += k;
                return t;
            }
        }

        // Kural 1, 4 ve 5'in ihlal toplamı: Sapma Eğrisi bileşeninin "asgari set"i
        public int AsgariSetToplami
        {
            get { return KuralIhlalleri[0] + KuralIhlalleri[3] + KuralIhlalleri[4]; }
        }

        public CalismaKurallari(IReadOnlyList<double> e, double sigma)
        {
            int n = e.Count;
            var sayac = new int[5];
            var ihlalli = new bool[n];

            // sigma = 0 ise (sabit seri) σ'ya bağlı kurallar (1-3) tanımsızdır, atlanır
            bool sigmaVar = sigma > 0;

            var son3 = new Queue<double>();   // kural 2 penceresi
            var son5 = new Queue<double>();   // kural 3 penceresi
            int ayniTarafSerisi = 0;          // kural 4: aynı taraftaki ardışık nokta sayısı
            int ayniTarafIsareti = 0;
            int artisSerisi = 0;              // kural 5: ardışık artış (+) veya azalış (−) sayısı

            for (int i = 0; i < n; i++)
            {
                double v = e[i];
                bool bu = false;

                if (sigmaVar && Math.Abs(v) > 3 * sigma)
                {
                    sayac[0]++; bu = true;
                }

                son3.Enqueue(v); if (son3.Count > 3) son3.Dequeue();
                son5.Enqueue(v); if (son5.Count > 5) son5.Dequeue();

                if (sigmaVar && son3.Count == 3 && AyniTarafta(son3, v, 2 * sigma, 2))
                {
                    sayac[1]++; bu = true;
                }
                if (sigmaVar && son5.Count == 5 && AyniTarafta(son5, v, 1 * sigma, 4))
                {
                    sayac[2]++; bu = true;
                }

                int isaret = Math.Sign(v);
                if (isaret != 0 && isaret == ayniTarafIsareti) ayniTarafSerisi++;
                else { ayniTarafIsareti = isaret; ayniTarafSerisi = isaret == 0 ? 0 : 1; }
                if (ayniTarafSerisi >= 9)
                {
                    sayac[3]++; bu = true;
                }

                if (i > 0)
                {
                    double fark = v - e[i - 1];
                    if (fark > 0) artisSerisi = artisSerisi > 0 ? artisSerisi + 1 : 1;
                    else if (fark < 0) artisSerisi = artisSerisi < 0 ? artisSerisi - 1 : -1;
                    else artisSerisi = 0;
                }
                // 6 nokta = 5 ardışık artış veya azalış
                if (Math.Abs(artisSerisi) >= 5)
                {
                    sayac[4]++; bu = true;
                }

                ihlalli[i] = bu;
            }

            KuralIhlalleri = Array.AsReadOnly(sayac);
            IhlalliNokta = Array.AsReadOnly(ihlalli);
        }

        // Penceredeki noktalardan, şimdiki nokta ile aynı tarafta ve eşiğin ötesinde olanlar en az gerekli kadar mı;
        // şimdiki nokta da eşiğin ötesinde olmalı (kural o noktada tamamlanır)
        private static bool AyniTarafta(Queue<double> pencere, double simdiki, double esik, int gerekli)
        {
            if (Math.Abs(simdiki) <= esik) return false;
            int yon = Math.Sign(simdiki);
            int say = 0;
            foreach (double v in pencere)
                if (Math.Sign(v) == yon && Math.Abs(v) > esik) say++;
            return say >= gerekli;
        }
    }
}
