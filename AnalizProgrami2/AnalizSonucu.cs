using System;
using System.Collections.Generic;

namespace AnalizProgrami2
{
    public enum TestTuru
    {
        AritmetikOrtalama, GeometrikOrtalama, HarmonikOrtalama, Mod, Medyan,
        Varyans, StandartSapma, AgirlikliOrtalama, Bernoulli, Binom
    }

    public enum GrafikTuru { Basiklik, Carpiklik, SapmaEgrisi, KararlilikEgrisi, DegisimGenligi }

    public static class Adlar
    {
        private static readonly string[] testler =
        {
            "Aritmetik Ortalama", "Geometrik Ortalama", "Harmonik Ortalama", "Mod", "Medyan",
            "Varyans", "Standart Sapma", "Ağırlıklı Ortalama", "Bernoulli Dağılımı", "Binom Dağılımı"
        };

        private static readonly string[] grafikler =
        {
            "Basıklık Katsayısı", "Çarpıklık Katsayısı", "Sapma Eğrisi", "Kararlılık Eğrisi", "Değişim Genliği"
        };

        public static string Test(TestTuru t) => testler[(int)t];
        public static string Grafik(GrafikTuru g) => grafikler[(int)g];
    }

    // Veri Girişi'nden gelen girdiler ve AnalizMotoru'nun hesapladıkları.
    // Tüm testler seçilmese de hesaplanır; sayfalar yalnızca seçilenleri gösterir.
    public class AnalizSonucu
    {
        // ---- Girdiler ----
        public string ProjeAdi { get; set; }
        public string OlcuBirimi { get; set; }
        public string Aciklama { get; set; }
        public string Sorumlu { get; set; }
        public DateTime BaslangicTarihi { get; set; }
        public DateTime BitisTarihi { get; set; }

        public string SutunAdi { get; set; }                 // seçilen sütunun adı veya "5. satır"
        public bool SatirSecimi { get; set; }
        public List<double> Degerler { get; set; } = new List<double>();
        public List<string> Etiketler { get; set; } = new List<string>(); // her değerin yeri: satır no veya sütun adı
        public List<double> Agirliklar { get; set; }         // yoksa null; varsa Degerler ile aynı uzunlukta
        // Tabloda tarih sütunu varsa her değerin tarihi (boş/okunamayan satır null); tarih sütunu yoksa null.
        // Doluysa Degerler ile aynı uzunluktadır.
        public List<DateTime?> Tarihler { get; set; }

        public double? IdealDeger { get; set; }
        public double? Tolerans { get; set; }                // kullanıcının girdiği ±
        public double? BasariSiniri { get; set; }            // Bernoulli/Binom: değer >= sınır ise başarı

        public HashSet<TestTuru> SeciliTestler { get; set; } = new HashSet<TestTuru>();
        public HashSet<GrafikTuru> SeciliGrafikler { get; set; } = new HashSet<GrafikTuru>();

        // ---- Hesaplananlar ----
        // Yeni katmanlı hesap: tüm test, grafik ve SPC nesneleri bu bağlamdadır (taban sınıflar üzerinden okunur).
        // AnalizMotoru doldurur; çizim ve yorum katmanı yalnızca buradan okur.
        public AnalizProgrami2.Hesap.HesapBaglami Hesap { get; set; }
        public AnalizProgrami2.Hesap.GenelKararlilik Genel { get; set; }          // GKO ve bileşenleri
        public AnalizProgrami2.Hesap.HedefeUyumHesabi HedefeUyum { get; set; }    // 6. bileşen (grafiği yok)
        public AnalizProgrami2.Hesap.SpcGenelKarari SpcKarari { get; set; }       // İstatistiksel Teorem kararları

        // Bernoulli değeri: p (0-1). Binom değeri: beklenen başarı sayısı n·p. Tanımsızsa null.
        public Dictionary<TestTuru, double?> Testler { get; } = new Dictionary<TestTuru, double?>();
        public double? CarpiklikKatsayisi { get; set; }
        public double? BasiklikKatsayisi { get; set; }       // fazla basıklık (normal dağılım = 0)

        public int BasariSayisi { get; set; }
        public double KullanilanBasariSiniri { get; set; }

        public double Referans { get; set; }                 // ideal değer; yoksa aritmetik ortalama
        public bool ReferansIdealMi => IdealDeger.HasValue;
        public double KullanilanTolerans { get; set; }

        // Yüzdeler 0-100; hesaplanamayan öğe null
        public Dictionary<TestTuru, double?> TestKararliligi { get; } = new Dictionary<TestTuru, double?>();
        public Dictionary<GrafikTuru, double?> GrafikKararliligi { get; } = new Dictionary<GrafikTuru, double?>();
        public double? KararlilikOrani { get; set; }

        // ---- Kısayollar ----
        public int VeriSayisi => Degerler.Count;
        public double? IlkDeger => Degerler.Count > 0 ? Degerler[0] : (double?)null;

        // Raporda birim elle değiştirilirse: aynı sonuçlar, farklı birim yazısı
        public AnalizSonucu BirimIle(string birim)
        {
            if ((birim ?? "") == (OlcuBirimi ?? "")) return this;
            var kopya = (AnalizSonucu)MemberwiseClone();
            kopya.OlcuBirimi = birim;
            return kopya;
        }

        // Sayı yanında ve grafik ekseninde: "• Metre (Uzunluk / Mesafe)" yerine "Metre"
        public string KisaBirim
        {
            get
            {
                string ham = (OlcuBirimi ?? "").Trim();
                string kisa = ham.TrimStart('•', ' ');
                int parantez = kisa.IndexOf(" (", StringComparison.Ordinal);
                if (parantez > 0) kisa = kisa.Substring(0, parantez).Trim();
                return kisa.Length > 0 ? kisa : ham;
            }
        }

        // Yalnızca kullanıcı testi seçtiyse değer döner
        public double? Gosterilecek(TestTuru t) =>
            SeciliTestler.Contains(t) && Testler.TryGetValue(t, out var d) ? d : null;

        public double? Ortalama => Gosterilecek(TestTuru.AritmetikOrtalama);
        public double? Varyans => Gosterilecek(TestTuru.Varyans);
        public double? StandartSapma => Gosterilecek(TestTuru.StandartSapma);
    }
}
