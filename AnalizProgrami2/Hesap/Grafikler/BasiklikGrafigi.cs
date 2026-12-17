using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AnalizProgrami2.Veri;

namespace AnalizProgrami2.Hesap.Grafikler
{
    // Basıklık katsayısı grafiği ve kararlılık bileşeni.
    // Kaynak: Istatistik_Formulleri.pdf madde 12 (m_k, b2, g2, G2, SE) ve
    //         Kararlılık algoritmaları.pdf "1. Basıklık katsayısı grafiğinin kararlılığı".
    //
    // Grafik: seri k = min(6, max(3, ⌊n/8⌋)) örtüşmeyen bloğa bölünür (BlokVerisi), her bloğun G2'si bir nokta olur.
    // Merkez çizgisi 0, kontrol sınırları ±3·SE_G2(bs). Tüm verinin G2'si ve z değeri ayrıca verilir.
    //
    // Bileşen (d_bas = d1^0,5 · d2^0,25 · d3^0,25):
    //   d1 = D(G2 / SE_G2(n); 1, 3)                         seviye
    //   d2 = |G2_b| ≤ 3·SE_G2(bs) olan blokların oranı       sınır içinde kalma
    //   d3 = Dp(p),  χ² = Σ(G2_b − Ḡ2)² / SE_G2(bs)², sd = k−1   bloklar arası homojenlik
    //
    // Kararlar:
    //  - n < 8: bileşen hesaplanamadı. 8 ≤ n < 16: blok yok, d2 ve d3 atlanır, d1'in üssü 1 olur (üsler toplamı 1 kalsın).
    //  - Sabit seri (m2 = 0): kuyruk kalınlığı ölçülemez; "normalden sapma yok" sayılır, g2 = 0, G2 = 0 alınır (d = 1).
    //  - Çizim serileri (tüm-veri G2) n ≥ 4 iken, blok serileri n ≥ 16 iken üretilir.
    public sealed class BasiklikGrafigi : GrafikHesabi
    {
        public override GrafikTuru Tur { get { return GrafikTuru.Basiklik; } }
        public override string Ad { get { return "Basıklık Katsayısı"; } }
        public override string Baslik { get { return "Basıklık Katsayısı"; } }
        public override KararlilikBileseni Bilesen { get; }

        // Merkez çizgisi: normal dağılımda fazla basıklık 0'dır
        public const double Merkez = 0.0;

        // Kontrol sınırı katsayısı: ±3·SE_G2(bs)
        public const double SinirKati = 3.0;

        // d1'de tam puan (a) ve sıfır puan (b) z sınırları: D(z; 1, 3)
        private const double ZTam = 1.0;
        private const double ZSifir = 3.0;

        // Bileşen alt skor üsleri (belge: 0,5 / 0,25 / 0,25)
        private const double Us1 = 0.5, Us2 = 0.25, Us3 = 0.25;

        // ---- Çizimin okuduğu veriler (kurucuda atanır, sonradan değişmez) ----

        public readonly int N;                 // ölçüm sayısı
        public readonly int K;                 // blok sayısı (blok yoksa 0)
        public readonly int Bs;                // blok boyu (blok yoksa 0)
        public readonly bool BlokVar;          // n ≥ 16 mı

        public readonly double? TumG2;         // tüm verinin düzeltilmiş fazla basıklığı G2 (n < 4 ise null)
        public readonly double? TumSE;         // SE_G2(n)
        public readonly double? TumZ;          // z = G2 / SE_G2(n)
        public readonly double? BlokSE;        // SE_G2(bs)
        public readonly double? SinirDeger;    // 3·SE_G2(bs); merkez ± bu değer çizilir

        // Her bloğun G2 değeri (blok yoksa boş)
        public readonly AkilliIsaretci<IReadOnlyList<double>> BlokG2;

        // Her bloğun ilk ölçümünün 0 tabanlı sırası (çizim X etiketi için); blok yoksa boş
        public readonly AkilliIsaretci<IReadOnlyList<double>> BlokBaslangic;

        public readonly double? Ki2;           // χ² (blok varsa)
        public readonly double? KiP;           // χ² p-değeri (blok varsa)
        public readonly int SinirIciBlok;      // |G2_b| ≤ sınır olan blok sayısı

        public BasiklikGrafigi(HesapBaglami baglam) : base(baglam)
        {
            // Ölçümler adresle çekilir; kopya yok
            IReadOnlyList<double> x = baglam.Kume.Adres.Degerler.Adres;
            BlokVerisi bloklar = baglam.Bloklar.Adres;

            N = x.Count;
            BlokVar = bloklar.Gecerli;

            // ---- Tüm veri: G2, SE, z ----
            TumG2 = TumVeriG2(x);
            TumSE = SeG2(N);
            TumZ = (TumG2.HasValue && TumSE.HasValue && TumSE.Value > 0) ? TumG2.Value / TumSE.Value : (double?)null;

            // ---- Blok serileri ----
            var blokG2 = new List<double>();
            var blokBas = new List<double>();
            if (BlokVar)
            {
                K = bloklar.K;
                Bs = bloklar.Bs;
                BlokSE = SeG2(Bs);
                SinirDeger = BlokSE.HasValue ? SinirKati * BlokSE.Value : (double?)null;
                for (int b = 0; b < K; b++)
                {
                    int bas = b * Bs;
                    double? g = BlokG2Degeri(x, bas, Bs);
                    blokG2.Add(g ?? 0);
                    blokBas.Add(bas);
                }
            }
            BlokG2 = AkilliIsaretci<IReadOnlyList<double>>.Olustur(new ReadOnlyCollection<double>(blokG2));
            BlokBaslangic = AkilliIsaretci<IReadOnlyList<double>>.Olustur(new ReadOnlyCollection<double>(blokBas));

            // ---- Blok istatistikleri (d2, d3 için) ----
            int icinde = 0;
            double? ki2 = null, kiP = null;
            if (BlokVar && BlokSE.HasValue && BlokSE.Value > 0)
            {
                icinde = SinirIcindeSay(blokG2, SinirDeger.Value);
                ki2 = Homojenlik(blokG2, BlokSE.Value);
                kiP = Istenebilirlik.KhiKareSagKuyruk(ki2.Value, K - 1);
            }
            SinirIciBlok = icinde;
            Ki2 = ki2;
            KiP = kiP;

            Bilesen = BilesenKur();
        }

        // ---- Formül fonksiyonları (saf, static) ----

        // m_k = (1/n) Σ (xᵢ − x̄)^k, k = 2 ve 4; x[bas .. bas+adet−1] aralığı için (kopya yok).
        // Kaynak: Istatistik_Formulleri.pdf madde 12. Örnek (4,6,6,8,10): m2 = 4,16; m4 = 33,84.
        // Karar: sabit seride (sapma, sayı duyarlılığının altında) m2 ve m4 tam 0 alınır, yuvarlama artığı bölmeyi bozmasın.
        public static void Momentler(IReadOnlyList<double> x, int bas, int adet, out double m2, out double m4)
        {
            m2 = 0;
            m4 = 0;
            if (adet <= 0) return;

            // Ortalama ve ölçek (yuvarlama eşiği için)
            // Büyük sayı çevresinde dar yayılan seride yuvarlama kaybı olmasın diye toplam ilk değere göre alınır
            double ilk = x[bas];
            double toplam = 0, enBuyuk = 0;
            for (int i = bas; i < bas + adet; i++)
            {
                toplam += x[i] - ilk;
                enBuyuk = Math.Max(enBuyuk, Math.Abs(x[i]));
            }
            double ort = ilk + toplam / adet;

            double s2 = 0, s4 = 0;
            for (int i = bas; i < bas + adet; i++)
            {
                double d = x[i] - ort;
                double d2 = d * d;
                s2 += d2;
                s4 += d2 * d2;
            }
            m2 = s2 / adet;
            m4 = s4 / adet;

            // Standart sapma ölçeğin 1e-13 katından (CarpiklikGrafigi ile tutarlı) küçükse seri sabit sayılır
            if (Math.Sqrt(m2) <= 1e-13 * enBuyuk)
            {
                m2 = 0;
                m4 = 0;
            }
        }

        // b2 = m4 / m2²  (normalde 3);  g2 = b2 − 3  (fazla basıklık, normalde 0)
        // Kaynak: Istatistik_Formulleri.pdf madde 12. Örnek: b2 = 33,84 / 4,16² = 1,956; g2 = −1,044.
        // Karar: m2 = 0 (sabit seri) için basıklık tanımsızdır; "normalden sapma yok" sayılıp g2 = 0 döner.
        public static double FazlaBasiklik(double m2, double m4)
        {
            if (m2 <= 0) return 0;
            double g2 = m4 / (m2 * m2) - 3;
            return double.IsNaN(g2) || double.IsInfinity(g2) ? 0 : g2;
        }

        // G2 = (n−1) / ((n−2)(n−3)) · [(n+1)·g2 + 6]  — örneklem düzeltmeli fazla basıklık.
        // Kaynak: Istatistik_Formulleri.pdf madde 12. Örnek (n=5): G2 = −0,178. n < 4 için tanımsız → null.
        public static double? OrnekG2(int n, double g2)
        {
            if (n < 4) return null;
            return (n - 1.0) / ((n - 2.0) * (n - 3.0)) * ((n + 1.0) * g2 + 6.0);
        }

        // SE_G1(n) = √( 6n(n−1) / ((n−2)(n+1)(n+3)) )  — normal varsayımı altında çarpıklığın standart hatası.
        // Kaynak: Kararlılık algoritmaları.pdf "1." bölümü. n < 3 için tanımsız → null.
        public static double? SeG1(int n)
        {
            if (n < 3) return null;
            return Math.Sqrt(6.0 * n * (n - 1.0) / ((n - 2.0) * (n + 1.0) * (n + 3.0)));
        }

        // SE_G2(n) = 2 · SE_G1(n) · √( (n²−1) / ((n−3)(n+5)) )  — basıklığın standart hatası.
        // Kaynak: Kararlılık algoritmaları.pdf "1." bölümü. n < 4 için tanımsız → null.
        public static double? SeG2(int n)
        {
            if (n < 4) return null;
            double? se1 = SeG1(n);
            if (!se1.HasValue) return null;
            return 2.0 * se1.Value * Math.Sqrt(((double)n * n - 1.0) / ((n - 3.0) * (n + 5.0)));
        }

        // x[bas .. bas+adet−1] aralığının G2'si: Momentler → FazlaBasiklik → OrnekG2 zinciri
        public static double? BlokG2Degeri(IReadOnlyList<double> x, int bas, int adet)
        {
            double m2, m4;
            Momentler(x, bas, adet, out m2, out m4);
            if (adet < 4) return null;
            // Karar: sabit seride G2 = 0 (formüldeki +6 sabiti g2 = 0'a uygulanırsa anlamsız bir sapma çıkar)
            if (m2 <= 0) return 0.0;
            return OrnekG2(adet, FazlaBasiklik(m2, m4));
        }

        // Tüm verinin G2'si
        public static double? TumVeriG2(IReadOnlyList<double> x)
        {
            return BlokG2Degeri(x, 0, x.Count);
        }

        // d2 için: |G2_b| ≤ sınır olan blok sayısı (merkez 0)
        public static int SinirIcindeSay(IReadOnlyList<double> g2, double sinir)
        {
            int say = 0;
            for (int b = 0; b < g2.Count; b++)
                if (Math.Abs(g2[b] - Merkez) <= sinir) say++;
            return say;
        }

        // χ² = Σ (G2_b − Ḡ2)² / SE_G2(bs)²   (serbestlik k − 1)
        // Kaynak: Kararlılık algoritmaları.pdf "1." bölümü, 3. alt skor.
        public static double Homojenlik(IReadOnlyList<double> g2, double seBlok)
        {
            double ort = 0;
            for (int b = 0; b < g2.Count; b++) ort += g2[b];
            ort /= g2.Count;

            double toplam = 0;
            for (int b = 0; b < g2.Count; b++)
            {
                double d = g2[b] - ort;
                toplam += d * d;
            }
            return toplam / (seBlok * seBlok);
        }

        // ---- Kararlılık bileşeni ----

        // d_bas = d1^0,5 · d2^0,25 · d3^0,25  (blok yoksa yalnızca d1, üssü 1)
        private KararlilikBileseni BilesenKur()
        {
            if (N < KararlilikAgirliklari.EnAzOlcum)
                return KararlilikBileseni.Hesaplanamadi(Ad, KararlilikAgirliklari.Basiklik, "en az 8 ölçüm gerekli");

            if (!TumZ.HasValue)
                return KararlilikBileseni.Hesaplanamadi(Ad, KararlilikAgirliklari.Basiklik, "G2 hesaplanamadı");

            var alt = new List<AltSkor>();
            var notlar = new List<string>();
            double d1 = Istenebilirlik.D(TumZ.Value, ZTam, ZSifir);

            if (BlokVar && KiP.HasValue)
            {
                alt.Add(new AltSkor("Seviye (G2)", d1, Us1,
                    "G2 = " + Bicim.Sayi(TumG2) + ", z = " + Bicim.Sayi(TumZ)));

                double d2 = (double)SinirIciBlok / K;
                alt.Add(new AltSkor("Sınır içinde kalma", d2, Us2,
                    SinirIciBlok + "/" + K + " blok ±3·SE sınırı içinde"));

                double d3 = Istenebilirlik.Dp(KiP.Value);
                alt.Add(new AltSkor("Bloklar arası homojenlik", d3, Us3,
                    "χ² = " + Bicim.Sayi(Ki2) + ", p = " + Bicim.P(KiP)));
            }
            else
            {
                // Karar: blok testi yok; kalan tek alt skorun üssü 1 olur
                alt.Add(new AltSkor("Seviye (G2)", d1, 1.0,
                    "G2 = " + Bicim.Sayi(TumG2) + ", z = " + Bicim.Sayi(TumZ) + "; blok testi atlandı (n<16)"));
                notlar.Add("blok testi atlandı (n<16)");
            }

            if (N < KararlilikAgirliklari.GuvenilirlikOlcumSayisi)
                notlar.Add("n<30: düşük güvenilirlik");

            return new KararlilikBileseni(Ad, KararlilikAgirliklari.Basiklik, alt,
                notlar.Count == 0 ? null : string.Join("; ", notlar));
        }

        public override string Ozet()
        {
            string s = "Basıklık grafiği: G2 = " + Bicim.Sayi(TumG2);
            if (TumZ.HasValue) s += " (z = " + Bicim.Sayi(TumZ) + ")";
            if (Bilesen != null && Bilesen.Yuzde.HasValue) s += ", kararlılık " + Bicim.Yuzde(Bilesen.Yuzde);
            return s;
        }
    }
}
