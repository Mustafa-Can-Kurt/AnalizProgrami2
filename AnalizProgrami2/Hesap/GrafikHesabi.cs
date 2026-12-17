namespace AnalizProgrami2.Hesap
{
    // Beş grafiğin (Basıklık, Çarpıklık, Sapma Eğrisi, Kararlılık Eğrisi, Değişim Genliği) atası.
    // Grafik sınıfları Hesap/Grafikler klasöründedir. Her biri
    //   1) grafiğin çizim verisini (salt okunur alanlar),
    //   2) o grafiğin kararlılık bileşenini (d1, d2, d3 alt skorları ve ağırlıkları)
    // kendi içinde, fonksiyonlar halinde hesaplar. Çizimi Cizim klasöründeki ayrı sınıf yapar.
    public abstract class GrafikHesabi : HesapNesnesi
    {
        protected GrafikHesabi(HesapBaglami baglam) : base(baglam)
        {
        }

        public abstract GrafikTuru Tur { get; }

        // Grafiğin başlığı (ör. "Sapma Eğrisi")
        public abstract string Baslik { get; }

        // Grafiğin kararlılık bileşeni; hesaplanamıyorsa (ör. n < 16) Hesaplandi=false olan bileşen
        public abstract KararlilikBileseni Bilesen { get; }
    }
}
