using System;
using System.Collections.Generic;
using AnalizProgrami2.Hesap.Spc;
using AnalizProgrami2.Hesap.Testler;

namespace AnalizProgrami2.Hesap
{
    // Hedefe uyum bileşeni (altı kararlılık bileşeninden biri; ağırlık 0,25).
    // Kaynak: Kararlılık algoritmaları.pdf, bölüm 6 "Hedefe uyum: Bernoulli, binom ve Cpm".
    //
    //   d_hed = d1^0,5 · d2^0,5
    //   d1 = D↑(p_alt; p0 − 0,20, p0)   p_alt: Bernoulli başarı oranının %95 Wilson alt sınırı
    //                                   (varsayılan p0 = 0,95: alt sınır ≥ %95 ise 1, ≤ %75 ise 0)
    //   d2 = D↑(Cpm; 0,67, 1,33)        Cpm: Taguchi yetenek indeksi (YeterlilikIndeksleri, SPC adım 7)
    //
    // Bu sınıf kendi hesabını yapmaz: Wilson alt sınırını BernoulliTesti'nden, Cpm'i YeterlilikIndeksleri'nden
    // çeker (aynı hesap iki yerde yapılmasın). Bu yüzden ikisi de bağlama önceden eklenmiş olmalıdır.
    // Bir grafiğe bağlı değildir; bu yüzden GrafikHesabi değil HesapNesnesi'nden kalıtır.
    // Çıktı değişmezdir: bileşen kurucuda kurulur.
    public sealed class HedefeUyumHesabi : HesapNesnesi
    {
        // Bernoulli Wilson alt sınırı için D↑ eşiği: alt = p0 − Pay (belgedeki 0,20)
        public const double WilsonPayi = 0.20;

        // Cpm için D↑ eşikleri (belgedeki 0,67 ve 1,33)
        public const double CpmAlt = 0.67;
        public const double CpmUst = 1.33;

        // Alt skor üsleri: d_hed = d1^0,5 · d2^0,5
        public const double UsWilson = 0.5;
        public const double UsCpm = 0.5;

        public override string Ad { get { return "Hedefe Uyum"; } }

        // Hesaplanan bileşen (alt skorlarıyla)
        public readonly KararlilikBileseni Bilesen;

        public HedefeUyumHesabi(HesapBaglami baglam) : base(baglam)
        {
            int n = baglam.Kume.Adres.N;

            // n < 8: genel oran hesaplanmıyor; bileşen de tanımsız sayılır
            if (n < KararlilikAgirliklari.EnAzOlcum)
            {
                Bilesen = KararlilikBileseni.Hesaplanamadi(Ad, KararlilikAgirliklari.HedefeUyum,
                    "en az " + KararlilikAgirliklari.EnAzOlcum + " ölçüm gerekli");
                return;
            }

            var alt = new List<AltSkor>();
            string not = null;
            double p0 = baglam.Hedef.Adres.P0;

            // d1: Bernoulli Wilson alt sınırı (varsa). Ölçüm yoksa NaN → atlanır.
            if (baglam.Var<BernoulliTesti>())
            {
                var bern = baglam.Bul<BernoulliTesti>();
                double pAlt = bern.WilsonAltSinir;
                if (!double.IsNaN(pAlt))
                {
                    double d1 = Istenebilirlik.DYukari(pAlt, p0 - WilsonPayi, p0);
                    alt.Add(new AltSkor("Hedefe uyum oranı (Wilson alt sınır)", d1, UsWilson,
                        bern.BasariSayisi + "/" + n + " ölçüm tolerans içinde; %95 Wilson alt sınırı " +
                        Bicim.P(pAlt) + " (hedef " + Bicim.P(p0) + ")"));
                }
            }

            // d2: Cpm (varsa ve tanımlıysa)
            if (baglam.Var<YeterlilikIndeksleri>())
            {
                double? cpm = baglam.Bul<YeterlilikIndeksleri>().Cpm;
                if (cpm.HasValue && !double.IsNaN(cpm.Value))
                {
                    double d2 = Istenebilirlik.DYukari(cpm.Value, CpmAlt, CpmUst);
                    alt.Add(new AltSkor("Cpm", d2, UsCpm, "Cpm = " + Bicim.Sayi(cpm.Value)));
                }
            }

            if (alt.Count == 0)
            {
                Bilesen = KararlilikBileseni.Hesaplanamadi(Ad, KararlilikAgirliklari.HedefeUyum,
                    "Wilson alt sınırı ve Cpm hesaplanamadı");
                return;
            }

            // Biri eksikse kalan alt skorun üssü 1 olacak şekilde yeniden ölçeklenir ("Karar:")
            if (alt.Count == 1)
            {
                var tek = alt[0];
                alt[0] = new AltSkor(tek.Ad, tek.Deger, 1.0, tek.Aciklama);
                not = "tek alt skor kullanıldı (diğeri hesaplanamadı)";
            }

            Bilesen = new KararlilikBileseni(Ad, KararlilikAgirliklari.HedefeUyum, alt, not);
        }

        public override string Ozet()
        {
            return Bilesen.Aciklama();
        }
    }
}
