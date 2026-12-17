using System;
using System.Collections.Generic;
using MathNet.Numerics.Distributions;

namespace AnalizProgrami2.Hesap.Spc
{
    // Adım 3 — Mann–Kendall trend testi ve Sen eğimi.
    // Kaynak: Kararlilik_Istatistiksel_Analiz.pdf, bölüm 2.3.
    //
    //   S = Σ_{k=1}^{n−1} Σ_{j=k+1}^{n} sgn(x_j − x_k)
    //   Var(S) = [ n(n−1)(2n+5) − Σ_p t_p(t_p−1)(2t_p+5) ] / 18      (t_p: p. eşit değer grubunun büyüklüğü)
    //   Z = (S−1)/√Var(S)  (S>0);  0  (S=0);  (S+1)/√Var(S)  (S<0)
    //   Sen eğimi: β = medyan{ (x_j − x_i)/(j − i) , i < j }
    //   p = 2(1 − Φ(|Z|));  |Z| > 1,96 ise anlamlı trend vardır.
    //
    // H0: monoton trend yoktur (Soru: zamanla artış/azalış var mı?). Ölçümlerin giriş sırası zaman sırasıdır.
    //
    // Kararlar (belgede belirtilmemiş yerler):
    //  - Karar: n < 8 ise adım hesaplanamaz (EK-B: "en az 8 ölçüm gerekli"). 8 ≤ n < 10 için hesap yapılır,
    //    ancak normal yaklaşım zayıf olduğundan Karar metnine "küçük n: yaklaşık" notu eklenir.
    //  - Karar: S, O(n²) çift döngü yerine Fenwick (ikili indeksli) ağaçla O(n log n)'de hesaplanır; sonuç aynıdır
    //    (tam sayı, eşitlikler sgn = 0 sayılır). Büyük n'de (yüz binlerce) bekleme olmaz.
    //  - Karar: Sen eğimi n(n−1)/2 eğim gerektirir. n > 2000 ise bellek koruması: 2000 eşit aralıklı ölçüm
    //    seçilir (gerçek sıra numaralarıyla, yani eğim yine "birim/ölçüm"), en fazla 1.999.000 eğim (~16 MB) tutulur.
    //    Bu durumda SenEgimiYaklasik = true olur ve Karar metninde belirtilir. n ≤ 2000'de tam hesaptır.
    //  - Karar: Var(S) = 0 (sabit seri ya da tüm değerler eşit) ise Z = 0, p = 1 alınır (trend yok).
    //  - Karar: Kararsız ⇔ |Z| > 1,96 (PDF'nin Karar cümlesi).
    //  - Karar: p = 2·Φ(−|Z|) yazılır (= 2(1−Φ(|Z|)); uç kuyrukta daha duyarlıdır).
    public sealed class MannKendallTesti : SpcAdimi
    {
        // En az ölçüm sayısı (EK-B: n < 8 → hesaplanamadı)
        public const int EnAzOlcum = 8;

        // Normal yaklaşımın güvenilir sayıldığı en küçük n (PDF: n ≥ 10)
        public const int NormalYaklasimN = 10;

        // Sen eğimi için tam hesabın üst sınırı; aşılırsa örnekleme yapılır (bellek koruması)
        public const int EnFazlaSenNoktasi = 2000;

        // Anlamlılık için kritik |Z| (α = 0,05, iki yönlü)
        public const double ZKritik = 1.96;

        // S istatistiği; hesaplanamadıysa null
        public readonly long? S;

        // Eşitlik düzeltmeli Var(S); hesaplanamadıysa null
        public readonly double? VarS;

        // Z_MK; hesaplanamadıysa null
        public readonly double? Z;

        // İki yönlü p-değeri; hesaplanamadıysa null
        public readonly double? P;

        // Sen eğimi (birim/ölçüm); hesaplanamadıysa null
        public readonly double? SenEgimi;

        // true: Sen eğimi n > 2000 olduğu için örneklenmiş noktalardan hesaplandı
        public readonly bool SenEgimiYaklasik;

        public override int Adim { get { return 3; } }
        public override string Ad { get { return "Adım 3 — Mann–Kendall + Sen eğimi"; } }
        public override string Soru { get { return "Zamanla artış/azalış var mı?"; } }
        public override string Yontem { get { return "Mann–Kendall + Sen eğimi"; } }
        public override string H0 { get { return "Monoton trend yoktur"; } }

        // Yalnızca kurucuda atanır (sonradan değişmez)
        public override SpcSonucu Sonuc { get; }

        public MannKendallTesti(HesapBaglami baglam) : base(baglam)
        {
            // Ölçümler adresle çekilir; dizi kopyalanmaz
            IReadOnlyList<double> x = baglam.Kume.Adres.Degerler.Adres;
            int n = x.Count;

            if (n < EnAzOlcum)
            {
                Sonuc = SpcSonucu.HesaplanamadiSonucu(
                    "Mann–Kendall için en az " + EnAzOlcum + " ölçüm gerekli (n = " + n + ").");
                return;
            }

            // NaN / ∞ varsa karşılaştırmalar anlamsızdır: tanımlı davranış = hesaplanamadı
            for (int i = 0; i < n; i++)
            {
                if (double.IsNaN(x[i]) || double.IsInfinity(x[i]))
                {
                    Sonuc = SpcSonucu.HesaplanamadiSonucu("Ölçümlerde sayı olmayan değer var.");
                    return;
                }
            }

            long s = SIstatistigi(x);
            double varS = VaryansS(x);
            double z = ZDegeri(s, varS);
            double p = PDegeri(z);
            bool yaklasik = SenYaklasikMi(n);
            double beta = SenEgimiHesapla(x);

            S = s;
            VarS = varS;
            Z = z;
            P = p;
            SenEgimi = beta;
            SenEgimiYaklasik = yaklasik;

            bool trend = Math.Abs(z) > ZKritik;
            Sonuc = new SpcSonucu(true, p, trend, IstatistikMetni(s, varS, z, p, beta),
                KararMetni(trend, z, beta, n, yaklasik));
        }

        // S = Σ_{k<j} sgn(x_j − x_k)  — PDF 2.3.
        // Her j için önceki değerlerden küçük (a) ve büyük (b) olanların sayısı bulunur, S += a − b.
        // Eşit değerler 0 katkı verir. Sayım, değerlerin sıra numaraları üzerinde Fenwick ağacıyla yapılır.
        public static long SIstatistigi(IReadOnlyList<double> x)
        {
            int n = x.Count;
            if (n < 2) return 0;

            // Ayrık (tekil) değerlerin sıralı listesi: eşit değerler aynı sıra numarasını alır
            double[] sirali = new double[n];
            for (int i = 0; i < n; i++) sirali[i] = x[i];
            Array.Sort(sirali);
            int m = 0;
            for (int i = 0; i < n; i++)
            {
                if (m == 0 || sirali[i].CompareTo(sirali[m - 1]) != 0)
                    sirali[m++] = sirali[i];
            }

            int[] agac = new int[m + 1];
            long s = 0;
            for (int j = 0; j < n; j++)
            {
                int r = Array.BinarySearch(sirali, 0, m, x[j]) + 1;   // 1 tabanlı sıra numarası
                int kucuk = FenwickToplam(agac, r - 1);                // x_j'den küçük önceki değer sayısı
                int kucukEsit = FenwickToplam(agac, r);                // küçük + eşit
                int buyuk = j - kucukEsit;                             // x_j'den büyük önceki değer sayısı
                s += kucuk - buyuk;
                FenwickEkle(agac, r);
            }
            return s;
        }

        // Fenwick ağacında 1..i aralığının toplamı
        private static int FenwickToplam(int[] agac, int i)
        {
            int t = 0;
            for (; i > 0; i -= i & (-i)) t += agac[i];
            return t;
        }

        // Fenwick ağacında i. konuma 1 ekler
        private static void FenwickEkle(int[] agac, int i)
        {
            for (; i < agac.Length; i += i & (-i)) agac[i]++;
        }

        // Σ_p t_p (t_p − 1)(2 t_p + 5): eşit değer gruplarının düzeltme terimi — PDF 2.3
        public static double BagDuzeltmesi(IReadOnlyList<double> x)
        {
            int n = x.Count;
            double[] sirali = new double[n];
            for (int i = 0; i < n; i++) sirali[i] = x[i];
            Array.Sort(sirali);

            double toplam = 0;
            int bas = 0;
            while (bas < n)
            {
                int son = bas + 1;
                while (son < n && sirali[son].CompareTo(sirali[bas]) == 0) son++;
                double t = son - bas;   // eşit değer grubunun büyüklüğü
                toplam += t * (t - 1) * (2 * t + 5);
                bas = son;
            }
            return toplam;
        }

        // Var(S) = [ n(n−1)(2n+5) − Σ t(t−1)(2t+5) ] / 18  — PDF 2.3 (eşitlik düzeltmeli)
        public static double VaryansS(IReadOnlyList<double> x)
        {
            double n = x.Count;
            double v = (n * (n - 1) * (2 * n + 5) - BagDuzeltmesi(x)) / 18.0;
            return v < 0 ? 0 : v;
        }

        // Z_MK: (S−1)/√Var (S>0), 0 (S=0), (S+1)/√Var (S<0) — süreklilik düzeltmeli. Var ≤ 0 ise 0 (karar).
        public static double ZDegeri(long s, double varS)
        {
            if (!(varS > 0) || s == 0) return 0;
            double kok = Math.Sqrt(varS);
            return s > 0 ? (s - 1) / kok : (s + 1) / kok;
        }

        // p = 2(1 − Φ(|Z|)) = 2Φ(−|Z|)  — iki yönlü
        public static double PDegeri(double z)
        {
            return Math.Min(1.0, 2.0 * Normal.CDF(0, 1, -Math.Abs(z)));
        }

        // n > 2000 ise Sen eğimi örneklenmiş noktalardan hesaplanır
        public static bool SenYaklasikMi(int n)
        {
            return n > EnFazlaSenNoktasi;
        }

        // Sen eğimi β = medyan{ (x_j − x_i)/(j − i) , i < j }  — PDF 2.3. Birim: ölçüm başına değişim.
        // n > 2000 ise 2000 eşit aralıklı ölçüm seçilir; eğim yine gerçek sıra numaralarıyla bulunur.
        public static double SenEgimiHesapla(IReadOnlyList<double> x)
        {
            int n = x.Count;
            if (n < 2) return 0;

            // Kullanılacak ölçümlerin (0 tabanlı) sıra numaraları
            int m = Math.Min(n, EnFazlaSenNoktasi);
            int[] sira = new int[m];
            for (int i = 0; i < m; i++)
                sira[i] = m == n ? i : (int)Math.Round(i * (double)(n - 1) / (m - 1));

            // Eğimler tek dizide toplanır (en çok 1.999.000 eleman)
            double[] egim = new double[m * (m - 1) / 2];
            int sayac = 0;
            for (int a = 0; a < m - 1; a++)
                for (int b = a + 1; b < m; b++)
                    egim[sayac++] = (x[sira[b]] - x[sira[a]]) / (sira[b] - sira[a]);

            // Medyan: yerinde sıralanır (ayrıca kopya çıkarılmaz)
            Array.Sort(egim);
            int c = egim.Length;
            return c % 2 == 1 ? egim[c / 2] : (egim[c / 2 - 1] + egim[c / 2]) / 2.0;
        }

        // Sayıyı yazar; çok küçük eğimler 0'a yuvarlanmasın diye anlamlı hane kullanılır
        private static string SayiYaz(double d)
        {
            if (d != 0 && Math.Abs(d) < 0.001) return d.ToString("G3");
            return Bicim.Sayi(d);
        }

        private static string IstatistikMetni(long s, double varS, double z, double p, double beta)
        {
            return "S = " + s + ", Var(S) = " + Bicim.Sayi(varS) + ", Z = " + Bicim.Sayi(z)
                + ", p: " + Bicim.P(p) + ", Sen eğimi = " + SayiYaz(beta) + " birim/ölçüm";
        }

        private static string KararMetni(bool trend, double z, double beta, int n, bool yaklasik)
        {
            string yon = z > 0 ? "artan" : "azalan";
            string metin;
            if (trend)
                metin = "Anlamlı " + yon + " trend var (Z = " + Bicim.Sayi(z) + "); Sen eğimi "
                    + SayiYaz(beta) + " birim/ölçüm.";
            else
                metin = "Anlamlı trend yok (|Z| ≤ 1,96); Sen eğimi " + SayiYaz(beta) + " birim/ölçüm.";

            if (n < NormalYaklasimN)
                metin += " Küçük n (" + n + " < 10): normal yaklaşım zayıf kalır, sonuç yaklaşıktır.";
            if (yaklasik)
                metin += " Bellek koruması: n > " + EnFazlaSenNoktasi + " olduğundan Sen eğimi "
                    + EnFazlaSenNoktasi + " eşit aralıklı ölçümden hesaplandı (yaklaşık).";
            return metin;
        }

        public override string Ozet()
        {
            if (!Sonuc.Hesaplandi) return Ad + ": " + Sonuc.Karar;
            return Ad + ": " + Sonuc.Istatistik + " — " + Sonuc.Karar;
        }
    }
}
