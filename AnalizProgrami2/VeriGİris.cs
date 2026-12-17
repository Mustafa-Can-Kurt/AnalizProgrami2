using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using ExcelDataReader;

namespace AnalizProgrami2
{
    public partial class VeriGİris : UserControl
    {
        // Analiz bitince Form1'e haber verir
        public event Action<AnalizSonucu> AnalizTamamlandi;

        // "Projeyi Sil" sonrası Form1 diğer sayfaları temizler
        public event Action ProjeSilindi;

        public VeriGİris()
        {
            InitializeComponent();
            Tema.KartUygula(groupBox1, groupBox2);
            Tema.KoyuKaydirmaCubugu(dataGridView1);
            dataGridView1.RowHeaderMouseClick += dataGridView1_RowHeaderMouseClick;
            // Bernoulli/Binom başarısı artık |x − T| ≤ Δ (tolerans içinde); eski "başarı sınırı" kullanılmaz
            txtBasariSiniri.Enabled = false;
            txtBasariSiniri.Text = "";
            lblBasariSiniri.Text = "Başarı: |x − T| ≤ Δ";
            // .NET 6 ve üstü kullanıyorsan alttaki satırın başındaki // işaretini kaldır
            // Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        }

        // "İdeal değer yok" işaretliyse giriş kutusu kapatılır
        private void chkIdealYok_CheckedChanged(object sender, EventArgs e)
        {
            txtIdealDeger.Enabled = !chkIdealYok.Checked;
        }

        // Excel butonu
        private void button1_Click(object sender, EventArgs e)
        {
            DosyaSecVeGoster("Excel Dosyası Seçin", "Excel Dosyaları (*.xlsx)|*.xlsx", ExcelOku);
        }

        // CSV butonu
        private void button2_Click_1(object sender, EventArgs e)
        {
            DosyaSecVeGoster("CSV Dosyası Seçin", "CSV Dosyaları (*.csv)|*.csv", CsvOku);
        }

        // ColumnHeaderSelect modunda satır başlığı satırı seçmez; hücreler elle seçilir
        private void dataGridView1_RowHeaderMouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || e.RowIndex < 0)
                return;

            dataGridView1.ClearSelection();
            foreach (DataGridViewCell hucre in dataGridView1.Rows[e.RowIndex].Cells)
                hucre.Selected = true;
        }

        // Analizi Başlat butonu
        private void button3_Click_1(object sender, EventArgs e)
        {
            // Proje adı kontrolü
            if (string.IsNullOrWhiteSpace(textBox1.Text))
            {
                Uyar("Lütfen proje adını girin.");
                textBox1.Focus();
                return;
            }

            // Ölçü birim tipi kontrolü
            if (string.IsNullOrWhiteSpace(comboBox1.Text))
            {
                Uyar("Lütfen ölçü birim tipini seçin veya yazın.");
                comboBox1.Focus();
                return;
            }

            // İdeal değer: boş veya "yok" ise null, yazılmışsa sayı olmalı
            double? idealDeger = null;
            if (!chkIdealYok.Checked && !string.IsNullOrWhiteSpace(txtIdealDeger.Text))
            {
                if (!SayiyaCevir(txtIdealDeger.Text, out double ideal))
                {
                    Uyar("İdeal değer sayı olmalıdır.");
                    txtIdealDeger.Focus();
                    return;
                }
                idealDeger = ideal;
            }

            // Tolerans: boş veya sıfırdan büyük sayı
            double? tolerans = null;
            if (!string.IsNullOrWhiteSpace(txtTolerans.Text))
            {
                if (!SayiyaCevir(txtTolerans.Text, out double t) || t <= 0)
                {
                    Uyar("Tolerans sıfırdan büyük bir sayı olmalıdır.");
                    txtTolerans.Focus();
                    return;
                }
                tolerans = t;
            }

            // Başarı sınırı: boş veya sayı
            double? basariSiniri = null;
            if (!string.IsNullOrWhiteSpace(txtBasariSiniri.Text))
            {
                if (!SayiyaCevir(txtBasariSiniri.Text, out double sinir))
                {
                    Uyar("Başarı sınırı sayı olmalıdır.");
                    txtBasariSiniri.Focus();
                    return;
                }
                basariSiniri = sinir;
            }

            var hucreler = dataGridView1.SelectedCells.Cast<DataGridViewCell>()
                        .Where(h => !dataGridView1.Rows[h.RowIndex].IsNewRow)
                        .OrderBy(h => h.RowIndex)
                        .ThenBy(h => h.ColumnIndex)
                        .ToList();

            if (hucreler.Count == 0)
            {
                Uyar("Lütfen tablodan bir sütun veya satır başlığına tıklayın ya da hücreleri seçin.");
                return;
            }

            // Tek sütun (tek hücre dahil) sütun seçimidir; değilse tek satır olmalı
            bool tekSutun = hucreler.Select(h => h.ColumnIndex).Distinct().Count() == 1;
            bool tekSatir = hucreler.Select(h => h.RowIndex).Distinct().Count() == 1;

            if (!tekSutun && !tekSatir)
            {
                Uyar("Lütfen yalnızca tek bir sütundan veya tek bir satırdan seçim yapın.");
                return;
            }

            var secilenTestler = IsaretliOlanlar<TestTuru>(groupBox1, Adlar.Test);
            var secilenGrafikler = IsaretliOlanlar<GrafikTuru>(groupBox2, Adlar.Grafik);

            if (secilenTestler.Count == 0 && secilenGrafikler.Count == 0)
            {
                Uyar("Lütfen en az bir test veya grafik işaretleyin.");
                return;
            }

            bool satirSecimi = !tekSutun;

            // Ağırlık yalnızca sütun seçiminde kullanılır; listenin ilk öğesi "(yok)"
            int agirlikSutunu = satirSecimi ? -1 : cmbAgirlikSutunu.SelectedIndex - 1;

            var sayilar = new List<double>();
            var etiketler = new List<string>();
            var agirliklar = agirlikSutunu >= 0 ? new List<double>() : null;

            // Tarihler yalnızca sütun seçiminde okunur
            int tarihSutunu = -1;
            if (!satirSecimi)
            {
                var kullanilanSatirlar = hucreler.Where(h => SayiyaCevir(h.Value, out _))
                    .Select(h => h.RowIndex)
                    .ToList();
                tarihSutunu = TarihSutunuBul(kullanilanSatirlar, hucreler[0].ColumnIndex);
            }
            var tarihler = tarihSutunu >= 0 ? new List<DateTime?>() : null;

            foreach (var hucre in hucreler)
            {
                if (!SayiyaCevir(hucre.Value, out double sayi))
                    continue;

                sayilar.Add(sayi);
                etiketler.Add(satirSecimi
                    ? dataGridView1.Columns[hucre.ColumnIndex].HeaderText
                    : (hucre.RowIndex + 1).ToString());

                if (tarihler != null)
                {
                    var tarihHucresi = dataGridView1.Rows[hucre.RowIndex].Cells[tarihSutunu];
                    tarihler.Add(TariheCevir(tarihHucresi.Value, out DateTime tarih) ? tarih : (DateTime?)null);
                }

                if (agirliklar == null)
                    continue;

                var agirlikHucresi = dataGridView1.Rows[hucre.RowIndex].Cells[agirlikSutunu];
                if (!SayiyaCevir(agirlikHucresi.Value, out double agirlik) || agirlik < 0)
                {
                    Uyar((hucre.RowIndex + 1) + ". satırdaki ağırlık sıfır veya pozitif bir sayı olmalıdır.");
                    return;
                }
                agirliklar.Add(agirlik);
            }

            if (sayilar.Count == 0)
            {
                Uyar("Seçtiğiniz alanda sayısal veri bulunamadı.");
                return;
            }

            var sonuc = new AnalizSonucu
            {
                ProjeAdi = textBox1.Text.Trim(),
                OlcuBirimi = comboBox1.Text.Trim(),
                Aciklama = textBox3.Text,
                Sorumlu = textBox5.Text,
                BaslangicTarihi = dtpBaslangicTarihi.Value,
                BitisTarihi = dateTimePicker1.Value,
                IdealDeger = idealDeger,
                Tolerans = tolerans,
                BasariSiniri = basariSiniri,
                SatirSecimi = satirSecimi,
                SutunAdi = satirSecimi
                    ? (hucreler[0].RowIndex + 1) + ". satır"
                    : dataGridView1.Columns[hucreler[0].ColumnIndex].HeaderText,
                Degerler = sayilar,
                Etiketler = etiketler,
                Agirliklar = agirliklar,
                Tarihler = tarihler,
                SeciliTestler = secilenTestler,
                SeciliGrafikler = secilenGrafikler
            };

            // Ağırlık yoksa veya toplamı sıfırsa ağırlıklı ortalama hesaplanamaz
            if ((agirliklar == null || agirliklar.Sum() <= 0) && secilenTestler.Contains(TestTuru.AgirlikliOrtalama))
            {
                string bilgi = satirSecimi
                    ? "Ağırlıklı ortalama yalnızca sütun seçiminde hesaplanır. Diğer sonuçlar hesaplanacak."
                    : agirliklar == null
                        ? "Ağırlık sütunu seçilmediği için ağırlıklı ortalama hesaplanmayacak."
                        : "Seçilen ağırlıkların toplamı sıfır olduğu için ağırlıklı ortalama hesaplanmayacak.";
                MessageBox.Show(bilgi, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            AnalizMotoru.Hesapla(sonuc);

            AnalizTamamlandi?.Invoke(sonuc);
        }

        // Gruptaki işaretli kutuları, kutunun yazısına bakarak türlere çevirir
        private HashSet<T> IsaretliOlanlar<T>(GroupBox grup, Func<T, string> ad)
        {
            var isaretliler = new HashSet<string>(grup.Controls.OfType<CheckBox>()
                .Where(k => k.Checked)
                .Select(k => k.Text));

            return new HashSet<T>(Enum.GetValues(typeof(T)).Cast<T>()
                .Where(tur => isaretliler.Contains(ad(tur))));
        }

        private void Uyar(string mesaj)
        {
            MessageBox.Show(mesaj, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        // Hücredeki değeri sayıya çevirir (12,5 ve 12.5 kabul edilir)
        private bool SayiyaCevir(object deger, out double sayi)
        {
            sayi = 0;
            if (deger is double || deger is float || deger is decimal || deger is int || deger is long)
            {
                sayi = Convert.ToDouble(deger);
                return true;
            }

            string metin = deger as string;
            if (string.IsNullOrWhiteSpace(metin))
                return false;

            var kultur = metin.LastIndexOf(',') > metin.LastIndexOf('.')
                ? CultureInfo.GetCultureInfo("tr-TR")
                : CultureInfo.InvariantCulture;

            return double.TryParse(metin, NumberStyles.Float | NumberStyles.AllowThousands, kultur, out sayi)
                && !double.IsNaN(sayi) && !double.IsInfinity(sayi);
        }

        // CSV'deki tarih yazımları; d, M ve H iki haneli değerleri de kabul eder
        private static readonly string[] tarihBicimleri =
            (from gun in new[] { "d.M.yyyy", "d/M/yyyy", "d-M-yyyy", "yyyy-M-d" }
             from saat in new[] { "", " H:mm", " H:mm:ss.FFFFFFF", "'T'H:mm", "'T'H:mm:ss.FFFFFFF" }
             select gun + saat).ToArray();

        // Hücredeki değeri tarihe çevirir. DateTime.TryParse kullanılmaz: tr-TR "1.5" gibi
        // sayıları da tarih sayar. Yalnızca saat içeren Excel hücreleri (yıl < 1900) tarih değildir.
        private bool TariheCevir(object deger, out DateTime tarih)
        {
            tarih = default(DateTime);
            if (deger is DateTime dt)
                tarih = dt;
            else if (!(deger is string metin) || !DateTime.TryParseExact(metin, tarihBicimleri,
                CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out tarih))
                return false;

            return tarih.Year >= 1900;
        }

        // Soldan ilk tarih sütunu: kullanılan satırların en az %80'inde (ve en az birinde)
        // tarih olan, değer sütunu dışındaki sütun. Yoksa -1.
        private int TarihSutunuBul(List<int> satirlar, int degerSutunu)
        {
            for (int sutun = 0; sutun < dataGridView1.Columns.Count; sutun++)
            {
                if (sutun == degerSutunu)
                    continue;

                // %20'den fazlası tarih değilse sütunun kalanına bakılmaz (büyük dosyada saniyeler sürüyor)
                int tarihSayisi = 0, digerSayisi = 0;
                foreach (int satir in satirlar)
                {
                    if (TariheCevir(dataGridView1.Rows[satir].Cells[sutun].Value, out _))
                        tarihSayisi++;
                    else if (++digerSayisi * 5L > satirlar.Count)
                        break;
                }

                if (tarihSayisi > 0 && digerSayisi * 5L <= satirlar.Count)
                    return sutun;
            }

            return -1;
        }

        private void DosyaSecVeGoster(string baslik, string filtre, Func<string, DataTable> okuyucu)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = baslik;
                ofd.Filter = filtre;

                if (ofd.ShowDialog() != DialogResult.OK)
                    return;

                try
                {
                    TabloyuGoster(okuyucu(ofd.FileName));
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Dosya okunurken hata oluştu:\n" + ex.Message, "Hata",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void TabloyuGoster(DataTable tablo)
        {
            dataGridView1.SelectionMode = DataGridViewSelectionMode.RowHeaderSelect;
            dataGridView1.DataSource = null;
            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dataGridView1.DataSource = tablo;

            // Başlığa tıklayınca sıralama yerine sütun seçilsin
            foreach (DataGridViewColumn sutun in dataGridView1.Columns)
                sutun.SortMode = DataGridViewColumnSortMode.NotSortable;

            dataGridView1.SelectionMode = DataGridViewSelectionMode.ColumnHeaderSelect;
            dataGridView1.ClearSelection();

            cmbAgirlikSutunu.Items.Clear();
            cmbAgirlikSutunu.Items.Add("(yok)");
            foreach (DataGridViewColumn sutun in dataGridView1.Columns)
                cmbAgirlikSutunu.Items.Add(sutun.HeaderText);
            cmbAgirlikSutunu.SelectedIndex = 0;
        }

        private DataTable ExcelOku(string dosyaYolu)
        {
            using (var stream = File.Open(dosyaYolu, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = ExcelReaderFactory.CreateOpenXmlReader(stream))
            {
                return TabloyaCevir(reader);
            }
        }

        private DataTable CsvOku(string dosyaYolu)
        {
            byte[] veri;
            using (var stream = File.Open(dosyaYolu, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var kopya = new MemoryStream())
            {
                stream.CopyTo(kopya);
                veri = kopya.ToArray();
            }

            var kodlama = KodlamaBul(veri);
            var ayarlar = new ExcelReaderConfiguration
            {
                FallbackEncoding = kodlama,
                AutodetectSeparators = new char[] { AyiriciBul(veri, kodlama) }
            };

            using (var bellek = new MemoryStream(veri))
            using (var reader = ExcelReaderFactory.CreateCsvReader(bellek, ayarlar))
            {
                return TabloyaCevir(reader);
            }
        }

        // Ayırıcı yalnızca başlık satırından belirlenir; veri satırlarındaki
        // ondalık virgüller sütunu bölmesin
        private char AyiriciBul(byte[] veri, Encoding kodlama)
        {
            string metin;
            using (var okuyucu = new StreamReader(new MemoryStream(veri), kodlama, true))
                metin = okuyucu.ReadToEnd();

            char[] adaylar = { ';', '\t', '|', ',' };   // öncelik sırasıyla
            var bulunanlar = new HashSet<char>();
            bool tirnakIcinde = false, alanBasi = true;

            foreach (char c in metin.TrimStart('\r', '\n'))
            {
                if (tirnakIcinde)
                {
                    tirnakIcinde = c != '"';
                    continue;
                }

                if (c == '\r' || c == '\n')
                    break;

                // Tırnak yalnızca alanın başında (veya "" kaçışında) açılır
                if (c == '"' && alanBasi)
                {
                    tirnakIcinde = true;
                    alanBasi = false;
                    continue;
                }

                bool ayiriciMi = adaylar.Contains(c);
                if (ayiriciMi)
                    bulunanlar.Add(c);
                alanBasi = ayiriciMi || c == '"';
            }

            foreach (char aday in adaylar)
            {
                if (bulunanlar.Contains(aday))
                    return aday;
            }

            // Tek sütun: dosyada hiç geçmeyen bir karakter ayırıcı olarak verilir
            char kullanilmayan = '\u001F';
            while (metin.IndexOf(kullanilmayan) >= 0)
                kullanilmayan--;
            return kullanilmayan;
        }

        private Encoding KodlamaBul(byte[] veri)
        {
            try
            {
                new UTF8Encoding(false, true).GetString(veri);
                return Encoding.UTF8;
            }
            catch (DecoderFallbackException)
            {
                return Encoding.GetEncoding(1254);
            }
        }

        private DataTable TabloyaCevir(IExcelDataReader reader)
        {
            var ayarlar = new ExcelDataSetConfiguration
            {
                ConfigureDataTable = _ => new ExcelDataTableConfiguration { UseHeaderRow = true }
            };

            return reader.AsDataSet(ayarlar).Tables[0];
        }

        
        
    }
}
