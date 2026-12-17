using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace AnalizProgrami2
{
    public partial class istatikselHesaplama
    {
        // Sağ üstteki grafik kararlılık satırları ve ilerleme çubukları
        private struct KararlilikSatiri
        {
            public GrafikTuru Grafik;
            public bool HedefeUyum;   // 6. çubuk: grafiği olmayan "Hedefe Uyum" bileşeni
            public Label Yuzde;
            public ProgressBar Cubuk;
        }

        private KararlilikSatiri[] kararlilikSatirlari;

        // OnLoad geç kalır: çubuk pencereleri oluştuktan sonra boyut değişince açık renkli kenar görünüyor
        protected override void OnHandleCreated(EventArgs e)
        {
            KararlilikKur();
            base.OnHandleCreated(e);
        }

        // İsimleri yazar, satırları genişletir, kullanılmayan 3 satırı gizler (bir kez çalışır)
        private void KararlilikKur()
        {
            if (kararlilikSatirlari != null) return;

            // Kontroller yukarıdan aşağı sırayla; numaraları konum sırasını izlemez
            var paneller = new[] { panel12, panel17, panel19, panel18, panel21, panel20, panel23, panel22 };
            var adlar = new[] { label25, label23, label30, label28, label34, label32, label38, label36 };
            var yuzdeler = new[] { label24, label22, label29, label27, label33, label31, label37, label35 };
            var cubuklar = new[] { progressBar1, progressBar2, progressBar4, progressBar3,
                                   progressBar6, progressBar5, progressBar8, progressBar7 };
            string[] isimler =
            {
                "Basıklık Kararlılığı", "Çarpıklık Kararlılığı", "Sapma Eğrisi Kararlılığı",
                "Kararlılık Eğrisi Kararlılığı", "Değişim Genliği Kararlılığı",
                "Hedefe Uyum"   // 6. bileşen (Bernoulli/binom + Cpm); önceden gizli duran satır kullanılır
            };

            for (int i = 0; i < isimler.Length; i++)
                adlar[i].Text = isimler[i];

            // Ölçüler mevcut yazı tipinden hesaplanır; ekran ölçeklemesinden etkilenmez
            int adGenisligi = adlar.Take(isimler.Length).Max(a => a.PreferredWidth);
            int yuzdeGenisligi = TextRenderer.MeasureText("%100,0", yuzdeler[0].Font).Width;
            int panelGenisligi = adlar[0].Left + adGenisligi + yuzdeGenisligi + 4;
            int aralik = cubuklar[0].Left - paneller[0].Right;
            int sagBosluk = panel11.ClientSize.Width - cubuklar[0].Right;

            kararlilikSatirlari = new KararlilikSatiri[isimler.Length];
            for (int i = 0; i < paneller.Length; i++)
            {
                if (i >= isimler.Length)
                {
                    paneller[i].Visible = false;
                    cubuklar[i].Visible = false;
                    continue;
                }

                paneller[i].Width = panelGenisligi;

                var yuzde = yuzdeler[i];
                yuzde.AutoSize = false;
                yuzde.TextAlign = ContentAlignment.MiddleRight;
                yuzde.SetBounds(panelGenisligi - yuzdeGenisligi - 2, 0, yuzdeGenisligi, paneller[i].Height);

                var cubuk = cubuklar[i];
                cubuk.Left = paneller[i].Right + aralik;
                cubuk.Width = panel11.ClientSize.Width - sagBosluk - cubuk.Left;
                // constructor'daki kenar gizleme bölgesi yeni genişliğe göre yenilenir
                cubuk.Region = new Region(new Rectangle(1, 1, cubuk.Width - 2, cubuk.Height - 2));
                // Sayfa gösterilmeden kurulduysa (açılış ekranı) ilk yerleşimde genişlik değişir; bölge de izler
                cubuk.SizeChanged += (s, e) =>
                {
                    var c = (ProgressBar)s;
                    if (c.Width > 2 && c.Height > 2)
                        c.Region = new Region(new Rectangle(1, 1, c.Width - 2, c.Height - 2));
                };

                kararlilikSatirlari[i] = new KararlilikSatiri
                {
                    Grafik = i < 5 ? (GrafikTuru)i : GrafikTuru.Basiklik,
                    HedefeUyum = i == 5,
                    Yuzde = yuzde,
                    Cubuk = cubuk
                };
            }
        }

        // Grafik seçili olsun olmasın beş grafiğin yüzdesi gösterilir
        private void KararlilikGoster(AnalizSonucu sonuc)
        {
            KararlilikKur();
            foreach (var satir in kararlilikSatirlari)
            {
                double? d = null;
                if (satir.HedefeUyum)
                {
                    if (sonuc != null && sonuc.HedefeUyum != null) d = sonuc.HedefeUyum.Bilesen.Yuzde;
                }
                else if (sonuc != null && sonuc.GrafikKararliligi.TryGetValue(satir.Grafik, out var deger))
                    d = deger;
                KararlilikYaz(satir, d);
            }
        }

        private void KararlilikTemizle()
        {
            KararlilikKur();
            foreach (var satir in kararlilikSatirlari)
                KararlilikYaz(satir, null);
        }

        private static void KararlilikYaz(KararlilikSatiri satir, double? yuzde)
        {
            satir.Yuzde.Text = Yorumlar.Yuzde(yuzde);
            satir.Yuzde.ForeColor =
                !yuzde.HasValue ? Tema.MetinSoluk
                : yuzde.Value >= AnalizMotoru.KararliSiniri ? Color.FromArgb(52, 211, 153)
                : yuzde.Value >= Hesap.KararlilikAgirliklari.SinirdaSiniri ? Color.FromArgb(251, 191, 36)
                : Color.FromArgb(248, 113, 113);
            satir.Cubuk.Value = yuzde.HasValue ? (int)Math.Round(yuzde.Value) : 0;
        }
    }
}
