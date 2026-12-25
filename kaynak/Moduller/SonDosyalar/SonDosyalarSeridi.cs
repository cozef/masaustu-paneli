using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using MasaustuPaneli.Cekirdek;
using MasaustuPaneli.Ekran;
using MasaustuPaneli.Moduller.Kategoriler;
using Dosyalar = MasaustuPaneli.Cekirdek.SonDosyalar;

namespace MasaustuPaneli.Moduller.SonDosyalar;

/// <summary>Çubuktaki "İndirilenler" ve "Ekran resmi" düğmeleri ile açtıkları sayfalar.</summary>
internal sealed class SonDosyalarSeridi : StackPanel
{
    const int Parti = 48; // bir seferde gösterilen
    readonly IPanelEvi ev;
    readonly Dictionary<DosyaYeri, Button> dugmeler = [];

    public SonDosyalarSeridi(IPanelEvi ev)
    {
        this.ev = ev;
        (Orientation, VerticalAlignment) = (Orientation.Horizontal, VerticalAlignment.Center);
        Yenile();
        Renkler.Degisti += Yenile;
        ev.SahipDegisti += SeciliyiGoster;
    }

    void Yenile()
    {
        Children.Clear();
        var r = ev.Ayarlar.Renkler;
        Ekle(DosyaYeri.Indirilenler, "İndirilenler", r.IndirilenlerKarti);
        Ekle(DosyaYeri.EkranResimleri, "Ekran resmi", r.EkranKarti);
        SeciliyiGoster();
        ev.CubuguKur();
    }

    void Ekle(DosyaYeri y, string ad, Kart kart)
    {
        var d = Parca.BuyukDugme(kart, ad, () => { if (Equals(ev.AcikSahip, y)) ev.PanelKapat(); else Ac(y); });
        dugmeler[y] = d;
        Children.Add(d);
    }

    void SeciliyiGoster() { foreach (var (y, d) in dugmeler) Parca.Sec(d, Equals(ev.AcikSahip, y)); }

    public void Ac(DosyaYeri yer)
    {
        var resimli = yer == DosyaYeri.EkranResimleri;
        var ad = resimli ? "Ekran resimleri" : "İndirilenler";
        var simgeler = new SimgeYukleyici();
        Panel alan = resimli ? new WrapPanel() : new StackPanel { Margin = new(0, 0, 6, 0) };
        var sayi = Parca.Yazi("", 12.5, "SonukYazi");
        sayi.Margin = new(10, 2, 0, 0);
        var ara = Parca.Kutu("", "Ara…", 210);
        var klasor = Parca.Dugme("Klasörü aç", "DoluDugme", null, () => Calistir(new Oge { Ad = ad + " klasörü", Yol = Dosyalar.Klasor(yer) }));
        var ust = new DockPanel { Margin = new(0, 0, 6, 0) };
        var eskiler = Parca.Dugme("Eskileri temizle", "DoluDugme", "Uzun süredir duranları gösterir, seçtiklerini çöp kutusuna gönderir", () => new EskiSayfasi(ev, () => Ac(yer)).Ac());
        foreach (var x in resimli ? new FrameworkElement[] { ara, klasor } : [ara, klasor, eskiler]) { DockPanel.SetDock(x, Dock.Right); x.Margin = new(8, 0, 0, 0); ust.Children.Add(x); }
        ust.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children = { Parca.Yazi(ad, 17, kalin: true), sayi } });

        List<SonDosya>? liste = null;
        var (sinir, kapandi) = (Parti, false);

        void Doldur()
        {
            alan.Children.Clear();
            if (liste is null) { alan.Children.Add(Parca.Yazi("Bakılıyor…", renk: "SonukYazi")); return; }
            var aranan = ara.Text.Trim();
            var uyan = aranan.Length == 0 ? liste : liste.FindAll(d => Cekirdek.Kategoriler.Iceriyor(d.Ad, aranan));
            sayi.Text = resimli ? $"{uyan.Count} resim" : $"{uyan.Count} öğe";
            var istek = new List<(Oge, Action<bool, bool, ImageSource?>)>();
            foreach (var d in uyan.Take(sinir)) alan.Children.Add(resimli ? Resim(d, istek) : Satir(d, istek));
            if (uyan.Count == 0)
                alan.Children.Add(Parca.Yazi(aranan.Length > 0 ? "Bu adla bir şey yok." : resimli ? "Henüz ekran resmi yok." : "Şu an indirilmiş bir şey yok. Yeni inen burada kendiliğinden görünür.", renk: "SonukYazi"));
            if (uyan.Count > sinir)
            {
                var daha = Parca.Dugme($"Daha eskileri göster ({uyan.Count - sinir})", "DoluDugme", null, () => { sinir += Parti; Doldur(); });
                (daha.HorizontalAlignment, daha.VerticalAlignment, daha.Margin) = (HorizontalAlignment.Left, VerticalAlignment.Center, new(0, 6, 0, 8));
                alan.Children.Add(daha);
            }
            simgeler.Yukle(istek, true, resimli);
        }

        // Yavaş diskte panel donmasın diye klasör arka planda okunur.
        async void Oku()
        {
            List<SonDosya> yeni = [];
            try { yeni = await Task.Run(() => Dosyalar.Listele(yer)); }
            catch (Exception h) when (h is IOException or UnauthorizedAccessException) { Kayit.Yaz("klasör okunamadı", h); if (!kapandi) ev.Bildir("Klasör okunamadı."); }
            if (kapandi || (liste is not null && liste.SequenceEqual(yeni))) return;
            liste = yeni;
            Doldur();
        }

        var bekle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        bekle.Tick += (_, _) => { bekle.Stop(); Oku(); };
        var izleyici = Izle(yer, degisen => Dispatcher.BeginInvoke(() => { if (kapandi) return; simgeler.Unut(degisen); if (!bekle.IsEnabled) bekle.Start(); }));

        ara.TextChanged += (_, _) => { sinir = Parti; Doldur(); };
        var sayfa = Parca.Sayfa(ust, alan);
        sayfa.Unloaded += (_, _) => { kapandi = true; bekle.Stop(); izleyici?.Dispose(); simgeler.Birak(); };
        Doldur();
        ev.PanelAc(yer, sayfa);
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () => ara.Focus());
        Oku();
    }

    /// <summary>Klasörü yalnız sayfa açıkken izler; panel kapalıyken hiç iş yapılmaz.</summary>
    static FileSystemWatcher? Izle(DosyaYeri yer, Action<string> degisti)
    {
        try
        {
            var yol = Dosyalar.Klasor(yer);
            if (!Directory.Exists(yol)) return null;
            var i = new FileSystemWatcher(yol) { NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.Size | NotifyFilters.LastWrite };
            i.Created += (_, e) => degisti(e.FullPath);
            i.Changed += (_, e) => degisti(e.FullPath);
            i.Deleted += (_, e) => degisti(e.FullPath);
            i.Renamed += (_, e) => degisti(e.FullPath);
            i.EnableRaisingEvents = true;
            return i;
        }
        catch (Exception h) when (h is IOException or ArgumentException or UnauthorizedAccessException) { Kayit.Yaz("klasör izlenemedi", h); return null; }
    }

    static Oge OgeYap(SonDosya d) => new() { Yol = d.Yol, Ad = Kabuk.AdBul(d.Yol) };

    void Calistir(Oge o) { if (Kabuk.Ac(o) is { } hata) ev.Bildir(hata); else ev.Cekil(); }

    static ContextMenu Menu(params (string Ad, Action Is)[] secenekler)
    {
        var m = new ContextMenu();
        foreach (var (ad, is_) in secenekler) m.Items.Add(Parca.Secenek(ad, is_));
        return m;
    }

    /// <summary>Kategoriye bırakılırsa eklenir; WhatsApp, klasör gibi başka yere bırakılırsa kopyası gider.</summary>
    static DataObject Veri(SonDosya d)
    {
        var v = new DataObject(KategoriSeridi.IcVeri, OgeYap(d));
        v.SetData(DataFormats.FileDrop, new[] { d.Yol });
        return v;
    }

    Button Satir(SonDosya d, List<(Oge, Action<bool, bool, ImageSource?>)> istek)
    {
        var simge = new Border { Width = 28, Height = 28, Margin = new(0, 0, 12, 0) };
        var ad = Parca.Yazi(d.Ad);
        ad.TextTrimming = TextTrimming.CharacterEllipsis;
        var zaman = Parca.Yazi(d.Iniyor ? "İniyor…" : Dosyalar.ZamanYazisi(d.Zaman, DateTime.Now), 12.5, "SonukYazi");
        var boyut = Parca.Yazi(d.Klasor ? "Klasör" : Dosyalar.BoyutYazisi(d.Boyut), 12.5, "SonukYazi");
        (zaman.Width, boyut.Width) = (130, 76);
        var goster = Parca.Dugme("Yerini göster", "DoluDugme", null, () => { Kabuk.KlasordeGoster(OgeYap(d)); ev.Cekil(); });
        (goster.Padding, goster.FontSize) = (new(10, 4, 10, 4), 12.5);
        var p = new DockPanel();
        DockPanel.SetDock(simge, Dock.Left);
        p.Children.Add(simge);
        foreach (var x in new FrameworkElement[] { goster, boyut, zaman }) { DockPanel.SetDock(x, Dock.Right); p.Children.Add(x); }
        p.Children.Add(ad);

        var b = Parca.Dugme(p, "Dugme", d.Ad, () => { if (d.Iniyor) ev.Bildir("Bu dosya hâlâ iniyor."); else Calistir(OgeYap(d)); });
        (b.HorizontalContentAlignment, b.Padding, b.Margin, b.ToolTip) = (HorizontalAlignment.Stretch, new(10, 5, 8, 5), new(0, 0, 0, 5), d.Yol);
        b.SetResourceReference(Control.BackgroundProperty, "Kutu");
        b.ContextMenu = Menu(("Aç", () => Calistir(OgeYap(d))), ("Yerini göster", () => { Kabuk.KlasordeGoster(OgeYap(d)); ev.Cekil(); }));
        if (!d.Iniyor) Parca.Surukle(b, () => Veri(d), DragDropEffects.Copy | DragDropEffects.Link);
        istek.Add((OgeYap(d), (_, k, resim) => simge.Child = k ? Simgeler.Klasor(ev.Ayarlar.Renkler.IndirilenlerKarti.Renk, 28) : resim is not null ? new Image { Source = resim } : Simgeler.Duz(d.Iniyor ? "indir" : "belge", 26)));
        return b;
    }

    FrameworkElement Resim(SonDosya d, List<(Oge, Action<bool, bool, ImageSource?>)> istek)
    {
        var yer = new Border { Height = 100, CornerRadius = new(10, 10, 0, 0) };
        yer.SetResourceReference(Border.BackgroundProperty, "Ustunde");
        var ac = Parca.Dugme(yer, "Dugme", $"Ekran resmi, {Dosyalar.ZamanYazisi(d.Zaman, DateTime.Now)}. Açmak için tıkla.", () => Calistir(OgeYap(d)));
        (ac.Padding, ac.HorizontalContentAlignment, ac.ToolTip) = (new(0), HorizontalAlignment.Stretch, d.Ad);
        istek.Add((OgeYap(d), (_, _, resim) => { if (resim is not null) yer.Background = new ImageBrush(resim) { Stretch = Stretch.UniformToFill, AlignmentY = AlignmentY.Top }; }));
        Parca.Surukle(ac, () => Veri(d), DragDropEffects.Copy | DragDropEffects.Link);

        Button kopya = null!;
        kopya = Parca.Dugme("Kopyala", "DoluDugme", "Resmi kopyala", () => Kopyala(d, kopya));
        (kopya.Padding, kopya.FontSize) = (new(8, 3, 8, 3), 12);
        var zaman = Parca.Yazi(Dosyalar.ZamanYazisi(d.Zaman, DateTime.Now), 11.5, "SonukYazi");
        zaman.TextTrimming = TextTrimming.CharacterEllipsis;
        var alt = new DockPanel { Margin = new(8, 5, 5, 5) };
        DockPanel.SetDock(kopya, Dock.Right);
        alt.Children.Add(kopya);
        alt.Children.Add(zaman);
        var kart = new Border { Width = 178, CornerRadius = new(11), Margin = new(0, 0, 8, 8), Child = new StackPanel { Children = { ac, alt } } };
        kart.SetResourceReference(Border.BackgroundProperty, "Kutu");
        kart.ContextMenu = Menu(("Aç", () => Calistir(OgeYap(d))), ("Kopyala", () => Kopyala(d, kopya)), ("Yerini göster", () => { Kabuk.KlasordeGoster(OgeYap(d)); ev.Cekil(); }));
        return kart;
    }

    async void Kopyala(SonDosya d, Button dugme)
    {
        try
        {
            await PanoyaKoy(d.Yol);
            dugme.Content = "✓ Hazır";
            await Task.Delay(1600);
            dugme.Content = "Kopyala";
        }
        catch (Exception h) when (Beklenen(h))
        {
            Kayit.Yaz("resim kopyalanamadı", h);
            ev.Bildir("Resim kopyalanamadı. Silinmiş olabilir veya pano o an meşgul; bir daha dene.");
        }
    }

    /// <summary>Silinmiş, bozuk veya kilitli dosya ve meşgul pano; program hatası değil.</summary>
    public static bool Beklenen(Exception h) => h is IOException or UnauthorizedAccessException or ExternalException or NotSupportedException or FileFormatException or ArgumentException or OverflowException;

    static async Task PanoyaKoy(string yol) => Clipboard.SetDataObject(await Task.Run(() => PanoVerisi(yol)), true); // panel kapansa da panoda kalsın

    /// <summary>Hem resim hem dosya olarak kopyalar: sohbete de klasöre de yapıştırılabilir.</summary>
    public static DataObject PanoVerisi(string yol)
    {
        using var f = new FileStream(yol, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        BitmapSource r = BitmapFrame.Create(f, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        r.Freeze();
        var v = new DataObject();
        v.SetImage(r);
        v.SetFileDropList([yol]);
        return v;
    }
}
