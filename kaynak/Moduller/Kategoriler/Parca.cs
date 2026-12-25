using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using MasaustuPaneli.Ekran;

namespace MasaustuPaneli.Moduller.Kategoriler;

/// <summary>Panel görünüşlerinin ortak küçük parçaları.</summary>
internal static class Parca
{
    public static TextBlock Yazi(string metin, double boy = 13, string renk = "Yazi", bool kalin = false)
    {
        var y = new TextBlock { Text = metin, FontSize = boy, FontWeight = kalin ? FontWeights.SemiBold : FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center };
        y.SetResourceReference(TextBlock.ForegroundProperty, renk);
        return y;
    }

    public static Button Dugme(object icerik, string stil, string? ipucu, Action tikla)
    {
        var d = new Button { Content = icerik, ToolTip = ipucu };
        d.SetResourceReference(FrameworkElement.StyleProperty, stil);
        if (ipucu is not null) System.Windows.Automation.AutomationProperties.SetName(d, ipucu);
        d.Click += (_, _) => tikla();
        return d;
    }

    public static TextBox Kutu(string metin, string ipucu, double en)
    {
        var k = new TextBox { Text = metin, Tag = ipucu, Width = en };
        k.SetResourceReference(FrameworkElement.StyleProperty, "Yazma");
        System.Windows.Automation.AutomationProperties.SetName(k, ipucu);
        return k;
    }

    public static MenuItem Secenek(string ad, Action tikla)
    {
        var m = new MenuItem { Header = ad };
        m.Click += (_, _) => tikla();
        return m;
    }

    /// <summary>Üstte başlık ve arama, altta kayan alan.</summary>
    public static DockPanel Sayfa(UIElement baslik, UIElement icerik)
    {
        var p = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(baslik, Dock.Top);
        p.Children.Add(baslik);
        p.Children.Add(new ScrollViewer { Content = icerik, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false, Margin = new Thickness(0, 10, 0, 0) });
        return p;
    }

    /// <summary>Tutup çekince sürüklemeyi başlatır; kısa tıklamayı bozmaz.</summary>
    public static void Surukle(ButtonBase d, Func<DataObject> veri)
    {
        Point? ilk = null;
        d.PreviewMouseLeftButtonDown += (_, e) => ilk = e.GetPosition(d);
        d.PreviewMouseLeftButtonUp += (_, _) => ilk = null;
        d.PreviewMouseMove += (_, e) =>
        {
            if (ilk is not { } i || e.LeftButton != MouseButtonState.Pressed) return;
            var f = e.GetPosition(d) - i;
            if (Math.Abs(f.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(f.Y) < SystemParameters.MinimumVerticalDragDistance) return;
            ilk = null;
            d.ReleaseMouseCapture();
            DragDrop.DoDragDrop(d, veri(), DragDropEffects.Move);
        };
    }
}
