using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AnalizProgrami2.Veri;

namespace AnalizProgrami2.Hesap.Testler
{
    // Bernoulli dağılımı: her ölçüm bir deneme; Yᵢ = 1 eğer |xᵢ − T| ≤ Δ, değilse 0.
    // p̂ = K / n, K = Σ Yᵢ;  Var = p̂(1 − p̂).
    // Kaynak: Istatistik_Formulleri.pdf, madde 9;  Kararlılık algoritmaları.pdf, bölüm 6.
    // Örnek: T = 7, Δ = 2, x = (4, 6, 6, 8, 10) → Y = (0, 1, 1, 1, 0), K = 3, p̂ = 0,6, Var = 0,24.
    //
    // Karar: T/Δ belirlenmemişse (HedefVar yok) Deger = null, Denemeler boş, Varyans/Wilson NaN (BinomTesti bunu "veri yetersiz" sayar).
    // Karar: eski "değer ≥ başarı sınırı" kuralı KALDIRILDI (kullanıcı kararı); başarı = tolerans içinde olmak.
    // Karar: C# aynı ada sahip alan ile yöntemi bir sınıfta barındıramaz (CS0102). İstenen alan
    //        "WilsonAltSinir" olarak kaldı; static formül fonksiyonu "WilsonAltSinirHesapla" adını aldı.
    public sealed class BernoulliTesti : TestHesabi
    {
        // Wilson aralığı için %95 güven düzeyinin z değeri (derleme zamanı sabiti)
        public const double VarsayilanZ = 1.96;

        public override TestTuru Tur { get { return TestTuru.Bernoulli; } }

        public override string Ad { get { return "Bernoulli Dağılımı"; } }

        // p̂ = K / n; ölçüm yoksa null
        public override double? Deger { get; }

        public override string KararlilikRolu
        {
            get { return "Bernoulli / binom: Hedefe uyum"; }
        }

        // Yᵢ dizisi (1: tolerans içinde, 0: dışında); ReadOnlyCollection<int> içinde, kopyalanmadan paylaşılır
        public readonly AkilliIsaretci<IReadOnlyList<int>> Denemeler;

        // K = ΣYᵢ (tolerans içindeki ölçüm sayısı)
        public readonly int BasariSayisi;

        // Var(Y) = p̂(1 − p̂); ölçüm yoksa NaN
        public readonly double Varyans;

        // Wilson p_alt (z = 1,96); ölçüm yoksa NaN
        public readonly double WilsonAltSinir;

        // K sayacı döngüde değişen durumdur (KURALLAR madde 5)
        private volatile int basariSayaci;

        public BernoulliTesti(HesapBaglami baglam) : base(baglam)
        {
            // Ölçümler ve hedef (T, Δ) adresle çekilir; kopya yok
            IReadOnlyList<double> x = baglam.Kume.Adres.Degerler.Adres;
            basariSayaci = 0;

            // T ve Δ henüz belirlenmediyse istisna yok: tanımlı davranış (Deger = null, boş deneme, NaN)
            if (!baglam.HedefVar)
            {
                Denemeler = AkilliIsaretci<IReadOnlyList<int>>.Olustur(new ReadOnlyCollection<int>(new int[0]));
                BasariSayisi = 0;
                Deger = null;
                Varyans = double.NaN;
                WilsonAltSinir = double.NaN;
                return;
            }

            HedefBilgisi hedef = baglam.Hedef.Adres;

            int n = x.Count;
            var y = new int[n];
            for (int i = 0; i < n; i++)
            {
                // Yᵢ = 1 eğer |xᵢ − T| ≤ Δ; tek kaynak: HedefBilgisi.ToleransIcinde
                y[i] = hedef.ToleransIcinde(x[i]) ? 1 : 0;
                if (y[i] == 1) basariSayaci++;
            }

            Denemeler = AkilliIsaretci<IReadOnlyList<int>>.Olustur(new ReadOnlyCollection<int>(y));
            BasariSayisi = basariSayaci;

            if (n == 0)
            {
                Deger = null;
                Varyans = double.NaN;
                WilsonAltSinir = double.NaN;
                return;
            }

            double pSapka = OranHesapla(BasariSayisi, n);
            Deger = pSapka;
            Varyans = VaryansHesapla(pSapka);
            WilsonAltSinir = WilsonAltSinirHesapla(BasariSayisi, n);
        }

        // Tek deneme: Yᵢ = 1 eğer |x − T| ≤ Δ, değilse 0   (madde 9)
        // Kural kopyalanmaz: HedefBilgisi.ToleransIcinde'ye devredilir (tek kaynak).
        public static int Deneme(double x, double t, double delta)
        {
            return new HedefBilgisi(t, delta, true, 0).ToleransIcinde(x) ? 1 : 0;
        }

        // p̂ = K / n   (madde 9)
        public static double OranHesapla(int k, int n)
        {
            return (double)k / n;
        }

        // Var(Y) = p̂(1 − p̂)   (madde 9)
        public static double VaryansHesapla(double p)
        {
            return p * (1 - p);
        }

        // P(Y = y) = p^y (1 − p)^(1−y), y ∈ {0, 1}   (madde 9)
        public static double BernoulliOlasiligi(int y, double p)
        {
            return y == 1 ? p : 1 - p;
        }

        // Wilson alt sınırı (Kararlılık algoritmaları.pdf, bölüm 6):
        // p_alt = (p̂ + z²/(2n) − z·√(p̂(1−p̂)/n + z²/(4n²))) / (1 + z²/n)
        public static double WilsonAltSinirHesapla(int k, int n, double z = VarsayilanZ)
        {
            if (n <= 0) return double.NaN;
            double p = (double)k / n;
            double z2 = z * z;
            double pay = p + z2 / (2.0 * n) - z * Math.Sqrt(p * (1 - p) / n + z2 / (4.0 * n * n));
            double alt = pay / (1 + z2 / n);
            // Yuvarlama artığı [0, 1] dışına taşmasın
            return Math.Max(0, Math.Min(1, alt));
        }

        public override string Ozet()
        {
            if (!Deger.HasValue) return "Bernoulli: hesaplanamadı";
            int n = Denemeler.Adres.Count;
            return "Bernoulli: p̂ = " + Bicim.Sayi(Deger) + " (" + BasariSayisi + "/" + n + " ölçüm tolerans içinde)";
        }
    }
}
