using System;

namespace AnalizProgrami2.Hesap
{
    // Her test, grafik ve SPC adımının ortak atası.
    //
    // Katmanlı mimari: Veri (OlcumKumesi...)  →  Hesap (bu sınıflar)  →  Cizim / Yorumlar / Rapor / sayfalar.
    // Üst katmanlar sonuçlara somut sınıfı bilmeden, bu tabana (ve TestHesabi, GrafikHesabi, SpcAdimi
    // soyut sınıflarına) bakarak ulaşır: kalıtım + çok biçimlilik.
    //
    // Kural: her sonuç NESNE KURULURKEN (kurucuda) hesaplanır ve `readonly` / salt okunur özelliklerde
    // tutulur; sonradan değişmez. Hesap katmanı WinForms'a ve ScottPlot'a bağımlı olamaz.
    public abstract class HesapNesnesi
    {
        // Ortak bağlam: ölçüm kümesi, hedef bilgisi, daha önce hesaplanmış nesneler
        protected readonly HesapBaglami Baglam;

        protected HesapNesnesi(HesapBaglami baglam)
        {
            if (baglam == null) throw new ArgumentNullException("baglam");
            Baglam = baglam;
        }

        // Ekranda ve raporda görünen ad (ör. "Aritmetik Ortalama")
        public abstract string Ad { get; }

        // Tek satırlık Türkçe özet (ör. "Aritmetik ortalama: 6,8")
        public abstract string Ozet();
    }
}
