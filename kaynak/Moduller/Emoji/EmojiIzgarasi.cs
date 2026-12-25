using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using MasaustuPaneli.Ekran;

namespace MasaustuPaneli.Moduller.Emoji;

/// <summary>
/// Emojileri eşit karelere dizer. Yüzlerce düğme yerine tek parça çizilir: hızlı açılır, az bellek tutar.
/// Resimler arka planda satır satır hazırlanır.
/// </summary>
internal sealed class EmojiIzgarasi : FrameworkElement
{
    const string TurkBayragi = "🇹🇷"; // Windows bayrakları harfle gösterir, bunu biz çizeriz
    const int Dilim = 2; // bir seferde hazırlanan satır
    static readonly Brush Kirmizi = Renkler.Firca("#E30A17");
    static readonly Geometry AyYildiz = Geometry.Parse("M11.4,10.6A5,5 0 1 0 11.4,17.4A4,4 0 1 1 11.4,10.6ZM12.6,14L15.6,13.1L15.5,10.2L17.3,12.6L20.2,11.7L18.4,14L20.2,16.3L17.3,15.4L15.5,17.8L15.6,14.9Z");

    readonly IReadOnlyList<string> liste;
    readonly int sutun;
    readonly double kare;
    readonly ImageSource?[] resimler;
    int ustunde = -1, secili = -1;
    volatile bool birakildi; // sayfa değişti: kalanı çizilmez

    public event Action<string>? Secildi;
    public event Action<string?>? UstundeDegisti;

    /// <param name="yogunluk">Bir ölçünün kaç piksel olduğu.</param>
    public EmojiIzgarasi(IReadOnlyList<string> liste, int sutun, double kare, double yogunluk)
    {
        (this.liste, this.sutun, this.kare) = (liste, sutun, kare);
        (Cursor, HorizontalAlignment, VerticalAlignment) = (Cursors.Hand, HorizontalAlignment.Left, VerticalAlignment.Top);
        resimler = new ImageSource?[(Satir + Dilim - 1) / Dilim];
        var px = (int)Math.Round(kare * yogunluk);
        Unloaded += (_, _) => Birak();
        Task.Run(() =>
        {
            try
            {
                using var cizer = new EmojiCizer();
                for (var n = 0; n < resimler.Length && !birakildi; n++)
                {
                    var i = n;
                    var r = cizer.Izgara([.. liste.Skip(i * Dilim * sutun).Take(Dilim * sutun).Select(e => e == TurkBayragi ? " " : e)], sutun, px, px * .62f);
                    Dispatcher.BeginInvoke(() => { if (birakildi) return; resimler[i] = r; InvalidateVisual(); });
                }
            }
            catch (Exception h) { Cekirdek.Kayit.Yaz("emoji çizilemedi", h); }
        });
    }

    /// <summary>Artık gösterilmeyecek; kalanı çizilmez.</summary>
    public void Birak() { birakildi = true; Array.Clear(resimler); }

    int Satir => (liste.Count + sutun - 1) / sutun;
    public bool Hazir => resimler.All(r => r is not null);
    public IReadOnlyList<string> Liste => liste;

    /// <summary>Klavyeyle gezilen veya açık olan kare; -1 ise yok.</summary>
    public int Secili { get => secili; set { secili = value; InvalidateVisual(); } }

    protected override Size MeasureOverride(Size s) => new(sutun * kare, Satir * kare);

    Rect Yer(int i) => new(i % sutun * kare, i / sutun * kare, kare, kare);
    public Rect SeciliYer => Yer(Math.Max(0, secili));

    protected override void OnRender(DrawingContext c)
    {
        c.DrawRectangle(Brushes.Transparent, null, new(RenderSize));
        if (secili >= 0) c.DrawRoundedRectangle((Brush)FindResource("Secili"), null, Yer(secili), 9, 9);
        if (ustunde >= 0 && ustunde != secili) c.DrawRoundedRectangle((Brush)FindResource("Ustunde"), null, Yer(ustunde), 9, 9);
        for (var i = 0; i < resimler.Length; i++)
            if (resimler[i] is { } r) c.DrawImage(r, new(0, i * Dilim * kare, sutun * kare, r.Height / r.Width * sutun * kare));
        for (var i = 0; i < liste.Count; i++)
        {
            if (liste[i] != TurkBayragi) continue;
            var y = Yer(i);
            c.PushTransform(new MatrixTransform(kare / 28, 0, 0, kare / 28, y.X, y.Y));
            c.DrawRoundedRectangle(Kirmizi, null, new(4, 7.5, 20, 13), 1.5, 1.5);
            c.DrawGeometry(Brushes.White, null, AyYildiz);
            c.Pop();
        }
    }

    int Bul(Point p)
    {
        var (x, y) = ((int)(p.X / kare), (int)(p.Y / kare));
        var i = y * sutun + x;
        return p.X >= 0 && p.Y >= 0 && x < sutun && i < liste.Count ? i : -1;
    }

    void Ustune(int i)
    {
        if (i == ustunde) return;
        ustunde = i;
        InvalidateVisual();
        UstundeDegisti?.Invoke(i < 0 ? null : liste[i]);
    }

    protected override void OnMouseMove(MouseEventArgs e) => Ustune(Bul(e.GetPosition(this)));
    protected override void OnMouseLeave(MouseEventArgs e) => Ustune(-1);
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { if (Bul(e.GetPosition(this)) is >= 0 and var i) Sec(i); }

    public void Sec(int i) => Secildi?.Invoke(liste[i]);
}
