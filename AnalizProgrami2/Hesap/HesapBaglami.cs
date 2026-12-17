using System;
using System.Collections.Generic;
using System.Linq;
using AnalizProgrami2.Veri;

namespace AnalizProgrami2.Hesap
{
    // Bir analizin ortak bağlamı. Veriyi AkilliIsaretci'lerle tutar; hesap nesneleri veriye
    // bu işaretçilerin Adres'i ile ulaşır, kopyalamaz. Hesaplanan her nesne Ekle ile kaydolur ve
    // sonraki nesneler onu Bul<T>() ile çeker (ör. Varyans, Aritmetik Ortalama'yı bulur).
    public sealed class HesapBaglami
    {
        public readonly AkilliIsaretci<OlcumKumesi> Kume;
        public readonly AkilliIsaretci<HareketliAralikVerisi> HareketliAralik;
        public readonly AkilliIsaretci<BlokVerisi> Bloklar;

        // İdeal değer T ve tolerans Δ, ortalama ve s hesaplandıktan sonra bir kez belirlenir
        private AkilliIsaretci<HedefBilgisi> hedef;

        // Sıra önemli: bir nesne ancak kendinden önce eklenenleri bulabilir
        private readonly List<HesapNesnesi> kayitlar = new List<HesapNesnesi>();

        public HesapBaglami(OlcumKumesi kume)
        {
            if (kume == null) throw new ArgumentNullException("kume");
            Kume = AkilliIsaretci<OlcumKumesi>.Olustur(kume);
            HareketliAralik = AkilliIsaretci<HareketliAralikVerisi>.Olustur(
                new HareketliAralikVerisi(kume.Degerler.Adres));
            Bloklar = AkilliIsaretci<BlokVerisi>.Olustur(new BlokVerisi(kume.N));
        }

        // T ve Δ belirlendi mi
        public bool HedefVar
        {
            get { return hedef != null; }
        }

        public AkilliIsaretci<HedefBilgisi> Hedef
        {
            get
            {
                if (hedef == null)
                    throw new InvalidOperationException("Hedef (T, Δ) henüz belirlenmedi; önce HedefiBelirle çağrılmalı.");
                return hedef;
            }
        }

        // Aritmetik ortalama ve standart sapma hesaplandıktan sonra bir kez çağrılır
        public void HedefiBelirle(double ortalama, double? standartSapma)
        {
            if (hedef != null) throw new InvalidOperationException("Hedef zaten belirlendi.");
            var k = Kume.Adres;
            hedef = AkilliIsaretci<HedefBilgisi>.Olustur(
                HedefBilgisi.Coz(k.IdealDeger, k.Tolerans, ortalama, standartSapma, k.P0));
        }

        // Hesaplanan nesneyi kaydeder ve aynısını döndürür
        public T Ekle<T>(T nesne) where T : HesapNesnesi
        {
            if (nesne == null) throw new ArgumentNullException("nesne");
            kayitlar.Add(nesne);
            return nesne;
        }

        // Daha önce kaydedilmiş T türündeki nesne; yoksa hata (hesap sırası yanlış demektir)
        public T Bul<T>() where T : HesapNesnesi
        {
            var bulunan = kayitlar.OfType<T>().FirstOrDefault();
            if (bulunan == null)
                throw new InvalidOperationException(typeof(T).Name + " henüz hesaplanmadı (hesap sırası).");
            return bulunan;
        }

        public bool Var<T>() where T : HesapNesnesi
        {
            return kayitlar.OfType<T>().Any();
        }

        // Çok biçimli erişim: üst katmanlar bu listelerden somut sınıfı bilmeden okur
        public IReadOnlyList<HesapNesnesi> Hepsi
        {
            get { return kayitlar.AsReadOnly(); }
        }

        public IReadOnlyList<TestHesabi> Testler
        {
            get { return kayitlar.OfType<TestHesabi>().ToList().AsReadOnly(); }
        }

        public IReadOnlyList<GrafikHesabi> Grafikler
        {
            get { return kayitlar.OfType<GrafikHesabi>().ToList().AsReadOnly(); }
        }

        public IReadOnlyList<SpcAdimi> SpcAdimlari
        {
            get { return kayitlar.OfType<SpcAdimi>().OrderBy(a => a.Adim).ToList().AsReadOnly(); }
        }
    }
}
