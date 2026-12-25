using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace MasaustuPaneli.Moduller.Saat;

internal sealed class Saat : IModul
{
    static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");
    readonly TextBlock saat = Yazi(18, FontWeights.SemiBold, "Yazi"), tarih = Yazi(11, FontWeights.Normal, "SonukYazi");
    readonly StackPanel kutu = new() { MinWidth = 78, VerticalAlignment = VerticalAlignment.Center };

    public Saat() { kutu.Children.Add(saat); kutu.Children.Add(tarih); }

    public string Ad => "Saat";
    public FrameworkElement CubukGorunusu => kutu;
    public void Olc() { }

    public void Goster()
    {
        var d = DateTime.Now;
        saat.Text = d.ToString("HH:mm", Turkce);
        tarih.Text = d.ToString("d MMM ddd", Turkce);
        kutu.ToolTip = d.ToString("d MMMM yyyy dddd", Turkce);
    }

    public void Dispose() { }

    static TextBlock Yazi(double boy, FontWeight kalinlik, string renk)
    {
        var y = new TextBlock { FontSize = boy, FontWeight = kalinlik, HorizontalAlignment = HorizontalAlignment.Center };
        y.SetResourceReference(TextBlock.ForegroundProperty, renk);
        return y;
    }
}
