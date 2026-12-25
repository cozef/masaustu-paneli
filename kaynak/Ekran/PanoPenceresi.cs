using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using MasaustuPaneli.Cekirdek;

namespace MasaustuPaneli.Ekran;

/// <summary>
/// Windows'un pano geçmişi imlecin yanında açılır; imleç öbür ekrandaysa oraya gider. Bu görünmez küçük kutu imleci panelin
/// yanına alır, seçileni de asıl yazılan pencereye yapıştırır. Geçmiş kapanınca kendisi de kapanır.
/// </summary>
internal sealed class PanoPenceresi : Window
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern nint FindWindowExW(nint ust, nint onceki, string sinif, string? ad);

    readonly DispatcherTimer bak = new() { Interval = TimeSpan.FromMilliseconds(80) };
    readonly nint hedef;
    bool bitti, acildi;
    long son = Environment.TickCount64;

    /// <param name="yer">Ekrandaki piksel yeri.</param>
    public PanoPenceresi(nint hedef, Point yer)
    {
        this.hedef = hedef;
        var kutu = new TextBox { BorderThickness = new(0) };
        (Title, Content, Width, Height, Opacity) = ("Pano geçmişi", kutu, 24, 24, .01);
        (WindowStyle, AllowsTransparency, Background, ResizeMode) = (WindowStyle.None, true, Brushes.Transparent, ResizeMode.NoResize);
        (ShowInTaskbar, Topmost, WindowStartupLocation) = (false, true, WindowStartupLocation.Manual);
        SourceInitialized += (_, _) => Win.SetWindowPos(new WindowInteropHelper(this).Handle, 0, (int)yer.X, (int)yer.Y, 0, 0, Win.BoyDegistirme | Win.SiraDegistirme);
        ContentRendered += (_, _) =>
        {
            Activate();
            kutu.Focus();
            Araclar.TusGonder([Araclar.Win, Araclar.V]);
            bak.Start();
        };
        // Seçilen şeyi Windows Ctrl+V ile gönderir; geçmişin emoji bölümünden seçilen ise yazı olarak gelir
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.V || Keyboard.Modifiers != ModifierKeys.Control) return;
            e.Handled = true;
            Bitir(() => Yazici.PanodanYapistir(hedef));
        };
        kutu.TextChanged += (_, _) => { var metin = kutu.Text; Bitir(() => Yazici.Yaz(hedef, metin)); };
        Deactivated += (_, _) => Bitir(null);
        bak.Tick += (_, _) => Bak();
        Closed += (_, _) => bak.Stop();
    }

    void Bak()
    {
        var simdi = Environment.TickCount64;
        nint p = 0;
        while ((p = FindWindowExW(0, p, "Shell_LightDismissOverlay", null)) != 0 && !Win.IsWindowVisible(p)) { }
        if (p != 0) (acildi, son) = (true, simdi);
        // Seçilen, geçmiş kapandıktan az sonra gelir. Hiç açılmadıysa da beklemede kalma.
        else if (simdi - son > (acildi ? 500 : 2500)) Bitir(() => { Win.SetForegroundWindow(hedef); return Task.FromResult(true); });
    }

    async void Bitir(Func<Task<bool>>? sonra)
    {
        if (bitti) return;
        bitti = true;
        try { if (sonra is not null && hedef != 0) await sonra(); }
        catch (Exception h) { Kayit.Yaz("panodan yapıştırılamadı", h); }
        Close();
    }
}
