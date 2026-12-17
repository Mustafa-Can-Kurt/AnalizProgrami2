using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using AnalizProgrami2.Hesap.Spc;

namespace AnalizProgrami2.Hesap
{
    // SPC yedi adımının genel kararı ve "İstatistiksel Teorem Kararları" kutusunun metni.
    // Kaynak: Kararlilik_Istatistiksel_Analiz.pdf, "1 Analiz akışı" altındaki "Genel karar":
    //
    //   • Adım 1'de (I-MR + çalışma kuralları) ihlal yoksa VE 2–5. testlerin (runs, Mann–Kendall,
    //     Pettitt, Levene) hiçbirinde H0 reddedilmediyse süreç istatistiksel olarak KARARLIDIR.
    //   • Adım 6 (Shapiro–Wilk) kararlılığı etkilemez; yalnızca yeterlilik indekslerinin normal
    //     varsayımla yorumlanıp yorumlanamayacağını söyler.
    //   • Adım 7 yalnızca kararlı süreçte "yeterlilik" (Cp, Cpk), kararsızda "performans" (Pp, Ppk) adını alır.
    //
    // Sınıf adımları SpcAdimi tabanı üzerinden (çok biçimli) dolaşır; hangi somut adımın ne yaptığını bilmez.
    // Yalnızca 6. ve 7. adımın özel çıktısı (NormalMi, Yorumla) için o iki somut sınıfa bakar.
    // Çıktılar kurucuda kurulur ve değişmez.
    public sealed class SpcGenelKarari : HesapNesnesi
    {
        public override string Ad { get { return "SPC genel kararı"; } }

        // true: kararlı, false: kararsız, null: karar verilemedi (veri yetersiz)
        public readonly bool? Kararli;

        // "Genel karar" tek cümle
        public readonly string GenelKarar;

        // Kutuya yazılacak tam metin (satır satır)
        public readonly IReadOnlyList<string> Satirlar;

        public SpcGenelKarari(HesapBaglami baglam) : base(baglam)
        {
            IReadOnlyList<SpcAdimi> adimlar = baglam.SpcAdimlari;
            var satirlar = new List<string>();
            satirlar.Add("İSTATİSTİKSEL TEOREM KARARLARI (SPC, α = 0,05)");
            satirlar.Add("");

            // Adım 1–5: kararlılık kararına girenler; 6 ve 7 girmez
            var karaGirenler = adimlar.Where(a => a.Adim >= 1 && a.Adim <= 5).ToList();
            var hesaplananlar = karaGirenler.Where(a => a.Sonuc.Hesaplandi && a.Sonuc.Kararsiz.HasValue).ToList();
            var reddedenler = hesaplananlar.Where(a => a.Sonuc.Kararsiz.Value).ToList();

            if (hesaplananlar.Count == 0)
            {
                Kararli = null;
                GenelKarar = "Karar verilemedi: SPC adımları için yeterli ölçüm yok (en az 8 ölçüm gerekli).";
            }
            else if (reddedenler.Count > 0)
            {
                Kararli = false;
                GenelKarar = "Süreç istatistiksel olarak KARARSIZ: " +
                             string.Join("; ", reddedenler.Select(a => "Adım " + a.Adim + " (" + a.Yontem + ")")) + ".";
            }
            else
            {
                Kararli = true;
                GenelKarar = "Süreç istatistiksel olarak KARARLI: kontrol dışı nokta/desen yok ve 2–5. testlerin hiçbirinde H0 reddedilmedi.";
                int eksik = karaGirenler.Count - hesaplananlar.Count;
                if (eksik > 0) GenelKarar += " (" + eksik + " adım hesaplanamadı.)";
            }

            foreach (var a in adimlar)
            {
                satirlar.Add("Adım " + a.Adim + " — " + a.Soru);
                satirlar.Add("   Yöntem: " + a.Yontem + "   |   H0: " + a.H0);
                if (a.Sonuc.Hesaplandi)
                {
                    if (!string.IsNullOrEmpty(a.Sonuc.Istatistik)) satirlar.Add("   " + a.Sonuc.Istatistik);
                    satirlar.Add("   Karar: " + a.Sonuc.Karar);
                }
                else
                {
                    satirlar.Add("   Hesaplanamadı: " + a.Sonuc.Karar);
                }
                satirlar.Add("");
            }

            // Adım 6 notu: normal mi? (yeterlilik indekslerinin yorumu için)
            bool? normal = null;
            if (baglam.Var<ShapiroWilkTesti>()) normal = baglam.Bul<ShapiroWilkTesti>().NormalMi;
            if (normal == false)
                satirlar.Add("Not: Dağılım normal değil; Cp/Cpk/Pp/Ppk normal varsayımıyla yorumlanamaz " +
                             "(dönüşüm ya da yüzdelik tabanlı yöntem, ISO 22514-4).");

            // Adım 7: kararlıysa yeterlilik, değilse performans adıyla
            if (baglam.Var<YeterlilikIndeksleri>() && Kararli.HasValue)
                satirlar.Add(baglam.Bul<YeterlilikIndeksleri>().Yorumla(Kararli.Value));

            satirlar.Add("");
            satirlar.Add("GENEL KARAR: " + GenelKarar);

            Satirlar = new ReadOnlyCollection<string>(satirlar);
        }

        // Kutuya konacak tek metin (Windows satır sonu)
        public string Metin()
        {
            return string.Join(Environment.NewLine, Satirlar);
        }

        public override string Ozet()
        {
            return GenelKarar;
        }
    }
}
