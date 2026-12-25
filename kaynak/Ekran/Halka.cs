using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Media;

namespace MasaustuPaneli.Ekran;

/// <summary>Yarım halka gösterge: ortada sayı, altında ad.</summary>
internal sealed class Halka : FrameworkElement
{
    static readonly Typeface Ince = new("Segoe UI Variable Text, Segoe UI"),
        Kalin = new(new FontFamily("Segoe UI Variable Text, Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    readonly string ad;
    int? yuzde;

    public Halka(string ad) { this.ad = ad; Width = 52; Height = 44; Margin = new Thickness(2, 0, 2, 0); Renkler.Degisti += InvalidateVisual; }

    public void Ayarla(double? deger, string ayrinti)
    {
        ToolTip = ayrinti;
        AutomationProperties.SetName(this, ayrinti);
        int? yeni = deger is { } d ? (int)Math.Round(d) : null;
        if (yeni == yuzde) return; // sayı değişmediyse yeniden çizme
        yuzde = yeni;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext c)
    {
        c.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize)); // üstüne gelince yazı çıksın diye
        var orta = new Point(ActualWidth / 2, 21);
        c.DrawGeometry(null, Kalem(Renkler.Iz), Yay(orta, 1));
        if (yuzde is > 0 and var y) c.DrawGeometry(null, Kalem(Renkler.Yuk(y)), Yay(orta, y / 100.0));
        Yaz(c, yuzde?.ToString(CultureInfo.InvariantCulture) ?? "–", Kalin, 13, Renkler.Yazi, 10);
        Yaz(c, ad, Ince, 11, Renkler.SonukYazi, 27);
    }

    static Pen Kalem(Brush f) => new(f, 3.6) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };

    static StreamGeometry Yay(Point m, double oran)
    {
        const double r = 17;
        var a = Math.PI * (1 - oran);
        var g = new StreamGeometry();
        using (var x = g.Open())
        {
            x.BeginFigure(new Point(m.X - r, m.Y), false, false);
            x.ArcTo(new Point(m.X + r * Math.Cos(a), m.Y - r * Math.Sin(a)), new Size(r, r), 0, false, SweepDirection.Clockwise, true, false);
        }
        g.Freeze();
        return g;
    }

    void Yaz(DrawingContext c, string yazi, Typeface t, double boy, Brush f, double ust)
    {
        var y = new FormattedText(yazi, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, t, boy, f, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        c.DrawText(y, new Point((ActualWidth - y.Width) / 2, ust));
    }
}
