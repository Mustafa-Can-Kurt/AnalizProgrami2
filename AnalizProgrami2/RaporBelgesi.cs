using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AnalizProgrami2
{
    // Raporlama sayfasındaki alanlar + analiz sonucu
    internal class RaporGirdileri
    {
        public string RaporBasligi { get; set; }
        public string ProjeAdi { get; set; }
        public string OlcuBirimi { get; set; }
        public string Aciklama { get; set; }
        public string Sorumlu { get; set; }
        public DateTime BitisTarihi { get; set; }
        public HashSet<TestTuru> Testler { get; set; } = new HashSet<TestTuru>();
        public HashSet<GrafikTuru> Grafikler { get; set; } = new HashSet<GrafikTuru>();
        public AnalizSonucu Sonuc { get; set; }   // analiz yapılmadıysa null
    }

    internal static class RaporBelgesi
    {
        private const int GrafikGenisligi = 1500;
        private const int GrafikYuksekligi = 700;

        // Önizleme her değişiklikte yenilendiği için grafikler sonuç ve birim başına bir kez çizilir.
        // Anahtar asıl sonuçtur (birim kopyası her seferinde yeni nesnedir); tür başına son birim saklanır.
        private static readonly ConditionalWeakTable<AnalizSonucu, Dictionary<GrafikTuru, Tuple<string, byte[]>>> grafikOnbellegi =
            new ConditionalWeakTable<AnalizSonucu, Dictionary<GrafikTuru, Tuple<string, byte[]>>>();

        static RaporBelgesi()
        {
            QuestPDF.Settings.License = LicenseType.Community;
            // Yazı tipinde bulunmayan bir karakter (emoji vb.) raporu durdurmasın
            QuestPDF.Settings.ThrowOnMissingTextGlyphs = false;
        }

        public static byte[] PdfOlustur(RaporGirdileri girdi)
        {
            return Belge(girdi).GeneratePdf();
        }

        // Önizleme ve yazdırma için her sayfanın PNG görüntüsü
        public static List<byte[]> SayfaResimleri(RaporGirdileri girdi, int dpi)
        {
            var ayarlar = new ImageGenerationSettings { ImageFormat = ImageFormat.Png, RasterDpi = dpi };
            return Belge(girdi).GenerateImages(ayarlar).ToList();
        }

        private static Document Belge(RaporGirdileri girdi)
        {
            return Document.Create(belge => belge.Page(sayfa =>
            {
                sayfa.Size(PageSizes.A4);
                sayfa.Margin(36);
                sayfa.PageColor(Colors.White);
                sayfa.DefaultTextStyle(y => y.FontSize(10).FontColor(Colors.Grey.Darken4));

                sayfa.Content().Column(icerik => Icerik(icerik, girdi));

                sayfa.Footer().PaddingTop(8).AlignCenter().Text(m =>
                {
                    m.DefaultTextStyle(y => y.FontSize(8).FontColor(Colors.Grey.Darken1));
                    m.Span("Sayfa ");
                    m.CurrentPageNumber();
                    m.Span(" / ");
                    m.TotalPages();
                });
            }));
        }

        private static void Icerik(ColumnDescriptor icerik, RaporGirdileri girdi)
        {
            // Birim rapor sayfasında değiştirilmiş olabilir; metin ve grafikler onu kullanır
            var s = girdi.Sonuc?.BirimIle(girdi.OlcuBirimi);
            icerik.Spacing(14);

            icerik.Item().BorderBottom(2).BorderColor(Colors.Blue.Darken2).PaddingBottom(6)
                .Text(string.IsNullOrWhiteSpace(girdi.RaporBasligi) ? "Analiz Raporu" : Metin(girdi.RaporBasligi))
                .FontSize(20).Bold();

            Bolum(icerik, "Proje Bilgileri", b => BilgiTablosu(b, new[]
            {
                Cift("Proje adı", girdi.ProjeAdi),
                Cift("Ölçü birimi", girdi.OlcuBirimi?.TrimStart('•', ' ')),
                Cift("Sorumlu", girdi.Sorumlu),
                Cift("Başlangıç tarihi", Tarih(s?.BaslangicTarihi)),
                Cift("Bitiş tarihi", Tarih(girdi.BitisTarihi)),
                Cift("Açıklama", girdi.Aciklama)
            }));

            if (s == null || s.VeriSayisi == 0)
            {
                icerik.Item().Text("Henüz analiz yapılmadı.").Italic();
                return;
            }

            Bolum(icerik, "Analiz Özeti", b => BilgiTablosu(b, new[]
            {
                Cift("Baz alınan değer", Yorumlar.Sayi(s.Referans) +
                                         (s.ReferansIdealMi ? " (ideal değer)" : " (aritmetik ortalama)")),
                Cift("Tolerans", "±" + Yorumlar.Sayi(s.KullanilanTolerans)),
                Cift("Kararlılık oranı (GKO)", Yorumlar.Yuzde(s.KararlilikOrani) +
                                               (s.Genel != null && s.Genel.Hesaplandi ? " — " + s.Genel.Sinif : "")),
                Cift("Hedefe uyum", Yorumlar.Yuzde(s.HedefeUyum != null ? s.HedefeUyum.Bilesen.Yuzde : null)),
                Cift("Veri sayısı", s.VeriSayisi.ToString("#,##0")),
                Cift("İlk ölçüm", Yorumlar.Sayi(s.IlkDeger))
            }));

            if (girdi.Testler.Count > 0)
                Bolum(icerik, "Testler", b => TestTablosu(b, girdi.Testler, s));

            if (girdi.Grafikler.Count > 0)
                Grafikler(icerik, girdi.Grafikler, girdi.Sonuc, s);

            Bolum(icerik, "Kararlılık Analizi", b => b.Text(Metin(Yorumlar.Ozet(s))));
            // Seçilenlerden hiçbirinin oranı yoksa metin boş yere "sonuçlar stabil" der
            if (girdi.Grafikler.Any(g => s.GrafikKararliligi.TryGetValue(g, out var y) && y.HasValue) ||
                (s.HedefeUyum != null && s.HedefeUyum.Bilesen.Hesaplandi))
                Bolum(icerik, "Yapılacaklar",
                    b => b.Text(Metin(Yorumlar.Yapilacaklar(s, girdi.Testler, girdi.Grafikler))));
            // SPC yedi adımı ve genel karar (İstatistiksel Teorem Kararları)
            if (s.SpcKarari != null)
                Bolum(icerik, "İstatistiksel Teorem Kararları", b => b.Text(Metin(Yorumlar.TeoremKararlari(s))));
            Bolum(icerik, "Ölçüm Verileri", b => VeriTablosu(b, s));
        }

        // Başlık sayfa sonunda yalnız kalmasın diye altında yer aranır
        private static void Bolum(ColumnDescriptor icerik, string baslik, Action<IContainer> govde)
        {
            icerik.Item().EnsureSpace(90).Column(sutun =>
            {
                sutun.Item().PaddingBottom(6).Text(baslik).FontSize(13).SemiBold().FontColor(Colors.Blue.Darken3);
                govde(sutun.Item());
            });
        }

        private static KeyValuePair<string, string> Cift(string ad, string deger) =>
            new KeyValuePair<string, string>(ad, string.IsNullOrWhiteSpace(deger) ? "—" : Metin(deger));

        // Satır sonu ve sekme karakterleri yazı tipinde ayrı bir şekil olarak görünmesin
        private static string Metin(string m) => (m ?? "").Replace("\r", "").Replace("\t", "    ");

        private static string Tarih(DateTime? t) =>
            t.HasValue && t.Value != default(DateTime) ? t.Value.ToString("dd.MM.yyyy") : "—";

        private static IContainer Hucre(IContainer c) =>
            c.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(3).PaddingHorizontal(4);

        private static IContainer BaslikHucresi(IContainer c) =>
            c.Background(Colors.Grey.Lighten3).BorderBottom(1).BorderColor(Colors.Grey.Medium)
                .PaddingVertical(4).PaddingHorizontal(4).DefaultTextStyle(y => y.SemiBold());

        private static void BilgiTablosu(IContainer alan, IEnumerable<KeyValuePair<string, string>> satirlar)
        {
            alan.Table(tablo =>
            {
                tablo.ColumnsDefinition(k =>
                {
                    k.ConstantColumn(130);
                    k.RelativeColumn();
                });

                foreach (var satir in satirlar)
                {
                    tablo.Cell().Element(Hucre).Text(satir.Key).FontColor(Colors.Grey.Darken2);
                    tablo.Cell().Element(Hucre).Text(satir.Value);
                }
            });
        }

        private static void TestTablosu(IContainer alan, HashSet<TestTuru> testler, AnalizSonucu s)
        {
            alan.Table(tablo =>
            {
                tablo.ColumnsDefinition(k =>
                {
                    k.RelativeColumn(2);
                    k.RelativeColumn(4);
                });

                // Testlerin kendi kararlılık yüzdesi yoktur (yeni tasarım): yalnızca değerleri gösterilir
                tablo.Header(h =>
                {
                    h.Cell().Element(BaslikHucresi).Text("Test");
                    h.Cell().Element(BaslikHucresi).Text("Değer");
                });

                foreach (var tur in testler.OrderBy(t => (int)t))
                {
                    tablo.Cell().Element(Hucre).Text(Adlar.Test(tur));
                    tablo.Cell().Element(Hucre).Text(TestDegeri(tur, s));
                }
            });
        }

        private static string TestDegeri(TestTuru tur, AnalizSonucu s)
        {
            if (!s.Testler.TryGetValue(tur, out var deger) || !deger.HasValue)
                return "—";

            if (tur == TestTuru.Bernoulli)
                return "p = " + Yorumlar.Sayi(deger) +
                       " (başarı: |x − T| ≤ " + Yorumlar.Sayi(s.KullanilanTolerans) + ")";

            if (tur == TestTuru.Binom)
            {
                double? p = s.Testler.TryGetValue(TestTuru.Bernoulli, out var b) ? b : null;
                return "n = " + Yorumlar.Sayi(s.VeriSayisi) + ", p = " + Yorumlar.Sayi(p) + ", n·p = " + Yorumlar.Sayi(deger);
            }

            return Yorumlar.Sayi(deger);
        }

        private static void Grafikler(ColumnDescriptor icerik, HashSet<GrafikTuru> grafikler,
            AnalizSonucu asil, AnalizSonucu s)
        {
            bool ilk = true;
            foreach (var tur in grafikler.OrderBy(g => (int)g))
            {
                double? yuzde = s.GrafikKararliligi.TryGetValue(tur, out var y) ? y : null;
                byte[] resim = GrafikResmi(tur, asil, s);
                bool bolumBasi = ilk;
                ilk = false;

                // Boyu sabit orantılı olduğundan bir grafik bloğu sayfaya her zaman sığar
                icerik.Item().ShowEntire().Column(sutun =>
                {
                    if (bolumBasi)
                        sutun.Item().PaddingBottom(6).Text("Grafikler")
                            .FontSize(13).SemiBold().FontColor(Colors.Blue.Darken3);

                    sutun.Item().PaddingBottom(4)
                        .Text(Adlar.Grafik(tur) + " (kararlılık: " + Yorumlar.Yuzde(yuzde) + ")").SemiBold();

                    if (resim != null)
                        sutun.Item().Image(resim).FitWidth();
                    else
                        sutun.Item().Text("Grafik oluşturulamadı.").Italic();
                });
            }
        }

        private static byte[] GrafikResmi(GrafikTuru tur, AnalizSonucu asil, AnalizSonucu s)
        {
            var resimler = grafikOnbellegi.GetOrCreateValue(asil);
            string birim = s.OlcuBirimi ?? "";
            lock (resimler)
            {
                if (resimler.TryGetValue(tur, out var kayit) && kayit.Item1 == birim)
                    return kayit.Item2;

                byte[] resim;

                try
                {
                    resim = GrafikCizici.Png(tur, s, GrafikGenisligi, GrafikYuksekligi);
                }
                catch (Exception hata)
                {
                    // Tek bir grafik çizilemezse raporun kalanı yine üretilir
                    System.Diagnostics.Debug.WriteLine(hata);
                    return null;
                }

                resimler[tur] = Tuple.Create(birim, resim);
                return resim;
            }
        }

        // Uzun veri sayfalarca yer tutmasın diye ölçümler yan yana gruplar halinde dizilir
        private static void VeriTablosu(IContainer alan, AnalizSonucu s)
        {
            bool agirlikli = s.Agirliklar != null && s.Agirliklar.Count == s.VeriSayisi;
            int grup = agirlikli || s.SatirSecimi ? 2 : 3;

            alan.Table(tablo =>
            {
                tablo.ColumnsDefinition(k =>
                {
                    for (int g = 0; g < grup; g++)
                    {
                        k.RelativeColumn();
                        k.RelativeColumn();
                        if (agirlikli) k.RelativeColumn();
                    }
                });

                tablo.Header(h =>
                {
                    for (int g = 0; g < grup; g++)
                    {
                        h.Cell().Element(BaslikHucresi).PaddingLeft(g > 0 ? 14 : 0).Text("Konum");
                        h.Cell().Element(BaslikHucresi).AlignRight().Text("Değer");
                        if (agirlikli) h.Cell().Element(BaslikHucresi).AlignRight().Text("Ağırlık");
                    }
                });

                for (int i = 0; i < s.VeriSayisi; i++)
                {
                    tablo.Cell().Element(Hucre).PaddingLeft(i % grup > 0 ? 14 : 0)
                        .Text(Konum(s, i)).FontColor(Colors.Grey.Darken2);
                    tablo.Cell().Element(Hucre).AlignRight().Text(Yorumlar.Sayi(s.Degerler[i]));
                    if (agirlikli)
                        tablo.Cell().Element(Hucre).AlignRight().Text(Yorumlar.Sayi(s.Agirliklar[i]));
                }
            });
        }

        private static string Konum(AnalizSonucu s, int i)
        {
            if (s.Etiketler == null || i >= s.Etiketler.Count)
                return (i + 1).ToString();
            return s.SatirSecimi ? Metin(s.Etiketler[i]) + " sütunu" : s.Etiketler[i] + ". satır";
        }
    }
}
