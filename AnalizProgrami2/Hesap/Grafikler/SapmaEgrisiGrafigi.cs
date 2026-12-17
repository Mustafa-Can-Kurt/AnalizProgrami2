using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AnalizProgrami2.Hesap.Testler;
using AnalizProgrami2.Veri;

namespace AnalizProgrami2.Hesap.Grafikler
{
    // Sapma eğrisi: eᵢ = xᵢ − T değerlerinin zaman grafiği (hedefe göre çizilmiş bireysel değer grafiği).
    // Kaynak: Istatistik_Formulleri.pdf madde 13; Kararlılık algoritmaları.pdf, "3. Sapma eğrisinin kararlılığı".
    //
    // Çizim verisi:
    //   eᵢ = xᵢ − T,   ē = (1/n) Σ eᵢ,   %eᵢ = 100·(xᵢ − T)/T,   zᵢ = (xᵢ − x̄)/s,   OMS = (1/n) Σ |xᵢ − x̄|
    //   Merkez 0, kontrol sınırları ±3σ̂ (σ̂ = MR̄ / 1,128)
    //   EWMA: z_t = λ e_t + (1 − λ) z_{t−1}, λ = 0,2, z_0 = 0;  sınır L = 3σ̂ √(λ / (2 − λ))
    //   Örnek (x = 4, 6, 6, 8, 10; T = 7): e = (−3, −1, −1, 1, 3), ē = −0,2, OMS = 1,76,
    //   z = (−1,23; −0,35; −0,35; 0,53; 1,40)
    //
    // Kararlılık bileşeni:  d_sap = d₁^0,40 · d₂^0,35 · d₃^0,25
    //   d₁ kural ihlalleri : r = (kural 1 + kural 4 + kural 5 ihlali) / n,  d₁ = max(0, 1 − r/0,10)
    //   d₂ EWMA            : d₂ = D(max|z_t| / L; 1, 2)
    //   d₃ doğrusal trend  : eᵢ = α + β·i eğiminin t istatistiği (n − 2 sd),  d₃ = D(|t|; 2, 4)
    // Kullanıcı kararı: kendi içinde kararlı ama hedef dışı süreç (T ≠ ortalama) bu eğride kararlı sayılmaz;
    // kural 4 (9 ardışık aynı taraf) ve EWMA birlikte düşer.
    //
    // Sonuç kurucuda hesaplanır, sonradan değişmez. Çizim sınıfı bu alanları okur, hiç hesap yapmaz.
    public sealed class SapmaEgrisiGrafigi : GrafikHesabi
    {
        // EWMA düzgünleştirme katsayısı λ (Kararlılık algoritmaları.pdf, "3. Sapma eğrisinin kararlılığı")
        public const double Lambda = 0.2;

        // Bileşen içi üsler (d₁ 0,40; d₂ 0,35; d₃ 0,25; toplam 1)
        public const double UsKural = 0.40;
        public const double UsEwma = 0.35;
        public const double UsTrend = 0.25;

        // d₁'deki ihlal oranı tavanı: r ≥ %10 ise d₁ = 0
        public const double IhlalOraniSiniri = 0.10;

        public override GrafikTuru Tur { get { return GrafikTuru.SapmaEgrisi; } }
        public override string Ad { get { return "Sapma Eğrisi"; } }
        public override string Baslik { get { return "Sapma Eğrisi"; } }
        public override KararlilikBileseni Bilesen { get; }

        // ---- Çizim verisi (içleri ReadOnlyCollection; kopyalanmadan adresle okunur) ----

        // eᵢ = xᵢ − T
        public readonly AkilliIsaretci<IReadOnlyList<double>> Sapma;

        // %eᵢ = 100·(xᵢ − T)/T;  T = 0 ise tanımsız olduğundan 0 yazılır (Karar)
        public readonly AkilliIsaretci<IReadOnlyList<double>> YuzdeSapma;

        // zᵢ = (xᵢ − x̄)/s;  s = 0 ise 0 (Karar: sabit seride standartlaştırma tanımsız)
        public readonly AkilliIsaretci<IReadOnlyList<double>> ZSkoru;

        // EWMA serisi z_t (z_0 = 0 başlangıcından sonraki n değer)
        public readonly AkilliIsaretci<IReadOnlyList<double>> EwmaSerisi;

        // Hedef T ve ortalama
        public readonly double T;
        public readonly double Ortalama;

        // ē ve OMS
        public readonly double OrtalamaSapma;
        public readonly double OrtalamaMutlakSapma;

        // Merkez çizgisi (her zaman 0), σ̂ ve ±3σ̂ kontrol sınırları. σ̂ = 0 ise sınır yoktur (SinirVar = false).
        public readonly double Merkez;
        public readonly double SigmaSapka;
        public readonly double UstSinir;       // +3σ̂
        public readonly double AltSinir;       // −3σ̂
        public readonly bool SinirVar;

        // EWMA sınırı ±L
        public readonly double EwmaSiniri;

        // Çalışma kuralı ihlalleri (kural 1, 4, 5 asgari set; çizimde ihlalli noktalar işaretlenir)
        public readonly CalismaKurallari Kurallar;

        // Bileşenin ham göstergeleri
        public readonly int IhlalSayisi;            // kural 1 + 4 + 5
        public readonly double IhlalOrani;          // r = ihlal / n
        public readonly double EwmaOrani;           // max|z_t| / L  (L = 0 ise 0)
        public readonly double EgimT;               // eğimin t istatistiği (n < 3 ise NaN)

        // "EWMA sınırı 2,2 kat aşıldı, trend t = 4,3" gibi tek satır alt skor yorumu
        public readonly string AltSkorYorumu;

        public SapmaEgrisiGrafigi(HesapBaglami baglam) : base(baglam)
        {
            // Ölçümleri ve hedefi adresle çek: kopya yok
            IReadOnlyList<double> x = baglam.Kume.Adres.Degerler.Adres;
            int n = x.Count;
            HareketliAralikVerisi mr = baglam.HareketliAralik.Adres;
            Merkez = 0;

            // x̄ hazır testten alınır; yoksa kendi formülüyle
            double ortalama = baglam.Var<AritmetikOrtalamaTesti>() && baglam.Bul<AritmetikOrtalamaTesti>().Deger.HasValue
                ? baglam.Bul<AritmetikOrtalamaTesti>().Deger.Value
                : AritmetikOrtalamaTesti.Ortalama(x);
            Ortalama = ortalama;

            // Karar: HedefiBelirle henüz çağrılmadıysa (kural 8: istisna yok) T = x̄ sayılır; bu, ideal değer
            // girilmediğindeki varsayılanla aynıdır (HedefBilgisi.Coz).
            T = baglam.HedefVar ? baglam.Hedef.Adres.T : ortalama;

            // s hazır testten alınır; yoksa (ya da n = 1 ise) 0 sayılır
            double s = 0;
            if (baglam.Var<StandartSapmaTesti>() && baglam.Bul<StandartSapmaTesti>().Deger.HasValue)
                s = baglam.Bul<StandartSapmaTesti>().Deger.Value;
            else if (n > 1)
                s = OrnekStandartSapma(x, ortalama);

            // Seriler
            double[] e = SapmaSerisi(x, T);
            var eListe = new ReadOnlyCollection<double>(e);
            Sapma = AkilliIsaretci<IReadOnlyList<double>>.Olustur(eListe);
            YuzdeSapma = AkilliIsaretci<IReadOnlyList<double>>.Olustur(
                new ReadOnlyCollection<double>(YuzdeSapmaSerisi(eListe, T)));
            ZSkoru = AkilliIsaretci<IReadOnlyList<double>>.Olustur(
                new ReadOnlyCollection<double>(ZSkorlari(x, ortalama, s)));

            OrtalamaSapma = OrtalamaSapmaHesapla(eListe);
            OrtalamaMutlakSapma = OrtalamaMutlakSapmaHesapla(x, ortalama);

            // Kontrol sınırları ±3σ̂
            SigmaSapka = mr.Gecerli ? mr.SigmaSapka : 0;
            SinirVar = SigmaSapka > 0;
            UstSinir = KontrolSiniri(SigmaSapka);
            AltSinir = -UstSinir;

            // EWMA ve sınırı
            double[] ewma = Ewma(eListe, Lambda);
            EwmaSerisi = AkilliIsaretci<IReadOnlyList<double>>.Olustur(new ReadOnlyCollection<double>(ewma));
            EwmaSiniri = EwmaSinir(SigmaSapka, Lambda);

            // Kural ihlalleri (CalismaKurallari kullanılır; hesap tekrarlanmaz)
            Kurallar = new CalismaKurallari(eListe, SigmaSapka);
            IhlalSayisi = Kurallar.AsgariSetToplami;
            IhlalOrani = n > 0 ? Math.Min(1.0, (double)IhlalSayisi / n) : 0;   // bir nokta birden çok kuralı ihlal edebilir; oran en çok %100

            EwmaOrani = EwmaOraniHesapla(ewma, EwmaSiniri);
            EgimT = DogrusalEgimT(eListe);

            Bilesen = BilesenKur(n);
            AltSkorYorumu = YorumKur();
        }

        // ---------------------------------------------------------------------------------------
        // Bileşen: d_sap = d₁^0,40 · d₂^0,35 · d₃^0,25   ("3. Sapma eğrisinin kararlılığı")
        // n < 8 ise hesaplanamaz (KararlilikAgirliklari.EnAzOlcum). Blok gerekmez; n ≥ 8 yeter.
        private KararlilikBileseni BilesenKur(int n)
        {
            if (n < KararlilikAgirliklari.EnAzOlcum)
                return KararlilikBileseni.Hesaplanamadi(Ad, KararlilikAgirliklari.SapmaEgrisi,
                    "en az " + KararlilikAgirliklari.EnAzOlcum + " ölçüm gerekli");

            double d1 = KuralSkoru(IhlalOrani);
            double d2 = EwmaSkoru(EwmaOrani);
            double d3 = TrendSkoru(EgimT);

            // Karar: σ̂ = 0 (sabit seri) ise kontrol sınırı yoktur; kural 1 ve EWMA sınırı tanımsızdır → ihlal yok.
            // Sabit ama hedef dışı seri yine de kural 4 (aynı taraf) ile yakalanır.
            string sinirNotu = SinirVar ? null : "σ̂ = 0: kontrol sınırı yok";

            var alt = new List<AltSkor>
            {
                new AltSkor("Kural ihlalleri", d1, UsKural,
                    IhlalSayisi + " ihlal, oran " + Bicim.Yuzde(IhlalOrani * 100)),
                new AltSkor("EWMA", d2, UsEwma, EwmaYorumu()),
                new AltSkor("Doğrusal trend", d3, UsTrend, TrendYorumu())
            };
            return new KararlilikBileseni(Ad, KararlilikAgirliklari.SapmaEgrisi, alt, sinirNotu);
        }

        private string EwmaYorumu()
        {
            if (!SinirVar) return "EWMA sınırı yok (σ̂ = 0)";
            return EwmaOrani > 1
                ? "EWMA sınırı " + Bicim.Sayi(Math.Round(EwmaOrani, 1)) + " kat aşıldı"
                : "EWMA sınır içinde (sınırın " + Bicim.Sayi(Math.Round(EwmaOrani, 2)) + " katı)";
        }

        private string TrendYorumu()
        {
            if (double.IsNaN(EgimT)) return "trend t hesaplanamadı";
            if (double.IsInfinity(EgimT)) return "trend t = ∞ (kusursuz doğrusal sürüklenme)";
            return "trend t = " + Bicim.Sayi(Math.Round(Math.Abs(EgimT), 1));
        }

        private string YorumKur()
        {
            return EwmaYorumu() + ", " + TrendYorumu();
        }

        // ---------------------------------------------------------------------------------------
        // Formül fonksiyonları (public static, saf)

        // eᵢ = xᵢ − T            (Istatistik_Formulleri.pdf, madde 13)
        public static double[] SapmaSerisi(IReadOnlyList<double> x, double t)
        {
            var e = new double[x.Count];
            for (int i = 0; i < e.Length; i++) e[i] = x[i] - t;
            return e;
        }

        // %eᵢ = 100·eᵢ/T          (madde 13);  T = 0 ise 0
        public static double[] YuzdeSapmaSerisi(IReadOnlyList<double> e, double t)
        {
            var y = new double[e.Count];
            if (t == 0) return y;
            for (int i = 0; i < y.Length; i++) y[i] = 100.0 * e[i] / t;
            return y;
        }

        // zᵢ = (xᵢ − x̄)/s         (madde 13);  s ≤ 0 ise 0
        public static double[] ZSkorlari(IReadOnlyList<double> x, double ortalama, double s)
        {
            var z = new double[x.Count];
            if (!(s > 0)) return z;
            for (int i = 0; i < z.Length; i++) z[i] = (x[i] - ortalama) / s;
            return z;
        }

        // ē = (1/n) Σ eᵢ          (madde 13)
        private static double OrtalamaSapmaHesapla(IReadOnlyList<double> e)
        {
            if (e.Count == 0) return 0;
            double t = 0;
            for (int i = 0; i < e.Count; i++) t += e[i];
            return t / e.Count;
        }

        // OMS = (1/n) Σ |xᵢ − x̄|  (madde 13)
        public static double OrtalamaMutlakSapmaHesapla(IReadOnlyList<double> x, double ortalama)
        {
            if (x.Count == 0) return 0;
            double t = 0;
            for (int i = 0; i < x.Count; i++) t += Math.Abs(x[i] - ortalama);
            return t / x.Count;
        }

        // Kontrol sınırı +3σ̂        (Kararlılık algoritmaları.pdf, 3. bölüm; madde 13)
        public static double KontrolSiniri(double sigmaSapka)
        {
            return 3 * sigmaSapka;
        }

        // EWMA: z_t = λ e_t + (1 − λ) z_{t−1}, z_0 = 0   (Kararlılık algoritmaları.pdf, 3. bölüm, alt skor 2)
        public static double[] Ewma(IReadOnlyList<double> e, double lambda)
        {
            var z = new double[e.Count];
            double onceki = 0;   // z_0
            for (int i = 0; i < z.Length; i++)
            {
                onceki = lambda * e[i] + (1 - lambda) * onceki;
                z[i] = onceki;
            }
            return z;
        }

        // EWMA sınırı L = 3σ̂ √(λ / (2 − λ))
        public static double EwmaSinir(double sigmaSapka, double lambda)
        {
            return 3 * sigmaSapka * Math.Sqrt(lambda / (2 - lambda));
        }

        // max|z_t| / L; L = 0 (sabit seri) ise sınır yok, oran 0
        public static double EwmaOraniHesapla(IReadOnlyList<double> z, double sinir)
        {
            if (!(sinir > 0)) return 0;
            double en = 0;
            for (int i = 0; i < z.Count; i++) en = Math.Max(en, Math.Abs(z[i]));
            return en / sinir;
        }

        // d₁ = max(0, 1 − r/0,10)
        public static double KuralSkoru(double ihlalOrani)
        {
            return Math.Max(0, 1 - ihlalOrani / IhlalOraniSiniri);
        }

        // d₂ = D(max|z_t|/L; 1, 2): sınır içindeyse 1, iki katına çıkınca 0
        public static double EwmaSkoru(double oran)
        {
            return Istenebilirlik.D(oran, 1, 2);
        }

        // d₃ = D(|t|; 2, 4); t hesaplanamadıysa (NaN, n < 3) eğim yok sayılır, d₃ = 1 (Karar)
        public static double TrendSkoru(double t)
        {
            if (double.IsNaN(t)) return 1;
            return Istenebilirlik.D(t, 2, 4);
        }

        // eᵢ = α + β·i regresyonunda β'nın t istatistiği, n − 2 serbestlik derecesi
        //   t = β̂ / SE(β̂),   β̂ = Sxy/Sxx,   SE = √( SSE/(n−2) / Sxx ),  SSE = Syy − β̂·Sxy
        // i = 1..n. n < 3 ise NaN. Sabit seri ise t = 0; kusursuz doğru ise ±∞ (Karar).
        public static double DogrusalEgimT(IReadOnlyList<double> e)
        {
            int n = e.Count;
            if (n < 3) return double.NaN;

            double xo = (n + 1) / 2.0;
            double yo = OrtalamaSapmaHesapla(e);

            double sxx = 0, sxy = 0, syy = 0, enBuyuk = 0;
            for (int i = 0; i < n; i++)
            {
                double dx = (i + 1) - xo;
                double dy = e[i] - yo;
                sxx += dx * dx;
                sxy += dx * dy;
                syy += dy * dy;
                enBuyuk = Math.Max(enBuyuk, Math.Abs(e[i]));
            }

            // Yuvarlama gürültüsü sabit seriyi eğimli göstermesin
            if (syy <= n * Math.Pow(1e-12 * enBuyuk, 2)) return 0;

            double beta = sxy / sxx;
            double sse = Math.Max(0, syy - beta * sxy);
            if (sse <= 1e-20 * syy) return beta == 0 ? 0 : (beta > 0 ? double.PositiveInfinity : double.NegativeInfinity);

            double se = Math.Sqrt(sse / (n - 2) / sxx);
            return beta / se;
        }

        // Örneklem standart sapması (yalnızca StandartSapmaTesti yokken yedek)
        private static double OrnekStandartSapma(IReadOnlyList<double> x, double ortalama)
        {
            double t = 0;
            for (int i = 0; i < x.Count; i++) t += (x[i] - ortalama) * (x[i] - ortalama);
            return Math.Sqrt(t / (x.Count - 1));
        }

        public override string Ozet()
        {
            string s = Ad + ": ē = " + Bicim.Sayi(OrtalamaSapma) + ", OMS = " + Bicim.Sayi(OrtalamaMutlakSapma);
            if (Bilesen.Hesaplandi) s += ", kararlılık " + Bicim.Yuzde(Bilesen.Yuzde);
            return s;
        }
    }
}
