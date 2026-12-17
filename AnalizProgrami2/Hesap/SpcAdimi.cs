namespace AnalizProgrami2.Hesap
{
    // Bir SPC adımının sonucu. Değişmezdir.
    public sealed class SpcSonucu
    {
        // Adım hesaplanabildi mi (ör. runs testi için yeterli veri var mı)
        public readonly bool Hesaplandi;

        // Test p-değeri; test olmayan adımlarda (I-MR kuralları, yeterlilik indeksleri) null
        public readonly double? P;

        // true: kararsızlık işareti (H0 reddedildi / kural ihlali / indeks yetersiz); false: kararlı; null: hesaplanamadı
        public readonly bool? Kararsiz;

        // İstatistik özeti, ör. "R = 14, E(R) = 21, Z = −2,24, p = 0,025"
        public readonly string Istatistik;

        // Tek cümlelik karar, ör. "Seri rastgele değil: kümelenme veya kayma var."
        public readonly string Karar;

        public SpcSonucu(bool hesaplandi, double? p, bool? kararsiz, string istatistik, string karar)
        {
            Hesaplandi = hesaplandi;
            P = p;
            Kararsiz = kararsiz;
            Istatistik = istatistik;
            Karar = karar;
        }

        public static SpcSonucu HesaplanamadiSonucu(string neden)
        {
            return new SpcSonucu(false, null, null, "", neden);
        }
    }

    // Kararlılık_Istatistiksel_Analiz.pdf'teki yedi adımdan birinin atası:
    //   1 I-MR kontrol grafiği + çalışma kuralları, 2 Runs testi, 3 Mann–Kendall + Sen eğimi,
    //   4 Pettitt, 5 Levene / Brown–Forsythe, 6 Shapiro–Wilk, 7 Yeterlilik indeksleri.
    // Sonuçlar "İstatistiksel Teorem Kararları" kutusuna yazılır.
    public abstract class SpcAdimi : HesapNesnesi
    {
        protected SpcAdimi(HesapBaglami baglam) : base(baglam)
        {
        }

        public abstract int Adim { get; }

        // Sorulan soru, ör. "Ardışık değerler rastgele mi?"
        public abstract string Soru { get; }

        public abstract string Yontem { get; }

        // Kararlı durumu anlatan sıfır hipotezi H0
        public abstract string H0 { get; }

        public abstract SpcSonucu Sonuc { get; }
    }
}
