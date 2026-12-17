using System.Windows.Forms;

namespace AnalizProgrami2
{
    public partial class GenelBakis
    {
        private const int GorunenDeger = 30;   // fazlası sürüklenerek görülür
        private const string SuruklemeIpucu =
            "Sürükleyerek diğer değerleri görün.\nTekerlek: yakınlaştır, orta tık: tümünü göster.";
        private readonly ToolTip grafikIpucu = new ToolTip();

        // formsPlot1: sapma eğrisi, formsPlot2: kararlılık eğrisi
        private void GrafikleriCiz(AnalizSonucu sonuc)
        {
            // Bu iki grafik, kullanıcı seçmemiş olsa da çizilir
            GrafikCiz(formsPlot1, GrafikTuru.SapmaEgrisi, sonuc);
            GrafikCiz(formsPlot2, GrafikTuru.KararlilikEgrisi, sonuc);
        }

        private void GrafikCiz(ScottPlot.WinForms.FormsPlot grafik, GrafikTuru tur, AnalizSonucu sonuc)
        {
            bool pencereli = sonuc.VeriSayisi > GorunenDeger;

            GrafikCizici.Ciz(grafik.Plot, tur, sonuc, koyu: true, isaretli: pencereli);
            grafik.Plot.Title(string.Empty);   // kart başlığı aynı adı zaten yazıyor
            // yalnızca ilk değerler gösterilir; Y ekseni tüm veriye göre kalır
            if (pencereli) grafik.Plot.Axes.SetLimitsX(0.5, GorunenDeger + 0.5);

            // çift tıklamada açılan performans yazısı kapatılır
            grafik.UserInputProcessor.DoubleLeftClickBenchmark(false);
            IpucuAyarla(grafik, pencereli ? SuruklemeIpucu : null);
            grafik.Refresh();
        }

        // Fare, FormsPlot'un içindeki çizim denetiminin üzerinde durur; ipucu ona da verilir
        private void IpucuAyarla(Control grafik, string metin)
        {
            grafikIpucu.SetToolTip(grafik, metin);
            foreach (Control alt in grafik.Controls)
                grafikIpucu.SetToolTip(alt, metin);
        }

        private void GrafikleriTemizle()
        {
            foreach (var grafik in new[] { formsPlot1, formsPlot2 })
            {
                IpucuAyarla(grafik, null);
                // Plot.Clear başlık, lejant ve eksen yazılarını bırakır; Reset hepsini sıfırlar
                grafik.Reset();
                grafik.UserInputProcessor.DoubleLeftClickBenchmark(false);   // Reset geri açar
                Tema.GrafikUygula(grafik);   // temayı geri uygular ve yeniler
            }
        }
    }
}
