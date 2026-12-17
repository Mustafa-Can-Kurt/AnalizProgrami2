using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AnalizProgrami2.Hesap.Testler;
using AnalizProgrami2.Veri;

namespace AnalizProgrami2.Hesap.Grafikler
{
    // Değişim genliği grafiği (MR grafiği) ve kararlılık bileşeni.
    // Kaynak: Istatistik_Formulleri.pdf madde 15; Kararlılık algoritmaları.pdf "5. Değişim genliğinin kararlılığı".
    //
    // Çizim verisi: MRᵢ = |xᵢ − xᵢ₋₁| (i = 2..n), merkez MR̄, üst sınır UCL = 3,267·MR̄.
    // Ek çıktılar: R = max − min, A = R/2, göreli genlik R/x̄ (%), IQR = Q3 − Q1.
    // Örnek: x = (4, 6, 6, 8, 10) → R = 6, A = 3, MR = (2, 0, 2, 2), MR̄ = 1,5, UCL = 4,90, göreli genlik %88,2.
    //
    // Bileşen: d_gen = d₁^0,35 · d₂^0,30 · d₃^0,35
    //   d₁ ani sıçramalar, d₂ toplam genlik oranı ρ, d₃ genliğin zamanla değişmesi (yarıların varyans oranı).
    public sealed class DegisimGenligiGrafigi : GrafikHesabi
    {
        // Alt skor üsleri (Kararlılık algoritmaları.pdf, bölüm 5); toplamları 1'dir
        public const double Us1 = 0.35;
        public const double Us2 = 0.30;
        public const double Us3 = 0.35;

        // d₁: MR'ın UCL'yi aşabilme payı (%5) — d₁ = max(0, 1 − q/0,05)
        public const double IzinVerilenOran = 0.05;

        // d₂: D(ρ − 1; 0,25; 1) sınırları
        public const double RoA = 0.25;
        public const double RoB = 1.0;

        // d₃: D(z; 1,5; 3) sınırları
        public const double ZA = 1.5;
        public const double ZB = 3.0;

        public override GrafikTuru Tur { get { return GrafikTuru.DegisimGenligi; } }
        public override string Ad { get { return "Değişim Genliği"; } }
        public override string Baslik { get { return "Değişim Genliği"; } }
        public override KararlilikBileseni Bilesen { get; }

        // ---- Çizim verisi (çizim sınıfı yalnızca bunları okur) ----

        // MR₂..MRₙ; n < 2 ise boş. HareketliAralikVerisi ile AYNI dizi (kopyalanmaz, işaretçi paylaşılır)
        public readonly AkilliIsaretci<IReadOnlyList<double>> MR;

        // UCL'yi aşan MRᵢ'lerin ölçüm sıra numaraları (1 tabanlı; MR[j] → ölçüm j+2), çizimde işaretlenir
        public readonly AkilliIsaretci<IReadOnlyList<int>> IhlalSirasi;

        public readonly double MRBar;         // merkez çizgisi MR̄
        public readonly double UCL;           // 3,267·MR̄

        // ---- Genlik ölçüleri ----
        public readonly double EnKucuk;       // x_min
        public readonly double EnBuyuk;       // x_max
        public readonly double R;             // toplam genlik (aralık)
        public readonly double A;             // yarı genlik R/2
        public readonly double? GoreliGenlikYuzde;  // R/|x̄|·100; x̄ = 0 ise null
        public readonly double Q1;
        public readonly double Q3;
        public readonly double IQR;           // çeyrekler arası genlik

        // ---- Bileşen ara değerleri ----
        public readonly double IhlalOrani;    // q
        public readonly double Rho;           // ρ = R / E(R); hesaplanamadıysa NaN
        public readonly double FOrani;        // F = büyük/küçük yarı varyansı; hesaplanamadıysa NaN
        public readonly double ZF;            // z; hesaplanamadıysa NaN

        public DegisimGenligiGrafigi(HesapBaglami baglam) : base(baglam)
        {
            IReadOnlyList<double> x = baglam.Kume.Adres.Degerler.Adres;
            HareketliAralikVerisi mrVeri = baglam.HareketliAralik.Adres;
            int n = x.Count;

            // MR ve UCL hazır ortak veriden alınır (hesap tekrarlanmaz); işaretçi kopyalanır, dizi değil
            MR = baglam.HareketliAralik.Adres.MR.Kopyala();
            MRBar = mrVeri.MRBar;
            UCL = mrVeri.UstKontrolSiniri;
            IReadOnlyList<double> mr = MR.Adres;

            IhlalSirasi = AkilliIsaretci<IReadOnlyList<int>>.Olustur(
                new ReadOnlyCollection<int>(IhlalIndeksleri(mr, UCL)));
            IhlalOrani = mr.Count > 0 ? (double)IhlalSirasi.Adres.Count / mr.Count : 0;

            EnKucuk = EnKucukDeger(x);
            EnBuyuk = EnBuyukDeger(x);
            R = Aralik(EnKucuk, EnBuyuk);
            A = YariGenlik(R);

            // x̄: AritmetikOrtalamaTesti varsa ondan, yoksa formül fonksiyonundan (aynı fonksiyon)
            double ortalama = baglam.Var<AritmetikOrtalamaTesti>()
                ? (baglam.Bul<AritmetikOrtalamaTesti>().Deger ?? AritmetikOrtalamaTesti.Ortalama(x))
                : AritmetikOrtalamaTesti.Ortalama(x);
            GoreliGenlikYuzde = GoreliGenlik(R, ortalama);

            Q1 = Ceyrek(x, 0.25);
            Q3 = Ceyrek(x, 0.75);
            IQR = Q3 - Q1;

            // d₂ girdisi. Karar: E(R) için σ olarak belgenin yazdığı kısa dönem σ̂ = MR̄/1,128 kullanılır
            // (metinde σ̂ simgesi duruyor; uzun dönem s kullanılırsa seviye kayması s'i de şişirip ρ'yu gizlerdi).
            // Sabit seride (σ̂ = 0) ρ tanımsız → NaN, d₂ = 1.
            Rho = n >= 2 ? GenlikOrani(R, mrVeri.SigmaSapka, n) : double.NaN;

            // d₃ girdisi: serinin ilk n/2 ve kalan ölçümleri
            int n1 = n / 2;
            int n2 = n - n1;
            FOrani = n >= 4 ? VaryansOrani(Varyans(x, 0, n1), Varyans(x, n1, n2)) : double.NaN;
            ZF = FZ(FOrani, n1, n2);

            Bilesen = BilesenKur(n);
        }

        // Bileşeni kurar (alanlar kurucuda hazırlandı)
        private KararlilikBileseni BilesenKur(int n)
        {
            if (n < KararlilikAgirliklari.EnAzOlcum)
                return KararlilikBileseni.Hesaplanamadi(Ad, KararlilikAgirliklari.DegisimGenligi,
                    "en az " + KararlilikAgirliklari.EnAzOlcum + " ölçüm gerekli");

            double d1 = SicramaSkoru(IhlalOrani);
            double rho = Rho;
            double d2 = double.IsNaN(rho) ? 1 : GenlikSkoru(rho);
            double f = FOrani;
            double d3 = DegisimSkoru(ZF);

            string a1 = "MR sınırı aşan: " + Bicim.Yuzde(IhlalOrani * 100);
            string a2 = double.IsNaN(rho)
                ? "genlik oranı hesaplanamadı (seri sabit)"
                : "genlik oranı ρ = " + Bicim.Sayi(rho);
            string a3 = double.IsNaN(f)
                ? "yarılar varyans oranı hesaplanamadı"
                : "yarılar varyans oranı F = " + (double.IsInfinity(f) ? "∞" : Bicim.Sayi(f));

            return new KararlilikBileseni(Ad, KararlilikAgirliklari.DegisimGenligi, new[]
            {
                new AltSkor("Ani sıçramalar", d1, Us1, a1),
                new AltSkor("Toplam genlik", d2, Us2, a2),
                new AltSkor("Genliğin değişimi", d3, Us3, a3)
            });
        }

        // ---------------- Formül fonksiyonları ----------------

        // MRᵢ > UCL olanların ölçüm sıra numaraları (MR[j] → ölçüm j+2, 1 tabanlı)
        //   Karar: UCL = 0 (MR̄ = 0, sabit seri) iken hiçbir MR "aşmış" sayılmaz (kesin > ile, sınır yok).
        public static List<int> IhlalIndeksleri(IReadOnlyList<double> mr, double ucl)
        {
            var liste = new List<int>();
            for (int j = 0; j < mr.Count; j++)
                if (mr[j] > ucl) liste.Add(j + 2);
            return liste;
        }

        // R = x_max − x_min  — Istatistik_Formulleri.pdf madde 15
        public static double Aralik(double enKucuk, double enBuyuk)
        {
            return enBuyuk - enKucuk;
        }

        // A = R / 2 (yarı genlik)  — madde 15
        public static double YariGenlik(double r)
        {
            return r / 2.0;
        }

        // Göreli genlik = R / x̄ · 100 (%)  — madde 15. Örnek: 6/6,8 = %88,2
        // Karar: x̄ negatifse mutlak değeri kullanılır; x̄ = 0 ise tanımsız → null.
        public static double? GoreliGenlik(double r, double ortalama)
        {
            if (ortalama == 0 || double.IsNaN(ortalama)) return null;
            return r / Math.Abs(ortalama) * 100.0;
        }

        // Çeyrek (kantil) q ∈ [0,1]: doğrusal aradeğerleme, h = (n−1)q (Excel QUARTILE.INC / numpy varsayılanı)
        // Karar: IQR için bu yöntem seçildi (PDF yöntem belirtmiyor).
        // Boş dizi için NaN değil 0 döner.
        public static double Ceyrek(IReadOnlyList<double> x, double q)
        {
            int n = x.Count;
            if (n == 0) return 0;
            double[] s = new double[n];
            for (int i = 0; i < n; i++) s[i] = x[i];   // yerel kopya: ortak dizinin sırası bozulmasın
            Array.Sort(s);
            double h = (n - 1) * q;
            int alt = (int)Math.Floor(h);
            int ust = Math.Min(n - 1, alt + 1);
            return s[alt] + (h - alt) * (s[ust] - s[alt]);
        }

        // x_min = min(xᵢ): R = x_max − x_min için alt uç  — Istatistik_Formulleri.pdf madde 15. Boş dizi için 0 (kural 8).
        public static double EnKucukDeger(IReadOnlyList<double> x)
        {
            double m = double.PositiveInfinity;
            for (int i = 0; i < x.Count; i++) if (x[i] < m) m = x[i];
            return x.Count == 0 ? 0 : m;
        }

        // x_max = max(xᵢ): R = x_max − x_min için üst uç  — Istatistik_Formulleri.pdf madde 15. Boş dizi için 0 (kural 8).
        public static double EnBuyukDeger(IReadOnlyList<double> x)
        {
            double m = double.NegativeInfinity;
            for (int i = 0; i < x.Count; i++) if (x[i] > m) m = x[i];
            return x.Count == 0 ? 0 : m;
        }

        // d₁ = max(0, 1 − q/0,05)  — Kararlılık algoritmaları.pdf 5.1
        public static double SicramaSkoru(double q)
        {
            return Math.Max(0, 1 - q / IzinVerilenOran);
        }

        // E(R) ≈ 2·Φ⁻¹((n − 0,375)/(n + 0,25))·σ  (Blom yaklaşımı)  — 5.2
        public static double BeklenenAralik(int n, double sigma)
        {
            return 2.0 * Istenebilirlik.NormalTers((n - 0.375) / (n + 0.25)) * sigma;
        }

        // ρ = R / E(R). E(R) ≤ 0 (σ = 0, sabit seri) ise tanımsız → NaN; çağıran d₂ = 1 sayar.
        public static double GenlikOrani(double r, double sigma, int n)
        {
            double beklenen = BeklenenAralik(n, sigma);
            if (!(beklenen > 0)) return double.NaN;
            return r / beklenen;
        }

        // d₂ = D(ρ − 1; 0,25; 1)  — 5.2
        public static double GenlikSkoru(double rho)
        {
            return Istenebilirlik.D(rho - 1, RoA, RoB);
        }

        // Örnek varyans (n−1 paydalı), x[baslangic .. baslangic+adet−1]; adet < 2 ise 0.
        // İki geçişli (önce ortalama) hesap: sayısal olarak kararlı.
        public static double Varyans(IReadOnlyList<double> x, int baslangic, int adet)
        {
            if (adet < 2) return 0;
            double toplam = 0;
            for (int i = baslangic; i < baslangic + adet; i++) toplam += x[i];
            double ort = toplam / adet;
            double kareler = 0;
            for (int i = baslangic; i < baslangic + adet; i++)
            {
                double d = x[i] - ort;
                kareler += d * d;
            }
            return kareler / (adet - 1);
        }

        // F = büyük varyans / küçük varyans (≥ 1)  — 5.3
        // Karar: ikisi de 0 ise F = 1 (fark yok); yalnızca küçük olan 0 ise F = +∞ (genlik tamamen değişmiş).
        public static double VaryansOrani(double v1, double v2)
        {
            double buyuk = Math.Max(v1, v2);
            double kucuk = Math.Min(v1, v2);
            if (buyuk == 0) return 1;
            if (kucuk == 0) return double.PositiveInfinity;
            return buyuk / kucuk;
        }

        // z = ln F / √(2/(n₁−1) + 2/(n₂−1))  — 5.3
        public static double FZ(double f, int n1, int n2)
        {
            if (double.IsNaN(f)) return double.NaN;
            if (double.IsPositiveInfinity(f)) return double.PositiveInfinity;
            return Math.Log(f) / Math.Sqrt(2.0 / (n1 - 1) + 2.0 / (n2 - 1));
        }

        // d₃ = D(z; 1,5; 3)  — 5.3
        public static double DegisimSkoru(double z)
        {
            return Istenebilirlik.D(z, ZA, ZB);
        }

        public override string Ozet()
        {
            string s = "Değişim genliği: R = " + Bicim.Sayi(R) + ", A = " + Bicim.Sayi(A)
                + ", MR̄ = " + Bicim.Sayi(MRBar) + ", UCL = " + Bicim.Sayi(UCL)
                + ", göreli genlik " + Bicim.Yuzde(GoreliGenlikYuzde)
                + ", IQR = " + Bicim.Sayi(IQR);
            if (Bilesen != null && Bilesen.Hesaplandi) s += " (" + Bilesen.Aciklama() + ")";
            return s;
        }
    }
}
