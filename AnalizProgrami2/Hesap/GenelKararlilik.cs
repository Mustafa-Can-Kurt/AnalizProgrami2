using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace AnalizProgrami2.Hesap
{
    // Genel Kararlılık Oranı (GKO): altı bileşen skorunun ağırlıklı GEOMETRİK ortalamasının 100 ile çarpımı.
    // Kaynak: Kararlılık algoritmaları.pdf, "Genel Kararlılık Oranı (GKO)".
    //
    //   GKO = 100 · ( Π d_j^w_j )^(1 / Σ w_j)
    //
    // Geometrik ortalama nedeniyle bir bileşen 0 olursa GKO da 0 olur ("veto"). Kullanıcı kararı:
    // her bileşen en az %1 sayılır (KararlilikBileseni.AltSinir), GKO %0'a düşmez.
    // Hesaplanamayan bileşenin (ör. n < 16 iken blok testleri) ağırlığı diğerlerine orantılı dağıtılır.
    // n < 8 ise genel oran hesaplanmaz.  Değişmezdir.
    public sealed class GenelKararlilik
    {
        public readonly IReadOnlyList<KararlilikBileseni> Bilesenler;

        public readonly bool Hesaplandi;

        // 0..100; hesaplanamadıysa null
        public readonly double? Oran;

        // "Çok kararlı" / "Kararlı" / "Sınırda" / "Kararsız"; hesaplanamadıysa null
        public readonly string Sinif;

        // Hesaplanamama nedeni veya genel not
        public readonly string Not;

        // Raporda gösterilecek uyarılar (düşük güvenilirlik, eksik bileşen, ideal değer = ortalama)
        public readonly IReadOnlyList<string> Uyarilar;

        public GenelKararlilik(IEnumerable<KararlilikBileseni> bilesenler, int olcumSayisi, bool idealDegerYok)
        {
            var liste = bilesenler.ToList();
            Bilesenler = new ReadOnlyCollection<KararlilikBileseni>(liste);

            var uyarilar = new List<string>();
            if (idealDegerYok)
                uyarilar.Add("İdeal değer girilmedi: T = aritmetik ortalama. Sapma eğrisi ve Cpm yalnızca " +
                             "kendi ortalamasına göre kararlılığı ölçer; \"yanlış yerde kararlı\" bir süreç fark edilmez.");

            if (olcumSayisi < KararlilikAgirliklari.EnAzOlcum)
            {
                Hesaplandi = false;
                Not = "Genel kararlılık oranı için en az " + KararlilikAgirliklari.EnAzOlcum + " ölçüm gerekli (n = " + olcumSayisi + ").";
                Uyarilar = new ReadOnlyCollection<string>(uyarilar);
                return;
            }

            var hesaplanan = liste.Where(b => b.Hesaplandi).ToList();
            foreach (var b in liste.Where(b => !b.Hesaplandi))
                uyarilar.Add(b.Ad + " hesaplanamadı (" + b.Not + "); ağırlığı diğer bileşenlere dağıtıldı.");

            if (olcumSayisi < KararlilikAgirliklari.GuvenilirlikOlcumSayisi)
                uyarilar.Add("n = " + olcumSayisi + " < " + KararlilikAgirliklari.GuvenilirlikOlcumSayisi +
                             ": düşük güvenilirlik; sınıf sınırlarını temkinli yorumlayın.");

            double agirlikToplami = hesaplanan.Sum(b => b.Agirlik);
            if (hesaplanan.Count == 0 || agirlikToplami <= 0)
            {
                Hesaplandi = false;
                Not = "Hiçbir kararlılık bileşeni hesaplanamadı.";
                Uyarilar = new ReadOnlyCollection<string>(uyarilar);
                return;
            }

            // Ağırlıklı geometrik ortalama logaritma toplamıyla hesaplanır (alt taşmayı önler)
            double logToplam = 0;
            foreach (var b in hesaplanan)
                logToplam += b.Agirlik * Math.Log(Math.Max(b.Skor, KararlilikBileseni.AltSinir));

            Hesaplandi = true;
            Oran = 100 * Math.Exp(logToplam / agirlikToplami);
            Sinif = KararlilikAgirliklari.Sinif(Oran.Value);
            Not = "";
            Uyarilar = new ReadOnlyCollection<string>(uyarilar);
        }
    }
}
