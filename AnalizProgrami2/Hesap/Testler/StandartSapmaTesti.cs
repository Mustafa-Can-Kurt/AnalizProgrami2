using System;
using System.Collections.Generic;
using AnalizProgrami2.Veri;

namespace AnalizProgrami2.Hesap.Testler
{
    // Standart sapma (örneklem): s = √s²,  s² = Σ(xᵢ − x̄)² / (n − 1)
    // Kaynak: Istatistik_Formulleri.pdf, madde 8.  Örnek: s = √5,2 = 2,280
    // Değişim (varyasyon) katsayısı: CV = s / |x̄| (× %100).  Örnek: CV = 2,280 / 6,8 = 0,335 → %33,5
    //
    // Kararlılıkta kullanımı (Kararlılık algoritmaları.pdf, "Temel istatistikler" tablosu,
    // "Varyans, standart sapma" satırı): Cpm, z-skorları, uzun dönem yayılım.
    // CV satırı: "Raporda göreli yayılım".
    //
    // Hesap sırası: VaryansTesti (ve onun dayandığı AritmetikOrtalamaTesti) bu sınıftan ÖNCE
    // bağlama eklenmiş olmalıdır. Varyans yeniden hesaplanmaz; hazır değer kullanılır.
    // Yoksa Deger null olur (istisna fırlatılmaz, kural 8).
    public sealed class StandartSapmaTesti : TestHesabi
    {
        public override TestTuru Tur { get { return TestTuru.StandartSapma; } }

        public override string Ad { get { return "Standart Sapma"; } }

        // s (örneklem standart sapması); n < 2 ise ya da varyans yoksa null
        public override double? Deger { get; }

        // YardimciGosterge = CV (oran olarak; 0,335 = %33,5). x̄ = 0 ya da s yoksa null.
        public override double? YardimciGosterge { get; }

        // CV = s / |x̄|; YardimciGosterge ile aynı değer, okunaklı adla da açıktır
        public readonly double? VaryasyonKatsayisi;

        // Standart hata s / √n (kümülatif ortalama grafiğindeki s/√t'nin son noktası); s yoksa null
        public readonly double? StandartHata;

        // Kitle standart sapması σ = √((1/n) Σ(xᵢ − x̄)²); ölçüm yoksa ya da x̄ bulunamazsa null
        public readonly double? KitleStandartSapmasi;

        public override string KararlilikRolu
        {
            get { return "Cpm, z-skorları, uzun dönem yayılım"; }
        }

        public StandartSapmaTesti(HesapBaglami baglam) : base(baglam)
        {
            // Ölçümleri adresle çek: işaretçinin gösterdiği dizi kopyalanmaz
            IReadOnlyList<double> x = baglam.Kume.Adres.Degerler.Adres;

            // s² VaryansTesti'nde zaten hesaplandı; tekrar hesaplanmaz.
            // Önce Var<T>() sorulur: Bul<T>() bulamazsa hata fırlatır (kural 8: istisna yok).
            double? varyans = null;
            if (baglam.Var<VaryansTesti>())
                varyans = baglam.Bul<VaryansTesti>().Deger;

            // x̄ aritmetik ortalama testinden hazır alınır
            double? ortalama = null;
            if (baglam.Var<AritmetikOrtalamaTesti>())
                ortalama = baglam.Bul<AritmetikOrtalamaTesti>().Deger;

            // s = √s²
            Deger = varyans.HasValue ? StandartSapma(varyans.Value) : null;

            // CV = s / |x̄|
            if (Deger.HasValue && ortalama.HasValue)
                VaryasyonKatsayisi = VaryasyonKatsayisiHesapla(Deger.Value, ortalama.Value);
            YardimciGosterge = VaryasyonKatsayisi;

            // SE = s / √n
            if (Deger.HasValue)
                StandartHata = StandartHataHesapla(Deger.Value, x.Count);

            // σ = √(σ²); σ² için VaryansTesti.KitleVaryansi (n'e bölen) kullanılır
            if (ortalama.HasValue)
            {
                double? kitleVaryansi = VaryansTesti.KitleVaryansi(x, ortalama.Value);
                if (kitleVaryansi.HasValue)
                    KitleStandartSapmasi = StandartSapma(kitleVaryansi.Value);
            }
        }

        // Formül: s = √s²   (Istatistik_Formulleri.pdf, madde 8)
        // Varyans negatif ya da sayı değilse tanımsızdır → null.
        public static double? StandartSapma(double varyans)
        {
            if (double.IsNaN(varyans) || varyans < 0) return null;
            return Math.Sqrt(varyans);
        }

        // Formül: CV = s / |x̄|   (madde 8; Kararlılık algoritmaları.pdf: "CV = s / |x̄|")
        // Oran olarak döner (0,335); yüzde için ×100. x̄ = 0 ise tanımsız → null.
        // (Not: C#'ta aynı adlı alan ve metot bir arada olamaz; bu yüzden metot "Hesapla" eki taşır.)
        public static double? VaryasyonKatsayisiHesapla(double s, double ortalama)
        {
            if (ortalama == 0 || double.IsNaN(ortalama) || double.IsNaN(s)) return null;
            return s / Math.Abs(ortalama);
        }

        // Formül: SE = s / √n   (kümülatif ortalama grafiğindeki s/√t ile aynı; madde 8'in uzantısı)
        // n < 1 ise tanımsız → null.
        public static double? StandartHataHesapla(double s, int n)
        {
            if (n < 1 || double.IsNaN(s)) return null;
            return s / Math.Sqrt(n);
        }

        public override string Ozet()
        {
            if (!Deger.HasValue)
                return "Standart sapma: hesaplanamadı (en az 2 ölçüm gerekir)";

            string satir = "Standart sapma: " + Bicim.Sayi(Deger);
            // Bicim.Yuzde yüzde değeri bekler: CV oranı × 100
            if (VaryasyonKatsayisi.HasValue)
                satir += " (CV " + Bicim.Yuzde(VaryasyonKatsayisi.Value * 100) + ")";
            return satir;
        }
    }
}
