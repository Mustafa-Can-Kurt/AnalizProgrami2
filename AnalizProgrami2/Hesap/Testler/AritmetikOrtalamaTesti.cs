using System;
using System.Collections.Generic;
using AnalizProgrami2.Veri;

namespace AnalizProgrami2.Hesap.Testler
{
    // Aritmetik ortalama: x̄ = (1/n) Σ xᵢ
    // Kaynak: Istatistik_Formulleri.pdf, madde 1.  Örnek: x = (4, 6, 6, 8, 10) → x̄ = 34/5 = 6,8
    //
    // Kararlılıkta kullanımı (Kararlılık algoritmaları.pdf): merkez; ideal değer girilmezse T = x̄.
    //
    // BU SINIF DİĞER TEST SINIFLARI İÇİN ÖRNEKTİR. Kurallar:
    //  - Sonuç kurucuda hesaplanır ve salt okunur özellikte tutulur (sonradan değişmez).
    //  - Veriye AkilliIsaretci.Adres ile ulaşılır; dizi kopyalanmaz.
    //  - Formül ayrı bir static fonksiyondur (Ortalama); başka sınıflar da onu çağırabilir.
    //  - Önceki hesaplara (varsa) Baglam.Bul<T>() ile ulaşılır.
    public sealed class AritmetikOrtalamaTesti : TestHesabi
    {
        public override TestTuru Tur { get { return TestTuru.AritmetikOrtalama; } }

        public override string Ad { get { return "Aritmetik Ortalama"; } }

        // x̄; get-only özellik yalnızca kurucuda atanabilir (const gibi davranır)
        public override double? Deger { get; }

        public override string KararlilikRolu
        {
            get { return "Merkez; ideal değer girilmezse T = x̄"; }
        }

        public AritmetikOrtalamaTesti(HesapBaglami baglam) : base(baglam)
        {
            // Ölçümleri adresle çek: işaretçinin gösterdiği dizi kopyalanmaz
            IReadOnlyList<double> x = baglam.Kume.Adres.Degerler.Adres;
            Deger = Ortalama(x);
        }

        // Formül fonksiyonu: x̄ = Σxᵢ / n
        public static double Ortalama(IReadOnlyList<double> x)
        {
            double toplam = 0;
            double enBuyuk = 0;
            for (int i = 0; i < x.Count; i++)
            {
                toplam += x[i];
                enBuyuk = Math.Max(enBuyuk, Math.Abs(x[i]));
            }

            double ortalama = toplam / x.Count;

            // 0,1 + 0,2 − 0,3 gibi toplamların yuvarlama artığı sıfır sayılır (tolerans 0'a çökmesin)
            if (Math.Abs(ortalama) <= 1e-12 * enBuyuk) ortalama = 0;
            return ortalama;
        }

        public override string Ozet()
        {
            return "Aritmetik ortalama: " + Bicim.Sayi(Deger);
        }
    }
}
