using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AnalizProgrami2.Veri;
using AnalizProgrami2.Hesap.Testler;

namespace AnalizProgrami2.Hesap.Spc
{
    // SPC Adım 1: Bireysel değer ve hareketli aralık (I-MR) kontrol grafiği + çalışma kuralları.
    // Kaynak: Kararlilik_Istatistiksel_Analiz.pdf, 2.1.
    //   MRi = |xi − xi−1|,  MR̄ = ortalama(MR),  σ̂ = MR̄ / 1,128      (HareketliAralikVerisi'nde hazır)
    //   I grafiği : UCL, LCL = x̄ ± 3σ̂ (= x̄ ± 2,66·MR̄)
    //   MR grafiği: UCL = D4·MR̄ = 3,267·MR̄, LCL = 0
    //   Çalışma kuralları 1–5 (Nelson): CalismaKurallari sınıfı (merkez = x̄, σ = σ̂).
    // H0: tüm noktalar sınır içinde, desen yok. Bir kural ihlali ya da MR UCL aşımı ⇒ kararsız.
    public sealed class IMRKontrolGrafigi : SpcAdimi
    {
        // MR grafiğinin alt sınırı sabittir: LCL = 0 (PDF 2.1)
        public const double MRAlt = 0.0;

        // Kuralların okunur adları (dizin 0 → Kural 1)
        private static readonly string[] KuralAdlari =
        {
            "Kural 1 (nokta ±3σ̂ dışında)",
            "Kural 2 (3 noktadan 2'si 2σ̂ ötesinde)",
            "Kural 3 (5 noktadan 4'ü 1σ̂ ötesinde)",
            "Kural 4 (9 nokta merkezin aynı tarafında)",
            "Kural 5 (6 nokta sürekli artan/azalan)"
        };

        public override int Adim { get { return 1; } }
        public override string Ad { get { return "Adım 1 — I-MR kontrol grafiği + çalışma kuralları"; } }
        public override string Soru { get { return "Kontrol dışı nokta veya desen var mı?"; } }
        public override string Yontem { get { return "I-MR kontrol grafiği + çalışma kuralları"; } }
        public override string H0 { get { return "Tüm noktalar sınır içinde, desen yok"; } }

        // Sonuç kurucuda bir kez kurulur (get-only)
        public override SpcSonucu Sonuc { get; }

        // I grafiği merkezi x̄, σ̂ ve sınırları (hesaplanamadıysa NaN)
        public readonly double Merkez;
        public readonly double SigmaSapka;
        public readonly double UstSinir;   // UCL = x̄ + 3σ̂
        public readonly double AltSinir;   // LCL = x̄ − 3σ̂
        public readonly double MRUst;      // MR UCL = 3,267·MR̄

        // Kural numarası (1..5) → o kuralı ihlal eden nokta sayısı
        public readonly IReadOnlyDictionary<int, int> KuralIhlalleri;

        // İhlalli I-grafiği noktalarının 0 tabanlı dizinleri (herhangi bir kural); gösterimde +1 ile satır no
        public readonly AkilliIsaretci<IReadOnlyList<int>> IhlalliNoktalar;

        // MR UCL'yi aşan hareketli aralıkların 0 tabanlı dizinleri: MR[i] noktalar i ve i+1 arasındadır
        public readonly AkilliIsaretci<IReadOnlyList<int>> MRAsanlar;

        public IMRKontrolGrafigi(HesapBaglami baglam) : base(baglam)
        {
            IReadOnlyList<double> x = baglam.Kume.Adres.Degerler.Adres;
            HareketliAralikVerisi hr = baglam.HareketliAralik.Adres;

            // Varsayılan (hesaplanamadı) değerler
            Merkez = double.NaN; SigmaSapka = double.NaN; UstSinir = double.NaN; AltSinir = double.NaN; MRUst = double.NaN;
            var bosKural = new Dictionary<int, int>();
            for (int k = 1; k <= 5; k++) bosKural[k] = 0;
            var ihlalListe = new List<int>();
            var mrListe = new List<int>();

            // Kural 8 / EK-B: n < 8 ⇒ hesaplanamadı
            if (x.Count < 8 || !hr.Gecerli)
            {
                KuralIhlalleri = new ReadOnlyDictionary<int, int>(bosKural);
                IhlalliNoktalar = AkilliIsaretci<IReadOnlyList<int>>.Olustur(new ReadOnlyCollection<int>(ihlalListe));
                MRAsanlar = AkilliIsaretci<IReadOnlyList<int>>.Olustur(new ReadOnlyCollection<int>(mrListe));
                Sonuc = SpcSonucu.HesaplanamadiSonucu("I-MR grafiği için en az 8 ölçüm gerekli.");
                return;
            }

            Merkez = AritmetikOrtalamaTesti.Ortalama(x);
            SigmaSapka = hr.SigmaSapka;
            UstSinir = UstKontrolSiniri(Merkez, SigmaSapka);
            AltSinir = AltKontrolSiniri(Merkez, SigmaSapka);
            MRUst = hr.UstKontrolSiniri;

            // Karar: MR̄ = 0 (sabit seri) ise σ̂ = 0: sınırlar merkezde çöker, kurallar tanımsızdır.
            // Hiç ihlal sayılmaz (kontrol sınırı yok). Yalnızca yuvarlama artığı yüzünden Kural 4'ün
            // yanlış çalışmaması için CalismaKurallari bu durumda hiç çağrılmaz.
            if (hr.MRBar <= 0)
            {
                KuralIhlalleri = new ReadOnlyDictionary<int, int>(bosKural);
                IhlalliNoktalar = AkilliIsaretci<IReadOnlyList<int>>.Olustur(new ReadOnlyCollection<int>(ihlalListe));
                MRAsanlar = AkilliIsaretci<IReadOnlyList<int>>.Olustur(new ReadOnlyCollection<int>(mrListe));
                Sonuc = new SpcSonucu(true, null, false,
                    "x̄ = " + Bicim.Sayi(Merkez) + ", MR̄ = 0, ihlalli nokta = 0",
                    "Seri sabit (MR̄ = 0): kontrol sınırı oluşmaz, kural ihlali yok.");
                return;
            }

            // e_i = x_i − x̄ ve çalışma kuralları (merkez x̄, σ = σ̂)
            IReadOnlyList<double> e = SapmaSerisi(x, Merkez);
            var kurallar = new CalismaKurallari(e, SigmaSapka);

            for (int k = 0; k < 5; k++) bosKural[k + 1] = kurallar.KuralIhlalleri[k];
            KuralIhlalleri = new ReadOnlyDictionary<int, int>(bosKural);

            for (int i = 0; i < e.Count; i++)
                if (kurallar.IhlalliNokta[i]) ihlalListe.Add(i);
            IhlalliNoktalar = AkilliIsaretci<IReadOnlyList<int>>.Olustur(new ReadOnlyCollection<int>(ihlalListe));

            // MR grafiği: MR_i > UCL ise aşım (LCL = 0, aşağıdan aşılamaz)
            IReadOnlyList<double> mr = hr.MR.Adres;
            for (int i = 0; i < mr.Count; i++)
                if (MRAsti(mr[i], MRUst)) mrListe.Add(i);
            MRAsanlar = AkilliIsaretci<IReadOnlyList<int>>.Olustur(new ReadOnlyCollection<int>(mrListe));

            bool kararsiz = ihlalListe.Count > 0 || mrListe.Count > 0;
            string istatistik = "ihlalli nokta = " + ihlalListe.Count + ", MR UCL aşımı = " + mrListe.Count
                + ", x̄ = " + Bicim.Sayi(Merkez) + ", LCL = " + Bicim.Sayi(AltSinir)
                + ", UCL = " + Bicim.Sayi(UstSinir) + ", MR UCL = " + Bicim.Sayi(MRUst);

            Sonuc = new SpcSonucu(true, null, kararsiz, istatistik,
                KararMetni(e, ihlalListe, mrListe, kurallar));
        }

        // I grafiği üst sınırı: UCL = x̄ + 3σ̂   — PDF 2.1
        public static double UstKontrolSiniri(double ortalama, double sigmaSapka)
        {
            return ortalama + 3 * sigmaSapka;
        }

        // I grafiği alt sınırı: LCL = x̄ − 3σ̂   — PDF 2.1
        public static double AltKontrolSiniri(double ortalama, double sigmaSapka)
        {
            return ortalama - 3 * sigmaSapka;
        }

        // Merkezden sapma serisi: e_i = x_i − x̄ (CalismaKurallari'nın girdisi)   — PDF 2.1
        public static IReadOnlyList<double> SapmaSerisi(IReadOnlyList<double> x, double merkez)
        {
            var e = new double[x.Count];
            for (int i = 0; i < e.Length; i++) e[i] = x[i] - merkez;
            return new ReadOnlyCollection<double>(e);
        }

        // MR grafiği aşımı: MR_i > UCL = 3,267·MR̄   — PDF 2.1
        public static bool MRAsti(double mr, double ust)
        {
            return mr > ust;
        }

        // Karar metni: ihlal edilen kurallar ve ilk ihlalli noktanın numarası (1 tabanlı).
        // İlk ihlalli noktada hangi kuralın tamamlandığı, dizinin o noktaya kadarki önekiyle
        // CalismaKurallari yeniden çalıştırılarak bulunur (öncesinde ihlal olmadığı için sayaçlar yalnızca o noktayı sayar).
        private string KararMetni(IReadOnlyList<double> e, List<int> ihlal, List<int> mrAsan, CalismaKurallari kurallar)
        {
            if (ihlal.Count == 0 && mrAsan.Count == 0)
                return "Hiçbir kural ihlal edilmedi: grafik kontrol altında";

            var parca = new List<string>();
            if (ihlal.Count > 0)
            {
                int ilk = ihlal[0];
                var onek = new double[ilk + 1];
                for (int i = 0; i <= ilk; i++) onek[i] = e[i];
                var ilkKural = new CalismaKurallari(onek, SigmaSapka);

                var adlar = new List<string>();
                for (int k = 0; k < 5; k++)
                    if (ilkKural.KuralIhlalleri[k] > 0) adlar.Add(KuralAdlari[k]);

                var tumAdlar = new List<string>();
                for (int k = 0; k < 5; k++)
                    if (kurallar.KuralIhlalleri[k] > 0)
                        tumAdlar.Add(KuralAdlari[k] + ": " + kurallar.KuralIhlalleri[k]);

                parca.Add("Kural ihlali var, ilk ihlalli nokta " + (ilk + 1) + " (" + string.Join(", ", adlar)
                    + "); ihlal edilen kurallar: " + string.Join("; ", tumAdlar));
            }
            if (mrAsan.Count > 0)
                parca.Add("MR grafiği UCL'yi aştı (ilk: " + (mrAsan[0] + 2) + ". nokta, toplam " + mrAsan.Count + ")");

            return "Süreç kontrol dışı: " + string.Join(" | ", parca);
        }

        public override string Ozet()
        {
            return Ad + ": " + Sonuc.Istatistik + " — " + Sonuc.Karar;
        }
    }
}
