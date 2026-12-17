using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;

namespace AnalizProgrami2.Acilis
{
    // Açılış akışını yürüten uygulama bağlamı.
    // MainForm başta boştur: açılış penceresi kapanınca uygulama bitmez;
    // ana pencere gösterilince MainForm atanır ve uygulama onunla biter.
    public sealed class AcilisBaglami : ApplicationContext
    {
        // Karar: açılış ekranı en az bu kadar görünür (çubuk bu süreye yayılarak dolar)
        private const int EnAzSureMs = 2000;
        // Her adım arası kısa bekleme: UI canlı kalır, çubuk ve solma animasyonu akar
        private const int AdimAraligiMs = 40;
        // Ana pencerenin belirme süresi ve açılışın solmaya başladığı belirme oranı
        private const int BelirmeSuresiMs = 300;
        private const double SolmaBaslamaOrani = 0.25;

        private readonly AcilisPenceresi acilis;
        private readonly Stopwatch saat = Stopwatch.StartNew();
        private readonly Timer zamanlayici = new Timer { Interval = AdimAraligiMs };
        private readonly AcilisYoneticisi yonetici;
        private Form1 anaPencere;
        private bool gosterildi;     // ana pencere gösterildi mi (tek sefer; yalnız UI iş parçacığı)
        private bool calisiyor;      // adım çalışırken Tick yeniden girmesin (yalnız UI iş parçacığı)
        private bool kendiKapatma;   // açılışı biz kapatıyoruz (dışarıdan kapanma değil)

        public AcilisBaglami(AcilisPenceresi acilis)
        {
            this.acilis = acilis;

            var adimlar = new List<AcilisAdimi>
            {
                new AcilisAdimi("Ana pencere hazırlanıyor...", 2, () => anaPencere = new Form1())
            };
            string[] sayfaAdlari =
            {
                "Veri girişi hazırlanıyor...", "Genel bakış hazırlanıyor...",
                "İstatistiksel hesaplama hazırlanıyor...", "Grafik sayfası hazırlanıyor...",
                "Raporlama hazırlanıyor..."
            };
            for (int i = 0; i < Form1.HazirlanacakSayfaSayisi && i < sayfaAdlari.Length; i++)
            {
                int sira = i;   // lambda için kopya
                adimlar.Add(new AcilisAdimi(sayfaAdlari[sira], 2, () => anaPencere.SayfaHazirla(sira)));
            }
            adimlar.Add(new AcilisAdimi("Başlatılıyor...", 1, () => { }));

            yonetici = new AcilisYoneticisi(adimlar);
            yonetici.Ilerledi += (oran, ad) => acilis.Ekran.Durum = ad;

            acilis.Ekran.Dolduruldu += (s, e) => AnaPenceriyiGoster();

            // Açılış penceresi dışarıdan (Alt+F4) kapatılırsa uygulama takılı kalmasın
            acilis.FormClosed += (s, e) =>
            {
                if (!gosterildi && !kendiKapatma) ExitThread();
            };

            zamanlayici.Tick += Adim;
            zamanlayici.Start();
        }

        // Her tıkta en çok bir adım çalışır; ilerleme hedefi hem işin hem geçen sürenin gerisinde kalır
        private void Adim(object gonderen, EventArgs e)
        {
            if (calisiyor || gosterildi) return;
            calisiyor = true;
            zamanlayici.Stop();   // adım sürerken yeniden giriş olmasın
            try
            {
                // Yönetici adım hatalarını kendisi yutar; ana pencere eksikse AnaPenceriyiGoster yeniden dener
                if (!yonetici.Bitti) yonetici.SiradakiniCalistir();

                double sureOrani = Math.Min(1.0, saat.ElapsedMilliseconds / (double)EnAzSureMs);
                if (acilis.IsDisposed) return;
                acilis.Ekran.Ilerleme = Math.Min(yonetici.Oran, sureOrani);

                if (yonetici.Bitti && sureOrani >= 1.0)
                    acilis.Ekran.Ilerleme = 1.0;     // dolunca Dolduruldu tetiklenir; zamanlayıcı yeniden başlamaz
                else
                    zamanlayici.Start();
            }
            finally
            {
                calisiyor = false;
            }
        }

        private void AnaPenceriyiGoster()
        {
            if (gosterildi) return;
            zamanlayici.Stop();

            // Yedek yol: ana pencere adımda kurulamadıysa bir kez daha denenir
            if (anaPencere == null)
            {
                try { anaPencere = new Form1(); }
                catch (Exception ex)
                {
                    kendiKapatma = true;
                    if (!acilis.IsDisposed) acilis.Close();
                    MessageBox.Show("Uygulama başlatılamadı.\n\n" + ex.Message, "Hata",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    ExitThread();
                    return;
                }
            }
            gosterildi = true;

            // Opacity 0 ile gösterilir: ilk kare çizilmeden görünmez, beyaz flaş olmaz
            anaPencere.Opacity = 0;
            anaPencere.Show();
            anaPencere.VeriGirisiniAc();     // doğrudan Veri Girişi sayfası
            anaPencere.Update();             // ilk kare görünmezken çizilsin
            MainForm = anaPencere;           // ana pencere kapanınca uygulama biter

            // Ana pencere belirmeye başladıktan sonra açılış solar
            Belir(anaPencere, () => acilis.SolarakKapat(null));
        }

        // Ana pencere 0 -> 1 yumuşakça belirir; belirtilen orana gelince yariyaGelince çağrılır (bir kez)
        private static void Belir(Form form, Action yariyaGelince)
        {
            var sure = Stopwatch.StartNew();
            var z = new Timer { Interval = 15 };
            bool tetiklendi = false;
            z.Tick += (s, e) =>
            {
                if (form.IsDisposed) { z.Stop(); z.Dispose(); return; }   // kullanıcı hemen kapattıysa
                double t = Math.Min(1.0, sure.ElapsedMilliseconds / (double)BelirmeSuresiMs);
                form.Opacity = t;
                if (!tetiklendi && t >= SolmaBaslamaOrani)
                {
                    tetiklendi = true;
                    yariyaGelince();
                }
                if (t >= 1.0) { z.Stop(); z.Dispose(); }
            };
            z.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) zamanlayici.Dispose();
            base.Dispose(disposing);
        }
    }
}
