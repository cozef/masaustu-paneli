using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using MasaustuPaneli.Ekran;

namespace MasaustuPaneli.Moduller.Saat;

internal sealed class Saat : IModul
{
    static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");
    readonly TextBlock saat = Yazi(18, FontWeights.SemiBold, Renkler.Yazi), tarih = Yazi(11, FontWeights.Normal, Renkler.SonukYazi);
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

    static TextBlock Yazi(double boy, FontWeight kalinlik, System.Windows.Media.Brush renk) =>
        new() { FontSize = boy, FontWeight = kalinlik, Foreground = renk, HorizontalAlignment = HorizontalAlignment.Center };
}
