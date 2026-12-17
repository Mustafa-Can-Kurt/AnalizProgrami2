using System;
using System.Drawing;
using System.Windows.Forms;

namespace AnalizProgrami2
{
    public partial class GenelBakis : UserControl, ISonucSayfasi
    {
        public GenelBakis()
        {
            InitializeComponent();
            TabloRenkleriniAyarla();
            Tema.GrafikUygula(formsPlot1);
            Tema.GrafikUygula(formsPlot2);
            Tema.KartUygula(groupBox1, groupBox2, groupBox3, groupBox4, groupBox5, groupBox6);
            Tema.KoyuKaydirmaCubugu(dataGridView1, txtKararlilikOzeti);

            // Tablo ilk kez ekrana gelirken ilk hücreyi kendisi seçer; seçim bundan sonra kaldırılır
            dataGridView1.HandleCreated += (s, e) =>
                dataGridView1.BeginInvoke(new Action(dataGridView1.ClearSelection));
        }

        private void groupBox1_Enter(object sender, EventArgs e)
        {
        }

        private void groupBox4_Enter(object sender, EventArgs e)
        {
        }

        private void TabloRenkleriniAyarla()
        {
            // Normal satırlar: koyu zemin, açık yazı
            dataGridView1.DefaultCellStyle.BackColor = Tema.Kart;
            dataGridView1.DefaultCellStyle.ForeColor = Tema.Metin;
            dataGridView1.RowsDefaultCellStyle.BackColor = Tema.Kart;
            dataGridView1.RowsDefaultCellStyle.ForeColor = Tema.Metin;
            dataGridView1.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(41, 51, 69);
            dataGridView1.AlternatingRowsDefaultCellStyle.ForeColor = Tema.Metin;

            // Seçili hücre
            dataGridView1.DefaultCellStyle.SelectionBackColor = Tema.Vurgu;
            dataGridView1.DefaultCellStyle.SelectionForeColor = Color.White;

            // Sütun başlıkları
            dataGridView1.EnableHeadersVisualStyles = false;
            dataGridView1.ColumnHeadersDefaultCellStyle.BackColor = Tema.Yuzey;
            dataGridView1.ColumnHeadersDefaultCellStyle.ForeColor = Tema.Metin;
            dataGridView1.ColumnHeadersDefaultCellStyle.SelectionBackColor = Tema.Yuzey;
        }

        public void SonuclariGoster(AnalizSonucu sonuc)
        {
            label4.Text = sonuc.ProjeAdi;
            label5.Text = sonuc.OlcuBirimi.TrimStart('•', ' ');   // birim listesindeki madde işareti
            label6.Text = string.IsNullOrWhiteSpace(sonuc.Sorumlu) ? "—" : sonuc.Sorumlu;
            lblTarih.Text = sonuc.BaslangicTarihi.ToString("dd.MM.yyyy") + " / "
                + sonuc.BitisTarihi.ToString("dd.MM.yyyy");
            label12.Text = sonuc.VeriSayisi.ToString();
            label13.Text = Bicimle(sonuc.Ortalama);
            label14.Text = Bicimle(sonuc.StandartSapma);
            label15.Text = Bicimle(sonuc.Varyans);
            label16.Text = Yorumlar.Yuzde(sonuc.KararlilikOrani);
            txtKararlilikOzeti.Text = Yorumlar.Ozet(sonuc);

            DegerleriListele(sonuc);
            GrafikleriCiz(sonuc);
        }

        // "Projeyi Sil"
        public void Temizle()
        {
            foreach (var etiket in new[] { label4, label5, label6, lblTarih, label12, label13, label14, label15, label16 })
                etiket.Text = "—";

            TabloyuBosalt();
            txtKararlilikOzeti.Clear();
            GrafikleriTemizle();
        }

        private void TabloyuBosalt()
        {
            dataGridView1.DataSource = null;
            dataGridView1.Columns.Clear();
        }

        // Sütun seçiminde satır no + değer, satır seçiminde sütun adı + değer; ağırlık varsa o da
        private void DegerleriListele(AnalizSonucu sonuc)
        {
            TabloyuBosalt();

            bool agirlikVar = sonuc.Agirliklar != null && sonuc.Agirliklar.Count == sonuc.Degerler.Count;

            dataGridView1.Columns.Add("colYer", sonuc.SatirSecimi ? "Sütun" : "Satır No");
            dataGridView1.Columns.Add("colDeger", sonuc.SutunAdi + " (" + sonuc.KisaBirim + ")");
            if (agirlikVar)
                dataGridView1.Columns.Add("colAgirlik", "Ağırlık");

            dataGridView1.AllowUserToAddRows = false;
            dataGridView1.ReadOnly = true;
            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            for (int i = 0; i < sonuc.Degerler.Count; i++)
            {
                // Satır numarası sayı olarak eklenir; metin olursa sıralama 1, 10, 11, 2 diye gider
                object yer = sonuc.SatirSecimi ? (object)sonuc.Etiketler[i] : int.Parse(sonuc.Etiketler[i]);
                int satir = dataGridView1.Rows.Add(yer, sonuc.Degerler[i]);
                if (agirlikVar)
                    dataGridView1.Rows[satir].Cells["colAgirlik"].Value = sonuc.Agirliklar[i];
            }

            dataGridView1.ClearSelection();
        }

        private string Bicimle(double? deger)
        {
            return deger.HasValue ? deger.Value.ToString("N2") : "—";
        }
    }
}