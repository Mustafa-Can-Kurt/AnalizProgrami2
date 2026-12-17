using System;
using System.Threading;

namespace AnalizProgrami2.Veri
{
    // C++'taki std::shared_ptr'nin C# karşılığı (C#'ta belleği çöp toplayıcı yönetir, bu sınıf
    // aynı sahiplik kuralını görünür kılar).
    //
    //  - Olustur(nesne)  : nesneyi sarar, sahip sayısı 1 olur            (make_shared)
    //  - Kopyala()       : AYNI nesneye ikinci bir işaretçi verir, sayı artar  (shared_ptr kopyası)
    //  - Adres           : nesnenin kendisine "adresle" ulaşılır, veri KOPYALANMAZ  (operator->)
    //  - Dispose()       : sahipliği bırakır; son sahip bırakınca nesne serbest kalır
    //
    // Veriyi başka sınıfa vermek gerekirse nesne değil bu işaretçinin Kopyala() sonucu verilir.
    public sealed class AkilliIsaretci<T> : IDisposable where T : class
    {
        // Aynı nesneyi gösteren bütün işaretçilerin paylaştığı kontrol bloğu
        private sealed class KontrolBlogu
        {
            public T Nesne;
            public int Sayac;   // Interlocked ile değişir; rapor arka plan iş parçacığından da okunur
        }

        private KontrolBlogu blok;   // Dispose sonrası null

        private AkilliIsaretci(KontrolBlogu blok)
        {
            this.blok = blok;
        }

        // make_shared: nesneyi sarar
        public static AkilliIsaretci<T> Olustur(T nesne)
        {
            if (nesne == null) throw new ArgumentNullException("nesne");
            return new AkilliIsaretci<T>(new KontrolBlogu { Nesne = nesne, Sayac = 1 });
        }

        // shared_ptr kopyası: aynı nesne, sahip sayısı bir artar
        public AkilliIsaretci<T> Kopyala()
        {
            var b = blok;
            if (b == null) throw new ObjectDisposedException("AkilliIsaretci");
            Interlocked.Increment(ref b.Sayac);
            return new AkilliIsaretci<T>(b);
        }

        // Nesnenin kendisi (adres). Veri kopyalanmaz.
        public T Adres
        {
            get
            {
                var b = blok;
                if (b == null || b.Nesne == null) throw new ObjectDisposedException("AkilliIsaretci");
                return b.Nesne;
            }
        }

        public bool Gecerli
        {
            get { var b = blok; return b != null && b.Nesne != null; }
        }

        // use_count(): şu an kaç işaretçi bu nesneyi gösteriyor
        public int SahipSayisi
        {
            get { var b = blok; return b == null ? 0 : Volatile.Read(ref b.Sayac); }
        }

        public void Dispose()
        {
            var b = blok;
            if (b == null) return;
            blok = null;

            // Son sahip bıraktığında nesne serbest bırakılır
            if (Interlocked.Decrement(ref b.Sayac) == 0)
            {
                (b.Nesne as IDisposable)?.Dispose();
                b.Nesne = null;
            }
        }
    }
}
