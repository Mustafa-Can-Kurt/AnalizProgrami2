using System;
using System.Collections.Generic;
using AnalizProgrami2.Veri;

namespace AnalizProgrami2.Hesap.Testler
{
    // Geometrik ortalama: GO = (Π xᵢ)^(1/n) = exp( (1/n) Σ ln xᵢ ), yalnızca tüm xᵢ > 0 ise tanımlıdır.
    // Kaynak: Istatistik_Formulleri.pdf, madde 2.  Örnek: x = (4, 6, 6, 8, 10) → GO = 6,491
    //
    // Kararlılıkta kullanımı (Kararlılık algoritmaları.pdf, "Temel istatistikler" tablosu):
    //  AO ≥ GO ≥ HO; HO/AO oranı 1'e ne kadar yakınsa göreli yayılım o kadar düşük (yardımcı gösterge).
    //  Bu sınıf yardımcı gösterge olarak GO/AO oranını sunar.
    public sealed class GeometrikOrtalamaTesti : TestHesabi
    {
        public override TestTuru Tur { get { return TestTuru.GeometrikOrtalama; } }

        public override string Ad { get { return "Geometrik Ortalama"; } }

        // GO; bir değer ≤ 0 ise null. Yalnızca kurucuda atanır.
        public override double? Deger { get; }

        // Yardımcı gösterge: GO / AO (1'e yakınlık = düşük göreli yayılım). AO yoksa veya 0 ise null.
        public override double? YardimciGosterge { get; }

        // Karar: PDF yardımcı göstergeyi HO/AO olarak veriyor (HO sınıfında zaten var); GO için GO/AO seçildi
        // ve metin buna uyarlandı (AO ≥ GO ≥ HO ilişkisi korunur).
        public override string KararlilikRolu
        {
            get { return "AO ≥ GO ≥ HO; GO/AO oranı 1'e ne kadar yakınsa göreli yayılım o kadar düşük (yardımcı gösterge)"; }
        }

        public GeometrikOrtalamaTesti(HesapBaglami baglam) : base(baglam)
        {
            // Ölçümleri adresle çek: işaretçinin gösterdiği dizi kopyalanmaz
            IReadOnlyList<double> x = baglam.Kume.Adres.Degerler.Adres;
            Deger = GeometrikOrtalama(x);

            // Karar: AO daha önce hesaplanmadıysa Bul<T>() hata fırlatır; istisna yerine null (kural 8) için önce Var<T>() sorulur.
            if (Deger.HasValue && baglam.Var<AritmetikOrtalamaTesti>())
                YardimciGosterge = Oran(Deger.Value, baglam.Bul<AritmetikOrtalamaTesti>().Deger);
        }

        // Formül fonksiyonu: GO = exp( (1/n) Σ ln xᵢ ), tüm xᵢ > 0.
        // Çarpım yerine logaritma toplamı: Π xᵢ büyük n'de taşar/sıfıra çöker, toplam taşmaz.
        public static double? GeometrikOrtalama(IReadOnlyList<double> x)
        {
            if (x == null || x.Count == 0) return null;

            double logToplam = 0;
            for (int i = 0; i < x.Count; i++)
            {
                // Sıfır veya negatif değerde ln tanımsız: GO hesaplanamaz
                if (!(x[i] > 0) || double.IsInfinity(x[i])) return null;
                logToplam += Math.Log(x[i]);
            }
            return Math.Exp(logToplam / x.Count);
        }

        // Yardımcı gösterge: GO / AO. AO null veya 0 ise tanımsız → null.
        public static double? Oran(double go, double? ao)
        {
            if (!ao.HasValue || ao.Value == 0) return null;
            return go / ao.Value;
        }

        public override string Ozet()
        {
            if (!Deger.HasValue) return "Geometrik ortalama: hesaplanamadı (tüm değerler pozitif olmalı)";
            string s = "Geometrik ortalama: " + Bicim.Sayi(Deger);
            if (YardimciGosterge.HasValue) s += " (GO/AO = " + Bicim.Sayi(YardimciGosterge) + ")";
            return s;
        }
    }
}
