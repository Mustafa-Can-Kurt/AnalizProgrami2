using System;
using System.Collections.Generic;
using AnalizProgrami2.Veri;

namespace AnalizProgrami2.Hesap.Testler
{
    // Varyans (örneklem): s² = Σ(xᵢ − x̄)² / (n − 1)
    // Kaynak: Istatistik_Formulleri.pdf, madde 7.  Örnek: x = (4, 6, 6, 8, 10), x̄ = 6,8
    //   sapmalar −2,8; −0,8; −0,8; 1,2; 3,2 → kareler toplamı 20,8 → s² = 20,8 / 4 = 5,2
    // Kitle varyansı:     σ²  = (1/n) Σ(xᵢ − μ)²
    // Ağırlıklı varyans:  s²_w = Σ wᵢ (xᵢ − x̄_w)² / Σ wᵢ      (w = (1,2,2,1,4), x̄_w = 7,6 → 4,64)
    //
    // Kararlılıkta kullanımı (Kararlılık algoritmaları.pdf, "Temel istatistikler" tablosu,
    // "Varyans, standart sapma" satırı): Cpm, z-skorları, uzun dönem yayılım.
    //
    // Sayısal kararlılık: Σxᵢ² − n·x̄² biçimi 1e9 civarı dar yayılımda yok olur; bu yüzden
    // her formülde ortalama çıkarılarak iki geçişli toplam kullanılır.
    public sealed class VaryansTesti : TestHesabi
    {
        public override TestTuru Tur { get { return TestTuru.Varyans; } }

        public override string Ad { get { return "Varyans"; } }

        // s² (örneklem varyansı); n < 2 ise null (n − 1 = 0 ile bölünemez)
        public override double? Deger { get; }

        // Ağırlıklı varyans s²_w; ağırlık yoksa ya da Σw ≤ 0 ise null. Deger'i etkilemez.
        public readonly double? AgirlikliDeger;

        public override string KararlilikRolu
        {
            get { return "Cpm, z-skorları, uzun dönem yayılım"; }
        }

        public VaryansTesti(HesapBaglami baglam) : base(baglam)
        {
            // Ölçümleri adresle çek: işaretçinin gösterdiği dizi kopyalanmaz
            IReadOnlyList<double> x = baglam.Kume.Adres.Degerler.Adres;

            // x̄ aritmetik ortalama testinde zaten hesaplandıysa oradan alınır (tekrar hesaplanmaz).
            // Karar: Bul<T>() bulamazsa istisna fırlatır (kural 8); bu yüzden önce Var<T>() sorulur,
            // AO yoksa ya da Deger'i null ise ortalama yerelde AritmetikOrtalamaTesti.Ortalama ile bulunur.
            double? hazirOrtalama = null;
            if (baglam.Var<AritmetikOrtalamaTesti>())
                hazirOrtalama = baglam.Bul<AritmetikOrtalamaTesti>().Deger;
            double ortalama = hazirOrtalama ?? AritmetikOrtalamaTesti.Ortalama(x);
            Deger = OrnekVaryans(x, ortalama);

            // Ağırlık sütunu varsa ve toplamı pozitifse ağırlıklı varyans da üretilir
            var agirlikIsaretci = baglam.Kume.Adres.Agirliklar;
            if (agirlikIsaretci != null)
            {
                IReadOnlyList<double> w = agirlikIsaretci.Adres;
                if (AgirliklarGecerli(w))
                    AgirlikliDeger = AgirlikliVaryans(x, w);
            }
        }

        // Formül: s² = Σ(xᵢ − x̄)² / (n − 1)   (Istatistik_Formulleri.pdf, madde 7, örneklem)
        // Ortalama dışarıdan verilir (iki geçişli: önce x̄, sonra sapma kareleri). n < 2 → null.
        public static double? OrnekVaryans(IReadOnlyList<double> x, double ortalama)
        {
            if (x.Count < 2) return null;
            return KareSapmaToplami(x, ortalama) / (x.Count - 1);
        }

        // Formül: σ² = (1/n) Σ(xᵢ − μ)²   (madde 7, kitle). Ölçüm yoksa null.
        public static double? KitleVaryansi(IReadOnlyList<double> x, double mu)
        {
            if (x.Count < 1) return null;
            return KareSapmaToplami(x, mu) / x.Count;
        }

        // Formül: s²_w = Σ wᵢ (xᵢ − x̄_w)² / Σ wᵢ,  x̄_w = Σ wᵢxᵢ / Σ wᵢ   (madde 7, ağırlıklı)
        // Ağırlıklı ortalama burada yazılır (AgirlikliOrtalamaTesti'ne bağımlılık yok).
        // Uzunluklar uyuşmazsa, bir wᵢ negatif/NaN/∞ ise ya da Σw ≤ 0 ise null.
        public static double? AgirlikliVaryans(IReadOnlyList<double> x, IReadOnlyList<double> w)
        {
            if (x.Count == 0 || x.Count != w.Count) return null;
            if (!AgirliklarGecerli(w)) return null;
            double toplamW = AgirlikToplami(w);

            // 1. geçiş: ağırlıklı ortalama
            double agirlikliToplam = 0;
            for (int i = 0; i < x.Count; i++) agirlikliToplam += w[i] * x[i];
            double ortalamaW = agirlikliToplam / toplamW;

            // 2. geçiş: ağırlıklı sapma kareleri
            double kareToplam = 0;
            for (int i = 0; i < x.Count; i++)
            {
                double sapma = x[i] - ortalamaW;
                kareToplam += w[i] * sapma * sapma;
            }
            return kareToplam / toplamW;
        }

        // Yardımcı: Σ(xᵢ − m)²  (ikinci geçiş; birinci geçişte m zaten bulunmuştur)
        private static double KareSapmaToplami(IReadOnlyList<double> x, double m)
        {
            double toplam = 0;
            for (int i = 0; i < x.Count; i++)
            {
                double sapma = x[i] - m;
                toplam += sapma * sapma;
            }
            return toplam;
        }

        // Yardımcı: her wᵢ ≥ 0 (NaN/∞ değil) ve Σw > 0 mı? Negatif ağırlık negatif varyans üretebilir.
        private static bool AgirliklarGecerli(IReadOnlyList<double> w)
        {
            for (int i = 0; i < w.Count; i++)
                if (double.IsNaN(w[i]) || double.IsInfinity(w[i]) || w[i] < 0) return false;
            return AgirlikToplami(w) > 0;
        }

        // Yardımcı: Σ wᵢ
        private static double AgirlikToplami(IReadOnlyList<double> w)
        {
            double toplam = 0;
            for (int i = 0; i < w.Count; i++) toplam += w[i];
            return toplam;
        }

        public override string Ozet()
        {
            return "Varyans (s²): " + Bicim.Sayi(Deger);
        }
    }
}
