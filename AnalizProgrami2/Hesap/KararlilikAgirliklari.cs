namespace AnalizProgrami2.Hesap
{
    // Genel Kararlılık Oranı (GKO) bileşen ağırlıkları ve sınıf sınırları.
    // Kaynak: Kararlılık algoritmaları.pdf, "Genel Kararlılık Oranı (GKO)".
    // Hepsi derleme zamanı sabitidir (const); çalışırken değişmez.
    public static class KararlilikAgirliklari
    {
        public const double SapmaEgrisi = 0.25;     // kayma ve trend en kritik kararsızlık türü
        public const double HedefeUyum = 0.25;      // ideal değere ulaşma doğrudan hedef (binom + Cpm)
        public const double DegisimGenligi = 0.20;  // ani sıçramalar ve artan salınım
        public const double KararlilikEgrisi = 0.15;// dengeye oturma
        public const double Carpiklik = 0.075;      // şekil bilgisi, küçük n'de gürültülü
        public const double Basiklik = 0.075;       // şekil bilgisi, en gürültülü tahmin

        // Sınıflandırma (GKO, 0-100)
        public const double CokKararliSiniri = 85;
        public const double KararliSiniri = 70;
        public const double SinirdaSiniri = 50;

        // Genel oranın hesaplanabilmesi için en az ölçüm sayısı
        public const int EnAzOlcum = 8;

        // n bunun altındaysa raporda "düşük güvenilirlik" notu düşülür
        public const int GuvenilirlikOlcumSayisi = 30;

        public static string Sinif(double gko)
        {
            if (gko >= CokKararliSiniri) return "Çok kararlı";
            if (gko >= KararliSiniri) return "Kararlı";
            if (gko >= SinirdaSiniri) return "Sınırda";
            return "Kararsız";
        }
    }
}
