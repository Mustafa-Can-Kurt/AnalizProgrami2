using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using AnalizProgrami2.Hesap.Testler;
using AnalizProgrami2.Veri;

namespace AnalizProgrami2.Hesap.Grafikler
{
    // Kararlılık eğrisi: kümülatif (koşan) ortalama eğrisi ve çevresindeki hata bandı.
    // Kaynak: Istatistik_Formulleri.pdf madde 14; Kararlılık algoritmaları.pdf "4. Kararlılık eğrisinin kararlılığı".
    //
    //   m_t = (1/t) Σ x_i  (t = 1..n)         yinelemeli: m_t = m_{t−1} + (x_t − m_{t−1}) / t
    //   Hata bandı: m_n ± 2·s/√t              (s = uzun dönem standart sapma, StandartSapmaTesti'nden)
    //   Kayan pencere ortalaması: x̄_t^(k) = (1/k) Σ_{i=t−k+1..t} x_i   (isteğe bağlı; çizimde kullanılmaz)
    //   Örnek x = (4, 6, 6, 8, 10): m = (4; 5; 5,33; 6; 6,8), s/√t = (2,28; 1,61; 1,32; 1,14; 1,02)
    //
    // Kararlılık bileşeni:  d_kar = d1^0,5 · d2^0,5
    //   d1 = D(z; 1, 3),  z = max_{t ≥ n/2} |m_t − m_n| / (s/√(n/2))                    (yakınsama)
    //   d2 = Dp(p),       χ² = (k−1)·s²(blok ortalamaları) / (σ̂²/bs),  σ̂ = MR̄/1,128 (kısa dönem), sd = k−1
    //
    // Karar: n < 16 ise (Baglam.Bloklar.Gecerli = false) d2 atlanır, d1'in üssü 1 olur (KURALLAR EK-B).
    // Karar: z için uzun dönem s; χ² paydasında kısa dönem σ̂ (PDF 4.2; seviye kayması s'yi şişirip χ²'yi gizlemesin). σ̂ ≤ 0 (sabit seri) ise z = 0, d1 = 1, χ² = 0, p = 1, d2 = 1.
    // Karar: kayan pencere ortalamasında t < k iken eldeki t değerin ortalaması alınır (pencere dolana dek kısmi pencere).
    public sealed class KararlilikEgrisiGrafigi : GrafikHesabi
    {
        // Bileşendeki alt skor üsleri (belge: d_kar = d1^0,5 · d2^0,5)
        private const double Us1 = 0.5;
        private const double Us2 = 0.5;

        // Yuvarlama artığını sıfırdan ayırmak için göreli eşik
        private const double Esik = 1e-12;

        public override GrafikTuru Tur { get { return GrafikTuru.KararlilikEgrisi; } }
        public override string Ad { get { return "Kararlılık Eğrisi"; } }
        public override string Baslik { get { return "Kararlılık Eğrisi"; } }
        public override KararlilikBileseni Bilesen { get; }

        // m_t, t = 1..n (n < 2 ise boş)
        public readonly AkilliIsaretci<IReadOnlyList<double>> KumulatifOrtalama;

        // s/√t, t = 1..n (s yoksa boş)
        public readonly AkilliIsaretci<IReadOnlyList<double>> StandartHata;

        // Hata bandının alt ve üst sınırı: m_n ∓ 2·s/√t (s yoksa boş)
        public readonly AkilliIsaretci<IReadOnlyList<double>> BantAlt;
        public readonly AkilliIsaretci<IReadOnlyList<double>> BantUst;

        // Son kümülatif ortalama m_n ve uzun dönem s; hesaplanamıyorsa null
        public readonly double? SonOrtalama;
        public readonly double? Sapma;

        // d1'in girdisi z (yakınsama), d2'nin girdileri χ² ve p; hesaplanamıyorsa / atlandıysa null
        public readonly double? YakinsamaZ;
        public readonly double? KhiKare;
        public readonly double? BlokP;

        public KararlilikEgrisiGrafigi(HesapBaglami baglam) : base(baglam)
        {
            // Ölçümleri adresle çek: işaretçinin gösterdiği dizi kopyalanmaz
            IReadOnlyList<double> x = baglam.Kume.Adres.Degerler.Adres;
            int n = x.Count;

            // s: StandartSapmaTesti'nde hazır (yeniden hesaplanmaz); yoksa null (kural 8: istisna yok)
            double? s = null;
            if (baglam.Var<StandartSapmaTesti>())
                s = baglam.Bul<StandartSapmaTesti>().Deger;
            Sapma = s;

            // Çizim serileri n ≥ 2 iken üretilir (n < 8 olsa da)
            double[] m = n >= 2 ? KumulatifOrtalamaSerisi(x) : new double[0];
            KumulatifOrtalama = Sar(m);
            if (m.Length > 0) SonOrtalama = m[m.Length - 1];

            if (m.Length > 0 && s.HasValue)
            {
                double mn = m[m.Length - 1];
                var se = StandartHataSerisi(s.Value, n);
                var alt = new double[n];
                var ust = new double[n];
                for (int t = 1; t <= n; t++)
                {
                    alt[t - 1] = BantSiniri(mn, s.Value, t, -1);
                    ust[t - 1] = BantSiniri(mn, s.Value, t, +1);
                }
                StandartHata = Sar(se);
                BantAlt = Sar(alt);
                BantUst = Sar(ust);
            }
            else
            {
                StandartHata = Sar(new double[0]);
                BantAlt = Sar(new double[0]);
                BantUst = Sar(new double[0]);
            }

            // ---- Kararlılık bileşeni ----
            if (n < KararlilikAgirliklari.EnAzOlcum)
            {
                Bilesen = KararlilikBileseni.Hesaplanamadi(Ad, KararlilikAgirliklari.KararlilikEgrisi,
                    "en az " + KararlilikAgirliklari.EnAzOlcum + " ölçüm gerekli");
                return;
            }
            if (!s.HasValue)
            {
                Bilesen = KararlilikBileseni.Hesaplanamadi(Ad, KararlilikAgirliklari.KararlilikEgrisi,
                    "standart sapma hesaplanamadı");
                return;
            }

            bool blokVar = baglam.Bloklar.Adres.Gecerli;
            var altSkorlar = new List<AltSkor>();

            // 1) Yakınsama
            double z = Yakinsama(m, x, s.Value);
            YakinsamaZ = z;
            double d1 = Istenebilirlik.D(z, 1, 3);
            string a1 = (z <= 1 ? "ortalama yerleşti" : "ortalama yerleşmedi") + ": yakınsama z = " + Bicim.Sayi(z);
            altSkorlar.Add(new AltSkor("Yakınsama", d1, blokVar ? Us1 : 1.0, a1));

            // 2) Blok ortalamalarının homojenliği (yalnızca n ≥ 16)
            string not = null;
            if (blokVar)
            {
                BlokVerisi b = baglam.Bloklar.Adres;
                double[] bo = BlokOrtalamalari(x, b);
                double chi = KhiKareIstatistigi(bo, baglam.HareketliAralik.Adres.SigmaSapka, b.Bs);
                double p = Istenebilirlik.KhiKareSagKuyruk(chi, b.K - 1);
                KhiKare = chi;
                BlokP = p;
                double d2 = Istenebilirlik.Dp(p);
                string a2 = (p >= 0.05 ? "blok ortalamaları homojen" : "blok ortalamaları homojen değil")
                    + " (p = " + Bicim.P(p) + ")";
                altSkorlar.Add(new AltSkor("Blok ortalamalarının homojenliği", d2, Us2, a2));
            }
            else
            {
                not = "blok testi atlandı (n<16)";
            }

            Bilesen = new KararlilikBileseni(Ad, KararlilikAgirliklari.KararlilikEgrisi, altSkorlar, not);
        }

        // Diziyi salt okunur koleksiyona sarar; işaretçi tek sahiple başlar
        private static AkilliIsaretci<IReadOnlyList<double>> Sar(double[] dizi)
        {
            return AkilliIsaretci<IReadOnlyList<double>>.Olustur(new ReadOnlyCollection<double>(dizi));
        }

        // Koşan ortalamayı tutan iç sınıf: ortalama ve sayaç döngüde sürekli değiştiği için
        // volatile / Volatile.Read-Write kullanılır (KURALLAR madde 5; double volatile olamaz).
        private sealed class KosanOrtalama
        {
            private double ortalama;            // m_{t−1}; Volatile.Read/Write ile erişilir
            private volatile int sayac;         // şu ana dek işlenen ölçüm sayısı (t − 1)

            // m_t = m_{t−1} + (x_t − m_{t−1}) / t
            public double Ilerlet(double xt)
            {
                int t = sayac + 1;
                double onceki = Volatile.Read(ref ortalama);
                double yeni = onceki + (xt - onceki) / t;
                Volatile.Write(ref ortalama, yeni);
                sayac = t;
                return yeni;
            }
        }

        // Formül: m_t = m_{t−1} + (x_t − m_{t−1}) / t   (madde 14; yinelemeli biçim büyük toplam taşmasından kaçınır)
        // Örnek: x = (4, 6, 6, 8, 10) → (4; 5; 5,33; 6; 6,8)
        public static double[] KumulatifOrtalamaSerisi(IReadOnlyList<double> x)
        {
            var m = new double[x.Count];
            var kosan = new KosanOrtalama();
            for (int i = 0; i < x.Count; i++)
                m[i] = kosan.Ilerlet(x[i]);
            return m;
        }

        // Formül: s/√t, t = 1..n   (madde 14; örnek s = 2,28 → 2,28; 1,61; 1,32; 1,14; 1,02)
        public static double[] StandartHataSerisi(double s, int n)
        {
            var se = new double[n];
            for (int t = 1; t <= n; t++)
                se[t - 1] = s / Math.Sqrt(t);
            return se;
        }

        // Formül: hata bandı  m_n + işaret · 2·s/√t   (madde 14; işaret −1 alt, +1 üst sınır)
        public static double BantSiniri(double sonOrtalama, double s, int t, int isaret)
        {
            return sonOrtalama + isaret * 2 * s / Math.Sqrt(t);
        }

        // Formül: kayan pencere ortalaması x̄_t^(k) = (1/k) Σ_{i=t−k+1..t} x_i   (madde 14)
        // Queue<double> ile pencere kayar; t < k iken eldeki değerlerin ortalaması alınır. k < 1 ise boş dizi.
        public static double[] KayanPencereOrtalamasi(IReadOnlyList<double> x, int k)
        {
            if (k < 1) return new double[0];
            var sonuc = new double[x.Count];
            var pencere = new Queue<double>();
            double toplam = 0;
            for (int i = 0; i < x.Count; i++)
            {
                pencere.Enqueue(x[i]);
                toplam += x[i];
                if (pencere.Count > k) toplam -= pencere.Dequeue();
                sonuc[i] = toplam / pencere.Count;
            }
            return sonuc;
        }

        // Formül: z = max_{t ≥ n/2} |m_t − m_n| / (s/√(n/2))   (Kararlılık algoritmaları.pdf, 4.1)
        // t 1 tabanlıdır; s = 0 ya da fark yuvarlama artığıysa z = 0 (eğri yatay).
        public static double Yakinsama(IReadOnlyList<double> m, IReadOnlyList<double> x, double s)
        {
            int n = m.Count;
            if (n < 2) return 0;
            double mn = m[n - 1];

            double enBuyukX = 0;
            for (int i = 0; i < x.Count; i++) enBuyukX = Math.Max(enBuyukX, Math.Abs(x[i]));

            double enBuyukFark = 0;
            for (int t = 1; t <= n; t++)
            {
                if (2.0 * t < n) continue;          // t ≥ n/2
                enBuyukFark = Math.Max(enBuyukFark, Math.Abs(m[t - 1] - mn));
            }

            if (s <= 0 || enBuyukFark <= Esik * enBuyukX) return 0;
            return enBuyukFark / (s / Math.Sqrt(n / 2.0));
        }

        // Formül: blok ortalamaları  b_j = (1/bs) Σ x_{j·bs+i}, j = 0..k−1  (ilk k·bs ölçüm; BlokVerisi'ndeki karar)
        public static double[] BlokOrtalamalari(IReadOnlyList<double> x, BlokVerisi b)
        {
            var bo = new double[b.K];
            for (int j = 0; j < b.K; j++)
            {
                double toplam = 0;
                for (int i = 0; i < b.Bs; i++) toplam += x[j * b.Bs + i];
                bo[j] = toplam / b.Bs;
            }
            return bo;
        }

        // Formül: χ² = (k−1)·s²(blok ortalamaları) / (σ̂²/bs) = Σ(b_j − b̄)² / (σ̂²/bs)   (4.2; σ̂ = MR̄/1,128; sd = k−1)
        // σ̂ ≤ 0 (sabit seri) ise blok ortalamaları da eşittir → χ² = 0.
        public static double KhiKareIstatistigi(IReadOnlyList<double> blokOrtalamalari, double sigmaSapka, int bs)
        {
            int k = blokOrtalamalari.Count;
            if (k < 2 || sigmaSapka <= 0) return 0;

            double ort = 0;
            for (int j = 0; j < k; j++) ort += blokOrtalamalari[j];
            ort /= k;

            double kareler = 0;
            for (int j = 0; j < k; j++)
            {
                double f = blokOrtalamalari[j] - ort;
                kareler += f * f;
            }
            return kareler / (sigmaSapka * sigmaSapka / bs);
        }

        public override string Ozet()
        {
            if (!SonOrtalama.HasValue) return "Kararlılık eğrisi: çizilemedi (en az 2 ölçüm gerekir)";
            string satir = "Kararlılık eğrisi: son kümülatif ortalama " + Bicim.Sayi(SonOrtalama);
            if (Bilesen.Hesaplandi) satir += ", bileşen " + Bicim.Yuzde(Bilesen.Yuzde);
            return satir;
        }
    }
}
