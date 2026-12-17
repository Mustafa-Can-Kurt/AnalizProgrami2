using System;
using System.Collections.Generic;
using AnalizProgrami2.Veri;

namespace AnalizProgrami2.Hesap.Testler
{
    // Ağırlıklı ortalama: x̄_w = Σ wᵢxᵢ / Σ wᵢ
    // Kaynak: Istatistik_Formulleri.pdf, madde 4.  Örnek: x = (4, 6, 6, 8, 10), w = (1, 2, 2, 1, 4) → 38 / 10 = 7,6
    //
    // Kararlılıkta kullanımı (Kararlılık algoritmaları.pdf, "Ağırlıklı ortalama" satırı): ağırlık varsa
    // Cpm'deki merkez budur; ağırlıklar yoksa merkez = aritmetik ortalama (bkz. Merkez alanı).
    //
    // Ağırlık yoksa ya da geçersizse (sayısı ölçüm sayısına eşit değil, negatif ağırlık, toplam ≤ 0)
    // istisna fırlatılmaz; Deger = null olur (mevcut AnalizMotoru.AgirlikliOrtalama davranışı).
    // Merkez, aritmetik ortalamayı AritmetikOrtalamaTesti.Ortalama(x) formülüyle doğrudan hesaplar;
    // bu yüzden hesap sırasına bağımlılık ve Bul<T>() istisnası yoktur.
    public sealed class AgirlikliOrtalamaTesti : TestHesabi
    {
        public override TestTuru Tur { get { return TestTuru.AgirlikliOrtalama; } }

        public override string Ad { get { return "Ağırlıklı Ortalama"; } }

        // x̄_w; ağırlık yok / geçersiz ise null. Yalnızca kurucuda atanır (değişmez)
        public override double? Deger { get; }

        // Kararlılık hesabında kullanılacak merkez: Deger varsa x̄_w, yoksa aritmetik ortalama.
        // Salt okunur: kurucuda bir kez atanır.
        public readonly double Merkez;

        public override string KararlilikRolu
        {
            get { return "Ağırlık varsa Cpm'deki merkez; ağırlıklar yoksa merkez = aritmetik ortalama"; }
        }

        public AgirlikliOrtalamaTesti(HesapBaglami baglam) : base(baglam)
        {
            // Ölçümleri adresle çek: işaretçinin gösterdiği dizi kopyalanmaz
            IReadOnlyList<double> x = baglam.Kume.Adres.Degerler.Adres;

            // Ağırlık yoksa işaretçi null'dır; o durumda formül çağrılmaz
            AkilliIsaretci<IReadOnlyList<double>> wIsaretci = baglam.Kume.Adres.Agirliklar;
            if (wIsaretci == null)
                Deger = null;
            else
                Deger = AgirlikliOrtalama(x, wIsaretci.Adres);

            // PDF: ağırlıklar yoksa merkez = aritmetik ortalama
            if (Deger.HasValue)
                Merkez = Deger.Value;
            else
                Merkez = AritmetikOrtalamaTesti.Ortalama(x);
        }

        // Formül fonksiyonu: x̄_w = Σ wᵢxᵢ / Σ wᵢ   (Istatistik_Formulleri.pdf, madde 4)
        // Geçersiz girdide (null, uzunluk uyuşmazlığı, negatif/sonsuz ağırlık, Σw ≤ 0) null döner.
        public static double? AgirlikliOrtalama(IReadOnlyList<double> x, IReadOnlyList<double> w)
        {
            if (x == null || w == null || x.Count == 0 || w.Count != x.Count)
                return null;

            double agirlikToplami = 0;   // Σ wᵢ
            double carpimToplami = 0;    // Σ wᵢxᵢ
            for (int i = 0; i < x.Count; i++)
            {
                // Negatif ya da sayı olmayan ağırlık geçersizdir
                if (double.IsNaN(w[i]) || double.IsInfinity(w[i]) || w[i] < 0)
                    return null;
                agirlikToplami += w[i];
                carpimToplami += w[i] * x[i];
            }

            // Toplam ağırlık sıfır (ya da taşma) ise bölme tanımsızdır
            if (!(agirlikToplami > 0) || double.IsInfinity(agirlikToplami))
                return null;

            double sonuc = carpimToplami / agirlikToplami;
            if (double.IsNaN(sonuc) || double.IsInfinity(sonuc))
                return null;
            return sonuc;
        }

        public override string Ozet()
        {
            if (!Deger.HasValue)
                return "Ağırlıklı ortalama: hesaplanmadı (ağırlık yok ya da geçersiz)";
            return "Ağırlıklı ortalama: " + Bicim.Sayi(Deger);
        }
    }
}
