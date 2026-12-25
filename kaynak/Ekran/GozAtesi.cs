using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace MasaustuPaneli.Ekran;

/// <summary>
/// Baştaki kurdun gözlerinden çıkan alev. Yalnız yanarken çizilir, sönünce saat durur ve hiç işlem harcamaz.
/// Ölçüler resmin enine göredir (0-1); göz yerleri Resimler/kurt.png'den ölçüldü.
/// </summary>
sealed class GozAtesi : FrameworkElement
{
    static readonly (Point Yer, int Yon)[] Gozler = [(new(.368, .468), -1), (new(.631, .468), 1)];
    static readonly Brush Dis = Boya(0xD8, 0xFF, 0x2A, 0x8C), Orta = Boya(0xF0, 0xFF, 0x7A, 0x32), Ic = Boya(0xFF, 0xFF, 0xE0, 0x55), Kor = Boya(0xFF, 0xFF, 0xFB, 0xDC);

    readonly DispatcherTimer saat = new(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(33) };
    double guc, an;
    long onceki;

    /// <summary>Yanarken her karede sorulur; "hayır" deyince söner. Kaçan bir fare olayı ateşi açık bırakmaz.</summary>
    public Func<bool> Sursun { get; set; } = () => false;
    public bool Yaniyor => saat.IsEnabled;

    public GozAtesi()
    {
        IsHitTestVisible = false;
        saat.Tick += (_, _) => Ilerle();
    }

    public void Bak()
    {
        if (saat.IsEnabled || !Sursun()) return;
        onceki = Environment.TickCount64;
        saat.Start();
    }

    void Ilerle()
    {
        var simdi = Environment.TickCount64;
        var gecen = Math.Min(.1, (simdi - onceki) / 1000d);
        onceki = simdi;
        guc = Math.Clamp(guc + (Sursun() ? gecen / .22 : -gecen / .3), 0, 1);
        if (guc <= 0) saat.Stop();
        // Windows'ta hareketler kapalıysa alev durur hâlde görünür
        if (SystemParameters.ClientAreaAnimation) an += gecen;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext c)
    {
        if (guc <= 0) return;
        var b = Math.Min(ActualWidth, ActualHeight);
        foreach (var (yer, yon) in Gozler)
        {
            var f = yon * 1.7;
            // Dıştan içe üç renk; her biri ortada uzun, yanlarda kısa üç dil
            Alev(c, b, yer, yon, .150, .43, f, Dis);
            Alev(c, b, yer, yon, .108, .31, f + .6, Orta);
            Alev(c, b, yer, yon, .064, .19, f + 1.1, Ic);
            c.DrawEllipse(Kor, null, new(yer.X * b, yer.Y * b), .034 * b * guc, .020 * b * guc);
            for (var i = 0; i < 3; i++) // kıvılcımlar
            {
                var y = (an * 1.15 + i / 3d + (yon > 0 ? .17 : 0)) % 1;
                var r = .014 * b * (1 - y) * guc;
                c.DrawEllipse(i == 1 ? Ic : Orta, null, new((yer.X + yon * (.05 + .10 * y) + .022 * Math.Sin(an * 7 + i * 2.4)) * b, (yer.Y - .12 - .32 * y) * b), r, r);
            }
        }
    }

    void Alev(DrawingContext c, double b, Point goz, int yon, double en, double boy, double faz, Brush renk)
    {
        var g = new StreamGeometry { FillRule = FillRule.Nonzero };
        using (var y = g.Open())
            for (var i = -1; i <= 1; i++)
            {
                var titre = Math.Sin(an * 9.5 + faz + i * 2.1) * .6 + Math.Sin(an * 15.3 + faz * 2 + i) * .4;
                var h = boy * guc * (i == 0 ? 1 : .62) * (1 + .16 * titre);
                var w = en * (i == 0 ? .5 : .34) * (.6 + .4 * guc);
                var x = goz.X + i * en * .30;
                var uc = x + yon * h * .24 + i * en * .16 + .028 * Math.Sin(an * 6.3 + faz + i * 1.3) * guc;
                Point P(double px, double py) => new(px * b, py * b);
                y.BeginFigure(P(x, goz.Y + en * .20), true, true);
                y.BezierTo(P(x - w * 1.25, goz.Y + en * .12), P(x - w * .9, goz.Y - h * .42), P(uc, goz.Y - h), true, true);
                y.BezierTo(P(x + w * .55 + yon * h * .06, goz.Y - h * .50), P(x + w * 1.25, goz.Y + en * .12), P(x, goz.Y + en * .20), true, true);
            }
        g.Freeze();
        c.DrawGeometry(renk, null, g);
    }

    static SolidColorBrush Boya(byte a, byte r, byte g, byte b)
    {
        var f = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        f.Freeze();
        return f;
    }
}
