using System;
using System.Windows.Forms;
using AnalizProgrami2.Acilis;

namespace AnalizProgrami2
{
    internal static class Program
    {
        /// <summary>
        /// Uygulamanın ana girdi noktası.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            AcilisPenceresi acilis = null;
            try
            {
                acilis = new AcilisPenceresi();
                acilis.Show();
                Application.DoEvents();          // açılış ekranı hemen çizilsin
            }
            catch
            {
                // Karar: açılış ekranı kurulamazsa uygulama yine açılır (doğrudan ana pencere)
                if (acilis != null) { try { acilis.Dispose(); } catch { } }
                DogrudanAc();
                return;
            }

            Application.Run(new AcilisBaglami(acilis));
        }

        // Yedek yol: açılış ekranı olmadan, normal akışla aynı biçimde Veri Girişi açık gelir
        private static void DogrudanAc()
        {
            try
            {
                var form = new Form1();
                form.Shown += (s, e) => form.VeriGirisiniAc();
                Application.Run(form);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Uygulama başlatılamadı.\n\n" + ex.Message, "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
