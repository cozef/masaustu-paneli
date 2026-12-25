using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using MasaustuPaneli.Cekirdek;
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

    /// <summary>Düğme adı kadar yer kaplar; kenarlarına aralık kadar boşluk konur.</summary>
    public static void Olcule(Button d, double bosluk, bool adlar, bool dik)
    {
        ((StackPanel)d.Content).Children[1].Visibility = adlar ? Visibility.Visible : Visibility.Collapsed;
        d.Padding = dik ? new(3, 3 + bosluk / 4, 3, 2 + bosluk / 4) : new(3 + bosluk, 5, 3 + bosluk, 4);
    }

    /// <summary>Çubuktaki renkli simgeli düğme.</summary>
    public static Button BuyukDugme(Kart kart, string ad, Action tikla)
    {
        var y = Yazi(ad, 11);
        (y.HorizontalAlignment, y.TextTrimming, y.Margin) = (HorizontalAlignment.Center, TextTrimming.CharacterEllipsis, new(0, 3, 0, 0));
        var d = Dugme(new StackPanel { Children = { Simgeler.Kart(kart, 30), y } }, "Dugme", ad, tikla);
        (d.MinWidth, d.MaxWidth, d.HorizontalContentAlignment) = (38, 128, HorizontalAlignment.Stretch);
        return d;
    }

    public static void Sec(Button d, bool secili)
    {
        if (secili) d.SetResourceReference(Control.BackgroundProperty, "Secili"); else d.ClearValue(Control.BackgroundProperty);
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

    /// <summary>Sağ tık menüsü. İçi ancak açılırken kurulur; onlarca öğeli sayfa beklemeden gelsin.</summary>
    public static void Menu(FrameworkElement d, Func<object[]> icerik)
    {
        var m = new ContextMenu();
        void Kur() { m.Items.Clear(); foreach (var x in icerik()) m.Items.Add(x); }
        m.Tag = (Action)Kur; // testler menüyü fare olmadan kurabilsin
        d.ContextMenu = m;
        d.ContextMenuOpening += (_, _) => Kur();
    }

    /// <summary>Üstte başlık ve arama, altta kayan alan.</summary>
    public static DockPanel Sayfa(UIElement baslik, UIElement icerik)
    {
        var p = new DockPanel();
        DockPanel.SetDock(baslik, Dock.Top);
        p.Children.Add(baslik);
        p.Children.Add(new ScrollViewer { Content = icerik, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false, Margin = new Thickness(0, 10, 0, 0) });
        return p;
    }

    /// <summary>Tutup çekince sürüklemeyi başlatır; kısa tıklamayı bozmaz.</summary>
    public static void Surukle(ButtonBase d, Func<DataObject?> veri, DragDropEffects izin = DragDropEffects.Move, Action<DragDropEffects>? bitti = null)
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
            if (veri() is not { } v) return;
            var etki = DragDrop.DoDragDrop(d, v, izin);
            bitti?.Invoke(etki);
        };
    }
}
