using System;
using System.Collections.Generic;
using AnalizProgrami2.Veri;

namespace AnalizProgrami2.Hesap.Testler
{
    // Harmonik ortalama: HO = n / Σ(1/xᵢ), yalnızca tüm xᵢ > 0 ise tanımlıdır.
    // Kaynak: Istatistik_Formulleri.pdf, madde 3.  Örnek: x = (4, 6, 6, 8, 10) → HO = 5 / 0,8083 ≈ 6,186
    //
    // Kararlılıkta kullanımı: HO/AO oranı. PDF'e göre bu oran 1'e ne kadar yakınsa
    // göreli yayılım o kadar düşüktür (AO ≥ GO ≥ HO olduğundan oran her zaman ≤ 1'dir).
    //
    // Hesap sırası: AritmetikOrtalamaTesti bu sınıftan ÖNCE bağlama eklenmiş olmalıdır
    // (yoksa YardimciGosterge null olur; Deger yine hesaplanır).
    public sealed class HarmonikOrtalamaTesti : TestHesabi
    {
        // Oranın "1'e yakın" sayıldığı eşikler (Karar: PDF sayısal eşik vermiyor; yorum için seçildi)
        private const double GucluYakinlik = 0.95;
        private const double OrtaYakinlik = 0.85;

        public override TestTuru Tur { get { return TestTuru.HarmonikOrtalama; } }

        public override string Ad { get { return "Harmonik Ortalama"; } }

        // HO; veride sıfır veya negatif değer varsa null (get-only: yalnızca kurucuda atanır)
        public override double? Deger { get; }

        // HO/AO; AO yoksa veya 0 ise null (yalnızca kurucuda atanır)
        private readonly double? yardimciGosterge;

        public override double? YardimciGosterge
        {
            get { return yardimciGosterge; }
        }

        public override string KararlilikRolu
        {
            get
            {
                return "AO ≥ GO ≥ HO; HO/AO oranı 1'e ne kadar yakınsa göreli yayılım o kadar düşüktür; "
                    + "yalnızca tüm değerler pozitifken hesaplanır";
            }
        }

        public HarmonikOrtalamaTesti(HesapBaglami baglam) : base(baglam)
        {
            // Ölçümleri adresle çek: işaretçinin gösterdiği dizi kopyalanmaz
            IReadOnlyList<double> x = baglam.Kume.Adres.Degerler.Adres;
            Deger = HarmonikOrtalama(x);

            // AO daha önce hesaplandıysa oranı üret; Bul<T>() yoksa hata fırlattığından önce Var<T>() sorulur
            double? ao = null;
            if (baglam.Var<AritmetikOrtalamaTesti>())
                ao = baglam.Bul<AritmetikOrtalamaTesti>().Deger;
            yardimciGosterge = Oran(Deger, ao);
        }

        // Formül fonksiyonu: HO = n / Σ(1/xᵢ)   (Istatistik_Formulleri.pdf madde 3)
        // Boş dizi, sıfır/negatif/NaN değer veya taşan toplam için null döner (istisna yok).
        public static double? HarmonikOrtalama(IReadOnlyList<double> x)
        {
            if (x == null || x.Count == 0) return null;

            double terslerToplami = 0;
            for (int i = 0; i < x.Count; i++)
            {
                // Tek bir pozitif olmayan (veya sayı olmayan) değer tüm ortalamayı tanımsız yapar
                if (!(x[i] > 0)) return null;
                terslerToplami += 1.0 / x[i];
            }

            // Sonsuz ya da sıfır toplam (aşırı küçük/büyük değerler) güvenilir sonuç vermez
            if (double.IsInfinity(terslerToplami) || terslerToplami <= 0) return null;

            return x.Count / terslerToplami;
        }

        // Yardımcı gösterge fonksiyonu: HO/AO (PDF madde 3: 1'e yakınlık göreli yayılımın düşüklüğünü gösterir)
        public static double? Oran(double? ho, double? ao)
        {
            if (!ho.HasValue || !ao.HasValue) return null;
            if (ao.Value == 0) return null;
            return ho.Value / ao.Value;
        }

        // Oranın 1'e yakınlığına göre kısa Türkçe yorum (Özet için)
        public static string YayilimYorumu(double? oran)
        {
            if (!oran.HasValue) return "";
            if (oran.Value >= GucluYakinlik) return "oran 1'e çok yakın, göreli yayılım düşük";
            if (oran.Value >= OrtaYakinlik) return "oran 1'e orta derecede yakın, göreli yayılım orta";
            return "oran 1'den uzak, göreli yayılım yüksek";
        }

        public override string Ozet()
        {
            if (!Deger.HasValue)
                return "Harmonik ortalama: hesaplanamadı (tüm değerler pozitif olmalı)";

            string satir = "Harmonik ortalama: " + Bicim.Sayi(Deger);
            if (YardimciGosterge.HasValue)
                satir += " (HO/AO = " + Bicim.Sayi(YardimciGosterge) + "; " + YayilimYorumu(YardimciGosterge) + ")";
            return satir;
        }
    }
}
