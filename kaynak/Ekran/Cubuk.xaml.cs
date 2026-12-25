using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using MasaustuPaneli.Cekirdek;
using MasaustuPaneli.Moduller;
using MasaustuPaneli.Moduller.Araclar;
using MasaustuPaneli.Moduller.Kategoriler;
using MasaustuPaneli.Moduller.SonDosyalar;

namespace MasaustuPaneli.Ekran;

/// <summary>Üç hâli var: küçük gösterge, üstüne gelince kategoriler, tıklayınca panel.</summary>
internal sealed partial class Cubuk : Window, IPanelEvi
{
    const double Buyukluk = 1.12; // her şey bu oranda büyür
    const double PanelBoyu = 392;

    readonly Ayarlar ayarlar;
    readonly ModulListesi moduller;
    readonly KategoriSeridi serit;
    readonly SonDosyalarSeridi sonDosyalar;
    readonly AracDugmeleri araclar;
    readonly DispatcherTimer zaman = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(2) };
    readonly DispatcherTimer genislet = new() { Interval = TimeSpan.FromMilliseconds(200) }, daralt = new() { Interval = TimeSpan.FromMilliseconds(100) },
        bosalt = new(DispatcherPriority.ApplicationIdle) { Interval = TimeSpan.FromSeconds(4) };
    readonly Win.OlayIsleyici onDegisti; // Windows bunu saklar; silinmesin diye alanda durur
    nint pencere, kanca, onceki;
    bool yerlesti, tasiniyor, yukari;
    long sonIceride, acilmasin; // milisaniye
    Point? basilan;
    int tutan;
    object? sahip;

    public Cubuk(Ayarlar ayarlar, ModulListesi moduller)
    {
        (this.ayarlar, this.moduller) = (ayarlar, moduller);
        InitializeComponent();
        Govde.LayoutTransform = new ScaleTransform(Buyukluk, Buyukluk);
        serit = new KategoriSeridi(this);
        Gizli.Children.Add(Ayrac());
        Gizli.Children.Add(serit);
        Gizli.Children.Add(Ayrac());
        Gizli.Children.Add(sonDosyalar = new SonDosyalarSeridi(this));
        araclar = new AracDugmeleri(this);
        Gizli.Children.Add(araclar.Cubukta);
        AracYeri.Child = araclar.Altta;
        var sira = 0;
        foreach (var g in moduller.Gorunusler)
        {
            if (sira++ is 0 or 3) Sira.Children.Add(Ayrac());
            Sira.Children.Add(g);
        }
        UstteSecenegi.IsChecked = Topmost = ayarlar.HepUstte;

        onDegisti = (_, _, _, _, _, _, _) => TamEkranaBak();
        zaman.Tick += (_, _) => Yenile();
        genislet.Tick += (_, _) => { genislet.Stop(); if (!tasiniyor && Simdi >= acilmasin && FareIceride(0)) Genislet(); };
        // Açıkken farenin yerine bakılır; ancak kesintisiz bir süre dışarıda kalınca küçülür. Kenarda titreyen fare açıp kapatmaz.
        daralt.Tick += (_, _) =>
        {
            if (!Genis) { daralt.Stop(); return; }
            if (sahip is not null || tutan > 0 || tasiniyor || FareIceride(KenarPayi)) sonIceride = Simdi;
            else if (Simdi - sonIceride >= KapanmaSuresi) Daralt();
        };
        // Panel kapandıktan sonra resimlerin ve simgelerin belleği Windows'a geri verilir.
        bosalt.Tick += (_, _) => { bosalt.Stop(); if (sahip is null) BellegiBosalt(); };
        MouseEnter += (_, _) => genislet.Start();
        MouseLeave += (_, _) => genislet.Stop();
        ContextMenuOpening += (_, _) => tutan++;
        ContextMenuClosing += (_, _) => { tutan = Math.Max(0, tutan - 1); sonIceride = Simdi; };
        Deactivated += (_, _) => Dispatcher.BeginInvoke(() => { if (tutan == 0 && !IsActive) PanelKapat(); });
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape && sahip is not null) { PanelKapat(); e.Handled = true; } };

        // Dışarıdan bir şey sürüklenince kategoriler çıkar; kategori dışına bırakılan alınmaz.
        PreviewDragEnter += (_, _) => Genislet();
        PreviewDragOver += (_, _) => sonIceride = Simdi;
        DragOver += (_, e) => { e.Effects = DragDropEffects.None; e.Handled = true; };
        Drop += (_, e) => { e.Effects = DragDropEffects.None; e.Handled = true; };

        Sira.SizeChanged += (_, _) => Icerik.Width = Math.Max(660, Sira.ActualWidth + 24);
        // Pencere ancak ilk çizimden sonra yerleştirilebilir; o ana kadar görünmez durur.
        ContentRendered += (_, _) => { yerlesti = true; Yerlestir(); Opacity = 1; Yenile(); zaman.Start(); };
        SizeChanged += (_, _) => Yerlestir();
        DpiChanged += (_, _) => Dispatcher.BeginInvoke(Yerlestir);
    }

    /// <summary>Resimlerin asıl belleği .NET'in dışındadır ve ancak ikinci geçişte bırakılır.</summary>
    static void BellegiBosalt()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect(2, GCCollectionMode.Aggressive, true, true);
    }

    const int KapanmaSuresi = 700, KenarPayi = 14;
    static long Simdi => Environment.TickCount64;

    /// <summary>Testler kullanıcının faresine dokunmadan denesin diye değiştirilebilir.</summary>
    public Func<(int X, int Y)> FareYeri { get; set; } = () => { Win.GetCursorPos(out var n); return (n.X, n.Y); };

    /// <summary>WPF'in IsMouseOver'ı pencere boyu değişirken bir an yanılabilir; bu yüzden yer Windows'a sorulur.</summary>
    bool FareIceride(double pay)
    {
        if (!IsVisible || !Win.GetWindowRect(pencere, out var c)) return false;
        var (x, y) = FareYeri();
        var p = (int)(pay * VisualTreeHelper.GetDpi(this).DpiScaleX);
        return x >= c.Sol - p && x < c.Sag + p && y >= c.Ust - p && y < c.Alt + p;
    }

    static Rectangle Ayrac()
    {
        var r = new Rectangle { Width = 1, Height = 32, Margin = new Thickness(6, 0, 6, 0) };
        r.SetResourceReference(Shape.FillProperty, "Ayrac");
        return r;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        pencere = new WindowInteropHelper(this).Handle;
        Win.SetWindowLongPtr(pencere, -20, Win.GetWindowLongPtr(pencere, -20) | 0x80); // Alt+Tab'da görünmesin
        OneGecebilir(false);
        HwndSource.FromHwnd(pencere)!.AddHook(Mesaj);
        kanca = Win.SetWinEventHook(3, 3, 0, onDegisti, 0, 0, 0);
    }

    /// <summary>Panel kapalıyken çubuğa dokunmak çalıştığın pencereyi arkaya atmaz; açıkken yazı yazılabilsin diye öne geçer.</summary>
    void OneGecebilir(bool evet)
    {
        const nint OneGecmez = 0x08000000;
        var b = Win.GetWindowLongPtr(pencere, -20);
        Win.SetWindowLongPtr(pencere, -20, evet ? b & ~OneGecmez : b | OneGecmez);
    }

    nint Mesaj(nint p, int mesaj, nint w, nint l, ref bool bitti)
    {
        // Ekran takıldı, çıkarıldı veya görev çubuğu değişti
        if (mesaj is 0x007E or 0x001A) Dispatcher.BeginInvoke(Yerlestir, DispatcherPriority.Background);
        // Boy değişirken yer de aynı anda değişsin; yoksa çubuk bir an kayar.
        else if (mesaj == 0x0046 && yerlesti && !tasiniyor)
        {
            var y = Marshal.PtrToStructure<Win.PencereYeri>(l);
            if ((y.Bayrak & Win.BoyDegistirme) == 0 && Hedef(y.En, y.Boy) is var (x, u))
            {
                (y.X, y.Y) = (x, u);
                y.Bayrak &= ~Win.YerDegistirme;
                Marshal.StructureToPtr(y, l, false);
            }
        }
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
        if (gizle && IsVisible) { PanelKapat(); Hide(); }
        else if (!gizle && !IsVisible) { Show(); Yenile(); }
    }

    // ---- Yer ----

    Win.EkranBilgisi? Ekranim()
    {
        var ekranlar = Win.Ekranlar();
        if (ekranlar.Count == 0) return null;
        var e = ekranlar.Find(x => x.Ad == ayarlar.Ekran);
        if (e.Boyut == 0) e = ekranlar.Find(x => x.Ana);
        return e.Boyut == 0 ? ekranlar[0] : e;
    }

    int PanelPikseli => sahip is null ? 0 : (int)Math.Round(Icerik.Height * Buyukluk * VisualTreeHelper.GetDpi(this).DpiScaleY);

    (int, int)? Hedef(int en, int boy) => Ekranim() is { } e
        ? Yerlesim.PanelleYer(e.Calisma, en, boy, Math.Min(PanelPikseli, boy), yukari, ayarlar.OranX, ayarlar.OranY) : null;

    void Yerlestir()
    {
        if (!yerlesti || tasiniyor || !Win.GetWindowRect(pencere, out var c) || Hedef(c.En, c.Boy) is not var (x, y)) return;
        if (x != c.Sol || y != c.Ust) Win.SetWindowPos(pencere, 0, x, y, 0, 0, Win.BoyDegistirme | Win.SiraDegistirme | Win.Etkinlestirme);
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        basilan = e.GetPosition(this);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (e.LeftButton != MouseButtonState.Pressed) { basilan = null; return; }
        if (basilan is not { } b || (e.GetPosition(this) - b).Length < 5) return;
        basilan = null;
        Tasi(DragMove);
    }

    /// <summary>
    /// Taşınan hep küçük hâldir. Açık çubuk ekranı neredeyse kaplar; onu biraz çekmek küçük hâli ekranın öbür ucuna atardı.
    /// </summary>
    public void Tasi(Action surukle)
    {
        tasiniyor = true;
        try
        {
            PanelKapat();
            if (Genis && Win.GetWindowRect(pencere, out var g))
            {
                var (fx, fy) = FareYeri();
                var oran = Math.Clamp((fx - g.Sol) / (double)Math.Max(1, g.En), .1, .9);
                Daralt();
                UpdateLayout();
                Win.GetWindowRect(pencere, out var k);
                Win.SetWindowPos(pencere, 0, fx - (int)(k.En * oran), fy - Math.Clamp(fy - g.Ust, 8, Math.Max(8, k.Boy - 8)), 0, 0, Win.BoyDegistirme | Win.SiraDegistirme | Win.Etkinlestirme);
            }
            surukle();
        }
        finally { tasiniyor = false; }
        if (!Win.GetWindowRect(pencere, out var c) || Win.Ekran(Win.MonitorFromWindow(pencere, 2)) is not { } b) return;
        ayarlar.Ekran = b.Ad;
        (ayarlar.OranX, ayarlar.OranY) = Yerlesim.Oran(b.Calisma, c);
        Kaydet();
        Yerlestir();
        genislet.Start();
    }

    // ---- Üç hâl ----

    public bool Genis => Gizli.Visibility == Visibility.Visible;

    public void Genislet()
    {
        if (Genis) return;
        if (Ekranim() is { } e) Sigdir(e.Calisma.En / VisualTreeHelper.GetDpi(this).DpiScaleX / Buyukluk - Sira.ActualWidth - 40);
        Gizli.Visibility = Visibility.Visible;
        sonIceride = Simdi;
        daralt.Start();
    }

    /// <summary>Dar ekranda bütün büyük düğmeler birlikte biraz daralır; yine sığmazsa kategoriler ikinci sıraya geçer.</summary>
    void Sigdir(double yer)
    {
        const double Kucukler = 46 + 76 + 26; // ara, iki araç, ayraçlar
        var sayi = Math.Max(1, ayarlar.Kategoriler.Count + sonDosyalar.Children.Count);
        var en = Math.Clamp(Math.Floor((yer - Kucukler) / sayi), 62, Parca.DugmeEni);
        foreach (Button d in sonDosyalar.Children) d.Width = en;
        serit.Sigdir(en, yer - 76 - 26 - en * sonDosyalar.Children.Count);
    }

    void Daralt() { daralt.Stop(); Gizli.Visibility = Visibility.Collapsed; }

    public object? AcikSahip => sahip;
    public event Action? SahipDegisti;
    public Ayarlar Ayarlar => ayarlar;

    public void PanelAc(object kim, FrameworkElement icerik)
    {
        Genislet();
        Bildir("");
        if (sahip is null)
        {
            Icerik.Height = PanelBoyu;
            if (Ekranim() is { } e && Win.GetWindowRect(pencere, out var c))
            {
                var k = Buyukluk * VisualTreeHelper.GetDpi(this).DpiScaleY;
                Icerik.Height = Math.Min(PanelBoyu, Math.Max(160, (e.Calisma.Boy - c.Boy) / k - 4));
                yukari = Yerlesim.YukariAc(e.Calisma, c, (int)(Icerik.Height * k));
            }
            DockPanel.SetDock(Sira, yukari ? Dock.Bottom : Dock.Top);
            Icerik.BorderThickness = yukari ? new(0, 0, 0, 1) : new(0, 1, 0, 0);
            OneGecebilir(true);
            onceki = Win.GetForegroundWindow();
        }
        sahip = kim;
        SayfayiBirak();
        Yer.Content = icerik;
        Icerik.Visibility = Visibility.Visible;
        SahipDegisti?.Invoke();
        Activate();
    }

    /// <summary>Eski sayfanın içini boşaltır; WPF sayfanın bir ucunu tutsa bile resimler bellekte kalmaz.</summary>
    void SayfayiBirak()
    {
        var eski = Yer.Content as Panel;
        Yer.Content = null;
        foreach (var k in eski?.Children.OfType<ScrollViewer>().ToList() ?? [])
        {
            (k.Content as Panel)?.Children.Clear();
            k.Content = null;
        }
    }

    public void PanelKapat()
    {
        if (sahip is null) return;
        sahip = null;
        SayfayiBirak();
        FocusManager.SetFocusedElement(this, null);
        Keyboard.ClearFocus();
        Icerik.Visibility = Visibility.Collapsed;
        yukari = false;
        DockPanel.SetDock(Sira, Dock.Top);
        SahipDegisti?.Invoke();
        bosalt.Stop(); bosalt.Start();
        OneGecebilir(false);
        sonIceride = Simdi;
    }

    public async void OncekineGec(Action sonra)
    {
        var hedef = sahip is null ? 0 : onceki; // panel kapalıysa öndeki pencere zaten yerinde
        PanelKapat();
        acilmasin = Simdi + 1500;
        Daralt(); // ekran resminde yer kaplamasın
        if (hedef != 0 && hedef != pencere) Win.SetForegroundWindow(hedef);
        await Task.Delay(220);
        sonra();
    }

    public void Kaydet()
    {
        if (!ayarlar.Yaz(Ayarlar.Klasor)) Bildir("Değişiklik kaydedilemedi. Disk dolu veya dosya kilitli olabilir.");
    }

    public void Bildir(string yazi)
    {
        Bildirim.Text = yazi;
        Bildirim.Visibility = yazi.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    public IDisposable Tut() => new Tutma(this);

    sealed class Tutma : IDisposable
    {
        readonly Cubuk c;
        bool birakildi;
        public Tutma(Cubuk c) { this.c = c; c.tutan++; }
        public void Dispose() { if (birakildi) return; birakildi = true; c.tutan = Math.Max(0, c.tutan - 1); c.sonIceride = Simdi; }
    }

    // ---- Sağ tık menüsü ----

    void AyarAc(object s, RoutedEventArgs e) => serit.AyarAc();

    void UstteDegisti(object s, RoutedEventArgs e)
    {
        ayarlar.HepUstte = Topmost = UstteSecenegi.IsChecked;
        Kaydet();
    }

    void OrtayaAl(object s, RoutedEventArgs e)
    {
        var ilk = new Ayarlar();
        (ayarlar.OranX, ayarlar.OranY) = (ilk.OranX, ilk.OranY);
        Kaydet();
        Yerlestir();
    }

    void Kapat(object s, RoutedEventArgs e) => Close();

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        PanelKapat(); // yazılmakta olan not kaydedilsin
    }

    public AracDugmeleri AracDugmeleri => araclar;

    protected override void OnClosed(EventArgs e)
    {
        zaman.Stop(); genislet.Stop(); daralt.Stop(); bosalt.Stop();
        if (kanca != 0) Win.UnhookWinEvent(kanca);
        base.OnClosed(e);
        Application.Current?.Shutdown();
    }
}
