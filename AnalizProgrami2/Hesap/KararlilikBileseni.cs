using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;

namespace AnalizProgrami2.Hesap
{
    // Bir bileşenin tek bir alt skoru: d_i ∈ [0, 1] ve genel çarpımdaki üssü (ör. 0,40).
    public sealed class AltSkor
    {
        public readonly string Ad;          // ör. "Kural ihlalleri"
        public readonly double Deger;       // d_i, 0..1
        public readonly double Us;          // bileşen çarpımındaki üs (ağırlık)
        public readonly string Aciklama;    // ör. "7 ihlal, oran %7,5"

        public AltSkor(string ad, double deger, double us, string aciklama)
        {
            Ad = ad;
            Deger = Math.Max(0, Math.Min(1, deger));
            Us = us;
            Aciklama = aciklama;
        }
    }

    // Bir kararlılık bileşeninin sonucu (altı bileşenden biri). Değişmezdir.
    //   d_bileşen = Π d_i^us_i   (alt skorların ağırlıklı geometrik çarpımı)
    // Karar: bileşen skoru en az AltSinir (%1) sayılır; tek bir alt skor 0 olunca bileşen ve genel oran
    // %0'a düşmesin (kullanıcı isteği, belgenin önerdiği "alt sınır 0,01" seçeneği).
    public sealed class KararlilikBileseni
    {
        public const double AltSinir = 0.01;

        public readonly string Ad;
        public readonly double Agirlik;                      // GKO'daki ağırlık (KararlilikAgirliklari)
        public readonly bool Hesaplandi;
        public readonly IReadOnlyList<AltSkor> AltSkorlar;
        public readonly double Skor;                         // 0..1; Hesaplandi=false ise NaN
        public readonly string Not;                          // ör. "düşük güvenilirlik (n < 30)" / hesaplanamama nedeni

        public KararlilikBileseni(string ad, double agirlik, IEnumerable<AltSkor> altSkorlar, string not = null)
        {
            Ad = ad;
            Agirlik = agirlik;
            AltSkorlar = new ReadOnlyCollection<AltSkor>(altSkorlar.ToList());
            Hesaplandi = true;
            Not = not;

            double carpim = 1;
            foreach (var a in AltSkorlar)
                carpim *= Math.Pow(Math.Max(a.Deger, 0), a.Us);
            Skor = Math.Max(AltSinir, Math.Min(1, carpim));
        }

        // Bileşen hesaplanamadı (ör. veri yetersiz); GKO bunun ağırlığını diğerlerine dağıtır
        private KararlilikBileseni(string ad, double agirlik, string neden)
        {
            Ad = ad;
            Agirlik = agirlik;
            Hesaplandi = false;
            AltSkorlar = new ReadOnlyCollection<AltSkor>(new List<AltSkor>());
            Skor = double.NaN;
            Not = neden;
        }

        public static KararlilikBileseni Hesaplanamadi(string ad, double agirlik, string neden)
        {
            return new KararlilikBileseni(ad, agirlik, neden);
        }

        // 0..100 (ekranda gösterilen yüzde); hesaplanamadıysa null
        public double? Yuzde
        {
            get { return Hesaplandi ? Skor * 100 : (double?)null; }
        }

        // Puanı en çok düşüren alt skor (rapor: "neyi düzeltmeli")
        public AltSkor EnDusukAltSkor
        {
            get { return AltSkorlar.OrderBy(a => a.Deger).FirstOrDefault(); }
        }

        // "Sapma Eğrisi %92: ..." biçiminde, puanı düşüren alt skoru da gösteren satır
        public string Aciklama()
        {
            if (!Hesaplandi) return Ad + ": hesaplanamadı" + (string.IsNullOrEmpty(Not) ? "" : " (" + Not + ")") + ".";

            var m = new StringBuilder();
            m.Append(Ad).Append(" %").Append((Skor * 100).ToString("0.#"));
            var dusuk = EnDusukAltSkor;
            if (dusuk != null && dusuk.Deger < 0.999)
                m.Append(" — ").Append(dusuk.Ad).Append(" %").Append((dusuk.Deger * 100).ToString("0.#"))
                    .Append(string.IsNullOrEmpty(dusuk.Aciklama) ? "" : " (" + dusuk.Aciklama + ")");
            if (!string.IsNullOrEmpty(Not)) m.Append(" [").Append(Not).Append("]");
            return m.ToString();
        }
    }
}
