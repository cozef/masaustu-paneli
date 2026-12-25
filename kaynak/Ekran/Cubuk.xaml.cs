using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Shapes;
using System.Windows.Threading;
using MasaustuPaneli.Cekirdek;
using MasaustuPaneli.Moduller;

namespace MasaustuPaneli.Ekran;

internal sealed partial class Cubuk : Window
{
    readonly Ayarlar ayarlar;
    readonly ModulListesi moduller;
    readonly DispatcherTimer zaman = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(2) };
    readonly Win.OlayIsleyici onDegisti; // Windows bunu saklar; silinmesin diye alanda durur
    nint pencere, kanca;

    public Cubuk(Ayarlar ayarlar, ModulListesi moduller)
    {
        (this.ayarlar, this.moduller) = (ayarlar, moduller);
        InitializeComponent();
        var sira = 0;
        foreach (var g in moduller.Gorunusler)
        {
            if (sira++ is 0 or 3) Sira.Children.Add(new Rectangle { Width = 1, Height = 32, Margin = new Thickness(6, 0, 6, 0), Fill = Renkler.Ayrac });
            Sira.Children.Add(g);
        }
        UstteSecenegi.IsChecked = Topmost = ayarlar.HepUstte;
        onDegisti = (_, _, _, _, _, _, _) => TamEkranaBak();
        zaman.Tick += (_, _) => Yenile();
        // Pencere ancak ilk çizimden sonra yerleştirilebilir; o ana kadar görünmez durur.
        ContentRendered += (_, _) => { Yerlestir(); Opacity = 1; Yenile(); zaman.Start(); };
        SizeChanged += (_, _) => { if (IsLoaded) Yerlestir(); };
        DpiChanged += (_, _) => Dispatcher.BeginInvoke(Yerlestir);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        pencere = new WindowInteropHelper(this).Handle;
        // Alt+Tab'da görünmesin, tıklanınca çalıştığın pencerenin önüne geçmesin.
        Win.SetWindowLongPtr(pencere, -20, Win.GetWindowLongPtr(pencere, -20) | 0x80 | 0x08000000);
        HwndSource.FromHwnd(pencere)!.AddHook(Mesaj);
        kanca = Win.SetWinEventHook(3, 3, 0, onDegisti, 0, 0, 0);
    }

    nint Mesaj(nint p, int mesaj, nint w, nint l, ref bool bitti)
    {
        // Ekran takıldı, çıkarıldı veya görev çubuğu değişti
        if (mesaj is 0x007E or 0x001A) Dispatcher.BeginInvoke(Yerlestir, DispatcherPriority.Background);
        return 0;
    }

    async void Yenile()
    {
        TamEkranaBak();
        if (IsVisible) await moduller.Yenile();
    }

    void TamEkranaBak()
    {
        var gizle = TamEkran.Var(pencere);
        if (gizle && IsVisible) Hide();
        else if (!gizle && !IsVisible) { Show(); Yenile(); }
    }

    void Yerlestir()
    {
        if (pencere == 0 || !Win.GetWindowRect(pencere, out var c)) return;
        var ekranlar = Win.Ekranlar();
        if (ekranlar.Count == 0) return;
        var e = ekranlar.Find(x => x.Ad == ayarlar.Ekran);
        if (e.Boyut == 0) e = ekranlar.Find(x => x.Ana);
        if (e.Boyut == 0) e = ekranlar[0];
        var (x, y) = Yerlesim.Yer(e.Calisma, c.En, c.Boy, ayarlar.OranX, ayarlar.OranY);
        if (x != c.Sol || y != c.Ust) Win.SetWindowPos(pencere, 0, x, y, 0, 0, Win.BoyDegistirme | Win.SiraDegistirme | Win.Etkinlestirme);
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        Win.GetWindowRect(pencere, out var once);
        DragMove();
        if (!Win.GetWindowRect(pencere, out var c) || (c.Sol == once.Sol && c.Ust == once.Ust)) return;
        if (Win.Ekran(Win.MonitorFromWindow(pencere, 2)) is not { } b) return;
        ayarlar.Ekran = b.Ad;
        (ayarlar.OranX, ayarlar.OranY) = Yerlesim.Oran(b.Calisma, c);
        ayarlar.Yaz(Ayarlar.Klasor);
        Yerlestir();
    }

    void UstteDegisti(object s, RoutedEventArgs e)
    {
        ayarlar.HepUstte = Topmost = UstteSecenegi.IsChecked;
        ayarlar.Yaz(Ayarlar.Klasor);
    }

    void OrtayaAl(object s, RoutedEventArgs e)
    {
        var ilk = new Ayarlar();
        (ayarlar.OranX, ayarlar.OranY) = (ilk.OranX, ilk.OranY);
        ayarlar.Yaz(Ayarlar.Klasor);
        Yerlestir();
    }

    void Kapat(object s, RoutedEventArgs e) => Close();

    protected override void OnClosed(EventArgs e)
    {
        zaman.Stop();
        if (kanca != 0) Win.UnhookWinEvent(kanca);
        base.OnClosed(e);
        Application.Current.Shutdown();
    }
}
