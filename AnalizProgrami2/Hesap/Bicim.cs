using System;

namespace AnalizProgrami2.Hesap
{
    // Hesap katmanının metin biçimleri (Özet() satırları için). Yorumlar sınıfı bu katmanın ÜSTÜNDEdir,
    // bu yüzden Hesap sınıfları Yorumlar'a değil buraya bakar.
    public static class Bicim
    {
        // 6,8  /  1.234,5678  /  —
        public static string Sayi(double? d)
        {
            return d.HasValue && !double.IsNaN(d.Value) ? d.Value.ToString("#,##0.####") : "—";
        }

        // p-değeri: 0,025 / <0,001
        public static string P(double? p)
        {
            if (!p.HasValue || double.IsNaN(p.Value)) return "—";
            return p.Value < 0.001 ? "<0,001" : p.Value.ToString("0.###");
        }

        // %92,3
        public static string Yuzde(double? d)
        {
            return d.HasValue && !double.IsNaN(d.Value) ? "%" + d.Value.ToString("0.#") : "—";
        }
    }
}
