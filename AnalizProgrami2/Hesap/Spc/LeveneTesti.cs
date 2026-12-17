using System;
using System.Collections.Generic;
using AnalizProgrami2.Hesap.Testler;
using MathNet.Numerics.Distributions;

namespace AnalizProgrami2.Hesap.Spc
{
    // Adım 5 — Levene / Brown–Forsythe testi: varyans homojenliği.
    // Kaynak: Kararlilik_Istatistiksel_Analiz.pdf, bölüm 2.5.
    //
    //   Seri zaman sırasıyla k eşit gruba bölünür (örn. 4 çeyrek).
    //   Z_ij = | x_ij − x̃_i |        (x̃_i: i. grubun MEDYANI → Brown–Forsythe; ortalama olsaydı klasik Levene)
    //   W = (N−k)/(k−1) · Σ_i N_i (Z̄_i· − Z̄··)²  /  Σ_i Σ_j (Z_ij − Z̄_i·)²   ~  F(k−1, N−k)
    //   p = 1 − F.CDF(W);  p < 0,05 ise yayılım zaman içinde değişmiştir (değişim genliği kararsız).
    //
    // H0: grupların varyansları eşittir (Soru: yayılım zamanla değişiyor mu?).
    //
    // Kararlar (belgede belirtilmemiş yerler):
    //  - Karar: grup sayısı k = 4 (çeyrekler). n < 16 ise k = 2 (her grupta en az 4 ölçüm kalsın). n < 8 → hesaplanamadı (EK-B).
    //  - Karar: grup boyu bs = ⌊n/k⌋. n, k'nın katı değilse artan son (n mod k) ölçüm GRUP DIŞI bırakılır
    //    ("blok kalıntısı", BlokVerisi ile aynı kural); gruplar serinin ilk k·bs ölçümünü kapsar, N = k·bs.
    //    Kalıntı sayısı Istatistik metninde yazılır.
    //  - Karar: Z değerlerinin tümü 0 ise (sabit seri) W tanımsızdır: W = 0, p = 1 (yayılım değişmiyor) alınır.
    //    Payda 0 ama pay > 0 ise (her grupta Z sabit, ama gruplar arası farklı) W = +∞, p = 0 (yayılım değişiyor) alınır.
    //    "Payda 0" göreli eşikle denetlenir: payda ≤ 1e-24 · ΣΣ Z².
    //  - Karar: p, 1 − F.CDF(W) olarak hesaplanır (görev tanımı); çok küçük p'de 1e-16 altı 0 görünebilir.
    //  - Karar: Kararsız ⇔ p < 0,05.
    //  - Karar: Grup medyanı için MedyanTesti.Medyan kullanılır (çift sayıda ölçümde iki ortanın ortalaması).
    public sealed class LeveneTesti : SpcAdimi
    {
        // En az ölçüm sayısı (EK-B: n < 8 → hesaplanamadı)
        public const int EnAzOlcum = 8;

        // n < 16 ise grup sayısı 2, değilse 4
        public const int KucukSeriSiniri = 16;

        // Anlamlılık düzeyi α
        public const double Alfa = 0.05;

        // Göreli sıfır eşiği: payda ≤ bu değer · ΣΣ Z² ise payda 0 sayılır
        private const double PaydaEsigi = 1e-24;

        // W istatistiği (sabit seri → 0; payda 0, pay > 0 → +∞); hesaplanamadıysa null
        public readonly double? W;

        // p-değeri; hesaplanamadıysa null
        public readonly double? P;

        // Kullanılan grup sayısı k; hesaplanamadıysa 0
        public readonly int GrupSayisi;

        // Grup boyu bs; hesaplanamadıysa 0
        public readonly int GrupBoyu;

        // Grup dışında kalan ölçüm sayısı (n − k·bs)
        public readonly int Kalinti;

        public override int Adim { get { return 5; } }
        public override string Ad { get { return "Adım 5 — Levene / Brown–Forsythe"; } }
        public override string Soru { get { return "Yayılım zamanla değişiyor mu?"; } }
        public override string Yontem { get { return "Levene / Brown–Forsythe"; } }
        public override string H0 { get { return "Grupların varyansları eşittir"; } }

        // Yalnızca kurucuda atanır (sonradan değişmez)
        public override SpcSonucu Sonuc { get; }

        public LeveneTesti(HesapBaglami baglam) : base(baglam)
        {
            // Ölçümler adresle çekilir; dizi kopyalanmaz
            IReadOnlyList<double> x = baglam.Kume.Adres.Degerler.Adres;
            int n = x.Count;

            if (n < EnAzOlcum)
            {
                Sonuc = SpcSonucu.HesaplanamadiSonucu(
                    "Levene / Brown–Forsythe için en az " + EnAzOlcum + " ölçüm gerekli (n = " + n + ").");
                return;
            }

            // NaN / ∞ varsa W tanımsız olur: tanımlı davranış = hesaplanamadı
            for (int i = 0; i < n; i++)
            {
                if (double.IsNaN(x[i]) || double.IsInfinity(x[i]))
                {
                    Sonuc = SpcSonucu.HesaplanamadiSonucu("Ölçümlerde sayı olmayan değer var.");
                    return;
                }
            }

            int k = GrupSayisiBul(n);
            int bs = n / k;
            GrupSayisi = k;
            GrupBoyu = bs;
            Kalinti = n - k * bs;

            double w = WIstatistigi(x, k, bs);
            double p = PDegeri(w, k, k * bs);
            W = w;
            P = p;

            bool degisiyor = p < Alfa;
            Sonuc = new SpcSonucu(true, p, degisiyor, IstatistikMetni(w, p, k, bs, Kalinti),
                KararMetni(degisiyor, w, p));
        }

        // k: n < 16 ise 2, değilse 4 (n < 8 çağrılmadan önce elenir)
        public static int GrupSayisiBul(int n)
        {
            return n < KucukSeriSiniri ? 2 : 4;
        }

        // Brown–Forsythe W — PDF 2.5. x'in ilk k·bs ölçümü, bs'lik k gruba bölünür.
        //   W = (N−k)/(k−1) · Σ N_i (Z̄_i − Z̄)² / ΣΣ (Z_ij − Z̄_i)²
        // Z_ij = |x_ij − medyan_i|. Sabit seri (ΣΣ Z² = 0) için 0; payda 0 ama pay > 0 için +∞ (sınıf başındaki Karar).
        public static double WIstatistigi(IReadOnlyList<double> x, int k, int bs)
        {
            int toplamN = k * bs;

            // Z_ij değerleri grup grup tutulur
            double[][] z = new double[k][];
            double[] grupOrtalama = new double[k];
            double genelToplam = 0;
            double kareToplam = 0;   // ΣΣ Z² (göreli eşik için)
            for (int g = 0; g < k; g++)
            {
                // g. grubun ölçümleri (yerel dilim; dışarı verilmez)
                double[] dilim = new double[bs];
                for (int i = 0; i < bs; i++) dilim[i] = x[g * bs + i];

                double medyan = MedyanTesti.Medyan(dilim).Value;
                z[g] = new double[bs];
                double t = 0;
                for (int i = 0; i < bs; i++)
                {
                    z[g][i] = Math.Abs(dilim[i] - medyan);
                    t += z[g][i];
                    kareToplam += z[g][i] * z[g][i];
                }
                grupOrtalama[g] = t / bs;
                genelToplam += t;
            }
            double genelOrtalama = genelToplam / toplamN;

            // Pay: Σ N_i (Z̄_i − Z̄)²; payda: ΣΣ (Z_ij − Z̄_i)²
            double pay = 0;
            double payda = 0;
            for (int g = 0; g < k; g++)
            {
                double fark = grupOrtalama[g] - genelOrtalama;
                pay += bs * fark * fark;
                for (int i = 0; i < bs; i++)
                {
                    double d = z[g][i] - grupOrtalama[g];
                    payda += d * d;
                }
            }

            // Sabit seri: tüm Z = 0 → W tanımsız, 0 alınır
            if (kareToplam == 0) return 0;

            // Payda (göreli olarak) 0: grup içi yayılım yok
            if (payda <= PaydaEsigi * kareToplam)
                return pay <= PaydaEsigi * kareToplam ? 0 : double.PositiveInfinity;

            return (toplamN - k) / (double)(k - 1) * pay / payda;
        }

        // p = 1 − F.CDF(W; k−1, N−k)  — F(k−1, N−k) dağılımının sağ kuyruğu. W = ∞ → 0.
        public static double PDegeri(double w, int k, int toplamN)
        {
            if (double.IsPositiveInfinity(w)) return 0;
            if (w <= 0) return 1;
            double p = 1.0 - FisherSnedecor.CDF(k - 1, toplamN - k, w);
            return Math.Min(1.0, Math.Max(0.0, p));
        }

        private static string IstatistikMetni(double w, double p, int k, int bs, int kalinti)
        {
            string metin = "W = " + (double.IsPositiveInfinity(w) ? "∞" : Bicim.Sayi(w))
                + ", F(" + (k - 1) + "; " + (k * bs - k) + "), p: " + Bicim.P(p)
                + ", " + k + " grup × " + bs + " ölçüm";
            if (kalinti > 0) metin += ", " + kalinti + " ölçüm grup dışı (kalıntı)";
            return metin;
        }

        private static string KararMetni(bool degisiyor, double w, double p)
        {
            if (degisiyor)
                return "Yayılım zamanla değişiyor: değişim genliği kararsız (p: " + Bicim.P(p) + ").";
            if (w == 0 && p >= 1)
                return "Grupların yayılımı eşit (varyans homojen); seri sabit ya da yayılım değişmiyor.";
            return "Yayılım zaman içinde eşit (varyans homojen; p: " + Bicim.P(p) + ").";
        }

        public override string Ozet()
        {
            if (!Sonuc.Hesaplandi) return Ad + ": " + Sonuc.Karar;
            return Ad + ": " + Sonuc.Istatistik + " — " + Sonuc.Karar;
        }
    }
}
