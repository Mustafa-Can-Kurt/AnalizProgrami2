using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AnalizProgrami2
{
    public partial class istatikselHesaplama : UserControl, ISonucSayfasi
    {
        // Kart değerleri sığmadıkça sırayla küçülen yazı tipleri (ilki tasarımdaki boyut)
        private static readonly Font[] degerYazilari = new[] { 13F, 12F, 11F, 10F, 9F }
            .Select(boyut => new Font("Segoe UI Semibold", boyut, FontStyle.Regular, GraphicsUnit.Point, 162))
            .ToArray();

        public istatikselHesaplama()
        {
            InitializeComponent();

            // Yalnızca görünüm: ProgressBar renkleri tasarımcıdan ayarlanamıyor
            foreach (var bar in new[] { progressBar1, progressBar2, progressBar3, progressBar4,
                                        progressBar5, progressBar6, progressBar7, progressBar8 })
            {
                bar.HandleCreated += (s, e) => Tema.SetWindowTheme(bar.Handle, "", "");
                // klasik stilin açık renkli 1 px kenarını gizle
                bar.Region = new Region(new Rectangle(1, 1, bar.Width - 2, bar.Height - 2));
            }

            Tema.KoyuKaydirmaCubugu(textBox1, textBox2, textBox3);
        }

        public void SonuclariGoster(AnalizSonucu sonuc)
        {
            KartYaz(label13, sonuc.VeriSayisi);
            KartYaz(label16, sonuc.IlkDeger);

            KartYaz(label2, sonuc.Gosterilecek(TestTuru.AritmetikOrtalama));
            KartYaz(label4, sonuc.Gosterilecek(TestTuru.GeometrikOrtalama));
            KartYaz(label14, sonuc.Gosterilecek(TestTuru.HarmonikOrtalama));
            KartYaz(label8, sonuc.Gosterilecek(TestTuru.AgirlikliOrtalama));
            KartYaz(label6, sonuc.Gosterilecek(TestTuru.StandartSapma));
            KartYaz(label20, sonuc.Gosterilecek(TestTuru.Varyans));
            KartYaz(label18, sonuc.Gosterilecek(TestTuru.Mod));
            KartYaz(lblMedyan, sonuc.Gosterilecek(TestTuru.Medyan));

            double? p = sonuc.Gosterilecek(TestTuru.Bernoulli);
            KartYaz(lblBernoulli, p, "p = ");
            lblBernoulliAyrinti.Text = p.HasValue
                ? "Başarı: |x − T| ≤ " + Yorumlar.Sayi(sonuc.KullanilanTolerans) +
                  "  (" + sonuc.BasariSayisi + "/" + sonuc.VeriSayisi + ")"
                : "";

            double? beklenen = sonuc.Gosterilecek(TestTuru.Binom);
            KartYaz(lblBinom, beklenen, "n·p = ");
            // p, Bernoulli seçilmese de motorda hesaplıdır
            lblBinomAyrinti.Text = beklenen.HasValue
                ? "n = " + sonuc.VeriSayisi + "  ·  p = " + Yorumlar.Sayi(sonuc.Testler[TestTuru.Bernoulli]) +
                  "  ·  beklenen başarı"
                : "";

            textBox1.Text = Yorumlar.Yapilacaklar(sonuc);
            textBox2.Text = Yorumlar.GrafikKararlari(sonuc);
            // "İstatistiksel Teorem Kararları": SPC yedi adımı ve genel karar (Kararlilik_Istatistiksel_Analiz.pdf)
            textBox3.Text = Yorumlar.TeoremKararlari(sonuc);

            KararlilikGoster(sonuc);
        }

        public void Temizle()
        {
            foreach (var kart in new[] { label13, label2, label4, label14, label8, label6, label20,
                                         label18, label16, lblMedyan, lblBernoulli, lblBinom })
                KartYaz(kart, null);

            lblBernoulliAyrinti.Text = "";
            lblBinomAyrinti.Text = "";
            textBox1.Clear();
            textBox2.Clear();
            textBox3.Clear();

            KararlilikTemizle();
        }

        // Uzun sayı önce küçük yazıyla, yine sığmazsa üslü biçimde yazılır
        private static void KartYaz(Label kart, double? deger, string onEk = "")
        {
            string metin = deger.HasValue ? onEk + Yorumlar.Sayi(deger) : "—";
            Font yazi = degerYazilari.FirstOrDefault(f => Sigar(kart, metin, f));

            if (yazi == null)
            {
                metin = onEk + deger.Value.ToString("0.####E+0");
                yazi = degerYazilari.FirstOrDefault(f => Sigar(kart, metin, f))
                       ?? degerYazilari[degerYazilari.Length - 1];
            }

            kart.Font = yazi;
            kart.Text = metin;
        }

        private static bool Sigar(Label kart, string metin, Font yazi) =>
            TextRenderer.MeasureText(metin, yazi).Width <= kart.Width;
    }
}
