using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace AnalizProgrami2.Acilis
{
    // Açılış adımlarını Queue içinde tutar; her çağrıda bir adım çalıştırır ve ilerlemeyi olayla bildirir.
    // Adımlar UI iş parçacığında çalışır; çağıran, adımlar arasında arayüzü canlı tutar (Timer/DoEvents).
    public sealed class AcilisYoneticisi
    {
        // FIFO: ilk konan adım ilk çalışır
        private readonly Queue<AcilisAdimi> kuyruk;
        private readonly double toplamAgirlik;

        // Çalışmış adımların ağırlık toplamı. Karar: double için volatile yok, Volatile.Read/Write kullanılır
        // (oran başka iş parçacığından da okunabilsin).
        private double tamamlananAgirlik;

        // Ad: adım BAŞLARKEN adı, BİTİNCE yeni oranı bildirir
        public event Action<double, string> Ilerledi;

        public AcilisYoneticisi(IEnumerable<AcilisAdimi> adimlar)
        {
            if (adimlar == null) throw new ArgumentNullException("adimlar");
            var liste = adimlar.Where(a => a != null).ToList();
            kuyruk = new Queue<AcilisAdimi>(liste);
            toplamAgirlik = liste.Sum(a => (double)a.Agirlik);
        }

        // Kuyruk boşaldı mı
        public bool Bitti
        {
            get { return kuyruk.Count == 0; }
        }

        // 0..1 ilerleme oranı
        public double Oran
        {
            get
            {
                if (toplamAgirlik <= 0) return 1.0;   // adım yoksa iş bitmiştir
                double o = Volatile.Read(ref tamamlananAgirlik) / toplamAgirlik;
                return Math.Max(0, Math.Min(1, o));
            }
        }

        // Bir adım çalıştırır; hâlâ adım kalmışsa true. Adımdaki hata açılışı durdurmaz (adım atlanmış sayılır).
        public bool SiradakiniCalistir()
        {
            if (kuyruk.Count == 0) return false;

            var adim = kuyruk.Dequeue();
            Bildir(Oran, adim.Ad);                       // başlarken: eski oran + yeni ad

            try { adim.Calistir(); }
            catch (Exception ex)
            {
                // Karar: hazırlık adımı başarısız olursa uygulama yine açılmalı; sayfalar tembel yüklenir
                System.Diagnostics.Debug.WriteLine("Açılış adımı hatası (" + adim.Ad + "): " + ex.Message);
            }

            Volatile.Write(ref tamamlananAgirlik, Volatile.Read(ref tamamlananAgirlik) + adim.Agirlik);
            Bildir(Oran, adim.Ad);                       // bitince: yeni oran
            return kuyruk.Count > 0;
        }

        private void Bildir(double oran, string ad)
        {
            var olay = Ilerledi;
            if (olay != null) olay(oran, ad);
        }
    }
}
