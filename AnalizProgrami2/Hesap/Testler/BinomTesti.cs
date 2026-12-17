using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using AnalizProgrami2.Veri;

namespace AnalizProgrami2.Hesap.Testler
{
    // Binom dağılımı: n bağımsız Bernoulli denemesindeki başarı sayısı K = Σ Yᵢ ~ Binom(n, p).
    //   P(K = k) = C(n,k) pᵏ (1−p)ⁿ⁻ᵏ,  C(n,k) = n! / (k! (n−k)!)
    //   E[K] = n p,  Var(K) = n p (1−p),  P(K ≤ k) = Σ_{j=0..k} C(n,j) pʲ (1−p)ⁿ⁻ʲ
    // Kaynak: Istatistik_Formulleri.pdf, madde 10.
    // Örnek: p = 0,6, n = 5 → P(K = 3) = 10 × 0,216 × 0,16 = 0,3456, E[K] = 3, Var(K) = 1,2.
    //
    // Hedefe uyum (Kararlılık algoritmaları.pdf, bölüm 6): p0 (varsayılan 0,95) hedef uygunluk oranıdır;
    // gözlenen K için P(K ≤ k_gözlenen | n, p0) hesaplanır. Bu değer 0,05'in altındaysa
    // "süreç hedeflenen uygunluk oranını sağlamıyor" sonucu çıkar (raporda gösterilir).
    //
    // K ve p̂ BernoulliTesti'nde zaten hesaplandığı için burada TEKRAR hesaplanmaz; Baglam.Bul ile çekilir.
    //
    // Karar: Deger = n·p̂ (beklenen başarı sayısı E[K]); ölçüm yoksa null.
    // Karar: n > 1000 ise tek tek P(K=k) dağılımı (Dagilim) boş bırakılır (belleği ve süreyi şişirmemek için);
    //        fonksiyonlar (OlasilikKutlesi, BirikimliOlasilik) her n için çalışır.
    // Karar: C(n,k) büyük n'de double'a sığmaz (n ≳ 1030, tepe noktasında); Kombinasyon bu durumda
    //        +∞ döndürür, OlasilikKutlesi ise logaritma uzayında çalıştığı için taşmaz.
    public sealed class BinomTesti : TestHesabi
    {
        // Dağılım dizisinin üretileceği en büyük n (derleme zamanı sabiti)
        public const int DagilimSiniri = 1000;

        // P(K ≤ k | n, p0) bu eşiğin altındaysa süreç hedefi sağlamıyor sayılır (PDF bölüm 6)
        public const double HedefEsigi = 0.05;

        public override TestTuru Tur { get { return TestTuru.Binom; } }

        public override string Ad { get { return "Binom Dağılımı"; } }

        // E[K] = n·p̂ (beklenen başarı sayısı); ölçüm yoksa null
        public override double? Deger { get; }

        public override string KararlilikRolu
        {
            get { return "Hedefe uyum (Bernoulli / binom)"; }
        }

        // n: deneme (ölçüm) sayısı
        public readonly int N;

        // K: gözlenen başarı sayısı (BernoulliTesti'nden)
        public readonly int BasariSayisi;

        // p̂ = K / n (BernoulliTesti'nden); ölçüm yoksa NaN
        public readonly double OranSapka;

        // Var(K) = n p̂ (1 − p̂); ölçüm yoksa NaN (alan adı, Varyans() yöntemiyle çakışmasın diye VaryansDegeri; CS0102)
        public readonly double VaryansDegeri;

        // P(K = k_gözlenen | n, p̂); ölçüm yoksa NaN
        public readonly double GozlenenOlasilik;

        // Hedef uygunluk oranı p0 (HedefBilgisi'nden)
        public readonly double P0;

        // P(K ≤ k_gözlenen | n, p0); hesaplanamıyorsa null  (Kararlılık algoritmaları.pdf, bölüm 6)
        public readonly double? P0AltiOlasiligi;

        // P0AltiOlasiligi < 0,05 ise true: "süreç hedeflenen uygunluk oranını sağlamıyor"
        public readonly bool HedefiSaglamiyor;

        // Tek tek P(K = k), k = 0..n; n > DagilimSiniri ise (ya da ölçüm yoksa) BOŞ
        public readonly AkilliIsaretci<IReadOnlyList<double>> Dagilim;

        // Dağılım dizisindeki olasılıkların toplamı (tutarlılık göstergesi, ≈ 1); dizi boşsa NaN
        public readonly double DagilimToplami;

        // Dağılım üretilirken değişen koşan toplam: double volatile olamaz (CS0677), bu yüzden
        // özel alan + Volatile.Read/Write kullanılır (KURALLAR madde 5)
        private double kosanToplam;

        public BinomTesti(HesapBaglami baglam) : base(baglam)
        {
            // K ve p̂ hazır: aynı hesap tekrarlanmaz. Bernoulli bağlamda yoksa istisna yerine "veri yetersiz" dalı.
            BernoulliTesti bernoulli = baglam.Var<BernoulliTesti>() ? baglam.Bul<BernoulliTesti>() : null;
            BasariSayisi = bernoulli != null ? bernoulli.BasariSayisi : 0;
            N = bernoulli != null ? bernoulli.Denemeler.Adres.Count : 0;
            // Hedef henüz belirlenmediyse (HedefVar yok) p0 ölçüm kümesinden okunur; Hedef çağrısı istisna fırlatmasın
            P0 = baglam.HedefVar ? baglam.Hedef.Adres.P0 : baglam.Kume.Adres.P0;

            if (bernoulli == null || N == 0 || !bernoulli.Deger.HasValue)
            {
                // Veri yetersiz: tanımlı davranış (istisna yok)
                Deger = null;
                OranSapka = double.NaN;
                VaryansDegeri = double.NaN;
                GozlenenOlasilik = double.NaN;
                P0AltiOlasiligi = null;
                HedefiSaglamiyor = false;
                DagilimToplami = double.NaN;
                Dagilim = BosDagilim();
                return;
            }

            OranSapka = bernoulli.Deger.Value;
            Deger = Beklenen(N, OranSapka);
            VaryansDegeri = Varyans(N, OranSapka);
            GozlenenOlasilik = OlasilikKutlesi(N, BasariSayisi, OranSapka);

            // Hedef eşiği: P(K ≤ k | n, p0); p0 [0,1] dışındaysa tanımsız
            P0AltiOlasiligi = (P0 >= 0 && P0 <= 1) ? (double?)BirikimliOlasilik(N, BasariSayisi, P0) : null;
            HedefiSaglamiyor = P0AltiOlasiligi.HasValue && P0AltiOlasiligi.Value < HedefEsigi;

            if (N > DagilimSiniri)
            {
                // Büyük n: tek tek olasılıklar listelenmez
                DagilimToplami = double.NaN;
                Dagilim = BosDagilim();
            }
            else
            {
                var dizi = DagilimUret(N, OranSapka);
                Dagilim = AkilliIsaretci<IReadOnlyList<double>>.Olustur(new ReadOnlyCollection<double>(dizi));
                DagilimToplami = Volatile.Read(ref kosanToplam);
            }
        }

        // k = 0..n için P(K = k) dizisi; koşan toplam döngüde değiştiği için Volatile ile tutulur
        private double[] DagilimUret(int n, double p)
        {
            var dizi = new double[n + 1];
            Volatile.Write(ref kosanToplam, 0.0);
            for (int k = 0; k <= n; k++)
            {
                dizi[k] = OlasilikKutlesi(n, k, p);
                Volatile.Write(ref kosanToplam, Volatile.Read(ref kosanToplam) + dizi[k]);
            }
            return dizi;
        }

        // Boş dağılım dizisi (n büyük ya da veri yok)
        private static AkilliIsaretci<IReadOnlyList<double>> BosDagilim()
        {
            return AkilliIsaretci<IReadOnlyList<double>>.Olustur(new ReadOnlyCollection<double>(new double[0]));
        }

        // ---------------------------------------------------------------- formül fonksiyonları

        // ln C(n,k) = Σ_{i=1..k} [ln(n−k+i) − ln i]   (madde 10; C(n,k) = n!/(k!(n−k)!))
        // Simetri C(n,k) = C(n,n−k) ile döngü min(k, n−k) adımdır. Geçersiz k için −∞ (C = 0).
        public static double LogKombinasyon(int n, int k)
        {
            if (n < 0 || k < 0 || k > n) return double.NegativeInfinity;
            if (k > n - k) k = n - k;
            double toplam = 0;
            for (int i = 1; i <= k; i++)
                toplam += Math.Log(n - k + i) - Math.Log(i);
            return toplam;
        }

        // C(n,k) = n! / (k! (n−k)!)   (madde 10)
        // Çarpımsal biçim: C ← C·(n−k+i)/i; her adımda sonuç tam bir tam sayıdır (n küçükken kesin).
        // Geçersiz k için 0; double'a sığmazsa +∞ (bkz. sınıf başı "Karar").
        public static double Kombinasyon(int n, int k)
        {
            if (n < 0 || k < 0 || k > n) return 0;
            if (k > n - k) k = n - k;
            double sonuc = 1;
            for (int i = 1; i <= k; i++)
            {
                sonuc = sonuc * (n - k + i) / i;
                if (double.IsInfinity(sonuc)) return double.PositiveInfinity;
            }
            // Tam sayı olması gereken sonuçtaki yuvarlama artığını gider (2^53'e kadar kesin)
            return sonuc < 9007199254740992.0 ? Math.Round(sonuc) : sonuc;
        }

        // P(K = k) = C(n,k) pᵏ (1−p)ⁿ⁻ᵏ   (madde 10)
        // Taşmayı önlemek için logaritma uzayında: exp(ln C + k ln p + (n−k) ln(1−p)).
        // Uç durumlar: p = 0 → yalnız k = 0; p = 1 → yalnız k = n. Geçersiz k ya da p için 0 / NaN.
        public static double OlasilikKutlesi(int n, int k, double p)
        {
            if (n < 0 || double.IsNaN(p) || p < 0 || p > 1) return double.NaN;
            if (k < 0 || k > n) return 0;
            if (p == 0) return k == 0 ? 1 : 0;
            if (p == 1) return k == n ? 1 : 0;
            double logOlasilik = LogKombinasyon(n, k) + k * Math.Log(p) + (n - k) * Math.Log(1 - p);
            return Math.Min(1, Math.Exp(logOlasilik));
        }

        // P(K ≤ k) = Σ_{j=0..k} C(n,j) pʲ (1−p)ⁿ⁻ʲ   (madde 10)
        // MathNet Binomial.CDF (tamamlanmamış beta fonksiyonu) kullanılır; BirikimliToplam ile çapraz doğrulanır.
        public static double BirikimliOlasilik(int n, int k, double p)
        {
            if (n < 0 || double.IsNaN(p) || p < 0 || p > 1) return double.NaN;
            if (k < 0) return 0;
            if (k >= n) return 1;
            double sonuc = MathNet.Numerics.Distributions.Binomial.CDF(p, n, k);
            return Math.Max(0, Math.Min(1, sonuc));
        }

        // Aynı değerin doğrudan toplam hâli (çapraz doğrulama ve küçük n için): Σ_{j=0..k} P(K = j)   (madde 10)
        public static double BirikimliToplam(int n, int k, double p)
        {
            if (n < 0 || double.IsNaN(p) || p < 0 || p > 1) return double.NaN;
            if (k < 0) return 0;
            if (k >= n) return 1;
            double toplam = 0;
            for (int j = 0; j <= k; j++) toplam += OlasilikKutlesi(n, j, p);
            return Math.Min(1, toplam);
        }

        // E[K] = n p   (madde 10)
        public static double Beklenen(int n, double p)
        {
            return n * p;
        }

        // Var(K) = n p (1−p)   (madde 10)
        public static double Varyans(int n, double p)
        {
            return n * p * (1 - p);
        }

        // Rapor cümlesi: P(K ≤ k | n, p0) değeri ve hedef sonucu (Kararlılık algoritmaları.pdf, bölüm 6)
        public string HedefYorumu()
        {
            if (!P0AltiOlasiligi.HasValue)
                return "Hedef uygunluk oranı sınaması hesaplanamadı";
            string baslik = "P(K ≤ " + BasariSayisi + " | n = " + N + ", p0 = " + Bicim.Sayi(P0) + ") = " + Bicim.P(P0AltiOlasiligi);
            return HedefiSaglamiyor
                ? baslik + " < 0,05: süreç hedeflenen uygunluk oranını sağlamıyor"
                : baslik + " ≥ 0,05: hedeflenen uygunluk oranı reddedilmiyor";
        }

        public override string Ozet()
        {
            if (!Deger.HasValue) return "Binom: hesaplanamadı";
            return "Binom: n·p = " + Bicim.Sayi(Deger) + " (n = " + N + ", p̂ = " + Bicim.Sayi(OranSapka) + ")";
        }
    }
}
