using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using MasaustuPaneli.Cekirdek;
using MasaustuPaneli.Ekran;
using MasaustuPaneli.Moduller.Kategoriler;

namespace MasaustuPaneli.Moduller.Emoji;

/// <summary>
/// Yazı yazılan yerin üstünde açılan kart: emojiler, kullanıcının resimleri ve hazır mesajları.
/// Fareyle seçince açık kalır, Enter'la seçince kapanır. Başka yere tıklanınca, yazmaya devam edilince veya Esc'de kapanır.
/// </summary>
internal sealed class EmojiKarti : Window
{
    const int Sutun = 9;
    const double Kare = 40, SayfaBoyu = 292, EnAzSayfa = 130;
    static readonly string[] SekmeSimgeleri = ["🕘", .. Emojiler.Gruplar.Select(g => g.Simge), "🖼️", "💬"];
    static readonly string[] SekmeAdlari = ["Son kullandıkların", .. Emojiler.Gruplar.Select(g => g.Ad), "Resim ve GIF'lerin", "Hazır mesajların"];
    static int ResimSekmesi => SekmeAdlari.Length - 2;
    static int MesajSekmesi => SekmeAdlari.Length - 1;

    [StructLayout(LayoutKind.Sequential)] struct SonGirdi { public int Boyut; public uint Zaman; }
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref SonGirdi g);

    readonly IPanelEvi ev;
    readonly nint hedef;
    readonly double olcek;
    readonly Win.Dikdortgen? imlec;
    readonly TextBox ara = Parca.Kutu("", "Ara: gül, kalp, ateş…", double.NaN);
    readonly StackPanel sayfa = new();
    readonly ScrollViewer kayan;
    readonly TextBlock alt = Parca.Yazi("", 12.5, "SonukYazi");
    readonly Border altYer = new();
    readonly DispatcherTimer bak = new() { Interval = TimeSpan.FromMilliseconds(60) };
    EmojiIzgarasi? sekmeler, ilkIzgara;
    nint pencere;
    int sekme, tutan;
    bool kapaniyor, sonDegisti, basiliydi, escBasildi;
    readonly DispatcherTimer araBekle = new() { Interval = TimeSpan.FromMilliseconds(120) };
    readonly SimgeYukleyici simgeler = new();
    long acildi, yazildi;
    (int X, int Y) sonFare;
    uint sonGirdi;
    Task is_ = Task.CompletedTask;

    public nint Hedef => hedef;
    /// <summary>Dosya seçiliyor veya yazılıyor; şu an kapatılmaz.</summary>
    public bool Mesgul => tutan > 0;
    /// <summary>Ayarlar'daki emoji ve mesaj bölümü istendi.</summary>
    public event Action? AyarIstendi;
    public Func<(int X, int Y)> FareYeri { get; init; } = null!;
    public Func<bool> FareBasili { get; init; } = null!;

    /// <param name="hedef">Yazının gideceği pencere.</param>
    public EmojiKarti(IPanelEvi ev, nint hedef, double olcek)
    {
        (this.ev, this.hedef, this.olcek) = (ev, hedef, olcek);
        imlec = Yazici.ImlecYeri(hedef); // pencere öne geçince imleç kaybolur, önceden bakılır
        (Title, WindowStyle, AllowsTransparency, Background, ResizeMode) = ("Emoji", WindowStyle.None, true, Brushes.Transparent, ResizeMode.NoResize);
        (SizeToContent, ShowInTaskbar, Topmost, Opacity, UseLayoutRounding) = (SizeToContent.WidthAndHeight, false, true, 0, true);
        (FontFamily, FontSize) = (new("Segoe UI Variable Text, Segoe UI"), 13);

        kayan = new ScrollViewer { Content = sayfa, Height = SayfaBoyu, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false, Margin = new(0, 8, 0, 0) };
        alt.TextTrimming = TextTrimming.CharacterEllipsis;
        (altYer.Height, altYer.Child, altYer.Margin) = (24, alt, new(4, 4, 4, 2));
        var cizgi = new Border { Height = 1, Margin = new(0, 2, 0, 5) };
        cizgi.SetResourceReference(Border.BackgroundProperty, "Ayrac");
        var sekmeYeri = new Border();
        var kutu = new StackPanel { Width = Sutun * Kare + 14, Children = { ara, kayan, altYer, cizgi, sekmeYeri } };
        var govde = new Border { CornerRadius = new(Math.Min(16, ev.Ayarlar.Kose)), BorderThickness = new(Math.Clamp(ev.Ayarlar.CerceveKalinligi ?? 1, 1, 3)), Padding = new(12, 12, 10, 8), Child = kutu, LayoutTransform = new ScaleTransform(olcek, olcek) };
        govde.SetResourceReference(Border.BackgroundProperty, "Zemin");
        govde.SetResourceReference(Border.BorderBrushProperty, "PanelKenari");
        SetResourceReference(ForegroundProperty, "Yazi");
        Content = govde;

        // Hızlı yazarken her harfte yeniden çizilmesin
        ara.TextChanged += (_, _) => { araBekle.Stop(); if (ara.Text.Trim().Length == 0) Goster(sekme); else araBekle.Start(); };
        araBekle.Tick += (_, _) => { araBekle.Stop(); Sonuclar(); };
        PreviewKeyDown += Tus;
        PreviewKeyUp += (_, e) => { if (e.Key == Key.Escape && escBasildi) { e.Handled = true; GeriDon(); } }; // basılı Esc'nin tekrarı öbür programa gitmesin
        SourceInitialized += (_, _) =>
        {
            pencere = new WindowInteropHelper(this).Handle;
            Win.SetWindowLongPtr(pencere, -20, Win.GetWindowLongPtr(pencere, -20) | 0x80); // Alt+Tab'da görünmesin
            HwndSource.FromHwnd(pencere)!.AddHook(Mesaj);
            sekmeler = new(SekmeSimgeleri, SekmeSimgeleri.Length, Sutun * Kare / SekmeSimgeleri.Length, Yogunluk);
            sekmeler.Secildi += e => { ara.Text = ""; Goster(Array.IndexOf(SekmeSimgeleri, e)); };
            sekmeler.UstundeDegisti += e => AltYazi(e is null ? null : SekmeAdlari[Array.IndexOf(SekmeSimgeleri, e)]);
            sekmeYeri.Child = sekmeler;
            Goster(ev.Ayarlar.SonEmojiler.Count > 0 ? 0 : 1);
        };
        ContentRendered += (_, _) => { Yerlestir(); Opacity = 1; Activate(); ara.Focus(); };
        DpiChanged += (_, _) => Dispatcher.BeginInvoke(Yerlestir);
        bak.Tick += (_, _) => Bak();
        Closing += (_, _) => { kapaniyor = true; bak.Stop(); araBekle.Stop(); simgeler.Kapat(); Bosalt(); sekmeler?.Birak(); if (sonDegisti) ev.Kaydet(); };
        acildi = Environment.TickCount64;
        bak.Start();
    }

    double Yogunluk => VisualTreeHelper.GetDpi(this).DpiScaleX * olcek;
    static uint Girdi() { var g = new SonGirdi { Boyut = 8 }; GetLastInputInfo(ref g); return g.Zaman; }

    // ---- Yer ve kapanma ----

    /// <summary>İmlecin üstünde, sığmazsa altında; imleç bilinmiyorsa farenin yanında.</summary>
    void Yerlestir()
    {
        var (fx, fy) = FareYeri();
        var i = imlec ?? new() { Sol = fx, Ust = fy - 12, Sag = fx, Alt = fy + 12 };
        var ekranlar = Win.Ekranlar();
        if (ekranlar.Count == 0) return;
        var e = ekranlar.MinBy(x => Uzak(i.Sol, x.Tamami.Sol, x.Tamami.Sag - 1) + Uzak(i.Ust, x.Tamami.Ust, x.Tamami.Alt - 1)).Calisma;
        static int Uzak(int d, int az, int cok) => d < az ? az - d : d > cok ? d - cok : 0;
        Win.GetWindowRect(pencere, out var p);
        // Program yalnız harfin yerini söyler; boşluk yazı kutusunun kenarını da geçsin
        var bosluk = (int)(30 * VisualTreeHelper.GetDpi(this).DpiScaleX);
        var (ust, altta) = (i.Ust - bosluk - e.Ust, e.Alt - i.Alt - bosluk);
        // İki yana da sığmıyorsa geniş yanda kısalır, yazının üstüne binmez
        var kalan = p.Boy - kayan.Height * Yogunluk;
        var tam = kalan + SayfaBoyu * Yogunluk;
        var yukari = ust >= tam || (altta < tam && ust >= altta);
        kayan.Height = Math.Clamp(((yukari ? ust : altta) - kalan) / Yogunluk, EnAzSayfa, SayfaBoyu);
        UpdateLayout();
        Win.GetWindowRect(pencere, out p);
        var y = Math.Clamp(yukari ? i.Ust - bosluk - p.Boy : i.Alt + bosluk, e.Ust, Math.Max(e.Ust, e.Alt - p.Boy));
        var x = Math.Clamp(i.Sol - 40, e.Sol, Math.Max(e.Sol, e.Sag - p.En));
        Win.SetWindowPos(pencere, 0, x, y, 0, 0, Win.BoyDegistirme | Win.SiraDegistirme | Win.Etkinlestirme);
    }

    bool Ustumde((int X, int Y) f) => Win.GetWindowRect(pencere, out var c) && f.X >= c.Sol && f.X < c.Sag && f.Y >= c.Ust && f.Y < c.Alt;

    void Bak()
    {
        var (fare, girdi, basili) = (FareYeri(), Girdi(), FareBasili());
        var (klavye, simdi) = (girdi != sonGirdi && fare == sonFare && !basili, Environment.TickCount64);
        var yeniBasildi = basili && !basiliydi; // kaydırma çubuğunu çekerken fare karttan taşabilir
        (sonFare, sonGirdi, basiliydi) = (fare, girdi, basili);
        if (tutan > 0 || simdi - acildi < 400) return;
        var onde = Win.GetForegroundWindow();
        if (onde != 0 && onde != pencere && onde != hedef) Kapat();
        else if (yeniBasildi && !Ustumde(fare)) Kapat();
        // Hedefte yazmaya devam ediliyor: kart araya girmesin (bizim yazdıklarımız sayılmaz)
        else if (klavye && onde == hedef && !Ustumde(fare) && simdi - yazildi > 500) Kapat();
    }

    void Kapat() { if (!kapaniyor) Close(); }

    /// <summary>Kapanır, yazılan pencere yeniden öne gelir. Dosya seçme gibi bir pencere açıkken bir şey yapmaz.</summary>
    public void GeriDon()
    {
        if (Mesgul) return;
        if (IsActive) Win.SetForegroundWindow(hedef);
        Kapat();
    }

    /// <summary>Düğmelere tıklamak yazı yazılan pencereyi arkaya atmasın; yalnız arama kutusu öne geçirir.</summary>
    nint Mesaj(nint p, int m, nint w, nint l, ref bool bitti)
    {
        if (m != 0x21 || IsActive || ara.InputHitTest(Mouse.GetPosition(ara)) is not null) return 0; // WM_MOUSEACTIVATE
        bitti = true;
        return 3; // öne geçme, tıklama işlesin
    }

    void Tus(object s, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && e.IsRepeat) { e.Handled = true; return; } // basılı tutunca peş peşe konmasın
        if (e.Key == Key.Escape) { escBasildi = e.Handled = true; return; }
        if (araBekle.IsEnabled && e.Key is (Key.Enter or Key.Down)) { araBekle.Stop(); Sonuclar(); }
        if (ilkIzgara is not { } g || g.Liste.Count == 0) return;
        var adim = e.Key switch { Key.Down => Sutun, Key.Up => -Sutun, Key.Right when Gezer => 1, Key.Left when Gezer => -1, _ => 0 };
        if (adim != 0)
        {
            var yeni = g.Secili < 0 ? 0 : g.Secili + adim;
            if (yeni >= 0 && yeni < g.Liste.Count) { g.Secili = yeni; g.BringIntoView(g.SeciliYer); AltYazi(Emojiler.Ad(g.Liste[yeni])); }
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && g.Secili >= 0) { e.Handled = true; Koy(g.Liste[g.Secili], true); }
    }

    bool Gezer => ilkIzgara?.Secili >= 0 && (ara.Text.Length == 0 || ara.CaretIndex == ara.Text.Length);

    // ---- Sayfalar ----

    void AltYazi(string? yazi) => alt.Text = yazi ?? "";

    void Bosalt() { foreach (var g in sayfa.Children.OfType<EmojiIzgarasi>()) g.Birak(); sayfa.Children.Clear(); ilkIzgara = null; kayan.ScrollToTop(); AltYazi(null); }

    internal void Goster(int s)
    {
        (sekme, sekmeler!.Secili) = (s, s);
        Bosalt();
        if (s == 0)
        {
            if (ev.Ayarlar.SonEmojiler.Count > 0) Grup("Son kullandıkların", ev.Ayarlar.SonEmojiler);
            Grup(Emojiler.Gruplar[0].Ad, Emojiler.Gruplar[0].Liste);
        }
        else if (s == ResimSekmesi) Resimler();
        else if (s == MesajSekmesi) { Mesajlar(ev.Ayarlar.Mesajlar); sayfa.Children.Add(AltDugmeler(("arti", "Mesajları düzenle", () => { Kapat(); AyarIstendi?.Invoke(); }))); }
        else Grup(Emojiler.Gruplar[s - 1].Ad, Emojiler.Gruplar[s - 1].Liste);
    }

    void Baslik(string ad) => sayfa.Children.Add(new Border { Child = Parca.Yazi(ad, 12, "SonukYazi"), Margin = new(4, 2, 0, 4) });

    void Grup(string ad, IReadOnlyList<string> liste)
    {
        Baslik(ad);
        var g = new EmojiIzgarasi([.. liste], Sutun, Kare, Yogunluk) { Margin = new(0, 0, 0, 8) };
        g.Secildi += e => Koy(e, false);
        g.UstundeDegisti += e => AltYazi(e is null ? null : Emojiler.Ad(e));
        ilkIzgara ??= g;
        sayfa.Children.Add(g);
    }

    void Sonuclar()
    {
        Bosalt();
        var bulunan = Emojiler.Ara(ara.Text);
        var mesajlar = ev.Ayarlar.Mesajlar.Where(m => Cekirdek.Kategoriler.Iceriyor(m.Metin, ara.Text)).ToList();
        if (bulunan.Count > 0) { Grup("Emojiler", bulunan); ilkIzgara!.Secili = 0; AltYazi($"Enter: {Emojiler.Ad(bulunan[0])}"); }
        if (mesajlar.Count > 0) { Baslik("Hazır mesajlar"); Mesajlar(mesajlar); }
        if (sayfa.Children.Count == 0) Baslik("Bu adla bir şey yok.");
    }

    void Mesajlar(IEnumerable<Mesaj> liste)
    {
        var en = Sutun * Kare - 28;
        foreach (var m in liste)
        {
            // Emojisi renkli görünsün diye yazıyı Windows çizer
            var satir = Math.Clamp(m.Metin.Split('\n').Sum(x => 1 + x.Length / 46), 1, 4);
            var renk = ((SolidColorBrush)FindResource("Yazi")).Color;
            var r = new Image { Width = en, Height = satir * 20, HorizontalAlignment = HorizontalAlignment.Left, Source = EmojiCizer.Yazi(m.Metin, (int)(en * Yogunluk), (int)(satir * 20 * Yogunluk), (float)(13.5 * Yogunluk), renk) };
            var d = Parca.Dugme(r, "DoluDugme", null, () => Sirala(() => Yazici.Yaz(hedef, m.Metin), true));
            AutomationProperties.SetName(d, "Mesaj: " + m.Metin);
            (d.Margin, d.HorizontalContentAlignment, d.Width) = (new(0, 0, 0, 7), HorizontalAlignment.Left, Sutun * Kare);
            d.HorizontalAlignment = HorizontalAlignment.Left;
            d.MouseEnter += (_, _) => AltYazi(m.Kisayol is { } t ? $"Tuşu: {t}" : "Tıkla, yazdığın yere girsin");
            d.MouseLeave += (_, _) => AltYazi(null);
            sayfa.Children.Add(d);
        }
    }

    static WrapPanel AltDugmeler(params (string Simge, string Ad, Action Is)[] liste)
    {
        var p = new WrapPanel { Margin = new(0, 0, 0, 6) };
        foreach (var (simge, ad, is_) in liste)
        {
            var y = Parca.Yazi(ad, 12.5);
            y.Margin = new(6, 0, 0, 0);
            var d = Parca.Dugme(new StackPanel { Orientation = Orientation.Horizontal, Children = { Simgeler.Duz(simge, 16), y } }, "DoluDugme", null, is_);
            AutomationProperties.SetName(d, ad);
            (d.Padding, d.Margin) = (new(10, 6, 12, 6), new(0, 0, 8, 0));
            p.Children.Add(d);
        }
        return p;
    }

    void Resimler()
    {
        sayfa.Children.Add(AltDugmeler(("arti", "Dosyadan ekle", DosyadanEkle), ("pano", "Kopyaladığımı ekle", async () => Eklendi(await Resimlerim.PanodanEkle(Ayarlar.Klasor)))));
        var liste = Resimlerim.Liste(Ayarlar.Klasor);
        var not = Parca.Yazi(liste.Count == 0 ? "Kendi emoji, resim ve GIF'lerini buraya yükle. WhatsApp gibi resim kabul eden yerlere gider; YouTube yorumu yalnız yazı ve emoji alır." : "YouTube yorumu resim almaz. Çıkarmak için sağ tıkla.", 12, "SonukYazi");
        (not.TextWrapping, not.Margin) = (TextWrapping.Wrap, new(4, 0, 4, 8));
        sayfa.Children.Add(not);
        var dizi = new WrapPanel();
        var istek = new List<(Oge, Action<bool, bool, ImageSource?>)>();
        foreach (var yol in liste)
        {
            var yer = new Border { Width = 74, Height = 74 };
            istek.Add((new Oge { Yol = yol }, (_, _, r) => yer.Child = r is null ? Simgeler.Duz("resim", 30) : new Image { Source = r }));
            var d = Parca.Dugme(yer, "DoluDugme", null, () => Sirala(() => Yazici.Yapistir(hedef, yol), true));
            AutomationProperties.SetName(d, "Resim: " + Path.GetFileName(yol));
            (d.Padding, d.Margin) = (new(4), new(0, 0, 7, 7));
            d.MouseEnter += (_, _) => AltYazi(Path.GetFileName(yol));
            d.MouseLeave += (_, _) => AltYazi(null);
            d.ContextMenu = new ContextMenu { Items = { Parca.Secenek("Karttan çıkar", () => { tutan++; try { Cekirdek.Araclar.CopeAt([yol], pencere); } finally { tutan--; } simgeler.Unut(yol); Goster(ResimSekmesi); if (File.Exists(yol)) AltYazi("Çıkarılamadı."); }) } };
            d.ContextMenu.Opened += (_, _) => tutan++;
            d.ContextMenu.Closed += (_, _) => Dispatcher.BeginInvoke(() => tutan--, DispatcherPriority.Background);
            dizi.Children.Add(d);
        }
        sayfa.Children.Add(dizi);
        simgeler.Yukle(istek, true, kucukResim: true);
    }

    void DosyadanEkle()
    {
        var p = new Microsoft.Win32.OpenFileDialog { Title = "Karta eklenecek resimler", Multiselect = true, Filter = $"Resim ve GIF|{string.Join(';', Resimlerim.Turler.Select(t => "*" + t))}" };
        tutan++;
        try { if (p.ShowDialog(this) == true) Eklendi(Resimlerim.Ekle(Ayarlar.Klasor, p.FileNames)); }
        finally { tutan--; acildi = Environment.TickCount64; }
    }

    void Eklendi(string? sorun)
    {
        if (kapaniyor) return;
        Goster(ResimSekmesi);
        AltYazi(sorun);
    }

    // ---- Koyma ----

    void Koy(string emoji, bool kapat)
    {
        var son = ev.Ayarlar.SonEmojiler;
        son.Remove(emoji);
        son.Insert(0, emoji);
        if (son.Count > Ayarlar.EnCokSon) son.RemoveRange(Ayarlar.EnCokSon, son.Count - Ayarlar.EnCokSon);
        sonDegisti = true;
        Sirala(() => Yazici.Yaz(hedef, emoji), kapat);
    }

    /// <summary>Peş peşe tıklananlar sırayla gider.</summary>
    void Sirala(Func<Task<bool>> yaz, bool kapat)
    {
        is_ = Sirada(is_);
        async Task Sirada(Task once)
        {
            await once;
            tutan++;
            var oldu = false;
            try { oldu = await yaz(); }
            catch (Exception h) { Kayit.Yaz("karttan yazılamadı", h); }
            tutan--;
            yazildi = Environment.TickCount64;
            if (kapaniyor) return;
            if (!oldu) AltYazi("Koyamadım. Yazacağın yere bir kez tıkla, kartı yeniden aç. Yine olmazsa önce herhangi bir yazı kopyala.");
            else if (kapat) Kapat();
        }
    }
}
