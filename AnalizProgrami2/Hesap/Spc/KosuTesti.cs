using System;
using System.Collections.Generic;
using AnalizProgrami2.Hesap.Testler;

namespace AnalizProgrami2.Hesap.Spc
{
    // SPC Adım 2: Runs (Wald–Wolfowitz koşu) testi — rastgelelik.
    // Kaynak: Kararlilik_Istatistiksel_Analiz.pdf, 2.2.
    // Değerler medyanın üstünde (+) / altında (−) işaretlenir; medyana eşitler atılır.
    // Aynı işaretli kesintisiz dizilere "koşu" denir. R = koşu sayısı, n1 = üst, n2 = alt değer sayısı.
    //   E(R)   = 2·n1·n2/(n1+n2) + 1
    //   Var(R) = 2·n1·n2·(2·n1·n2 − n1 − n2) / ((n1+n2)²·(n1+n2−1))
    //   Z      = (R − E(R)) / √Var(R),   p = 2·(1 − Φ(|Z|))
    // H0: seri rastgeledir. |Z| > 1,96 ⇒ H0 reddedilir.
    //   Z < 0 (az koşu): kümelenme / kayma.   Z > 0 (çok koşu): aşırı ayar ya da iki kaynak arasında gidip gelme.
    public sealed class KosuTesti : SpcAdimi
    {
        // α = 0,05 iki yönlü kritik değer (PDF 2.2: |Z| > 1,96)
        public const double KritikZ = 1.96;

        // Sonuç hesaplanamadıysa NaN / 0 kalır (istisna yok)
        public readonly int R;        // koşu sayısı
        public readonly int N1;       // medyanın üstündeki değer sayısı
        public readonly int N2;       // medyanın altındaki değer sayısı
        public readonly double BeklenenR;
        public readonly double Z;

        public override int Adim { get { return 2; } }
        public override string Ad { get { return "Adım 2 — Runs (koşu) testi"; } }
        public override string Soru { get { return "Ardışık değerler rastgele mi?"; } }
        public override string Yontem { get { return "Runs (koşu) testi"; } }
        public override string H0 { get { return "Seri rastgeledir (bağımsız)"; } }

        // Sonuç kurucuda bir kez kurulur (get-only)
        public override SpcSonucu Sonuc { get; }

        public KosuTesti(HesapBaglami baglam) : base(baglam)
        {
            IReadOnlyList<double> x = baglam.Kume.Adres.Degerler.Adres;
            BeklenenR = double.NaN;
            Z = double.NaN;

            // EK-B: n < 8 ⇒ hesaplanamadı
            if (x.Count < 8)
            {
                Sonuc = SpcSonucu.HesaplanamadiSonucu("Runs testi için en az 8 ölçüm gerekli.");
                return;
            }

            double? medyan = MedyanTesti.Medyan(x);
            int r, n1, n2;
            KosuSayisi(x, medyan.Value, out r, out n1, out n2);
            R = r; N1 = n1; N2 = n2;

            // Karar: medyanın bir tarafında hiç değer yoksa (n1 = 0 ya da n2 = 0, ör. sabit seri ya da
            // değerlerin çoğu medyana eşit) ya da Var(R) = 0 ise (n1 = n2 = 1) test tanımsızdır.
            double varyans = KosuVaryansi(n1, n2);
            if (n1 == 0 || n2 == 0 || !(varyans > 0))
            {
                Sonuc = SpcSonucu.HesaplanamadiSonucu(
                    "Runs testi tanımsız: medyanın üstünde n1 = " + n1 + ", altında n2 = " + n2
                    + " değer var (medyana eşitler atılır).");
                return;
            }

            BeklenenR = BeklenenKosu(n1, n2);
            Z = ZDegeri(r, BeklenenR, varyans);
            double p = PDegeri(Z);
            bool reddedildi = Math.Abs(Z) > KritikZ;

            string istatistik = "R = " + r + ", E(R) = " + Bicim.Sayi(BeklenenR) + ", n1 = " + n1 + ", n2 = " + n2
                + ", Z = " + Bicim.Sayi(Z) + ", p = " + Bicim.P(p);

            Sonuc = new SpcSonucu(true, p, reddedildi, istatistik, KararMetni(reddedildi, Z));
        }

        // Koşu sayımı: medyana eşitler atılır; kalan ± dizisinde işaret değiştikçe yeni koşu başlar.
        // Önceki işaret tek bir değişkende tutulur (kuyruk gerekmez: yalnızca son işaret lazım).
        //   R = 1 + (ardışık işaret değişimi sayısı).   — PDF 2.2
        public static void KosuSayisi(IReadOnlyList<double> x, double medyan, out int r, out int n1, out int n2)
        {
            r = 0; n1 = 0; n2 = 0;
            int onceki = 0;   // son işaret: +1 üst, −1 alt, 0 henüz yok
            for (int i = 0; i < x.Count; i++)
            {
                int isaret = x[i] > medyan ? 1 : (x[i] < medyan ? -1 : 0);
                if (isaret == 0) continue;            // medyana eşit: at
                if (isaret > 0) n1++; else n2++;
                if (isaret != onceki) r++;            // işaret değişti (ya da ilk nokta): yeni koşu
                onceki = isaret;
            }
        }

        // E(R) = 2·n1·n2/(n1+n2) + 1   — PDF 2.2
        public static double BeklenenKosu(int n1, int n2)
        {
            return 2.0 * n1 * n2 / (n1 + n2) + 1;
        }

        // Var(R) = 2·n1·n2·(2·n1·n2 − n1 − n2) / ((n1+n2)²·(n1+n2−1))   — PDF 2.2
        // n1 + n2 ≤ 1 ise tanımsız → 0 döner (çağıran 0'ı tanımsız sayar)
        public static double KosuVaryansi(int n1, int n2)
        {
            double n = (double)n1 + n2;
            if (n <= 1) return 0;
            double a = 2.0 * n1 * n2;
            return a * (a - n) / (n * n * (n - 1));
        }

        // Z = (R − E(R)) / √Var(R)   — PDF 2.2
        public static double ZDegeri(int r, double beklenen, double varyans)
        {
            return (r - beklenen) / Math.Sqrt(varyans);
        }

        // İki yönlü p = 2·(1 − Φ(|Z|)); 1'i aşamaz
        public static double PDegeri(double z)
        {
            return Math.Min(1.0, 2.0 * (1.0 - Istenebilirlik.NormalBirikimli(Math.Abs(z))));
        }

        // Karar metni (PDF 2.2): az koşu = kümelenme/kayma, çok koşu = aşırı ayar / iki kaynak
        private static string KararMetni(bool reddedildi, double z)
        {
            if (!reddedildi)
                return "Seri rastgele görünüyor: rastgelelik hipotezi reddedilemedi.";
            if (z < 0)
                return "Seri rastgele değil: az koşu var, kümelenme veya kayma var.";
            return "Seri rastgele değil: çok koşu var, aşırı ayar veya iki kaynak arasında gidip gelme olabilir.";
        }

        public override string Ozet()
        {
            return Ad + ": " + Sonuc.Istatistik + " — " + Sonuc.Karar;
        }
    }
}
