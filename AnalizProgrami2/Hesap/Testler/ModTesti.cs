using System;
using System.Collections.Generic;
using AnalizProgrami2.Veri;

namespace AnalizProgrami2.Hesap.Testler
{
    // Mod: en sık tekrar eden değer.  Mod = argmax f(v),  f(v) = v değerinin tekrar sayısı
    // Kaynak: Istatistik_Formulleri.pdf, madde 5.  Örnek: x = (4, 6, 6, 8, 10) → Mod = 6
    //
    // Karar (mevcut program davranışı, AnalizMotoru.Mod ile aynı):
    //  - Hiçbir değer tekrar etmiyorsa (en büyük f = 1) mod yoktur: Deger = null.
    //  - Eşit sıklıkta birden çok mod varsa İLK görülen değer seçilir.
    //  - Tüm değerler aynıysa (n ≥ 2) mod o değerdir.
    //
    // Kararlılıkta kullanımı (Kararlılık algoritmaları.pdf): bilgi amaçlıdır.
    public sealed class ModTesti : TestHesabi
    {
        public override TestTuru Tur { get { return TestTuru.Mod; } }

        public override string Ad { get { return "Mod"; } }

        // Mod; tekrar eden değer yoksa null (get-only: yalnızca kurucuda atanır)
        public override double? Deger { get; }

        public override string KararlilikRolu
        {
            get { return "Bilgi amaçlı; sürekli veride sınıflanmış histogramdan alınmalı"; }
        }

        public ModTesti(HesapBaglami baglam) : base(baglam)
        {
            // Ölçümleri adresle çek: işaretçinin gösterdiği dizi kopyalanmaz
            IReadOnlyList<double> x = baglam.Kume.Adres.Degerler.Adres;
            Deger = Mod(x);
        }

        // Formül fonksiyonu: Mod = argmax f(v);  f(v) = v'nin tekrar sayısı (madde 5)
        // Tekrar eden değer yoksa null döner; eşitlikte ilk görülen değer seçilir.
        public static double? Mod(IReadOnlyList<double> x)
        {
            if (x == null || x.Count == 0) return null;

            // Sıklık tablosu f(v): değer → tekrar sayısı
            var sikLik = new Dictionary<double, int>();

            // İlk görülme sırası: Dictionary sırayı garanti etmez, bu yüzden her yeni (ayrık) değer
            // görüldüğü anda kuyruğa eklenir; eşitlikte baştan sona taranınca ilk görülen kazanır.
            var gorulmeSirasi = new Queue<double>();

            for (int i = 0; i < x.Count; i++)
            {
                int sayi;
                if (sikLik.TryGetValue(x[i], out sayi))
                {
                    sikLik[x[i]] = sayi + 1;
                }
                else
                {
                    sikLik[x[i]] = 1;
                    gorulmeSirasi.Enqueue(x[i]);
                }
            }

            // argmax: yalnızca kesin büyük sıklık değeri değiştirir → eşitlikte ilk görülen kalır
            double modDegeri = 0;
            int enBuyukSiklik = 0;
            while (gorulmeSirasi.Count > 0)
            {
                double v = gorulmeSirasi.Dequeue();
                if (sikLik[v] > enBuyukSiklik)
                {
                    enBuyukSiklik = sikLik[v];
                    modDegeri = v;
                }
            }

            // Hiçbir değer tekrar etmiyorsa mod yoktur
            if (enBuyukSiklik < 2) return null;
            return modDegeri;
        }

        // Gruplanmış (sınıflanmış) veri formülü:
        //   Mod = L + (fm − fm₋₁) / ((fm − fm₋₁) + (fm − fm₊₁)) · h
        // L: mod sınıfının alt sınırı, fm: mod sınıfı sıklığı, fm₋₁ / fm₊₁: önceki / sonraki sınıf sıklığı,
        // h: sınıf genişliği.  Kaynak: Istatistik_Formulleri.pdf, madde 5 (gruplanmış veri).
        // Karar: payda 0 ise (fm = fm₋₁ = fm₊₁, mod sınıfı belirsiz) sınıf orta noktası L + h/2 döner;
        // böylece NaN / istisna üretilmez.
        public static double GruplanmisMod(double altSinir, double fm, double fmOnceki, double fmSonraki, double sinifGenisligi)
        {
            double d1 = fm - fmOnceki;
            double d2 = fm - fmSonraki;
            double payda = d1 + d2;
            if (payda == 0) return altSinir + sinifGenisligi / 2;
            return altSinir + d1 / payda * sinifGenisligi;
        }

        public override string Ozet()
        {
            if (!Deger.HasValue) return "Mod: yok (tekrar eden değer yok)";
            return "Mod: " + Bicim.Sayi(Deger);
        }
    }
}
