using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AnalizProgrami2.Hesap.Testler;
using AnalizProgrami2.Veri;

namespace AnalizProgrami2.Hesap.Grafikler
{
    // Çarpıklık katsayısı grafiği: blok bazında G1 kontrol grafiği (merkez 0, sınırlar ±3·SE_G1(bs)).
    // Kaynak: Kararlılık algoritmaları.pdf, "2. Çarpıklık katsayısı grafiğinin kararlılığı";
    //         Istatistik_Formulleri.pdf, madde 11 (g1, G1, SE_G1, Pearson Sk1/Sk2).
    //
    // Kararlılık (Basıklık ile aynı şablon; yalnızca istatistik ve standart hata değişir):
    //   1. Seviye        : z_S = G1 / SE_G1(n),  d1 = D(z_S; 1, 3)
    //   2. Sınır içinde  : d2 = |G1,b| ≤ 3·SE_G1(bs) olan blok oranı
    //   3. Homojenlik    : χ² = Σ(G1,b − Ḡ1)² / SE_G1(bs)², sd = k−1, d3 = Dp(p)
    //   d_car = d1^0,5 · d2^0,25 · d3^0,25
    // Çapraz kontroller (skora GİRMEZ, raporda gösterilir): Pearson Sk2, Sk1 ve Jarque–Bera.
    //
    // Karar: Bu sınıf ağırlık sabitlerini ve blok yapısını (Baglam.Bloklar) hazır sınıflardan alır.
    // Karar: Seri sabitse (m2 ≈ 0) G1 tanımsızdır; "çarpıklık yok" kabul edilip G1 = 0 alınır
    //        (sabit seri simetriktir; kararlılık bileşeni cezalandırılmaz).
    // Karar: Jarque–Bera belgenin formülüyle düzeltilmiş G1 ve G2 ile hesaplanır (JB = n/6·(G1² + G2²/4));
    //        scipy.stats.jarque_bera ise düzeltmesiz g1, g2 kullanır, bu yüzden küçük n'de sayılar ayrışır.
    public sealed class CarpiklikGrafigi : GrafikHesabi
    {
        // Sabit eşikler (PDF): alt skor üsleri, D(z; 1, 3) sınırları, sınır katı ve p eşiği
        private const double Us1 = 0.5;           // d1 üssü
        private const double Us2 = 0.25;          // d2 üssü
        private const double Us3 = 0.25;          // d3 üssü
        private const double ZAlt = 1.0;          // D(z; 1, 3) alt
        private const double ZUst = 3.0;          // D(z; 1, 3) üst
        private const double SinirKati = 3.0;     // ±3·SE
        private const int ShapiroSiniri = 50;     // n < 50 ise Shapiro–Wilk önerilir
        private const double SabitSeriGoreli = 1e-13; // m2 ≤ (bu·maks|x|)² ise seri sabit sayılır

        public override GrafikTuru Tur { get { return GrafikTuru.Carpiklik; } }
        public override string Ad { get { return "Çarpıklık Katsayısı"; } }
        public override string Baslik { get { return "Çarpıklık Katsayısı"; } }
        public override KararlilikBileseni Bilesen { get; }

        // ---- Çizim verisi (çizim sınıfı yalnızca bunları okur) ----

        // Ölçüm sayısı n ve blok yapısı (k blok, blok boyu bs); blok testi yapılamıyorsa BlokVar=false
        public readonly int N;
        public readonly int K;
        public readonly int Bs;
        public readonly bool BlokVar;

        // Tüm veri G1 ve SE_G1(n), z = G1/SE; n < 3 ise null
        public readonly double? G1Tum;
        public readonly double? SeTum;
        public readonly double? Z;

        // Blok başına G1,b (k eleman); blok yoksa boş
        public readonly AkilliIsaretci<IReadOnlyList<double>> BlokG1;
        // Blokların 0 tabanlı ilk ve son ölçüm indisleri (çizimde tarih / satır etiketi için)
        public readonly AkilliIsaretci<IReadOnlyList<double>> BlokBaslangic;
        public readonly AkilliIsaretci<IReadOnlyList<double>> BlokBitis;
        // Kontrol sınırı ±3·SE_G1(bs) için SE_G1(bs) ve sınırın kendisi; blok yoksa null
        public readonly double? SeBlok;
        public readonly double? Sinir;

        // Çapraz kontroller (skora girmez): Pearson Sk1, Sk2; Jarque–Bera JB ve p; küçük n notu
        public readonly double? Sk1;
        public readonly double? Sk2;
        public readonly double? JB;
        public readonly double? JBp;
        public readonly string JBNotu;

        public CarpiklikGrafigi(HesapBaglami baglam) : base(baglam)
        {
            // Ölçümleri adresle çek: dizi kopyalanmaz
            IReadOnlyList<double> x = baglam.Kume.Adres.Degerler.Adres;
            BlokVerisi bloklar = baglam.Bloklar.Adres;
            N = x.Count;
            K = bloklar.Gecerli ? bloklar.K : 0;   // blok yokken (n < 16) 0: BasiklikGrafigi ile tutarlı
            Bs = bloklar.Gecerli ? bloklar.Bs : 0;
            BlokVar = bloklar.Gecerli;

            // Tüm veri G1, SE ve z (n ≥ 3 gerekir)
            G1Tum = OrnekG1(x);
            SeTum = N >= 3 ? SeG1(N) : (double?)null;
            Z = G1Tum.HasValue && SeTum.HasValue && SeTum.Value > 0 ? G1Tum.Value / SeTum.Value : (double?)null;

            // Blok serileri
            var g = new List<double>();
            var bas = new List<double>();
            var bit = new List<double>();
            if (BlokVar)
            {
                for (int b = 0; b < K; b++)
                {
                    double? gb = OrnekG1(x, b * Bs, Bs);
                    g.Add(gb ?? 0);
                    bas.Add(b * Bs);
                    bit.Add(b * Bs + Bs - 1);
                }
                SeBlok = SeG1(Bs);
                Sinir = SinirKati * SeBlok.Value;
            }
            BlokG1 = Sar(g);
            BlokBaslangic = Sar(bas);
            BlokBitis = Sar(bit);

            // Çapraz kontroller
            double ort = AritmetikOrtalamaTesti.Ortalama(x);
            double? s = OrnekStandartSapma(x);
            Sk2 = MedyanTesti.Pearson2(ort, MedyanTesti.Medyan(x), s);
            Sk1 = Pearson1(ort, ModTesti.Mod(x), s);
            double? jb = JarqueBera(G1Tum, OrnekG2(x), N);
            JB = jb;
            JBp = jb.HasValue ? JarqueBeraP(jb.Value) : (double?)null;
            JBNotu = N < ShapiroSiniri ? "n < 50: Shapiro–Wilk ile desteklenmesi önerilir" : null;

            Bilesen = BilesenKur();
        }

        // Okunur diziyi AkilliIsaretci içinde salt okunur koleksiyon yapar
        private static AkilliIsaretci<IReadOnlyList<double>> Sar(List<double> liste)
        {
            return AkilliIsaretci<IReadOnlyList<double>>.Olustur(new ReadOnlyCollection<double>(liste));
        }

        // ---- Kararlılık bileşeni ----

        // d_car = d1^0,5 · d2^0,25 · d3^0,25. n < 8: hesaplanamaz.
        // n < 16: d2 ve d3 atlanır, d1 üssü 1 olur (Karar: kalan üsler toplamı 1'e ölçeklenir).
        // n < 30: "düşük güvenilirlik" notu.
        private KararlilikBileseni BilesenKur()
        {
            if (N < KararlilikAgirliklari.EnAzOlcum)
                return KararlilikBileseni.Hesaplanamadi(Ad, KararlilikAgirliklari.Carpiklik,
                    "en az " + KararlilikAgirliklari.EnAzOlcum + " ölçüm gerekli");

            string not = N < KararlilikAgirliklari.GuvenilirlikOlcumSayisi
                ? "düşük güvenilirlik (n < " + KararlilikAgirliklari.GuvenilirlikOlcumSayisi + ")" : null;

            var alt = new List<AltSkor>();

            // 1. Seviye: d1 = D(G1/SE; 1, 3)
            double z = Z ?? 0;
            double d1 = Seviye(z);
            string a1 = "G1 = " + Bicim.Sayi(G1Tum) + ", z = " + Bicim.Sayi(z);

            if (!BlokVar)
            {
                alt.Add(new AltSkor("Seviye (G1/SE)", d1, 1.0, a1 + "; blok testi atlandı (n<16)"));
                return new KararlilikBileseni(Ad, KararlilikAgirliklari.Carpiklik, alt, not);
            }

            alt.Add(new AltSkor("Seviye (G1/SE)", d1, Us1, a1));

            // 2. Sınır içinde kalma oranı
            IReadOnlyList<double> gb = BlokG1.Adres;
            double sinir = Sinir.Value;
            int icinde;
            double d2 = SinirIciOran(gb, sinir, out icinde);
            alt.Add(new AltSkor("Sınır içinde kalma", d2, Us2,
                icinde + "/" + K + " blok ±" + Bicim.Sayi(sinir) + " içinde"));

            // 3. Homojenlik: χ² ve p
            double khi = KhiKare(gb, SeBlok.Value);
            double p = Istenebilirlik.KhiKareSagKuyruk(khi, K - 1);
            double d3 = Istenebilirlik.Dp(p);
            alt.Add(new AltSkor("Blok homojenliği", d3, Us3,
                "χ² = " + Bicim.Sayi(khi) + ", p = " + Bicim.P(p)));

            return new KararlilikBileseni(Ad, KararlilikAgirliklari.Carpiklik, alt, not);
        }

        // ---- Formül fonksiyonları (public static, saf) ----

        // g1 = m3 / m2^1,5;  G1 = √(n(n−1)) / (n−2) · g1  (örneklem düzeltmeli çarpıklık)
        // Kaynak: Istatistik_Formulleri.pdf, madde 11. Örnek: n=5, m2=4,16, m3=2,304 → g1 = 0,272, G1 = 0,405
        // (PDF'teki n(n−1)/(n−2) ifadesi kök altındadır; örnek sayıyla doğrulandı.)
        // n < 3 ise tanımsız → null. Sabit seri (m2 ≈ 0) için Karar: G1 = 0.
        public static double? OrnekG1(IReadOnlyList<double> x)
        {
            if (x == null) return null;
            return OrnekG1(x, 0, x.Count);
        }

        // Aynı formül, x dizisinin [bas, bas+adet) aralığında (kopya almadan; blok hesabı için)
        public static double? OrnekG1(IReadOnlyList<double> x, int bas, int adet)
        {
            if (x == null || adet < 3) return null;
            double m2, m3, m4;
            if (!Momentler(x, bas, adet, out m2, out m3, out m4)) return 0;
            double g1 = m3 / Math.Pow(m2, 1.5);
            double n = adet;
            return Math.Sqrt(n * (n - 1)) / (n - 2) * g1;
        }

        // SE_G1(n) = √( 6n(n−1) / ((n−2)(n+1)(n+3)) )   — madde 11. n < 3 için NaN değil 0 döner.
        public static double SeG1(int n)
        {
            if (n < 3) return 0;
            double d = n;
            return Math.Sqrt(6.0 * d * (d - 1) / ((d - 2) * (d + 1) * (d + 3)));
        }

        // Fazla basıklık G2 (Jarque–Bera için; BasiklikGrafigi'ne bağlanmamak için burada ayrı):
        //   g2 = m4/m2² − 3;  G2 = (n−1)/((n−2)(n−3)) · ((n+1)·g2 + 6)   — Istatistik_Formulleri.pdf, madde 12
        // n < 4 ise null. Sabit seri için Karar: G2 = 0.
        public static double? OrnekG2(IReadOnlyList<double> x)
        {
            if (x == null || x.Count < 4) return null;
            int n = x.Count;
            double m2, m3, m4;
            if (!Momentler(x, 0, n, out m2, out m3, out m4)) return 0;
            double g2 = m4 / (m2 * m2) - 3;
            double d = n;
            return (d - 1) / ((d - 2) * (d - 3)) * ((d + 1) * g2 + 6);
        }

        // Jarque–Bera: JB = n/6 · (G1² + G2²/4)  — Kararlılık algoritmaları.pdf, "2. Çarpıklık..." çapraz kontroller
        // G1 ya da G2 yoksa null.
        public static double? JarqueBera(double? g1, double? g2, int n)
        {
            if (!g1.HasValue || !g2.HasValue) return null;
            return n / 6.0 * (g1.Value * g1.Value + g2.Value * g2.Value / 4.0);
        }

        // p = exp(−JB/2)  (sd = 2 olan χ² sağ kuyruğu, statsmodels ile aynı)
        public static double JarqueBeraP(double jb)
        {
            return Math.Exp(-jb / 2.0);
        }

        // Pearson Sk1 = (x̄ − Mod) / s  — madde 11. Mod yoksa ya da s ≤ 0 ise null.
        public static double? Pearson1(double ortalama, double? mod, double? s)
        {
            if (!mod.HasValue || !s.HasValue || !(s.Value > 0)) return null;
            return (ortalama - mod.Value) / s.Value;
        }

        // Örneklem standart sapması s = √(Σ(xᵢ−x̄)²/(n−1)); n < 2 ise null
        public static double? OrnekStandartSapma(IReadOnlyList<double> x)
        {
            if (x == null || x.Count < 2) return null;
            double ort = AritmetikOrtalamaTesti.Ortalama(x);
            double toplam = 0;
            for (int i = 0; i < x.Count; i++) toplam += (x[i] - ort) * (x[i] - ort);
            return Math.Sqrt(toplam / (x.Count - 1));
        }

        // d1 = D(z; 1, 3)
        public static double Seviye(double z)
        {
            return Istenebilirlik.D(z, ZAlt, ZUst);
        }

        // d2: |G1,b| ≤ sinir olan blok oranı; icinde = bu blokların sayısı
        public static double SinirIciOran(IReadOnlyList<double> gb, double sinir, out int icinde)
        {
            icinde = 0;
            if (gb.Count == 0) return 1;
            for (int b = 0; b < gb.Count; b++)
                if (Math.Abs(gb[b]) <= sinir) icinde++;
            return (double)icinde / gb.Count;
        }

        // χ² = Σ(G1,b − Ḡ1)² / SE_G1(bs)²   (sd = k−1)
        public static double KhiKare(IReadOnlyList<double> gb, double seBlok)
        {
            if (gb.Count == 0 || !(seBlok > 0)) return 0;
            double ort = 0;
            for (int b = 0; b < gb.Count; b++) ort += gb[b];
            ort /= gb.Count;
            double toplam = 0;
            for (int b = 0; b < gb.Count; b++) toplam += (gb[b] - ort) * (gb[b] - ort);
            return toplam / (seBlok * seBlok);
        }

        // Merkezi momentler m2, m3, m4 (mk = (1/n) Σ (xᵢ − x̄)^k), [bas, bas+adet) aralığında.
        // Seri sabitse (m2 çok küçük) false döner. İki geçişli: önce ortalama, sonra sapmalar.
        private static bool Momentler(IReadOnlyList<double> x, int bas, int adet,
            out double m2, out double m3, out double m4)
        {
            double toplam = 0, enBuyuk = 0;
            for (int i = 0; i < adet; i++)
            {
                toplam += x[bas + i];
                enBuyuk = Math.Max(enBuyuk, Math.Abs(x[bas + i]));
            }
            double ort = toplam / adet;

            double s2 = 0, s3 = 0, s4 = 0;
            for (int i = 0; i < adet; i++)
            {
                double d = x[bas + i] - ort;
                s2 += d * d;
                s3 += d * d * d;
                s4 += d * d * d * d;
            }
            m2 = s2 / adet;
            m3 = s3 / adet;
            m4 = s4 / adet;

            double esik = SabitSeriGoreli * enBuyuk;
            return m2 > esik * esik && !double.IsNaN(m2) && !double.IsInfinity(m2);
        }

        // ---- Özet ----

        public override string Ozet()
        {
            string satir = "Çarpıklık G1 = " + Bicim.Sayi(G1Tum) + " (z = " + Bicim.Sayi(Z) + ")";
            if (Sk2.HasValue) satir += ", Sk2 = " + Bicim.Sayi(Sk2);
            if (JBp.HasValue) satir += ", Jarque–Bera p = " + Bicim.P(JBp);
            if (Bilesen.Hesaplandi) satir += "; kararlılık " + Bicim.Yuzde(Bilesen.Yuzde);
            return satir;
        }
    }
}
