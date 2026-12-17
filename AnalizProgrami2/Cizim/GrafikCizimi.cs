using System;
using System.Collections.Generic;
using System.Linq;

namespace AnalizProgrami2.Cizim
{
    // Çizim katmanının atası. Beş grafiğin her biri kendi alt sınıfında çizilir (Cizim/*Cizimi.cs);
    // ortak parçalar (palet, eksenler, lejant, yer ekseni...) burada durur. Çok biçimlilik:
    // GrafikCizici her türün çizimini bu taban üzerinden çağırır, hangi grafik olduğunu bilmez.
    internal abstract class GrafikCizimi
    {
        protected const string YaziTipi = "Segoe UI";
        protected const int IsaretSiniri = 5000;   // bundan çok veride noktalar çizimi ağırlaştırır

        protected class Palet
        {
            public ScottPlot.Color Zemin, Baslik, Yazi, Izgara, Veri, Cubuk, Ikinci, Referans, Sinir;
        }

        protected static Palet PaletSec(bool koyu)
        {
            Func<System.Drawing.Color, ScottPlot.Color> c = ScottPlot.Color.FromColor;
            Func<int, int, int, ScottPlot.Color> rgb = (r, g, b) => c(System.Drawing.Color.FromArgb(r, g, b));

            return new Palet
            {
                Zemin = koyu ? c(Tema.Kart) : rgb(255, 255, 255),
                Baslik = koyu ? c(Tema.Metin) : rgb(17, 24, 39),
                Yazi = koyu ? c(Tema.MetinSoluk) : rgb(55, 65, 81),
                Izgara = koyu ? c(Tema.Kenarlik) : rgb(226, 232, 240),
                Veri = koyu ? c(Tema.Vurgu) : rgb(37, 99, 235),
                Cubuk = (koyu ? c(Tema.Vurgu) : rgb(37, 99, 235)).WithAlpha(.55),
                Ikinci = koyu ? rgb(245, 158, 11) : rgb(217, 119, 6),
                Referans = koyu ? rgb(52, 211, 153) : rgb(5, 150, 105),
                Sinir = koyu ? rgb(248, 113, 113) : rgb(220, 38, 38)
            };
        }

        public abstract GrafikTuru Tur { get; }

        // Alt sınıf yalnızca kendi grafiğini çizer; plot önceden temizlenmiş ve boyanmıştır
        protected abstract void CizimiYap(ScottPlot.Plot plot, Palet p, AnalizSonucu s, bool isaretli);

        // plot önce temizlenir. koyu=true ekran teması, false rapor (beyaz zemin)
        // isaretli: grafik bir bölümü gösterecek şekilde yakınlaştırılacaksa çok veride de noktalar çizilir
        public void Ciz(ScottPlot.Plot plot, AnalizSonucu s, bool koyu, bool isaretli)
        {
            var p = PaletSec(koyu);
            Temizle(plot, p);

            if (s == null || s.Degerler == null || s.Degerler.Count == 0)
            {
                Mesaj(plot, p, Adlar.Grafik(Tur), "Veri yok");
                return;
            }

            CizimiYap(plot, p, s, isaretli);
        }

        // ---- Ortak parçalar ----

        // Aynı plot tekrar tekrar kullanıldığı için önceki çizimden hiçbir ayar kalmamalı
        protected static void Temizle(ScottPlot.Plot plot, Palet p)
        {
            plot.Clear();
            plot.Axes.Rules.Clear();
            plot.Axes.Right.MinimumSize = 0;
            plot.HideLegend();
            // veri alanı dışındaki lejant paneli Clear ile silinmez
            foreach (var panel in plot.Axes.GetPanels().OfType<ScottPlot.Panels.LegendPanel>().ToArray())
                plot.Axes.Remove(panel);
            plot.Title(string.Empty);
            plot.XLabel(string.Empty);
            plot.YLabel(string.Empty);
            plot.Axes.Bottom.TickGenerator = new ScottPlot.TickGenerators.NumericAutomatic();
            plot.Axes.Left.TickGenerator = new ScottPlot.TickGenerators.NumericAutomatic();

            plot.FigureBackground.Color = p.Zemin;
            plot.DataBackground.Color = p.Zemin;
            plot.Axes.Color(p.Yazi);
            plot.Axes.Title.Label.ForeColor = p.Baslik;
            plot.Grid.MajorLineColor = p.Izgara;

            plot.Legend.BackgroundColor = p.Zemin.WithAlpha(.85);
            plot.Legend.OutlineColor = p.Izgara;
            plot.Legend.ShadowColor = ScottPlot.Colors.Transparent;
            plot.Legend.FontColor = p.Baslik;

            plot.Font.Set(YaziTipi);
            plot.Legend.FontName = YaziTipi;
            plot.Legend.FontSize = 11;
            plot.Axes.Bottom.Label.FontSize = 12;
            plot.Axes.Left.Label.FontSize = 12;
            plot.Axes.Bottom.Label.Bold = false;
            plot.Axes.Left.Label.Bold = false;

            plot.Axes.SetLimits(0, 1, 0, 1);
        }

        protected static void Baslik(ScottPlot.Plot plot, string metin)
        {
            plot.Title(metin, 13);
        }

        protected static void Mesaj(ScottPlot.Plot plot, Palet p, string baslik, string mesaj)
        {
            Baslik(plot, baslik);
            var yazi = plot.Add.Text(mesaj, 0.5, 0.5);
            yazi.LabelFontName = YaziTipi;
            yazi.LabelFontSize = 13;
            yazi.LabelFontColor = p.Yazi;
            yazi.LabelAlignment = ScottPlot.Alignment.MiddleCenter;
            plot.Axes.Bottom.TickGenerator = new ScottPlot.TickGenerators.EmptyTickGenerator();
            plot.Axes.Left.TickGenerator = new ScottPlot.TickGenerators.EmptyTickGenerator();
            plot.Axes.SetLimits(0, 1, 0, 1);
        }

        // Çok büyük / küçük sayılarda veriler 10'un üssüne bölünür, üs eksen adına yazılır
        protected static int Us(IEnumerable<double> degerler)
        {
            double enBuyuk = degerler.Select(Math.Abs).Where(Sonlu).DefaultIfEmpty(0).Max();
            if (enBuyuk == 0 || (enBuyuk >= 1e-3 && enBuyuk < 1e6)) return 0;
            return Math.Max(-300, (int)Math.Floor(Math.Log10(enBuyuk) / 3) * 3);
        }

        // Büyük bir sayının çevresinde çok dar yayılan veride (ör. 1000000000,001) eksen okunabilsin
        // diye en küçük değer çıkarılır; çıkarılan sayı eksen adında yazar
        protected static double Kaydirma(IEnumerable<double> degerler)
        {
            var liste = degerler.ToList();
            double alt = liste.Min(), ust = liste.Max();
            return ust > alt && ust - alt < Math.Max(Math.Abs(alt), Math.Abs(ust)) * 1e-5 ? alt : 0;
        }

        protected static string DegerAdi(double kaydirma) =>
            kaydirma == 0 ? "Değer" : "Değer − " + kaydirma.ToString("G15");

        protected static bool Sonlu(double d) => !double.IsNaN(d) && !double.IsInfinity(d);

        protected static double[] Olcekle(IEnumerable<double> degerler, int us)
        {
            double bolen = Math.Pow(10, us);
            return degerler.Select(v => v / bolen).ToArray();
        }

        // Uzun adlarda birim alt satıra alınır, yoksa dar grafikte eksen adı kesilir
        protected static string EksenAdi(string ad, AnalizSonucu s, int us, bool dikey = true)
        {
            var ekler = new List<string>();
            if (us != 0) ekler.Add("×10^" + us);
            if (!string.IsNullOrWhiteSpace(s.KisaBirim)) ekler.Add(s.KisaBirim);
            if (ekler.Count == 0) return ad;

            int sinir = dikey ? 24 : 44;
            string tek = ad + " (" + string.Join(" ", ekler) + ")";
            if (tek.Length <= sinir) return tek;
            return ad + "\n(" + string.Join(" ", ekler).Replace(" bölü ", "/") + ")";
        }

        protected static string Katsayi(double? d)
        {
            if (!d.HasValue) return "—";
            double a = Math.Abs(d.Value);
            if (a < 1e-9) return "0"; // yuvarlama artığı (ör. 9,03E-16)
            return d.Value.ToString(a < 1e-3 || a >= 1e6 ? "0.##E+0" : "0.###");
        }

        // Aralık, sayı duyarlılığına göre yok denecek kadar küçük mü
        protected static bool Ayni(double a, double b) =>
            b - a <= Math.Max(Math.Abs(a), Math.Abs(b)) * 1e-10;

        // Aralık sıfırsa değerin çevresinde görünür bir pencere açar
        protected static void Genislet(ref double alt, ref double ust)
        {
            if (!Ayni(alt, ust)) return;
            double orta = (alt + ust) / 2;
            double yari = orta == 0 ? 1 : Math.Abs(orta) * 0.1;
            alt = orta - yari;
            ust = orta + yari;
        }

        protected static int KutuSayisi(int n) => Math.Max(5, Math.Min(30, (int)Math.Ceiling(Math.Sqrt(n))));

        protected static void Histogram(ScottPlot.Plot plot, Palet p, double[] x,
            out double altX, out double ustX, out double tepe)
        {
            double enKucuk = x.Min(), enBuyuk = x.Max();
            var cubuklar = new List<ScottPlot.Bar>();

            if (Ayni(enKucuk, enBuyuk))
            {
                altX = enKucuk;
                ustX = enBuyuk;
                Genislet(ref altX, ref ustX);
                cubuklar.Add(Cubuk(p, enKucuk, x.Length, (ustX - altX) / 5));
                tepe = x.Length;
            }
            else
            {
                int kutu = KutuSayisi(x.Length);
                double genislik = (enBuyuk - enKucuk) / kutu;
                var sayilar = new int[kutu];
                foreach (var v in x)
                    sayilar[Math.Max(0, Math.Min(kutu - 1, (int)((v - enKucuk) / genislik)))]++;

                for (int i = 0; i < kutu; i++)
                    if (sayilar[i] > 0)
                        cubuklar.Add(Cubuk(p, enKucuk + genislik * (i + 0.5), sayilar[i], genislik * 0.92));

                altX = enKucuk;
                ustX = enBuyuk;
                tepe = sayilar.Max();
            }

            plot.Add.Bars(cubuklar);
        }

        protected static ScottPlot.Bar Cubuk(Palet p, double konum, double deger, double genislik) =>
            new ScottPlot.Bar
            {
                Position = konum,
                Value = deger,
                Size = genislik,
                FillColor = p.Cubuk,
                LineWidth = 0
            };

        protected static void HistogramEksenleri(ScottPlot.Plot plot, AnalizSonucu s, double kaydirma, int us,
            double altX, double ustX, double tepe)
        {
            plot.XLabel(EksenAdi(DegerAdi(kaydirma), s, us, false));
            plot.YLabel("Sıklık");
            plot.Axes.Left.TickGenerator = new ScottPlot.TickGenerators.NumericAutomatic { IntegerTicksOnly = true };
            double pay = (ustX - altX) * 0.04;
            bool lejant = plot.PlottableList.SelectMany(c => c.LegendItems)
                .Any(i => !string.IsNullOrEmpty(i.LabelText));
            plot.Axes.SetLimits(altX - pay, ustX + pay, 0, tepe * 1.1);
            if (lejant) Lejant(plot);
        }

        protected static double[] Sira(int ilk, int adet) =>
            Enumerable.Range(ilk, adet).Select(i => (double)i).ToArray();

        protected static void Egri(ScottPlot.Plot plot, Palet p, double[] x, double[] y, bool isaretli = false)
        {
            var egri = plot.Add.Scatter(x, y, p.Veri);
            bool yakin = isaretli && y.Length <= IsaretSiniri;
            egri.LineWidth = y.Length <= 1000 || yakin ? 1.8f : 1f;
            egri.MarkerSize = y.Length <= 100 || yakin ? 6 : 0;
        }

        // X konumu 1..n sıra numarasıdır; altına o sıradaki tarih, satır numarası veya sütun adı yazılır
        protected static void YerEkseni(ScottPlot.Plot plot, AnalizSonucu s)
        {
            int n = s.VeriSayisi;
            var tarihler = s.Tarihler != null && s.Tarihler.Count == n ? s.Tarihler : null;
            bool saatli = tarihler != null && tarihler.Any(d => d.HasValue && d.Value.TimeOfDay != TimeSpan.Zero);
            // bütün tarihler aynı yıldaysa yıl eksen adına yazılır; kısa etiketten daha çok sığar
            var yillar = tarihler == null ? new List<int>()
                : tarihler.Where(d => d.HasValue).Select(d => d.Value.Year).Distinct().ToList();
            string gunBicimi = yillar.Count == 1 ? "dd'.'MM" : "dd.MM.yyyy";
            bool satirSecimi = s.SatirSecimi;
            var etiketler = s.Etiketler;

            Func<int, string> yaz = i =>
            {
                string yer = etiketler != null && i < etiketler.Count ? etiketler[i] : (i + 1).ToString();
                if (tarihler == null) return satirSecimi ? SutunEtiketi(yer) : yer;
                if (!tarihler[i].HasValue) return satirSecimi ? SutunEtiketi(yer) : "Satır " + yer;
                // saat alt satıra yazılır, yoksa dar grafikte yalnızca bir iki etiket sığar
                return tarihler[i].Value.ToString(saatli ? gunBicimi + "'\n'HH:mm" : gunBicimi,
                    System.Globalization.CultureInfo.InvariantCulture);
            };

            // en sağdaki etiketin yarısı veri alanından taşar; kesilmesin diye sağda yer bırakılır
            plot.Axes.Right.MinimumSize = tarihler != null ? 34 : satirSecimi ? 30 : 18;
            plot.XLabel(tarihler != null ? (yillar.Count == 1 ? "Tarih (" + yillar[0] + ")" : "Tarih") : satirSecimi ? "Sütun" : "Satır No");
            plot.Axes.Bottom.TickGenerator = new ScottPlot.TickGenerators.NumericAutomatic
            {
                IntegerTicksOnly = true,
                // sürükleme ve yakınlaştırmada her konum gelebilir
                LabelFormatter = konum =>
                {
                    double sira = Math.Round(konum);
                    if (!(sira >= 1 && sira <= n && Math.Abs(konum - sira) < 1e-6)) return string.Empty;
                    return yaz((int)sira - 1);
                }
            };
        }

        // Seçilen sütunun / satırın adı; uzun ad iki satıra bölünür, sığmayanı kısaltılır
        protected static string DegerEkseni(AnalizSonucu s, double kaydirma, int us)
        {
            const int satir = 24;
            string ad = (s.SutunAdi ?? "").Replace('\r', ' ').Replace('\n', ' ').Trim();
            if (ad.Length == 0) ad = "Değer";
            if (ad.Length > satir)
            {
                int bol = ad.LastIndexOf(' ', satir);
                if (bol < satir / 2) bol = satir;
                ad = ad.Substring(0, bol).TrimEnd() + "\n" + Kisalt(ad.Substring(bol).TrimStart(), satir);
            }
            if (kaydirma != 0) ad += "\n− " + kaydirma.ToString("G15");
            return EksenAdi(ad, s, us);
        }

        // Sütun adı dar yer kaplasın diye son kelimesi alt satıra yazılır
        protected static string SutunEtiketi(string ad)
        {
            ad = (ad ?? "").Replace('\r', ' ').Replace('\n', ' ').Trim();
            if (ad.Length <= 8) return ad;
            int bosluk = ad.LastIndexOf(' ');
            return bosluk < 0 ? OrtadanKisalt(ad, 10)
                : Kisalt(ad.Substring(0, bosluk), 8) + "\n" + OrtadanKisalt(ad.Substring(bosluk + 1), 8);
        }

        // Sütun adları çoğu kez yalnızca sonunda ayrışır ("Ölçüm 1", "Ölçüm 2"), bu yüzden ortası atılır
        protected static string OrtadanKisalt(string metin, int uzunluk)
        {
            metin = (metin ?? "").Replace('\r', ' ').Replace('\n', ' ');
            if (metin.Length <= uzunluk) return metin;
            int son = (uzunluk - 1) / 2;
            return metin.Substring(0, uzunluk - 1 - son) + "…" + metin.Substring(metin.Length - son);
        }

        protected static string Kisalt(string metin, int uzunluk)
        {
            metin = (metin ?? "").Replace('\r', ' ').Replace('\n', ' ');
            return metin.Length <= uzunluk ? metin : metin.Substring(0, uzunluk - 1).TrimEnd() + "…";
        }

        protected static void SiraEksenleri(ScottPlot.Plot plot, int ilk, int son,
            double altY, double ustY, string yAdi, bool sifirTabanli)
        {
            plot.XLabel("Ölçüm sırası");
            plot.YLabel(yAdi);
            plot.Axes.Bottom.TickGenerator = new ScottPlot.TickGenerators.NumericAutomatic { IntegerTicksOnly = true };

            Genislet(ref altY, ref ustY);
            if (sifirTabanli) altY = Math.Max(0, altY);
            double pay = ustY - altY;
            double xPay = Math.Max(0.5, (son - ilk) * 0.03);
            plot.Axes.SetLimits(ilk - xPay, son + xPay,
                sifirTabanli ? altY : altY - pay * 0.08, ustY + pay * 0.08);
            Lejant(plot);
        }

        protected static void Lejant(ScottPlot.Plot plot)
        {
            // lejant veriyi örtmesin diye veri alanının altında durur
            plot.Legend.Orientation = ScottPlot.Orientation.Horizontal;
            // dar grafikte de tek satıra sığsın ve veri alanından az yer alsın
            plot.Legend.SymbolWidth = 12;
            plot.Legend.SymbolPadding = 3;
            plot.Legend.InterItemPadding = new ScottPlot.PixelPadding(3, 3, 1, 1);
            plot.Legend.OutlineWidth = 0;
            plot.Legend.Margin = new ScottPlot.PixelPadding(0);
            plot.Legend.Padding = new ScottPlot.PixelPadding(2);
            plot.ShowLegend(ScottPlot.Edge.Bottom).Padding = new ScottPlot.PixelPadding(0);
        }
    }
}
