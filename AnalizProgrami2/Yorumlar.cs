using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace AnalizProgrami2
{
    // Sonuçlardan metin üretir. Genel Bakış, İstatistiksel Hesaplama ve rapor aynı metinleri kullanır.
    public static class Yorumlar
    {
        public static string Sayi(double? d) => d.HasValue ? d.Value.ToString("#,##0.####") : "—";
        public static string Yuzde(double? d) => d.HasValue ? "%" + d.Value.ToString("0.#") : "—";

        private static string BazAdi(AnalizSonucu s) =>
            s.ReferansIdealMi ? "ideal değer" : "aritmetik ortalama";

        private static string Konum(AnalizSonucu s, int i) =>
            s.SatirSecimi ? s.Etiketler[i] + " sütunu" : s.Etiketler[i] + ". satır";

        // Referans değerden en uzak ölçümler
        private static IEnumerable<string> EnUzaklar(AnalizSonucu s, int adet) =>
            Enumerable.Range(0, s.VeriSayisi)
                .OrderByDescending(i => Math.Abs(s.Degerler[i] - s.Referans))
                .Take(adet)
                .Where(i => s.Degerler[i] != s.Referans)
                .Select(i => Konum(s, i) + " (" + Sayi(s.Degerler[i]) + ")");

        // Ardışık ölçümler arasındaki en büyük değişim
        private static string EnBuyukDegisim(AnalizSonucu s)
        {
            if (s.VeriSayisi < 2) return null;
            int i = Enumerable.Range(1, s.VeriSayisi - 1)
                .OrderByDescending(j => Math.Abs(s.Degerler[j] - s.Degerler[j - 1])).First();
            if (s.Degerler[i] == s.Degerler[i - 1]) return null;   // değerler hiç değişmiyor
            return Konum(s, i - 1) + " ile " + Konum(s, i) + " arasında (" +
                   Sayi(s.Degerler[i - 1]) + " → " + Sayi(s.Degerler[i]) + ")";
        }

        // Genel Bakış: kararlılık analiz sonucu
        public static string Ozet(AnalizSonucu s)
        {
            var m = new StringBuilder();
            m.AppendLine("Baz alınan: " + BazAdi(s) + " = " + Sayi(s.Referans) + " " + s.KisaBirim +
                         " (tolerans ±" + Sayi(s.KullanilanTolerans) + ").");

            // GKO ve sınıfı (Çok kararlı / Kararlı / Sınırda / Kararsız); n < 8 ise neden yazılır
            double? oran = s.KararlilikOrani;
            if (s.Genel != null && !s.Genel.Hesaplandi)
                m.AppendLine("Genel kararlılık oranı hesaplanmadı: " + s.Genel.Not);
            else
                m.AppendLine("Genel kararlılık oranı " + Yuzde(oran) + ": " +
                             (s.Genel != null ? s.Genel.Sinif : "") + ".");
            if (s.Genel != null)
                foreach (var u in s.Genel.Uyarilar) m.AppendLine("Uyarı: " + u);
            if (s.SpcKarari != null)
                m.AppendLine("İstatistiksel karar: " + s.SpcKarari.GenelKarar);

            m.AppendLine("Değerler " + Sayi(s.Degerler.Min()) + " ile " + Sayi(s.Degerler.Max()) +
                         " arasında; ilk ölçüm " + Sayi(s.Degerler.First()) +
                         ", son ölçüm " + Sayi(s.Degerler.Last()) + ".");

            var uzak = EnUzaklar(s, 3).ToList();
            if (uzak.Count > 0)
                m.AppendLine("En yüksek sapma: " + string.Join(", ", uzak) + ".");

            string degisim = EnBuyukDegisim(s);
            if (degisim != null)
                m.AppendLine("En büyük değişim: " + degisim + ".");

            return m.ToString().TrimEnd();
        }

        // Yapılacaklar. Yalnızca seçilen testler anılır. Grafikler, küme verilmezse (ekran)
        // sağ üstteki çubuklar gibi hepsidir; rapor kendi seçimlerini verir.
        public static string Yapilacaklar(AnalizSonucu s,
            ICollection<TestTuru> yalnizTestler = null, ICollection<GrafikTuru> yalnizGrafikler = null)
        {
            // Yeni tasarımda testlerin kendi kararlılık yüzdesi yoktur (yalnızca grafik bileşenleri ve hedefe uyum).
            // yalnizTestler parametresi eski çağrılarla uyum için durur, kullanılmaz.
            if (s.Genel != null && !s.Genel.Hesaplandi)
                return "Kararlılık değerlendirmesi yapılamadı: " + s.Genel.Not;

            var grafikler = s.GrafikKararliligi
                .Where(k => k.Value.HasValue && (yalnizGrafikler == null || yalnizGrafikler.Contains(k.Key)))
                .Select(k => new { Ad = Adlar.Grafik(k.Key), Y = k.Value.Value }).ToList();
            double? hedefeUyum = s.HedefeUyum != null ? s.HedefeUyum.Bilesen.Yuzde : null;

            var dusukGrafik = grafikler.Where(a => a.Y < AnalizMotoru.KararliSiniri).OrderBy(a => a.Y).ToList();
            bool hedefeUyumDusuk = hedefeUyum.HasValue && hedefeUyum.Value < AnalizMotoru.KararliSiniri;
            var m = new StringBuilder();

            if (dusukGrafik.Count == 0 && !hedefeUyumDusuk)
            {
                m.AppendLine("Sonuçlar stabil: tüm kararlılık bileşenleri %" + AnalizMotoru.KararliSiniri + " ve üzerinde.");
                m.AppendLine();
                if (grafikler.Count > 0)
                    m.AppendLine("En yüksek grafikler: " + string.Join(", ",
                        grafikler.OrderByDescending(a => a.Y).Take(3).Select(a => a.Ad + " " + Yuzde(a.Y))) + ".");
                return m.ToString().TrimEnd();
            }

            if (dusukGrafik.Count > 0)
                m.AppendLine("Kararlılığı düşük grafikler: " +
                             string.Join(", ", dusukGrafik.Select(a => a.Ad + " " + Yuzde(a.Y))) + ".");
            if (hedefeUyumDusuk)
                m.AppendLine("Hedefe uyum düşük: " + Yuzde(hedefeUyum) + ".");

            // Puanı düşüren alt skor: "neyi düzeltmeli" (ör. "EWMA sınırı 2,2 kat aşıldı, trend t = 4,3")
            if (s.Genel != null)
                foreach (var b in s.Genel.Bilesenler.Where(b => b.Hesaplandi && b.Skor * 100 < AnalizMotoru.KararliSiniri))
                    m.AppendLine("• " + b.Aciklama());

            var uzak = EnUzaklar(s, 5).ToList();
            if (uzak.Count > 0)
            {
                m.AppendLine();
                m.AppendLine((s.ReferansIdealMi ? "İdeal değerden" : "Aritmetik ortalamadan") +
                             " (" + Sayi(s.Referans) + ") uzak şu ölçümleri kontrol ediniz: " +
                             string.Join(", ", uzak) + ".");
            }

            string degisim = EnBuyukDegisim(s);
            if (degisim != null)
                m.AppendLine("En geniş aralık " + degisim + "; bu ölçümleri kontrol ediniz.");

            return m.ToString().TrimEnd();
        }

        // İstatistiksel Hesaplama: grafik verilerinin kararları
        public static string GrafikKararlari(AnalizSonucu s)
        {
            var satirlar = s.GrafikKararliligi.OrderBy(k => (int)k.Key).Select(k =>
                Adlar.Grafik(k.Key) + " kararlılığı: " +
                (!k.Value.HasValue ? "hesaplanamadı (veri yetersiz)."
                    : Yuzde(k.Value) + (k.Value >= AnalizMotoru.KararliSiniri ? " — kararlı." : " — kontrol edilmeli.")));
            return string.Join(Environment.NewLine, satirlar);
        }

        // İstatistiksel Teorem Kararları kutusu: SPC yedi adımı ve genel karar
        public static string TeoremKararlari(AnalizSonucu s)
        {
            return s.SpcKarari != null ? s.SpcKarari.Metin() : "";
        }
    }
}
