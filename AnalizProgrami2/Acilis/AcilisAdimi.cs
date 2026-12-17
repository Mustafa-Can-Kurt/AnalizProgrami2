using System;

namespace AnalizProgrami2.Acilis
{
    // Açılışta çalıştırılacak tek bir hazırlık adımı. Değişmezdir (yalnız get).
    // Adımlar AcilisYoneticisi kuyruğuna konur ve sırayla UI iş parçacığında çalıştırılır.
    public sealed class AcilisAdimi
    {
        public string Ad { get; }          // ekranda gösterilen kısa metin (ör. "Sayfalar hazırlanıyor...")
        public int Agirlik { get; }        // ilerleme payı (> 0); toplam ağırlığa oranlanır
        public Action Calistir { get; }    // işi yapan eylem

        public AcilisAdimi(string ad, int agirlik, Action calistir)
        {
            if (calistir == null) throw new ArgumentNullException("calistir");
            Ad = ad ?? "";
            // Karar: sıfır/negatif ağırlık ilerlemeyi bozacağından en az 1 alınır
            Agirlik = Math.Max(1, agirlik);
            Calistir = calistir;
        }
    }
}
