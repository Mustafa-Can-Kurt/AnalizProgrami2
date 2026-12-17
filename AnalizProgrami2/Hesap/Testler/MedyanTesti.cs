using System;
using System.Collections.Generic;
using AnalizProgrami2.Veri;

namespace AnalizProgrami2.Hesap.Testler
{
    // Medyan: sıralı dizinin ortası.
    //   n tek  ise Med = x₍(n+1)/2₎
    //   n çift ise Med = ( x₍n/2₎ + x₍n/2+1₎ ) / 2
    // Kaynak: Istatistik_Formulleri.pdf, madde 6.  Örnek: sıralı 4, 6, 6, 8, 10 → n = 5 tek, 3. eleman → Med = 6
    //
    // Kararlılıkta kullanımı (Kararlılık algoritmaları.pdf, "Temel istatistikler"):
    // Pearson çarpıklığı 3(x̄ − Med)/s ile çapraz kontrol (skora girmez, raporda gösterilir).
    //
    // YardimciGosterge: Pearson ikinci çarpıklık katsayısı Sk₂ = 3(x̄ − Med)/s
    // (Istatistik_Formulleri.pdf, madde 11). Örnek: 3(6,8 − 6)/2,28 = 1,05
    // SIRA ŞARTI: Sk₂ için hesap bağlamına önce AritmetikOrtalamaTesti, VaryansTesti ve StandartSapmaTesti eklenmiş olmalı;
    // aksi halde (ya da s = 0 ise) YardimciGosterge null kalır.
    public sealed class MedyanTesti : TestHesabi
    {
        public override TestTuru Tur { get { return TestTuru.Medyan; } }

        public override string Ad { get { return "Medyan"; } }

        // Med; get-only özellik yalnızca kurucuda atanır (sonradan değişmez)
        public override double? Deger { get; }

        // Sk₂; s bulunamıyorsa ya da 0 ise null. Yalnızca kurucuda atanır.
        public override double? YardimciGosterge { get; }

        public override string KararlilikRolu
        {
            get { return "Pearson çarpıklığı 3(x̄ − Medyan)/s ile çapraz kontrol"; }
        }

        public MedyanTesti(HesapBaglami baglam) : base(baglam)
        {
            // Ölçümleri adresle çek: işaretçinin gösterdiği dizi kopyalanmaz
            IReadOnlyList<double> x = baglam.Kume.Adres.Degerler.Adres;

            // Boş veride Medyan null verir (istisna yok)
            double? medyan = Medyan(x);
            Deger = medyan;
            YardimciGosterge = null;
            if (medyan == null) return;

            // Karar: Sk₂ için x̄ ve s bağlamda önceden varsa hesaplanır; Bul<T>() yalnızca Var<T>() true iken çağrılır.
            double? ortalama = null;
            double? s = null;
            if (baglam.Var<AritmetikOrtalamaTesti>())
                ortalama = baglam.Bul<AritmetikOrtalamaTesti>().Deger;
            if (baglam.Var<StandartSapmaTesti>())
                s = baglam.Bul<StandartSapmaTesti>().Deger;

            // Tanımsız ya da s = 0 ise Pearson2 null verir
            YardimciGosterge = Pearson2(ortalama, medyan, s);
        }

        // Formül fonksiyonu: Med (n tek: ortadaki; n çift: iki ortanın ortalaması)  — Istatistik_Formulleri.pdf, madde 6
        // MathNet kullanılmaz. Sıralama için dizinin kopyası alınır: gelen dizi (ortak veri) sırası bozulmasın.
        // Boş dizi için null döner (kural 8).
        public static double? Medyan(IReadOnlyList<double> x)
        {
            int n = x.Count;
            if (n == 0) return null;

            // Yerel kopya: yalnızca burada sıralanır, dışarı verilmez
            double[] sirali = new double[n];
            for (int i = 0; i < n; i++) sirali[i] = x[i];
            Array.Sort(sirali);

            // 0 tabanlı dizinde x₍(n+1)/2₎ → indis n/2 (n tek)
            if (n % 2 == 1) return sirali[n / 2];

            // n çift: x₍n/2₎ ve x₍n/2+1₎ → 0 tabanlı indisler n/2−1 ve n/2
            return (sirali[n / 2 - 1] + sirali[n / 2]) / 2.0;
        }

        // Formül fonksiyonu: Sk₂ = 3(x̄ − Med)/s  — Istatistik_Formulleri.pdf, madde 11
        // > 0 sağa çarpık, < 0 sola çarpık, = 0 simetrik. Girdilerden biri null ya da s ≤ 0 ise tanımsız → null.
        public static double? Pearson2(double? ortalama, double? medyan, double? s)
        {
            if (ortalama == null || medyan == null || s == null) return null;
            if (!(s.Value > 0)) return null;
            return 3.0 * (ortalama.Value - medyan.Value) / s.Value;
        }
        public override string Ozet()
        {
            string satir = "Medyan: " + Bicim.Sayi(Deger);
            if (YardimciGosterge != null)
                satir += " (Pearson çarpıklığı Sk₂ = " + Bicim.Sayi(YardimciGosterge) + ")";
            return satir;
        }
    }
}


