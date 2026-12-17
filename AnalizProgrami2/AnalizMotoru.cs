using System;
using System.Collections.Generic;
using System.Linq;
using AnalizProgrami2.Hesap;
using AnalizProgrami2.Hesap.Grafikler;
using AnalizProgrami2.Hesap.Spc;
using AnalizProgrami2.Hesap.Testler;
using AnalizProgrami2.Veri;

namespace AnalizProgrami2
{
    // Hesap katmanının CEPHESİ. Kendi formülü yoktur: ölçüm kümesini kurar, test/grafik/SPC sınıflarını
    // doğru sırayla çalıştırır, sonuçları AnalizSonucu'na (üst katmanların okuduğu yere) yazar.
    // Tüm formüller Hesap\ altındaki sınıflardadır (her test, grafik ve SPC adımı ayrı sınıf).
    //
    // Hesap sırası (bir nesne yalnızca kendinden önce eklenenleri bulabilir):
    //   1. Aritmetik ortalama → Varyans → Standart sapma
    //   2. HedefiBelirle: T = ideal ?? ortalama, Δ = tolerans ?? %10·|T| (T = 0 ise 3s, o da 0 ise 1)
    //   3. Geometrik, Harmonik, Ağırlıklı ortalama, Mod, Medyan, Bernoulli, Binom
    //   4. Grafikler: Değişim, Sapma, Kararlılık, Basıklık, Çarpıklık
    //   5. SPC adımları 1–7 (İstatistiksel Teorem Kararları)
    //   6. Hedefe uyum bileşeni → Genel Kararlılık Oranı (GKO) → SPC genel kararı
    // Kaynak: Kararlılık algoritmaları.pdf, Istatistik_Formulleri.pdf, Kararlilik_Istatistiksel_Analiz.pdf.
    public static class AnalizMotoru
    {
        // GKO sınıf sınırı: "Kararlı" (>= 70)
        public const double KararliSiniri = KararlilikAgirliklari.KararliSiniri;

        // Hedef uygunluk oranı p0 (belgedeki varsayılan)
        private const double VarsayilanP0 = 0.95;

        public static void Hesapla(AnalizSonucu s)
        {
            var x = s.Degerler;
            if (x == null || x.Count == 0)
                throw new ArgumentException("Hesaplanacak değer yok.");

            // Ölçüm kümesi: veri bir kez, akıllı işaretçilerde tutulur; sınıflar adresle okur
            var kume = new OlcumKumesi(x, s.Agirliklar, s.Tarihler, s.Etiketler, s.IdealDeger, s.Tolerans, VarsayilanP0);
            var b = new HesapBaglami(kume);

            // 1. Temel istatistikler (T ve Δ için ortalama ve s gerekir)
            var ao = b.Ekle(new AritmetikOrtalamaTesti(b));
            b.Ekle(new VaryansTesti(b));
            var std = b.Ekle(new StandartSapmaTesti(b));

            // 2. Hedef (T, Δ): bir kez belirlenir
            b.HedefiBelirle(ao.Deger.Value, std.Deger);

            // 3. Diğer testler
            b.Ekle(new GeometrikOrtalamaTesti(b));
            b.Ekle(new HarmonikOrtalamaTesti(b));
            b.Ekle(new AgirlikliOrtalamaTesti(b));
            b.Ekle(new ModTesti(b));
            b.Ekle(new MedyanTesti(b));
            var bern = b.Ekle(new BernoulliTesti(b));
            b.Ekle(new BinomTesti(b));

            // 4. Grafikler (her biri kendi kararlılık bileşenini üretir)
            b.Ekle(new DegisimGenligiGrafigi(b));
            b.Ekle(new SapmaEgrisiGrafigi(b));
            b.Ekle(new KararlilikEgrisiGrafigi(b));
            b.Ekle(new BasiklikGrafigi(b));
            b.Ekle(new CarpiklikGrafigi(b));

            // 5. SPC adımları
            b.Ekle(new IMRKontrolGrafigi(b));
            b.Ekle(new KosuTesti(b));
            b.Ekle(new MannKendallTesti(b));
            b.Ekle(new PettittTesti(b));
            b.Ekle(new LeveneTesti(b));
            b.Ekle(new ShapiroWilkTesti(b));
            b.Ekle(new YeterlilikIndeksleri(b));

            // 6. Hedefe uyum bileşeni ve genel oran
            var hedefeUyum = b.Ekle(new HedefeUyumHesabi(b));
            var bilesenler = new List<KararlilikBileseni>();
            foreach (var g in b.Grafikler) bilesenler.Add(g.Bilesen);   // çok biçimli: taban sınıf üzerinden
            bilesenler.Add(hedefeUyum.Bilesen);
            var genel = new GenelKararlilik(bilesenler, kume.N, !s.IdealDeger.HasValue);
            var spc = b.Ekle(new SpcGenelKarari(b));

            Doldur(s, b, bern, genel, hedefeUyum, spc);
        }

        // Sonuçları üst katmanların okuduğu AnalizSonucu'na yazar
        private static void Doldur(AnalizSonucu s, HesapBaglami b, BernoulliTesti bern,
            GenelKararlilik genel, HedefeUyumHesabi hedefeUyum, SpcGenelKarari spc)
        {
            s.Hesap = b;
            s.Genel = genel;
            s.HedefeUyum = hedefeUyum;
            s.SpcKarari = spc;

            // Testler: taban sınıf (TestHesabi) üzerinden
            s.Testler.Clear();
            foreach (var t in b.Testler) s.Testler[t.Tur] = t.Deger;

            // Grafik kararlılık yüzdeleri (0-100; hesaplanamadıysa null)
            s.GrafikKararliligi.Clear();
            foreach (var g in b.Grafikler) s.GrafikKararliligi[g.Tur] = g.Bilesen.Yuzde;

            // Testlerin kendi kararlılık yüzdesi YOKTUR (yeni tasarım): tablo boş kalır
            s.TestKararliligi.Clear();

            s.CarpiklikKatsayisi = Sonlu(b.Bul<CarpiklikGrafigi>().G1Tum);
            s.BasiklikKatsayisi = Sonlu(b.Bul<BasiklikGrafigi>().TumG2);
            s.BasariSayisi = bern.BasariSayisi;
            s.KullanilanBasariSiniri = 0;   // başarı sınırı kaldırıldı: başarı = |x − T| ≤ Δ

            s.Referans = b.Hedef.Adres.T;
            s.KullanilanTolerans = b.Hedef.Adres.Delta;
            s.KararlilikOrani = genel.Oran;
        }

        private static double? Sonlu(double? d)
        {
            return d.HasValue && !double.IsNaN(d.Value) && !double.IsInfinity(d.Value) ? d : null;
        }
    }
}
