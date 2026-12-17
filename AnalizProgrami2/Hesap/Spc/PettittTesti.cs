using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AnalizProgrami2.Veri;

namespace AnalizProgrami2.Hesap.Spc
{
    // Adım 4 — Pettitt testi: kırılma (değişim) noktası.
    // Kaynak: Kararlilik_Istatistiksel_Analiz.pdf, bölüm 2.4.
    //
    //   r_i = x_i'nin tüm seri içindeki sırası (en küçük = 1; eşitlikte ortalama sıra)
    //   U_k = 2 Σ_{i=1}^{k} r_i − k(n+1),   k = 1, …, n−1
    //   K = max_k |U_k|,   k* = |U_k|'nın en büyük olduğu k (olası kırılma noktası)
    //   p ≈ 2 exp( −6K² / (n³ + n²) )
    //   p < 0,05 ise k*. ölçümden sonra seviye değişmiştir.
    //
    // H0: kırılma noktası yoktur (Soru: seviye bir noktada kırılmış mı?).
    //
    // Kararlar (belgede belirtilmemiş yerler):
    //  - Karar: n < 8 ise adım hesaplanamaz (EK-B). Eşitlikte ortalama sıra kullanılır (görev tanımı).
    //  - Karar: p ≈ 2exp(·) 1'i aşabilir; p > 1 ise 1'e kıstırılır.
    //  - Karar: K = 0 (sabit seri, bütün sıralar eşit) ise kırılma yoktur: KirilmaNoktasi = null, p = 1.
    //  - Karar: |U_k| eşit en büyük birden çok k varsa en küçük k seçilir (ilk bulunan).
    //  - Karar: U_{k*} > 0 ise ilk k ölçümün sıraları ortalamanın üstündedir → seviye k*'dan sonra DÜŞMÜŞTÜR;
    //    U_{k*} < 0 ise ARTMIŞTIR. Karar metninde yön bu işaretten yazılır.
    //  - Karar: Karar metninde kırılma, ölçüm numarası (k*) ile verilir; ölçüm kümesinde tarih varsa ayrıca
    //    k*. ölçümün tarihi (gg.aa.yyyy) eklenir, yoksa yalnızca sıra yazılır.
    //  - Karar: Kararsız ⇔ p < 0,05.
    public sealed class PettittTesti : SpcAdimi
    {
        // En az ölçüm sayısı (EK-B: n < 8 → hesaplanamadı)
        public const int EnAzOlcum = 8;

        // Anlamlılık düzeyi α
        public const double Alfa = 0.05;

        // U_k serisi (k = 1..n−1); hesaplanamadıysa boş
        public readonly AkilliIsaretci<IReadOnlyList<double>> UkSerisi;

        // K = max|U_k|; hesaplanamadıysa null
        public readonly double? K;

        // Kırılma noktası k* (1 tabanlı: k*. ölçümden SONRA seviye değişir); kırılma yoksa / hesaplanamadıysa null
        public readonly int? KirilmaNoktasi;

        // p-değeri; hesaplanamadıysa null
        public readonly double? P;

        public override int Adim { get { return 4; } }
        public override string Ad { get { return "Adım 4 — Pettitt testi"; } }
        public override string Soru { get { return "Seviye bir noktada kırılmış mı?"; } }
        public override string Yontem { get { return "Pettitt testi"; } }
        public override string H0 { get { return "Kırılma noktası yoktur"; } }

        // Yalnızca kurucuda atanır (sonradan değişmez)
        public override SpcSonucu Sonuc { get; }

        public PettittTesti(HesapBaglami baglam) : base(baglam)
        {
            // Ölçümler adresle çekilir; dizi kopyalanmaz
            OlcumKumesi kume = baglam.Kume.Adres;
            IReadOnlyList<double> x = kume.Degerler.Adres;
            int n = x.Count;

            if (n < EnAzOlcum)
            {
                UkSerisi = AkilliIsaretci<IReadOnlyList<double>>.Olustur(new ReadOnlyCollection<double>(new double[0]));
                Sonuc = SpcSonucu.HesaplanamadiSonucu(
                    "Pettitt testi için en az " + EnAzOlcum + " ölçüm gerekli (n = " + n + ").");
                return;
            }

            // NaN / ∞ varsa sıralama anlamsızdır: tanımlı davranış = hesaplanamadı
            for (int i = 0; i < n; i++)
            {
                if (double.IsNaN(x[i]) || double.IsInfinity(x[i]))
                {
                    UkSerisi = AkilliIsaretci<IReadOnlyList<double>>.Olustur(new ReadOnlyCollection<double>(new double[0]));
                    Sonuc = SpcSonucu.HesaplanamadiSonucu("Ölçümlerde sayı olmayan değer var.");
                    return;
                }
            }

            double[] sira = Siralar(x);
            double[] u = UkHesapla(sira);
            UkSerisi = AkilliIsaretci<IReadOnlyList<double>>.Olustur(new ReadOnlyCollection<double>(u));

            int kYildiz;
            double kBuyuk = EnBuyukMutlak(u, out kYildiz);
            double p = PDegeri(kBuyuk, n);

            K = kBuyuk;
            P = p;
            // K = 0: tüm U_k sıfır, anlamlı bir kırılma noktası yok
            if (kBuyuk > 0) KirilmaNoktasi = kYildiz;

            bool kirilma = p < Alfa;
            // Karar metnindeki yön ve k* için ilgili U değeri (u dizisi 0 tabanlı: U_k → u[k−1])
            double uYildiz = kBuyuk > 0 ? u[kYildiz - 1] : 0;
            Sonuc = new SpcSonucu(true, p, kirilma, IstatistikMetni(kBuyuk, kYildiz, p),
                KararMetni(kirilma, kYildiz, uYildiz, kume));
        }

        // r_i: ortalama sıra (en küçük değer 1; eşit değerler ilgili sıraların ortalamasını alır) — PDF 2.4
        // Gelen dizi değiştirilmez; yalnızca indeks dizisi sıralanır.
        public static double[] Siralar(IReadOnlyList<double> x)
        {
            int n = x.Count;
            double[] anahtar = new double[n];
            int[] indeks = new int[n];
            for (int i = 0; i < n; i++)
            {
                anahtar[i] = x[i];
                indeks[i] = i;
            }
            Array.Sort(anahtar, indeks);

            double[] r = new double[n];
            int bas = 0;
            while (bas < n)
            {
                int son = bas + 1;
                while (son < n && anahtar[son].CompareTo(anahtar[bas]) == 0) son++;

                // bas..son−1 arası eşit: 1 tabanlı sıralar bas+1..son, ortalaması (bas+1+son)/2
                double ortalamaSira = (bas + 1 + son) / 2.0;
                for (int i = bas; i < son; i++) r[indeks[i]] = ortalamaSira;
                bas = son;
            }
            return r;
        }

        // U_k = 2 Σ_{i≤k} r_i − k(n+1),  k = 1..n−1  — PDF 2.4. Dönen dizide U_k, (k−1). eleman.
        // Koşan toplam yerel değişkende tutulur (tek iş parçacığı; paylaşılan durum yok).
        public static double[] UkHesapla(IReadOnlyList<double> sira)
        {
            int n = sira.Count;
            double[] u = new double[Math.Max(0, n - 1)];

            double kosanToplam = 0;
            for (int k = 1; k <= n - 1; k++)
            {
                // Koşan toplam: Σ_{i≤k} r_i (ortalama sıralar yarım tam sayı → toplam tam doğru)
                kosanToplam += sira[k - 1];
                u[k - 1] = 2.0 * kosanToplam - k * (n + 1.0);
            }
            return u;
        }

        // K = max|U_k| ve onu veren k* (eşitlikte en küçük k); k* 1 tabanlıdır
        public static double EnBuyukMutlak(IReadOnlyList<double> u, out int kYildiz)
        {
            double enBuyuk = 0;
            kYildiz = 0;
            for (int k = 1; k <= u.Count; k++)
            {
                double m = Math.Abs(u[k - 1]);
                if (m > enBuyuk)
                {
                    enBuyuk = m;
                    kYildiz = k;
                }
            }
            return enBuyuk;
        }

        // p ≈ 2 exp( −6K² / (n³ + n²) ), 1'e kıstırılır — PDF 2.4
        public static double PDegeri(double k, int n)
        {
            double nn = n;
            double p = 2.0 * Math.Exp(-6.0 * k * k / (nn * nn * nn + nn * nn));
            return Math.Min(1.0, p);
        }

        private static string IstatistikMetni(double k, int kYildiz, double p)
        {
            string kirilma = kYildiz > 0 ? "k* = " + kYildiz : "k* yok";
            return "K = " + Bicim.Sayi(k) + ", " + kirilma + ", p: " + Bicim.P(p);
        }

        // k*. ölçüm: tarih varsa "12. ölçüm (03.05.2026)", yoksa "12. ölçüm"
        private static string OlcumAdi(OlcumKumesi kume, int k)
        {
            string ad = k + ". ölçüm";
            if (kume.Tarihler != null)
            {
                IReadOnlyList<DateTime?> tarih = kume.Tarihler.Adres;
                if (k - 1 < tarih.Count && tarih[k - 1].HasValue)
                    ad += " (" + tarih[k - 1].Value.ToString("dd.MM.yyyy") + ")";
            }
            return ad;
        }

        private static string KararMetni(bool kirilma, int kYildiz, double uYildiz, OlcumKumesi kume)
        {
            if (!kirilma)
                return "Anlamlı bir kırılma noktası yok (p ≥ 0,05); seviye sabit kalmış.";

            // U_k* > 0: ilk k ölçümün sıraları yüksek → sonrasında seviye düşmüş
            string yon = uYildiz > 0 ? "düşmüş" : "artmış";
            return "Seviye " + OlcumAdi(kume, kYildiz) + " sonrasında " + yon + " (kırılma noktası k* = " + kYildiz + ").";
        }

        public override string Ozet()
        {
            if (!Sonuc.Hesaplandi) return Ad + ": " + Sonuc.Karar;
            return Ad + ": " + Sonuc.Istatistik + " — " + Sonuc.Karar;
        }
    }
}
