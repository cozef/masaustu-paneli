using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace MasaustuPaneli.Ekran;

/// <summary>
/// Baştaki kurdun gözlerinden bakana doğru fışkıran alev. Yalnız yanarken çizilir, sönünce saat durur ve hiç işlem harcamaz.
/// Ölçüler resmin enine göredir (0-1); göz yerleri Resimler/kurt.png'den ölçüldü.
/// </summary>
sealed class GozAtesi : FrameworkElement
{
    static readonly (Point Yer, int Yon)[] Gozler = [(new(.368, .468), -1), (new(.631, .468), 1)];
    static readonly Brush Dis = Boya(0xD8, 0xFF, 0x2A, 0x8C), Orta = Boya(0xF0, 0xFF, 0x7A, 0x32), Ic = Boya(0xFF, 0xFF, 0xE0, 0x55), Kor = Boya(0xFF, 0xFF, 0xFB, 0xDC), Kivilcim = Boya(0xFF, 0xFF, 0xD0, 0x60);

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
        var eski = (guc, an);
        guc = Math.Clamp(guc + (Sursun() ? gecen / .22 : -gecen / .3), 0, 1);
        if (guc <= 0) saat.Stop();
        // Windows'ta hareketler kapalıysa alev durur hâlde görünür
        if (SystemParameters.ClientAreaAnimation) an += gecen;
        if (eski != (guc, an)) InvalidateVisual();
    }

    protected override void OnRender(DrawingContext c) => Ciz(c, Math.Min(ActualWidth, ActualHeight), an, guc);

    /// <summary>
    /// Alev dilleri gözden küçük çıkar, yaklaştıkça büyüyüp dışa ve aşağı açılır; bu yüzden bakana doğru gelir gibi görünür.
    /// Önce bütün dillerin pembesi, sonra turuncusu, sarısı çizilir ki tek bir alev gibi birleşsinler.
    /// </summary>
    internal static void Ciz(DrawingContext c, double b, double an, double guc)
    {
        if (guc <= 0) return;
        const int Dil = 18;
        foreach (var (yer, yon) in Gozler)
        {
            var goz = new Point(yer.X * b, yer.Y * b);
            foreach (var (renk, oran, son) in new[] { (Dis, 1.0, 1.0), (Orta, .74, .85), (Ic, .50, .62), (Kor, .30, .36) })
                for (var i = 0; i < Dil; i++)
                {
                    var sira = an * 1.35 + i / (double)Dil + (yon > 0 ? .5 / Dil : 0);
                    var (yas, no) = (sira % 1, Math.Floor(sira) * 3.7 + i * 2.4);
                    if (yas >= son) continue;
                    var aci = .40 + .62 * Math.Sin(no * 1.9) + .14 * Math.Sin(an * 9 + no); // dışa ve aşağı
                    var yol = (.02 + .29 * Math.Pow(yas, 1.25)) * guc * b;
                    var en = (.040 + .085 * yas) * (1 + .2 * Math.Sin(an * 13 + no)) * oran * guc * b;
                    // Yol boyunca uzayan yumuşak bir dil: uca doğru saydamlaşır
                    var boy = en * (1.25 + 1.1 * yas);
                    c.PushOpacity(Math.Min(1, (son - yas) / (.45 * son)));
                    c.PushTransform(new MatrixTransform(Dondur(goz, yon, aci, yol)));
                    c.DrawEllipse(renk, null, new(0, 0), boy, en);
                    c.Pop();
                    c.Pop();
                }
            // Kıvılcımlar da yaklaştıkça büyür
            for (var i = 0; i < 4; i++)
            {
                var yas = (an * 1.1 + i * .27 + (yon > 0 ? .13 : 0)) % 1;
                var aci = -.35 + i * .48;
                var (u, r) = ((.10 + .32 * yas * yas) * b, (.006 + .014 * yas) * b * guc);
                c.PushOpacity(1 - yas * yas);
                c.DrawEllipse(Kivilcim, null, new(goz.X + yon * Math.Cos(aci) * u, goz.Y + Math.Sin(aci) * u), r, r);
                c.Pop();
            }
            c.DrawEllipse(Kor, null, goz, .085 * b * guc, .062 * b * guc);
        }
    }

    static Matrix Dondur(Point goz, int yon, double aci, double yol)
    {
        var m = Matrix.Identity;
        m.Rotate(aci * 180 / Math.PI);
        m.Translate(Math.Cos(aci) * yol, Math.Sin(aci) * yol);
        m.Scale(yon, 1);
        m.Translate(goz.X, goz.Y);
        return m;
    }

    static RadialGradientBrush Boya(byte a, byte r, byte g, byte b)
    {
        var f = new RadialGradientBrush { GradientStops = { new(Color.FromArgb(a, r, g, b), 0), new(Color.FromArgb(a, r, g, b), .42), new(Color.FromArgb((byte)(a * .45), r, g, b), .72), new(Color.FromArgb(0, r, g, b), 1) } };
        f.Freeze();
        return f;
    }
}
