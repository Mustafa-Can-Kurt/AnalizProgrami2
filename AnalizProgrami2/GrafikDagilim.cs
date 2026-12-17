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
    public partial class GrafikDagilim : UserControl, ISonucSayfasi
    {
        // Her alan tek bir grafiğe aittir
        private readonly (GrafikTuru Tur, ScottPlot.WinForms.FormsPlot Grafik, Label Secilmedi)[] alanlar;

        public GrafikDagilim()
        {
            InitializeComponent();
            alanlar = new[]
            {
                (GrafikTuru.Basiklik, formsPlot1, lblBasiklikBos),
                (GrafikTuru.Carpiklik, formsPlot2, lblCarpiklikBos),
                (GrafikTuru.SapmaEgrisi, formsPlot3, lblSapmaBos),
                (GrafikTuru.KararlilikEgrisi, formsPlot5, lblKararlilikBos),
                (GrafikTuru.DegisimGenligi, formsPlot4, lblDegisimBos)
            };
            Temizle();
        }

        public void SonuclariGoster(AnalizSonucu sonuc)
        {
            foreach (var alan in alanlar)
            {
                bool secili = sonuc.SeciliGrafikler.Contains(alan.Tur);

                Bosalt(alan.Grafik);
                if (secili)
                {
                    GrafikCizici.Ciz(alan.Grafik.Plot, alan.Tur, sonuc, koyu: true);
                    // Katsayı yazmayan iç başlıklar üstteki sabit adı tekrarlıyor
                    if (alan.Tur != GrafikTuru.Basiklik && alan.Tur != GrafikTuru.Carpiklik)
                        alan.Grafik.Plot.Title(string.Empty);
                    alan.Grafik.Refresh();
                }
                alan.Grafik.Visible = secili;
                alan.Secilmedi.Visible = !secili;
            }
        }

        public void Temizle()
        {
            foreach (var alan in alanlar)
            {
                Bosalt(alan.Grafik);
                alan.Grafik.Visible = true;
                alan.Secilmedi.Visible = false;
            }
        }

        // Plot.Clear eksen ayarlarını bıraktığı için grafik sıfırdan kurulur
        private static void Bosalt(ScottPlot.WinForms.FormsPlot grafik)
        {
            grafik.Reset();
            Tema.GrafikUygula(grafik);
        }
    }
}
