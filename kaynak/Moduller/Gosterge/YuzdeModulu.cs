using System.Windows;
using MasaustuPaneli.Ekran;

namespace MasaustuPaneli.Moduller.Gosterge;

/// <summary>Yüzde gösteren modüllerin ortak kısmı.</summary>
internal abstract class YuzdeModulu(string ad, string kisaAd) : IModul
{
    readonly Halka halka = new(kisaAd);
    double? yuzde;
    string ayrinti = "";

    public string Ad => ad;
    public FrameworkElement CubukGorunusu => halka;
    public bool BuyuyunceGizle => true;

    /// <summary>Yüzde ve üstüne gelince görünecek yazı. Henüz bilinmiyorsa yüzde boş döner.</summary>
    public abstract (double? Yuzde, string Ayrinti) Oku();

    public void Olc() => (yuzde, ayrinti) = Oku();
    public void Goster() => halka.Ayarla(yuzde, ayrinti);
    public virtual void Dispose() { }
}
