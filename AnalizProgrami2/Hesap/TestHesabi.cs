namespace AnalizProgrami2.Hesap
{
    // Programdaki on testten her birinin atası (Aritmetik Ortalama, Geometrik Ortalama, ...).
    // Test sınıfları Hesap/Testler klasöründedir; her biri kendi formülünü fonksiyon olarak içerir.
    //
    // PDF'e göre (Kararlılık algoritmaları.pdf, "Temel istatistikler") bu değerler tek başına
    // kararlılık skoru DEĞİLDİR; kararlılık bileşenlerinin girdisidir. Bu yüzden testin kendi
    // yüzdesi yoktur; KararlilikRolu, değerin kararlılıkta nasıl kullanıldığını anlatır.
    public abstract class TestHesabi : HesapNesnesi
    {
        protected TestHesabi(HesapBaglami baglam) : base(baglam)
        {
        }

        public abstract TestTuru Tur { get; }

        // Testin sonucu; hesaplanamıyorsa null (ör. geometrik ortalama için değerler pozitif olmalı)
        public abstract double? Deger { get; }

        // PDF'teki "Kararlılıkta kullanımı" sütunu
        public abstract string KararlilikRolu { get; }

        // Varsa yardımcı gösterge (ör. HO/AO oranı); yoksa null
        public virtual double? YardimciGosterge
        {
            get { return null; }
        }
    }
}
