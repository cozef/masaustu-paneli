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
using MasaustuPaneli.Moduller.Emoji;
using MasaustuPaneli.Moduller.Araclar;
using MasaustuPaneli.Moduller.Kategoriler;
using MasaustuPaneli.Moduller.Masaustu;
using MasaustuPaneli.Moduller.Menu;
using MasaustuPaneli.Moduller.Raf;
using MasaustuPaneli.Moduller.SonDosyalar;

namespace MasaustuPaneli.Ekran;

/// <summary>Üç hâli var: küçük gösterge, üstüne gelince kategoriler, tıklayınca panel.</summary>
internal sealed partial class Cubuk : Window, IPanelEvi
{
    const double Buyukluk = 1.12; // her şey bu oranda büyür
    const double PanelBoyu = 392, DikPanelEni = 800;

    readonly Ayarlar ayarlar;
    readonly ModulListesi moduller;
    readonly KategoriSeridi serit;
    readonly SonDosyalarSeridi sonDosyalar;
    readonly RafSeridi raf;
    readonly AracDugmeleri araclar;
    readonly KareMenu kare;
    readonly MasaustuSayfasi masaustu;
    readonly DispatcherTimer zaman = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(2) };
    readonly DispatcherTimer genislet = new() { Interval = TimeSpan.FromMilliseconds(200) }, daralt = new() { Interval = TimeSpan.FromMilliseconds(100) },
        kenar = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(120) },
        bosalt = new(DispatcherPriority.ApplicationIdle) { Interval = TimeSpan.FromSeconds(4) };
    readonly Win.OlayIsleyici onDegisti; // Windows bunu saklar; silinmesin diye alanda durur
    nint pencere, kanca, onceki;
    readonly List<Rectangle> ayraclar = [];
    readonly Rectangle olcerAyraci; // göstergelerin önündeki çizgi, onlarla birlikte gizlenir
    readonly StackPanel olcerler = new() { Name = "Olcerler" }; // CPU, RAM, GPU
    double olcek = Buyukluk;
    bool yerlesti, tasiniyor, ters, dik; // ters: panel yukarı veya sola açılır; dik: çubuk dikey
    long sonIceride, acilmasin, kenarda; // milisaniye
    Point? basilan;
    int tutan;
    bool kenardanAyrilsin, kucukOnde; // kucukOnde: kenarda karelerin üstünde beklendi, çubuk büyümeden öne geldi
    ContextMenu? acikMenu;
    bool Tutuluyor => tutan > 0 || acikMenu is { IsOpen: true };
    object? sahip;

    public Cubuk(Ayarlar ayarlar, ModulListesi moduller)
    {
        (this.ayarlar, this.moduller) = (ayarlar, moduller);
        InitializeComponent();
        serit = new KategoriSeridi(this);
        Gizli.Children.Add(Ayrac());
        Gizli.Children.Add(serit);
        Gizli.Children.Add(Ayrac());
        Gizli.Children.Add(sonDosyalar = new SonDosyalarSeridi(this));
        Gizli.Children.Add(raf = new RafSeridi(this));
        araclar = new AracDugmeleri(this, serit.AramaAc);
        Gizli.Children.Add(araclar.Kutu);
        AracYeri.Child = araclar.Altta;
        masaustu = new MasaustuSayfasi(this, serit);
        kare = new KareMenu(this, Govde, serit, masaustu);
        masaustu.YeniSayisi += n =>
        {
            YeniSayi.Visibility = n > 0 ? Visibility.Visible : Visibility.Collapsed;
            ((TextBlock)YeniSayi.Child).Text = n > 99 ? "99+" : $"{n}";
            System.Windows.Automation.AutomationProperties.SetName(Kareler, n > 0 ? $"Menü, masaüstünde {n} yeni" : "Menü");
        };
        MenuyuKur();
        Sira.Children.Add(olcerAyraci = Ayrac());
        foreach (var g in moduller.Gorunusler(true)) olcerler.Children.Add(g);
        olcerler.Children.Add(Ayrac());
        Sira.Children.Add(olcerler);
        foreach (var g in moduller.Gorunusler(false)) Sira.Children.Add(g);
        Topmost = ayarlar.HepUstte;

        onDegisti = (_, _, _, _, _, _, _) => TamEkranaBak();
        zaman.Tick += (_, _) => Yenile();
        genislet.Tick += (_, _) =>
        {
            // Karelerin üstünde beklenir; fare oradan göstergelere geçince büyür.
            if (!Genis && !tasiniyor && Simdi >= acilmasin && FareIceride(0) && (kare.Acik || KarelerUstunde())) return;
            genislet.Stop();
            if (!tasiniyor && Simdi >= acilmasin && FareIceride(0)) Genislet();
        };
        // Açıkken farenin yerine bakılır; ancak kesintisiz bir süre dışarıda kalınca küçülür. Kenarda titreyen fare açıp kapatmaz.
        daralt.Tick += (_, _) =>
        {
            if (!Genis) { daralt.Stop(); return; }
            if (sahip is not null || kare.Acik || Tutuluyor || tasiniyor || FareIceride(KenarPayi)) sonIceride = Simdi;
            else if (Simdi - sonIceride >= KapanmaSuresi) Daralt();
        };
        // Panel kapandıktan sonra resimlerin ve simgelerin belleği Windows'a geri verilir.
        bosalt.Tick += (_, _) => { bosalt.Stop(); if (sahip is null) BellegiBosalt(); };
        MouseEnter += (_, _) => genislet.Start();
        // Menünün açık olup olmadığı kendisine sorulur. "Kapandı" haberi beklenmez: menüden bir şey açılınca
        // sayfa o an kapanır, haber çubuğa hiç ulaşmaz ve çubuk açık kalırdı.
        EventManager.RegisterClassHandler(typeof(ContextMenu), ContextMenu.OpenedEvent, new RoutedEventHandler((m, _) => acikMenu = (ContextMenu)m));
        Deactivated += (_, _) => ArkadaKaldiysa();
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape && kare.Acik) { MenuKapat(true); e.Handled = true; } else if (e.Key == Key.Escape && sahip is not null && !TusDinleniyor) { GeriDon(); e.Handled = true; } };

        // Dışarıdan bir şey sürüklenince kategoriler çıkar; kategori dışına bırakılan rafa konur.
        PreviewDragEnter += (_, _) => { if (!kare.Acik && !KarelerUstunde()) Genislet(); };
        PreviewDragOver += (_, _) => sonIceride = Simdi;
        DragOver += (_, e) => { e.Effects = RafSeridi.Etki(e); raf.Isik(e.Effects != DragDropEffects.None); e.Handled = true; };
        PreviewDragLeave += (_, _) => raf.Isik(false);
        PreviewDrop += (_, _) => raf.Isik(false);
        Drop += (_, e) =>
        {
            e.Effects = RafSeridi.Etki(e);
            e.Handled = true;
            if (e.Effects == DragDropEffects.None) return;
            var gelen = Kabuk.VeridenOku(e.Data);
            Dispatcher.BeginInvoke(DispatcherPriority.Background, () => raf.Koy(gelen)); // sürükleyen program beklemesin
        };

        Sira.SizeChanged += (_, _) => PanelEni();
        kenar.Tick += (_, _) => KenaraBak();
        // Pencere ancak ilk çizimden sonra yerleştirilebilir; o ana kadar görünmez durur.
        ContentRendered += (_, _) => { yerlesti = true; CubuguKur(); Yerlestir(); Opacity = 1; Yenile(); zaman.Start(); SirayaGec(); masaustu.Izle(); bosalt.Start(); };
        SizeChanged += (_, _) => Yerlestir();
        DpiChanged += (_, _) => Dispatcher.BeginInvoke(() => { CubuguKur(); Yerlestir(); });
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool HeapSetInformation(nint yigin, int ne, ref long bilgi, nint boy);

    /// <summary>Resimlerin asıl belleği .NET'in dışındadır ve ancak ikinci geçişte bırakılır.</summary>
    static void BellegiBosalt()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect(2, GCCollectionMode.Aggressive, true, true);
        // Windows'un çizim ve yazı tipi için ayırdığı, artık boş duran bellek de geri verilsin
        var bilgi = 1L; // sürüm 1, bayrak yok
        HeapSetInformation(0, 3, ref bilgi, 8);
    }

    const int KapanmaSuresi = 700, KenarPayi = 14;
    static long Simdi => Environment.TickCount64;

    /// <summary>Testler kullanıcının faresine dokunmadan denesin diye değiştirilebilir.</summary>
    public Func<(int X, int Y)> FareYeri { get; set; } = () => { Win.GetCursorPos(out var n); return (n.X, n.Y); };

    public Func<bool> FareBasili { get; set; } = () => Win.GetAsyncKeyState(1) < 0;

    /// <summary>WPF'in IsMouseOver'ı pencere boyu değişirken bir an yanılabilir; bu yüzden yer Windows'a sorulur.</summary>
    bool FareIceride(double pay)
    {
        if (!IsVisible || !Win.GetWindowRect(pencere, out var c)) return false;
        var (x, y) = FareYeri();
        var p = (int)(pay * VisualTreeHelper.GetDpi(this).DpiScaleX);
        return x >= c.Sol - p && x < c.Sag + p && y >= c.Ust - p && y < c.Alt + p;
    }

    Rectangle Ayrac()
    {
        var r = new Rectangle { Width = 1, Height = 32, Margin = new Thickness(6, 0, 6, 0) };
        r.SetResourceReference(Shape.FillProperty, "CubukCizgisi");
        ayraclar.Add(r);
        return r;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        pencere = new WindowInteropHelper(this).Handle;
        Win.SetWindowLongPtr(pencere, -20, Win.GetWindowLongPtr(pencere, -20) | 0x80); // Alt+Tab'da görünmesin
        OneGecebilir(false);
        CubuguKur();
        HwndSource.FromHwnd(pencere)!.AddHook(Mesaj);
        KisayollariKur();
        if (Alinamayan.Count > 0) Kayit.Yaz("kısayol alınamadı, başka bir program kullanıyor", new InvalidOperationException(string.Join(", ", Alinamayan)));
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
        if (mesaj is 0x007E or 0x001A) Dispatcher.BeginInvoke(() => { CubuguKur(); Yerlestir(); }, DispatcherPriority.Background);
        else if (mesaj == 0x0312 && w >= 1 && w <= kurulu.Count) // kısayol tuşu
        {
            kurulu[(int)w - 1].Is.Calistir();
            bitti = true;
        }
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

    // ---- Kısayol tuşları ----

    readonly List<(Kisayol Is, KisayolTusu Tus)> kurulu = []; // Windows'taki kimliği: sırası + 1
    bool tusDinleniyor, seciliSuruyor;

    public HashSet<KisayolTusu> Alinamayan { get; } = [];

    /// <summary>Ayarlarda yeni kısayol beklenirken eskiler bırakılır, Esc de paneli kapatmaz.</summary>
    public bool TusDinleniyor
    {
        get => tusDinleniyor;
        set { tusDinleniyor = value; KisayollariKur(); }
    }

    public IEnumerable<Kisayol> Kisayollar()
    {
        yield return new("Tarayıcıyı aç", Kisayol.Tarayici, () => ayarlar.TarayiciTusu, t => ayarlar.TarayiciTusu = t, () => TarayiciAc(""));
        yield return new("Panelde ara", Kisayol.Ara, () => ayarlar.AramaTusu, t => ayarlar.AramaTusu = t, () => SayfaAc(serit.AramaAcik, serit.AramaAc));
        yield return new("Seçili yazıyı ara", Kisayol.Secili, () => ayarlar.SeciliTusu, t => ayarlar.SeciliTusu = t, SeciliyiAra);
        yield return new("Emoji ve mesaj kartı", Kisayol.Emoji, () => ayarlar.EmojiTusu, t => ayarlar.EmojiTusu = t, EmojiAc);
        foreach (var m in ayarlar.Mesajlar) yield return new("Mesaj: " + SeciliYazi.Duzelt(m.Metin), m, () => m.Kisayol, t => m.Kisayol = t, () => MesajYaz(m));
        foreach (var k in ayarlar.Kategoriler) yield return Karttan(k, k.Ad, () => sahip == k, () => serit.KategoriAc(k));
        yield return Karttan(ayarlar.Renkler.IndirilenlerKarti, "İndirilenler", () => Equals(sahip, DosyaYeri.Indirilenler), () => sonDosyalar.Ac(DosyaYeri.Indirilenler));
        yield return Karttan(ayarlar.Renkler.EkranKarti, "Ekran resmi", () => Equals(sahip, DosyaYeri.EkranResimleri), () => sonDosyalar.Ac(DosyaYeri.EkranResimleri));
        yield return Karttan(ayarlar.Renkler.RafKarti, "Raf", () => raf.Acik, raf.Ac);
        foreach (var o in ayarlar.Kategoriler.Append(ayarlar.Menu).SelectMany(k => k.Ogeler))
            yield return new(o.Ad, o, () => o.Kisayol, t => o.Kisayol = t, () => { if (serit.Calistir(o) is { } hata) { OneGel(); Bildir(hata); } else if (Genis) Cekil(); });
    }

    Kisayol Karttan(Kart k, string ad, Func<bool> acik, Action ac) => new(ad, k, () => k.Kisayol, t => k.Kisayol = t, () => SayfaAc(acik(), ac));

    /// <summary>Aynı tuş ikinci basışta kapatır ve çalıştığın pencereye döner.</summary>
    void SayfaAc(bool acik, Action ac)
    {
        if (!IsVisible) return; // tam ekran oyun veya video varken çubuk gizlidir
        if (acik) { GeriDon(); return; }
        OneGel();
        ac();
    }

    void GeriDon()
    {
        var hedef = onceki;
        Cekil();
        if (hedef != 0) Win.SetForegroundWindow(hedef);
    }

    void TarayiciAc(string aranan)
    {
        if (Tarayicilar.AramayaGit(ayarlar.Tarayici, aranan) is { } hata) { OneGel(); serit.AyarAc(AyarBolumu.Tarayici); Bildir(hata); }
        else if (Genis) Cekil();
    }

    /// <summary>Seçili yazı yoksa boş arama çubuğu açılır.</summary>
    async void SeciliyiAra()
    {
        if (seciliSuruyor) return;
        seciliSuruyor = true;
        try
        {
            var yazi = SeciliYazi.Duzelt(await SeciliYazi.Oku());
            if (!yazi.Contains(' ') && Kabuk.Internet(yazi)) { if (Kabuk.Ac(new Oge { Ad = yazi, Yol = yazi }, ayarlar.Tarayici) is { } hata) { OneGel(); Bildir(hata); } }
            else TarayiciAc(yazi);
        }
        catch (Exception h) { Kayit.Yaz("seçili yazı aranamadı", h); }
        finally { seciliSuruyor = false; }
    }

    // ---- Emoji ve mesaj kartı ----

    void ArkadaKaldiysa() => Dispatcher.BeginInvoke(() => { if (Tutuluyor || IsActive) return; MenuKapat(); PanelKapat(); if (Genis && !FareIceride(0)) Daralt(); });

    /// <summary>Yazının gideceği pencere. Panel öndeyse ve not gibi yazı yazılan bir kutusunda değilse önceki pencere.</summary>
    nint YaziHedefi() => Win.GetForegroundWindow() is var o && o != pencere ? o : Keyboard.FocusedElement is TextBox { AcceptsReturn: true } ? pencere : onceki;

    EmojiKarti? emoji;
    long emojiKapandi;
    public EmojiKarti? EmojiKarti => emoji;

    public void EmojiAc()
    {
        if (emoji is not null) { emoji.GeriDon(); return; }
        if (!IsVisible || Simdi - emojiKapandi < 300) return; // açıkken düğmeye basınca kapanır, aynı tıklamayla yeniden açılmaz
        var hedef = YaziHedefi();
        var tut = hedef == pencere ? Tut() : null; // not veya ayar kutusuna yazılıyor: sayfa açık kalsın
        if (tut is null) if (Genis) Cekil(); else MenuKapat();
        emoji = new(this, hedef, Buyukluk) { FareYeri = () => FareYeri(), FareBasili = () => FareBasili() };
        emoji.Closed += (_, _) => { emoji = null; emojiKapandi = Simdi; if (tut is not null) { tut.Dispose(); ArkadaKaldiysa(); } bosalt.Stop(); bosalt.Start(); };
        emoji.AyarIstendi += () => { OneGel(); serit.AyarAc(AyarBolumu.Emoji); };
        emoji.Show();
    }

    async void MesajYaz(Mesaj m)
    {
        if (emoji is { Mesgul: true }) return;
        var hedef = emoji?.Hedef ?? YaziHedefi();
        emoji?.Close();
        try { await Yazici.Yaz(hedef, m.Metin); }
        catch (Exception h) { Kayit.Yaz("mesaj yazılamadı", h); }
    }

    /// <summary>Ayardaki bütün kısayolları Windows'a bildirir. Başka programın kullandıkları Alinamayan içinde kalır.</summary>
    void KisayollariKur()
    {
        if (pencere == 0) return;
        var yeni = tusDinleniyor ? [] : Kisayollar().Where(k => k.Oku() is not null).Select(k => (k, k.Oku()!)).ToList();
        if (Alinamayan.Count == 0 && yeni.Select(x => (x.k.Sahip, x.Item2)).SequenceEqual(kurulu.Select(x => (x.Is.Sahip, x.Tus)))) return;
        for (var i = 0; i < kurulu.Count; i++) KisayolTusu.Kaldir(pencere, i + 1);
        kurulu.Clear();
        Alinamayan.Clear();
        foreach (var (k, t) in yeni)
        {
            kurulu.Add((k, t));
            if (!t.Kur(pencere, kurulu.Count)) Alinamayan.Add(t);
        }
    }

    async void Yenile()
    {
        TamEkranaBak();
        if (IsVisible) await moduller.Yenile();
    }

    void TamEkranaBak()
    {
        var gizle = TamEkran.Var(pencere);
        if (gizle && IsVisible) { emoji?.Close(); MenuKapat(); PanelKapat(); Hide(); }
        else if (!gizle && !IsVisible) { Show(); SirayaGec(); Yenile(); }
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

    int PanelPikseli => sahip is null ? 0 : (int)Math.Round((dik ? Icerik.Width : Icerik.Height) * olcek * VisualTreeHelper.GetDpi(this).DpiScaleY);

    (int, int)? Hedef(int en, int boy)
    {
        if (Ekranim() is not { } e) return null;
        if (!dik) return Yerlesim.PanelleYer(e.Calisma, en, boy, Math.Min(PanelPikseli, boy), ters, ayarlar.OranX, ayarlar.OranY);
        var (y, x) = Yerlesim.PanelleYer(Yerlesim.Cevir(e.Calisma), boy, en, Math.Min(PanelPikseli, en), ters, ayarlar.OranY, ayarlar.OranX);
        return (x, y);
    }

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
        if (!ayarlar.YeriKilitli) Tasi(DragMove);
    }

    /// <summary>
    /// Taşınan hep küçük hâldir. Açık çubuk ekranı neredeyse kaplar; onu biraz çekmek küçük hâli ekranın öbür ucuna atardı.
    /// </summary>
    public void Tasi(Action surukle)
    {
        OneAl();
        MenuKapat();
        tasiniyor = true;
        try
        {
            PanelKapat();
            if (Genis && Win.GetWindowRect(pencere, out var g))
            {
                var (fx, fy) = FareYeri();
                var (ox, oy) = (Math.Clamp((fx - g.Sol) / (double)Math.Max(1, g.En), .1, .9), Math.Clamp((fy - g.Ust) / (double)Math.Max(1, g.Boy), .1, .9));
                Daralt();
                UpdateLayout();
                Win.GetWindowRect(pencere, out var k);
                Win.SetWindowPos(pencere, 0, fx - (int)(k.En * ox), fy - (int)(k.Boy * oy), 0, 0, Win.BoyDegistirme | Win.SiraDegistirme | Win.Etkinlestirme);
            }
            surukle();
            KenardanAyril();
        }
        finally { tasiniyor = false; }
        if (!Win.GetWindowRect(pencere, out var c) || Win.Ekran(Win.MonitorFromWindow(pencere, 2)) is not { } b) return;
        ayarlar.Ekran = b.Ad;
        (ayarlar.OranX, ayarlar.OranY) = Yerlesim.Oran(b.Calisma, c);
        KenaraOturt();
        CubuguKur(); // başka ekrana taşınmış olabilir
        Kaydet();
        Yerlestir();
        genislet.Start();
    }

    // ---- Kenara yapışma ----

    /// <summary>Yapışıkken kenar boyunca kaydırınca yapışık kalır; kenardan uzağa bırakılınca serbest olur ve yatay döner.</summary>
    void KenardanAyril()
    {
        if (ayarlar.Kenar is null || !Win.GetWindowRect(pencere, out var c) || Win.Ekran(Win.MonitorFromWindow(pencere, 2)) is not { } b) return;
        var a = b.Calisma;
        var uzak = ayarlar.Kenar switch { "Ust" => c.Ust - a.Ust, "Alt" => a.Alt - c.Alt, "Sol" => c.Sol - a.Sol, _ => a.Sag - c.Sag };
        if (uzak < 40 * VisualTreeHelper.GetDpi(this).DpiScaleX) return;
        ayarlar.Kenar = null;
        CubuguKur();
        UpdateLayout();
        if (!Win.GetWindowRect(pencere, out var y) || (y.En == c.En && y.Boy == c.Boy)) return;
        var (fx, fy) = FareYeri();
        Win.SetWindowPos(pencere, 0, fx - y.En / 2, fy - y.Boy / 2, 0, 0, Win.BoyDegistirme | Win.SiraDegistirme | Win.Etkinlestirme);
    }

    void KenaraOturt()
    {
        if (ayarlar.Kenar is "Ust" or "Alt") ayarlar.OranY = ayarlar.Kenar == "Ust" ? 0 : 1;
        else if (ayarlar.Kenar is "Sol" or "Sag") ayarlar.OranX = ayarlar.Kenar == "Sol" ? 0 : 1;
    }

    /// <summary>Çubuğu durduğu ekranın o kenarına, ortalayarak yapıştırır.</summary>
    public void Yapistir(string kenar, string? ekran = null)
    {
        MenuKapat();
        PanelKapat();
        ayarlar.Ekran = ekran ?? Ekranim()?.Ad;
        ayarlar.Kenar = kenar;
        ayarlar.Kilit = null; // yeni yerinde yeniden kilitli
        (ayarlar.OranX, ayarlar.OranY) = (.5, .5);
        KenaraOturt();
        CubuguKur();
        UpdateLayout();
        Yerlestir();
        Kaydet();
        sonIceride = Simdi;
    }

    // ---- Önde veya arkada durma ----

    const uint YerindeKal = Win.YerDegistirme | Win.BoyDegistirme | Win.Etkinlestirme;
    void OneAl() { if (!ayarlar.HepUstte) Win.SetWindowPos(pencere, -1, 0, 0, 0, 0, YerindeKal); }

    /// <summary>Küçükken "arkada dursun" seçiliyse bütün pencerelerin arkasına geçer ve kenar beklenir.</summary>
    void SirayaGec()
    {
        (kenarda, kucukOnde) = (0, false);
        if (ayarlar.HepUstte) { kenar.Stop(); return; }
        kenar.Start();
        if (Genis || tasiniyor) return;
        Win.SetWindowPos(pencere, -2, 0, 0, 0, 0, YerindeKal);
        Win.SetWindowPos(pencere, 1, 0, 0, 0, 0, YerindeKal);
    }

    void KenaraBak()
    {
        if (Genis) kucukOnde = false;
        if (kare.Acik) return;
        if (kucukOnde && !FareIceride(KenarPayi)) { SirayaGec(); return; }
        if (!yerlesti || !IsVisible || Genis || tasiniyor || Simdi < acilmasin || Ekranim() is not { } e || !Win.GetWindowRect(pencere, out var c)) { kenarda = 0; return; }
        var ((x, y), k) = (FareYeri(), VisualTreeHelper.GetDpi(this).DpiScaleX);
        if (!Yerlesim.KenardaMi(Yerlesim.EnYakinKenar(e.Calisma, c), e.Tamami, c, x, y, (int)(3 * k), (int)(12 * k), (int)(150 * k), Win.Ekranlar().Select(z => z.Tamami))) { kenarda = 0; kenardanAyrilsin = false; return; }
        if (kenardanAyrilsin) return;
        if (kenarda == 0) kenarda = Simdi;
        // Bir şey sürüklenirken daha uzun beklenir: pencereyi kenara yaslarken çubuk araya girmesin.
        if (Simdi - kenarda < (FareBasili() ? Math.Max(1500, ayarlar.KenarBekleme) : ayarlar.KenarBekleme)) return;
        if (KarelerUstunde()) { if (!kucukOnde) OneAl(); kucukOnde = true; Ates.Bak(); return; } // orası tıklanınca açılır
        Genislet();
        sonIceride = Simdi + 1200; // altta görev çubuğunu geçip çubuğa varacak kadar
    }

    public void OndeKalsin(bool evet)
    {
        ayarlar.HepUstte = Topmost = evet;
        SirayaGec();
        Kaydet();
    }

    /// <summary>Yapıştığı kenarda köşesiz, öbür yanda ayardaki kadar yuvarlak.</summary>
    public static CornerRadius Koseler(Ayarlar a)
    {
        var y = a.Kose;
        return (a.KenardaYuvarlak ? null : a.Kenar) switch { "Ust" => new(0, 0, y, y), "Alt" => new(y, y, 0, 0), "Sol" => new(0, y, y, 0), "Sag" => new(y, 0, 0, y), _ => new(y) };
    }

    /// <summary>
    /// Çubuğun yönünü ve boyunu kurar. Ekrana sığmazsa sırayla aralığı kısar, biraz küçültür, adları gizler, daha da küçültür.
    /// Açık ve kapalı hâl aynı ölçekte kalır; yoksa küçülen çubuk farenin altından kaçar.
    /// </summary>
    public void CubuguKur()
    {
        if (pencere == 0 || Ekranim() is not { } e) return;
        dik = ayarlar.Kenar is "Sol" or "Sag";
        var yon = dik ? Orientation.Vertical : Orientation.Horizontal;
        Sira.Orientation = Gizli.Orientation = olcerler.Orientation = serit.Orientation = sonDosyalar.Orientation = araclar.Cubukta.Orientation = yon;
        Sira.Margin = dik ? new(5, 12, 5, 12) : new(12, 5, 12, 5);
        Kareler.Margin = dik ? new(0, -5, 0, 0) : new(-5, 0, 0, 0);
        var kucuk = new[] { 32d, 36, 40, 42 }[ayarlar.Aralik];
        foreach (var d in serit.Children.OfType<Button>().Except(serit.Buyukler))
            (d.Width, d.Height, d.Padding, d.Margin, d.HorizontalAlignment) = (dik ? 42 : kucuk, dik ? kucuk : 42, new(2), new(0), HorizontalAlignment.Center);
        foreach (var d in araclar.Cubukta.Children.OfType<Button>()) (d.Width, d.Height, d.Padding) = (dik ? 38 : kucuk - 2, dik ? kucuk - 2 : 38, new(2));
        araclar.Kutu.Margin = dik ? new(0, 8, 0, 6) : new(8, 0, 8, 0);
        foreach (var r in ayraclar) (r.Width, r.Height, r.Margin) = dik ? (44, ayarlar.CizgiKalinligi, new Thickness(0, 6, 0, 6)) : (ayarlar.CizgiKalinligi, 32, new Thickness(6, 0, 6, 0));
        Govde.CornerRadius = Koseler(ayarlar);
        Cerceve.BorderThickness = new(ayarlar.CerceveKalinligi ?? 1);
        if (sahip is null) DockPanel.SetDock(Sira, dik ? Dock.Left : Dock.Top);

        var alan = (dik ? e.Calisma.Boy : e.Calisma.En) / VisualTreeHelper.GetDpi(this).DpiScaleX - 2;
        var genis = Genis;
        HaliGoster(true);
        serit.MaxWidth = serit.MaxHeight = double.PositiveInfinity;
        double Gereken(double bosluk, bool adlar)
        {
            foreach (var d in serit.Buyukler.Concat(sonDosyalar.Children.OfType<Button>())) Parca.Olcule(d, bosluk, adlar, dik);
            raf.Boyla(bosluk, adlar, dik);
            Olculsun(Sira);
            Sira.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            return (dik ? Sira.DesiredSize.Height : Sira.DesiredSize.Width) + 2;
        }
        var istenen = new[] { 0d, 5, 10, 16 }[ayarlar.Aralik];
        var gereken = 0d;
        bool Dene(bool adlar, double enAz)
        {
            for (var b = istenen; ; b = Math.Max(0, b - 4))
            {
                gereken = Gereken(b, adlar);
                if (gereken * Buyukluk <= alan) { olcek = Buyukluk; return true; }
                if (b == 0) break;
            }
            olcek = Math.Max(.7, alan / gereken);
            return olcek >= enAz;
        }
        if (!(ayarlar.Adlar && Dene(true, dik ? .88 : 1)) && !Dene(false, .7) || gereken * olcek > alan + 1)
        {
            // Çok fazla kategori: şerit ikinci sıraya geçer.
            var yer = alan / olcek - gereken + (dik ? serit.DesiredSize.Height : serit.DesiredSize.Width);
            if (dik) serit.MaxHeight = Math.Max(120, yer); else serit.MaxWidth = Math.Max(200, yer);
            Olculsun(Sira);
        }
        HaliGoster(genis);
        if (Govde.LayoutTransform is not ScaleTransform { ScaleX: var x } || x != olcek) Govde.LayoutTransform = new ScaleTransform(olcek, olcek);
    }

    static void Olculsun(DependencyObject o)
    {
        (o as UIElement)?.InvalidateMeasure();
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) Olculsun(VisualTreeHelper.GetChild(o, i));
    }

    const double EnAzPanelEni = 660;
    /// <summary>Yatayda sayfa hep çubuk kadar geniştir; çubuk daralınca o da daralır (yalnız içi sığmayacak kadar daralmaz).</summary>
    void PanelEni()
    {
        if (dik) return;
        Icerik.Width = Math.Max(EnAzPanelEni, Sira.ActualWidth + 24);
    }

    // ---- Üç hâl ----

    public bool Genis => Gizli.Visibility == Visibility.Visible;

    /// <summary>Küçükken göstergeler, büyükken kartlar. Göstergeler zaten hep küçük hâlde durduğu için büyüyünce yer kaplamaz.</summary>
    void HaliGoster(bool genis)
    {
        Gizli.Visibility = genis ? Visibility.Visible : Visibility.Collapsed;
        olcerAyraci.Visibility = olcerler.Visibility = genis && ayarlar.OlcerleriGizle ? Visibility.Collapsed : Visibility.Visible;
    }

    public void Genislet()
    {
        if (Genis) return;
        OneAl();
        HaliGoster(true);
        sonIceride = Simdi;
        daralt.Start();
    }

    /// <summary>Kullanıcı kısayola bastı: çubuk pencerelerin önüne gelir ve görülsün diye kısa süre açık durur.</summary>
    public void OneGel()
    {
        if (!IsVisible) return; // tam ekran oyun veya video varken rahatsız etmesin
        Win.SetWindowPos(pencere, -1, 0, 0, 0, 0, YerindeKal);
        Genislet();
        sonIceride = Simdi + 2000;
    }

    void Daralt() { daralt.Stop(); HaliGoster(false); SirayaGec(); }

    public object? AcikSahip => sahip;
    public event Action? SahipDegisti;
    public Ayarlar Ayarlar => ayarlar;

    public void PanelAc(object kim, FrameworkElement icerik, bool aracSirasi = true)
    {
        MenuKapat();
        AracYeri.Visibility = aracSirasi ? Visibility.Visible : Visibility.Collapsed;
        Genislet();
        Bildir("");
        if (sahip is null)
        {
            UpdateLayout();
            Icerik.Height = PanelBoyu;
            if (Ekranim() is { } e && Win.GetWindowRect(pencere, out var c))
            {
                var k = olcek * VisualTreeHelper.GetDpi(this).DpiScaleY;
                if (dik)
                {
                    Icerik.Width = Math.Min(DikPanelEni, Math.Max(300, (e.Calisma.En - c.En) / k - 4));
                    Icerik.Height = Math.Min(Math.Max(PanelBoyu, Sira.ActualHeight + 24), e.Calisma.Boy / k - 2);
                    ters = Yerlesim.YukariAc(Yerlesim.Cevir(e.Calisma), Yerlesim.Cevir(c), (int)(Icerik.Width * k));
                }
                else
                {
                    PanelEni();
                    Icerik.Height = Math.Min(PanelBoyu, Math.Max(160, (e.Calisma.Boy - c.Boy) / k - 4));
                    ters = Yerlesim.YukariAc(e.Calisma, c, (int)(Icerik.Height * k));
                }
            }
            DockPanel.SetDock(Sira, dik ? ters ? Dock.Right : Dock.Left : ters ? Dock.Bottom : Dock.Top);
            Icerik.BorderThickness = dik ? ters ? new(0, 0, 1, 0) : new(1, 0, 0, 0) : ters ? new(0, 0, 0, 1) : new(0, 1, 0, 0);
            OneGecebilir(true);
            OncekiniAl();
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
        ters = false;
        DockPanel.SetDock(Sira, dik ? Dock.Left : Dock.Top);
        SahipDegisti?.Invoke();
        bosalt.Stop(); bosalt.Start();
        OneGecebilir(false);
        sonIceride = Simdi;
    }

    public void Cekil()
    {
        MenuKapat();
        PanelKapat();
        acilmasin = Simdi + 1500;
        kenardanAyrilsin = true;
        Daralt();
    }

    public async void OncekineGec(Action sonra)
    {
        var hedef = Win.GetForegroundWindow() == pencere ? onceki : 0; // panel önde değilse kullanıcının penceresi zaten yerinde
        Cekil(); // ekran resminde yer kaplamasın
        if (hedef != 0) Win.SetForegroundWindow(hedef);
        await Task.Delay(220);
        sonra();
    }

    public event Action? Kaydedildi;
    public bool Kaydet()
    {
        KisayollariKur(); // kart veya program silinmiş olabilir
        var oldu = ayarlar.Yaz(Ayarlar.Klasor);
        if (!oldu) Bildir("Değişiklik kaydedilemedi. Disk dolu veya dosya kilitli olabilir.");
        Kaydedildi?.Invoke();
        return oldu;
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

    // ---- Kurdun menüsü ----

    readonly DispatcherTimer menuBak = new() { Interval = TimeSpan.FromMilliseconds(60) };
    public KareMenu KareMenu => kare;
    public MasaustuSayfasi Masaustu => masaustu;

    void MenuyuKur()
    {
        Point? ilk = null;
        Ates.Sursun = () => IsVisible && (Kareler.IsMouseOver || kare.Acik || kucukOnde && KarelerUstunde());
        Kareler.MouseEnter += (_, _) => Ates.Bak();
        Kareler.Click += (_, _) => { if (kare.Acik) MenuKapat(true); else MenuAc(); };
        // Kilit açıkken çubuk karelerinden tutulup da taşınabilsin
        Kareler.PreviewMouseLeftButtonDown += (_, e) => ilk = e.GetPosition(this);
        Kareler.PreviewMouseLeftButtonUp += (_, _) => ilk = null;
        Kareler.PreviewMouseMove += (_, e) =>
        {
            if (ilk is not { } i || e.LeftButton != MouseButtonState.Pressed || ayarlar.YeriKilitli || (e.GetPosition(this) - i).Length < 5) return;
            ilk = null;
            Kareler.ReleaseMouseCapture();
            Tasi(DragMove);
        };
        serit.BirakmaYeri(Kareler, ayarlar.Menu, null, Kareler);
        serit.MenuDegisti += MenuAc;
        kare.Secildi += is_ => { if (Genis) Cekil(); else MenuKapat(); is_(); };
        PreviewMouseDown += (_, _) => { if (kare.Acik && !Tutuluyor && !Kareler.IsMouseOver && !kare.Gorunus.IsMouseOver) MenuKapat(); };
        // Bırakmadan sonra Windows öne geçmemize izin vermeyebilir; o zaman başka yere tıklandığı buradan anlaşılır.
        menuBak.Tick += (_, _) =>
        {
            var (x, y) = FareYeri();
            if (kare.Acik && !IsActive && !Tutuluyor && !kare.Surukleniyor && FareBasili() && !kare.FareUstunde(x, y) && !FareIceride(0)) MenuKapat();
        };
    }

    public void MenuAc()
    {
        if (!IsVisible) return;
        PanelKapat();
        UpdateLayout();
        OneAl();
        OncekiniAl();
        OneGecebilir(true);
        Activate();
        var boy = Ekranim() is { } e ? (e.Calisma.Boy / VisualTreeHelper.GetDpi(this).DpiScaleY - (dik ? 20 : ActualHeight + 30)) / olcek : 600;
        kare.Ac(ayarlar.Kenar, olcek, Math.Max(200, boy));
        Ates.Bak();
        menuBak.Start();
    }

    /// <param name="geri">Çalışılan pencereye dönülsün.</param>
    void MenuKapat(bool geri = false)
    {
        if (!kare.Acik) return;
        menuBak.Stop();
        kare.Kapat();
        OneGecebilir(sahip is not null);
        sonIceride = Simdi;
        if (!Genis) SirayaGec();
        if (geri && onceki != 0) Win.SetForegroundWindow(onceki);
    }

    void OncekiniAl() { if (Win.GetForegroundWindow() is var p && p != pencere) onceki = p; }

    /// <summary>Küçük çubukta karelerden çizgiye kadar olan yer: üstüne gelince büyümez, yalnız tıklanır.</summary>
    bool KarelerUstunde()
    {
        if (Genis || !FareIceride(0) || !Win.GetWindowRect(pencere, out var c)) return false;
        var (k, (x, y)) = (VisualTreeHelper.GetDpi(this).DpiScaleX, FareYeri());
        var son = olcerAyraci.TransformToAncestor(this).Transform(new Point(0, 0));
        return dik ? y - c.Ust < son.Y * k : x - c.Sol < son.X * k;
    }

    // ---- Sağ tık menüsü ----

    void AyarAc(object s, RoutedEventArgs e) => serit.AyarAc();

    void Kapat(object s, RoutedEventArgs e) => Close();

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        PanelKapat(); // yazılmakta olan not kaydedilsin
    }

    public AracDugmeleri AracDugmeleri => araclar;

    protected override void OnClosed(EventArgs e)
    {
        for (var i = 0; i < kurulu.Count; i++) KisayolTusu.Kaldir(pencere, i + 1);
        kare.Kapat(); masaustu.Dispose(); menuBak.Stop();
        zaman.Stop(); genislet.Stop(); daralt.Stop(); bosalt.Stop(); kenar.Stop();
        if (kanca != 0) Win.UnhookWinEvent(kanca);
        base.OnClosed(e);
        Application.Current?.Shutdown();
    }
}
