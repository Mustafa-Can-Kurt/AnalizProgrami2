namespace AnalizProgrami2
{
    // Analiz sonucunu gösteren sayfalar. Form1 son sonucu saklar ve bu sayfalara dağıtır.
    public interface ISonucSayfasi
    {
        void SonuclariGoster(AnalizSonucu sonuc);
        void Temizle();   // "Projeyi Sil"
    }
}
