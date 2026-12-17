using System;
using System.Collections.Generic;
using AnalizProgrami2.Hesap.Testler;
using AnalizProgrami2.Veri;

namespace AnalizProgrami2.Hesap.Spc
{
    // Adım 7 — Süreç yeterliliği (Cp, Cpk: kısa dönem) ve performansı (Pp, Ppk: uzun dönem) ile Cpm.
    // Kaynak: Kararlilik_Istatistiksel_Analiz.pdf, §2.7; Kararlilik_algoritmalari.pdf, bölüm 6 (Cpm).
    //
    //   USL = T + Δ,  LSL = T − Δ
    //   σ̂ = MR̄ / 1,128 (kısa dönem),  s = uzun dönem standart sapma
    //   Cp  = (USL − LSL) / 6σ̂        Cpk = min((USL − x̄)/3σ̂, (x̄ − LSL)/3σ̂)
    //   Pp  = (USL − LSL) / 6s         Ppk = min((USL − x̄)/3s,  (x̄ − LSL)/3s)
    //   Cpm = (USL − LSL) / (6 √(s² + (x̄ − T)²)) = 2Δ / (6 √(s² + (x̄ − T)²))
    //
    // Karar: Cpk ve Ppk'de merkez ARİTMETİK ortalama x̄'dir (PDF §2.7 formülü x̄). Cpm'de merkez
    // AgirlikliOrtalamaTesti.Merkez'dir (ağırlık varsa x̄_w, yoksa x̄; Kararlilik_algoritmalari.pdf, bölüm 6).
    //
    // Bu adım kararlılığı etkilemez: Sonuc.Kararsiz hesaplandığında false'tur. Cpm, HedefeUyum bileşeni
    // tarafından YeterlilikIndeksleri.Cpm alanından okunur.
    public sealed class YeterlilikIndeksleri : SpcAdimi
    {
        // PDF §2.7 yorum eşikleri
        public const double YeterliEsigi = 1.33;
        public const double SinirdaEsigi = 1.00;

        // Karar: PDF "büyük fark" için sayı vermez. Kararlı PDF örneğinde bile Cpk 1,56 / Ppk 1,36
        // (göreli fark %12,8; yalnızca örnekleme gürültüsü) olduğundan %10 yanlış alarm verir.
        // Eşik %15 alınır: kayan seri (0,71 / 0,57 → %19,7) işaretlenir, kararlı seri işaretlenmez.
        public const double KaymaEsigi = 0.15;

        public override int Adim { get { return 7; } }
        public override string Ad { get { return "Adım 7 — Cp, Cpk, Pp, Ppk, Cpm"; } }
        public override string Soru { get { return "Kararlı süreç hedefi karşılıyor mu?"; } }
        public override string Yontem { get { return "Cp, Cpk, Pp, Ppk, Cpm (yorum: ≥ 1,33 yeterli, 1,00–1,33 sınırda, < 1,00 yetersiz)"; } }
        public override string H0 { get { return "(test değil; indeks)"; } }

        // Hesaplanamayan (σ̂ = 0, s = 0, hedef yok, n < 8) indeksler null kalır.
        // Karar: σ = 0 için "sonsuz" yerine null; Karar/Istatistik metni nedenini söyler.
        public readonly double? Cp;
        public readonly double? Cpk;
        public readonly double? Pp;
        public readonly double? Ppk;
        public readonly double? Cpm;

        // Kullanılan büyüklükler (rapor ve denetim için)
        public readonly double? SigmaKisa;   // σ̂ = MR̄ / 1,128
        public readonly double? SigmaUzun;   // s
        public readonly double? Merkez;      // Cpk/Ppk'de kullanılan x̄ (aritmetik ortalama)
        public readonly double? UstSinir;    // USL
        public readonly double? AltSinir;    // LSL

        public override SpcSonucu Sonuc { get; }

        public YeterlilikIndeksleri(HesapBaglami baglam) : base(baglam)
        {
            IReadOnlyList<double> x = baglam.Kume.Adres.Degerler.Adres;

            // Kural (EK-B): n < 8 için adım hesaplanamaz
            if (x.Count < 8)
            {
                Sonuc = SpcSonucu.HesaplanamadiSonucu("Yeterlilik indeksleri için en az 8 ölçüm gerekli.");
                return;
            }
            if (!baglam.HedefVar)
            {
                Sonuc = SpcSonucu.HesaplanamadiSonucu("İdeal değer ve tolerans belirlenmedi.");
                return;
            }
            if (!baglam.Var<StandartSapmaTesti>() || !baglam.Bul<StandartSapmaTesti>().Deger.HasValue)
            {
                Sonuc = SpcSonucu.HesaplanamadiSonucu("Uzun dönem standart sapma (s) hesaplanamadı.");
                return;
            }

            HedefBilgisi hedef = baglam.Hedef.Adres;
            double t = hedef.T;
            double delta = hedef.Delta;
            double usl = hedef.UstSinir;
            double lsl = hedef.AltSinir;
            double s = baglam.Bul<StandartSapmaTesti>().Deger.Value;
            double sigma = baglam.HareketliAralik.Adres.SigmaSapka;

            // Cpk/Ppk merkezi: aritmetik ortalama x̄ (PDF §2.7)
            double merkez = AritmetikOrtalamaTesti.Ortalama(x);
            // Cpm merkezi: ağırlık varsa x̄_w, yoksa x̄ (AgirlikliOrtalamaTesti.Merkez)
            double cpmMerkez = baglam.Var<AgirlikliOrtalamaTesti>()
                ? baglam.Bul<AgirlikliOrtalamaTesti>().Merkez
                : merkez;

            UstSinir = usl;
            AltSinir = lsl;
            SigmaKisa = sigma;
            SigmaUzun = s;
            Merkez = merkez;   // Cpk/Ppk merkezi (x̄)

            Cp = CpHesapla(usl, lsl, sigma);
            Cpk = CpkHesapla(usl, lsl, merkez, sigma);
            Pp = CpHesapla(usl, lsl, s);          // Pp, Cp ile aynı formül; σ yerine s
            Ppk = CpkHesapla(usl, lsl, merkez, s);
            Cpm = CpmHesapla(delta, s, cpmMerkez, t);

            Sonuc = SonucKur();
        }

        // Cp = (USL − LSL) / 6σ   (σ = σ̂ ise Cp, σ = s ise Pp).  PDF §2.7.  σ ≤ 0 ise tanımsız → null
        public static double? CpHesapla(double usl, double lsl, double sigma)
        {
            if (!(sigma > 0) || double.IsInfinity(sigma)) return null;
            return (usl - lsl) / (6 * sigma);
        }

        // Cpk = min((USL − x̄)/3σ, (x̄ − LSL)/3σ)   (σ = σ̂ ise Cpk, σ = s ise Ppk).  PDF §2.7
        public static double? CpkHesapla(double usl, double lsl, double merkez, double sigma)
        {
            if (!(sigma > 0) || double.IsInfinity(sigma) || double.IsNaN(merkez)) return null;
            return Math.Min((usl - merkez) / (3 * sigma), (merkez - lsl) / (3 * sigma));
        }

        // Cpm = 2Δ / (6 √(s² + (x̄ − T)²))   (Kararlilik_algoritmalari.pdf, bölüm 6; PDF §2.7)
        // Payda 0 (s = 0 ve x̄ = T) ise tanımsız → null
        public static double? CpmHesapla(double delta, double s, double merkez, double t)
        {
            if (double.IsNaN(s) || double.IsNaN(merkez) || double.IsNaN(t)) return null;
            double payda = 6 * Math.Sqrt(s * s + (merkez - t) * (merkez - t));
            if (!(payda > 0) || double.IsInfinity(payda)) return null;
            return 2 * delta / payda;
        }

        // PDF §2.7 yorumu: ≥ 1,33 yeterli, 1,00–1,33 sınırda, < 1,00 yetersiz
        public static string Siniflandir(double indeks)
        {
            if (double.IsNaN(indeks)) return "belirsiz";
            if (indeks >= YeterliEsigi) return "yeterli";
            if (indeks >= SinirdaEsigi) return "sınırda";
            return "yetersiz";
        }

        // Cpk ile Ppk arasındaki göreli fark büyük mü: (Cpk − Ppk)/|Cpk| > KaymaEsigi.
        // Ppk, Cpk'dan küçükse (uzun dönem kısa dönemden kötü) zaman içinde kayma işaretidir.
        public static bool KaymaVar(double? cpk, double? ppk)
        {
            if (!cpk.HasValue || !ppk.HasValue || cpk.Value == 0) return false;
            return (cpk.Value - ppk.Value) / Math.Abs(cpk.Value) > KaymaEsigi;
        }

        // Kararlı süreçte kısa dönem "yeterlilik" (Cp/Cpk), kararsızda uzun dönem "performans" (Pp/Ppk)
        // adıyla yorum; Cpk−Ppk farkı büyükse "zaman içinde kayma işareti" eklenir.
        public string Yorumla(bool kararli)
        {
            if (!Sonuc.Hesaplandi) return Sonuc.Karar;

            string ad1 = kararli ? "Cp" : "Pp";
            string ad2 = kararli ? "Cpk" : "Ppk";
            string tur = kararli ? "yeterlilik" : "performans";
            double? i1 = kararli ? Cp : Pp;
            double? i2 = kararli ? Cpk : Ppk;

            string metin;
            if (!i2.HasValue)
                metin = "Süreç " + tur + " indeksleri hesaplanamadı (yayılım sıfır).";
            else
                metin = "Süreç " + tur + ": " + ad2 + " = " + Bicim.Sayi(i2) + " (" + Siniflandir(i2.Value) + ")"
                      + (i1.HasValue ? ", " + ad1 + " = " + Bicim.Sayi(i1) : "") + ".";

            if (Cpm.HasValue)
                metin += " Cpm = " + Bicim.Sayi(Cpm) + " (" + Siniflandir(Cpm.Value) + ").";
            if (KaymaVar(Cpk, Ppk))
                metin += " Cpk ile Ppk arasındaki büyük fark, sürecin zaman içinde kaydığının işaretidir.";
            if (!kararli)
                metin += " Süreç kararlı olmadığından indeksler yalnızca geçmiş performansı gösterir.";
            return metin;
        }

        // Tek cümlelik özet: Cpm dahil; Kararsiz = false (adım kararlılığı etkilemez)
        private SpcSonucu SonucKur()
        {
            string istatistik = "Cp = " + Bicim.Sayi(Cp) + ", Cpk = " + Bicim.Sayi(Cpk)
                              + ", Pp = " + Bicim.Sayi(Pp) + ", Ppk = " + Bicim.Sayi(Ppk)
                              + ", Cpm = " + Bicim.Sayi(Cpm);

            string karar;
            if (!Ppk.HasValue && !Cpm.HasValue)
                karar = "Yayılım sıfır olduğundan yeterlilik indeksleri tanımsız (σ̂ = 0 ya da s = 0).";
            else
            {
                // Özet en kötümser uzun dönem göstergeye (Ppk) ve hedefe uyuma (Cpm) göre
                karar = "Cpm = " + Bicim.Sayi(Cpm) + (Cpm.HasValue ? " (" + Siniflandir(Cpm.Value) + ")" : "")
                      + ", Ppk = " + Bicim.Sayi(Ppk) + (Ppk.HasValue ? " (" + Siniflandir(Ppk.Value) + ")" : "") + ".";
                if (KaymaVar(Cpk, Ppk))
                    karar += " Cpk ile Ppk arasındaki fark zaman içinde kayma işaretidir.";
            }
            return new SpcSonucu(true, null, false, istatistik, karar);
        }

        public override string Ozet()
        {
            if (!Sonuc.Hesaplandi) return "Yeterlilik indeksleri: hesaplanamadı (" + Sonuc.Karar + ")";
            return "Yeterlilik indeksleri: " + Sonuc.Istatistik;
        }
    }
}
