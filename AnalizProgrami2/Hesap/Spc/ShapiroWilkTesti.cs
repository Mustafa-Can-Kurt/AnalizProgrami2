using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AnalizProgrami2.Veri;

namespace AnalizProgrami2.Hesap.Spc
{
    // Adım 6 — Shapiro–Wilk normallik testi.
    // Kaynak: Kararlilik_Istatistiksel_Analiz.pdf, §2.6.
    //
    //   W = ( Σ aᵢ x₍ᵢ₎ )² / Σ (xᵢ − x̄)²      (0 < W ≤ 1)
    //
    // aᵢ katsayıları ve p-değeri Royston'un AS R94 algoritmasıyla (Royston 1992, Applied Statistics 41;
    // Royston 1995, AS R94) KENDİ KODUMUZLA hesaplanır; MathNet'te Shapiro–Wilk yoktur. Yalnızca
    // Φ⁻¹ ve Φ için Istenebilirlik sarmalayıcıları kullanılır. Algoritma scipy.stats.shapiro ile aynıdır.
    //
    // Karar: p < 0,05 ise normal dağılım reddedilir. Bu KARARSIZLIK DEĞİL, dağılım biçimi bilgisidir:
    // bu yüzden Sonuc.Kararsiz hesaplandığında her zaman false'tur; yeterlilik yorumu NormalMi'ye bakar.
    public sealed class ShapiroWilkTesti : SpcAdimi
    {
        // Anlamlılık düzeyi α = 0,05
        public const double Alfa = 0.05;

        // Royston AS R94 desteklediği örneklem büyüklüğü aralığı
        public const int EnAzN = 3;
        public const int EnCokN = 5000;

        public override int Adim { get { return 6; } }
        public override string Ad { get { return "Adım 6 — Shapiro–Wilk"; } }
        public override string Soru { get { return "Dağılım normal mi?"; } }
        public override string Yontem { get { return "Shapiro–Wilk"; } }
        public override string H0 { get { return "Veri normal dağılımdan gelir"; } }

        // W istatistiği; hesaplanamadıysa null
        public readonly double? W;

        // p-değeri; hesaplanamadıysa null (Sonuc.P ile aynı)
        public readonly double? PDegeri;

        // Normal dağılım reddedilmediyse true, reddedildiyse false, hesaplanamadıysa null.
        // Yeterlilik indekslerinin yorumu (Cp/Cpk normal varsayımına dayanır) bunu kullanır.
        public readonly bool? NormalMi;

        // Kullanılan a₁..a_{⌊n/2⌋} katsayıları (pozitif yarı; a_{n+1−i} = −aᵢ). Hesaplanamadıysa null.
        public readonly AkilliIsaretci<IReadOnlyList<double>> Katsayilar;

        public override SpcSonucu Sonuc { get; }

        public ShapiroWilkTesti(HesapBaglami baglam) : base(baglam)
        {
            IReadOnlyList<double> x = baglam.Kume.Adres.Degerler.Adres;
            int n = x.Count;

            if (n < EnAzN)
            {
                Sonuc = SpcSonucu.HesaplanamadiSonucu("Shapiro–Wilk için en az " + EnAzN + " ölçüm gerekli.");
                return;
            }
            if (n > EnCokN)
            {
                // Karar: Royston yaklaşımı n ≤ 5000 için geçerlidir; üstünde p-değerine güvenilmez, hesaplanmaz.
                Sonuc = SpcSonucu.HesaplanamadiSonucu("Shapiro–Wilk en çok " + EnCokN + " ölçümde güvenilir (n = " + n + ").");
                return;
            }

            // Sıralı kopya: x₍₁₎ ≤ ... ≤ x₍ₙ₎ (yalnızca bu adım için gerekli, kaynak veriye dokunulmaz)
            double[] sirali = new double[n];
            for (int i = 0; i < n; i++)
            {
                if (double.IsNaN(x[i]) || double.IsInfinity(x[i]))
                {
                    Sonuc = SpcSonucu.HesaplanamadiSonucu("Ölçümlerde sayı olmayan değer var.");
                    return;
                }
                sirali[i] = x[i];
            }
            Array.Sort(sirali);

            // Sabit seri (aralık 0): W tanımsız
            // Karar: aralığa göreli çok küçük aralıklar da sabit sayılır (scipy: range < small).
            double aralik = sirali[n - 1] - sirali[0];
            if (!(aralik > 1e-19))
            {
                Sonuc = SpcSonucu.HesaplanamadiSonucu("Seri sabit (aralık 0): Shapiro–Wilk hesaplanamaz.");
                return;
            }

            double[] a = KatsayilariHesapla(n);
            Katsayilar = AkilliIsaretci<IReadOnlyList<double>>.Olustur(new ReadOnlyCollection<double>(a));

            double w = WHesapla(sirali, a);
            double p = PHesapla(w, n);
            W = w;
            PDegeri = p;
            NormalMi = p >= Alfa;

            string istatistik = "W = " + Bicim.Sayi(w) + ", p = " + Bicim.P(p) + ", n = " + n;
            string karar;
            if (p < Alfa)
                karar = "Normal dağılım reddedilir; bu kararsızlık değil, dağılım biçimi bilgisidir "
                      + "(yeterlilik indeksleri için dönüşüm ya da yüzdelik tabanlı yöntem düşünülebilir).";
            else
                karar = "Normal dağılım reddedilmedi; yeterlilik indeksleri normal varsayımıyla yorumlanabilir.";
            if (n >= 1000)
                karar += " Çok büyük n'de önemsiz sapmalar bile anlamlı çıkabilir.";

            // Kararsiz her zaman false: bu adım kararlılığı etkilemez
            Sonuc = new SpcSonucu(true, p, false, istatistik, karar);
        }

        // Royston polinomu: cc[0] + cc[1]·x + cc[2]·x² + ...  (Horner)
        public static double Polinom(double[] cc, double x)
        {
            double sonuc = 0;
            for (int j = cc.Length - 1; j >= 0; j--)
                sonuc = sonuc * x + cc[j];
            return sonuc;
        }

        // Katsayılar: mᵢ = Φ⁻¹((i − 0,375)/(n + 0,25)), Royston'un uç katsayı düzeltmeleriyle a₁..a_{⌊n/2⌋}.
        // Kaynak: Royston (1992) / AS R94. n = 3 için a₁ = √0,5 (kesin).
        // Dönen dizi pozitif yarıdır; tam katsayı vektörü antisimetriktir (a_{n+1−i} = −aᵢ), n tekse ortanca 0.
        public static double[] KatsayilariHesapla(int n)
        {
            int yarim = n / 2;
            double[] a = new double[yarim];

            if (n == 3)
            {
                a[0] = Math.Sqrt(0.5);
                return a;
            }

            double[] c1 = { 0, 0.221157, -0.147981, -2.07119, 4.434685, -2.706056 };
            double[] c2 = { 0, 0.042981, -0.293762, -1.752461, 5.682633, -3.582633 };

            double an25 = n + 0.25;
            double[] m = new double[yarim];   // mᵢ (negatif; en küçük sıra istatistikleri)
            double toplam2 = 0;
            for (int i = 0; i < yarim; i++)
            {
                m[i] = Istenebilirlik.NormalTers((i + 1 - 0.375) / an25);
                toplam2 += m[i] * m[i];
            }
            toplam2 *= 2;                       // Σ mᵢ² (tüm n sıra istatistiği; ortanca 0)
            double kokToplam2 = Math.Sqrt(toplam2);
            double rsn = 1.0 / Math.Sqrt(n);

            double a1 = Polinom(c1, rsn) - m[0] / kokToplam2;
            int ilk;
            double fac;
            if (n > 5)
            {
                // Son iki katsayı polinomla düzeltilir; kalanlar normalize edilir
                double a2 = -m[1] / kokToplam2 + Polinom(c2, rsn);
                fac = Math.Sqrt((toplam2 - 2 * m[0] * m[0] - 2 * m[1] * m[1])
                                / (1 - 2 * a1 * a1 - 2 * a2 * a2));
                a[1] = a2;
                ilk = 2;
            }
            else
            {
                fac = Math.Sqrt((toplam2 - 2 * m[0] * m[0]) / (1 - 2 * a1 * a1));
                ilk = 1;
            }
            a[0] = a1;
            for (int i = ilk; i < yarim; i++)
                a[i] = -m[i] / fac;
            return a;
        }

        // W = (Σ aᵢ x₍ᵢ₎)² / Σ (xᵢ − x̄)²;  a antisimetrik olduğundan Σ aᵢ x₍ᵢ₎ = Σ_{i≤n/2} aᵢ (x₍ₙ₊₁₋ᵢ₎ − x₍ᵢ₎)
        // Kaynak: PDF §2.6.  `sirali` artan sıralı olmalı (referansla geçer, kopyalanmaz).
        public static double WHesapla(IReadOnlyList<double> sirali, IReadOnlyList<double> a)
        {
            int n = sirali.Count;
            double ortalama = 0;
            for (int i = 0; i < n; i++) ortalama += sirali[i];
            ortalama /= n;

            double ss = 0;
            for (int i = 0; i < n; i++)
            {
                double d = sirali[i] - ortalama;
                ss += d * d;
            }

            double b = 0;
            for (int i = 0; i < a.Count; i++)
                b += a[i] * (sirali[n - 1 - i] - sirali[i]);

            double w = b * b / ss;
            if (w > 1) w = 1;      // yuvarlama taşması
            return w;
        }

        // p-değeri (Royston 1992/1995):
        //  n = 3 : p = (6/π)(asin√W − asin√0,75)   [kesin]
        //  4≤n≤11: y = −ln(γ − ln(1−W)), z = (y − μ)/σ ; μ, σ n'nin polinomları, γ = −2,273 + 0,459n
        //  n ≥ 12: y = ln(1−W), z = (y − μ)/σ ; μ, σ ln n'nin polinomları.  p = 1 − Φ(z)
        public static double PHesapla(double w, int n)
        {
            if (n == 3)
            {
                const double pi6 = 1.90985931710274;   // 6/π
                const double stqr = 1.04719755119660;  // asin(√0,75) = π/3
                double p3 = pi6 * (Math.Asin(Math.Sqrt(w)) - stqr);
                return p3 < 0 ? 0 : p3;
            }

            double[] g = { -2.273, 0.459 };
            double[] c3 = { 0.544, -0.39978, 0.025054, -6.714e-4 };
            double[] c4 = { 1.3822, -0.77857, 0.062767, -0.0020322 };
            double[] c5 = { -1.5861, -0.31082, -0.083751, 0.0038915 };
            double[] c6 = { -0.4803, -0.082676, 0.0030302 };

            double y = Math.Log(1 - w);
            double an = n;
            double ortalama, sapma;
            if (n <= 11)
            {
                double gama = Polinom(g, an);
                if (y >= gama) return 1e-99;      // W çok küçük: p ≈ 0
                y = -Math.Log(gama - y);
                ortalama = Polinom(c3, an);
                sapma = Math.Exp(Polinom(c4, an));
            }
            else
            {
                double lnn = Math.Log(an);
                ortalama = Polinom(c5, lnn);
                sapma = Math.Exp(Polinom(c6, lnn));
            }
            // Sağ kuyruk: 1 − Φ(z) = Φ(−z)  (küçük p'de duyarlı)
            return Istenebilirlik.NormalBirikimli(-(y - ortalama) / sapma);
        }

        public override string Ozet()
        {
            if (!Sonuc.Hesaplandi) return "Shapiro–Wilk: hesaplanamadı (" + Sonuc.Karar + ")";
            return "Shapiro–Wilk: " + Sonuc.Istatistik + (NormalMi == true ? " (normal reddedilmedi)" : " (normal reddedildi)");
        }
    }
}
