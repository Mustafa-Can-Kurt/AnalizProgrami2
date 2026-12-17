using System;
using System.Linq;
using System.Windows.Forms;

namespace AnalizProgrami2
{
    // "Projeyi Sil" butonu ve formun sıfırlanması
    public partial class VeriGİris
    {
        // Sayfanın kendi BindingContext'i olsun: yoksa Form1 panelinden ilk çıkarıldığında
        // tablo yeniden bağlanır ve seçili sütun kaybolur
        protected override void OnLoad(EventArgs e)
        {
            BindingContext = new BindingContext();
            base.OnLoad(e);
        }

        private void btnProjeSil_Click(object sender, EventArgs e)
        {
            var cevap = MessageBox.Show("Girilen tüm bilgiler, tablo ve analiz sonuçları silinecek. Emin misiniz?",
                "Projeyi Sil", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);

            if (cevap != DialogResult.Yes)
                return;

            FormuTemizle();
            ProjeSilindi?.Invoke();
        }

        // Sayfadaki tüm girdileri ilk açılıştaki haline döndürür
        private void FormuTemizle()
        {
            textBox1.Clear();
            comboBox1.SelectedIndex = -1;
            comboBox1.Text = "";
            chkIdealYok.Checked = false;
            txtIdealDeger.Clear();
            textBox3.Clear();
            dtpBaslangicTarihi.Value = DateTime.Today;
            dateTimePicker1.Value = DateTime.Today;
            textBox5.Clear();
            txtTolerans.Clear();
            txtBasariSiniri.Clear();

            foreach (var kutu in groupBox1.Controls.OfType<CheckBox>().Concat(groupBox2.Controls.OfType<CheckBox>()))
                kutu.Checked = false;

            // ColumnHeaderSelect açıkken yeni sütun eklenemez; önce varsayılan seçim moduna dönülür
            dataGridView1.SelectionMode = DataGridViewSelectionMode.RowHeaderSelect;
            dataGridView1.DataSource = null;
            dataGridView1.Columns.Clear();
            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;

            cmbAgirlikSutunu.DataSource = null;
            cmbAgirlikSutunu.Items.Clear();
        }
    }
}
