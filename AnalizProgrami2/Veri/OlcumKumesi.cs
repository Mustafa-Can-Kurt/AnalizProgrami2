using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace AnalizProgrami2.Veri
{
    // Kullanıcının seçtiği sütun/satırdaki ölçüm kümesi. Oluşturulduktan sonra DEĞİŞMEZ.
    // Her dizi ayrı bir AkilliIsaretci içinde tutulur; kullanmak isteyen sınıf nesneyi kopyalamaz,
    // işaretçinin Adres'i ile aynı diziye ulaşır.
    //
    // Ölçümlerin giriş sırası zaman sırası kabul edilir (Kararlılık algoritmaları.pdf, "Girdiler").
    public sealed class OlcumKumesi
    {
        // x1..xn (zaman sırasıyla)
        public readonly AkilliIsaretci<IReadOnlyList<double>> Degerler;

        // w1..wn; ağırlık yoksa null
        public readonly AkilliIsaretci<IReadOnlyList<double>> Agirliklar;

        // Her ölçümün tarihi; tabloda tarih sütunu yoksa null, tarihi boş satır için eleman null
        public readonly AkilliIsaretci<IReadOnlyList<DateTime?>> Tarihler;

        // Her ölçümün yeri: satır no veya sütun adı
        public readonly AkilliIsaretci<IReadOnlyList<string>> Etiketler;

        // Kullanıcının girdiği ideal değer ve tolerans (±Δ); girilmediyse null
        public readonly double? IdealDeger;
        public readonly double? Tolerans;

        // Hedef uygunluk oranı p0 (varsayılan 0,95)
        public readonly double P0;

        public OlcumKumesi(IEnumerable<double> degerler, IEnumerable<double> agirliklar,
            IEnumerable<DateTime?> tarihler, IEnumerable<string> etiketler,
            double? idealDeger, double? tolerans, double p0 = 0.95)
        {
            if (degerler == null) throw new ArgumentNullException("degerler");
            var x = new ReadOnlyCollection<double>(degerler.ToArray());
            if (x.Count == 0) throw new ArgumentException("Ölçüm yok.", "degerler");

            Degerler = AkilliIsaretci<IReadOnlyList<double>>.Olustur(x);

            if (agirliklar != null)
            {
                var w = new ReadOnlyCollection<double>(agirliklar.ToArray());
                if (w.Count == x.Count)
                    Agirliklar = AkilliIsaretci<IReadOnlyList<double>>.Olustur(w);
            }

            if (tarihler != null)
            {
                var t = new ReadOnlyCollection<DateTime?>(tarihler.ToArray());
                if (t.Count == x.Count)
                    Tarihler = AkilliIsaretci<IReadOnlyList<DateTime?>>.Olustur(t);
            }

            var e = etiketler == null
                ? Enumerable.Range(1, x.Count).Select(i => i.ToString()).ToArray()
                : etiketler.ToArray();
            Etiketler = AkilliIsaretci<IReadOnlyList<string>>.Olustur(new ReadOnlyCollection<string>(e));

            IdealDeger = idealDeger;
            Tolerans = tolerans;
            P0 = p0;
        }

        // Ölçüm sayısı n
        public int N
        {
            get { return Degerler.Adres.Count; }
        }
    }
}
