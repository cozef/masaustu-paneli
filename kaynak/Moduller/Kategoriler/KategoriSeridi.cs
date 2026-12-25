using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using MasaustuPaneli.Cekirdek;
using MasaustuPaneli.Ekran;
using Liste = MasaustuPaneli.Cekirdek.Kategoriler;

namespace MasaustuPaneli.Moduller.Kategoriler;

/// <summary>Çubuktaki kategori düğmeleri ve açtıkları paneller.</summary>
internal sealed class KategoriSeridi : WrapPanel
{
    public const string IcVeri = "MasaustuPaneli.Oge";
    static readonly object AramaSahibi = new(), AyarSahibi = new();
    readonly IPanelEvi ev;
    readonly SimgeYukleyici simgeler = new();
    readonly Dictionary<Kategori, Button> dugmeler = [];

    public KategoriSeridi(IPanelEvi ev) { this.ev = ev; (VerticalAlignment, HorizontalAlignment) = (VerticalAlignment.Center, HorizontalAlignment.Center); Yenile(); ev.SahipDegisti += SeciliyiGoster; acikZamani.Tick += (_, _) => AciklaraBak(); }

    List<Kategori> Hepsi => ev.Ayarlar.Kategoriler;
    Kategori Menu => ev.Ayarlar.Menu;
    /// <summary>Bir şey ya kategorilerin birinde durur ya da taşınır; kurdun menüsü bundan ayrıdır.</summary>
    List<Kategori> Yanindakiler(Kategori k) => k == Menu ? [Menu] : Hepsi;
    /// <summary>Menüye bir şey bırakıldı, yeniden gösterilsin.</summary>
    public event Action? MenuDegisti;

    // ---- Çubuktaki düğmeler ----

    public void Yenile()
    {
        Children.Clear();
        dugmeler.Clear();
        foreach (var kat in Hepsi)
        {
            var d = Parca.BuyukDugme(kat, kat.Ad, () => { if (ev.AcikSahip == kat) ev.PanelKapat(); else KategoriAc(kat); });
            d.ContextMenu = new ContextMenu { Items =
            {
                Parca.Secenek("Adını, renklerini, simgesini değiştir…", () => KartDuzenle(kat)),
                Parca.Secenek("Yeni kategori", () => YeniKategori()),
                Parca.Secenek("Kategoriyi sil…", () => KategoriSil(kat)),
            } };
            BirakmaYeri(d, kat, null, d);
            dugmeler[kat] = d;
            Children.Add(d);
        }
        if (Hepsi.Count == 0) Children.Add(Kucuk("arti", "Yeni kategori", () => YeniKategori()));
        SeciliyiGoster();
        ev.CubuguKur();
    }

    static Button Kucuk(string simge, string ad, Action tikla)
    {
        var d = Parca.Dugme(Simgeler.Duz(simge, 22), "Dugme", ad, tikla);
        (d.Width, d.Height, d.VerticalAlignment, d.Margin) = (42, 42, VerticalAlignment.Center, new(4, 0, 0, 0));
        return d;
    }

    void SeciliyiGoster()
    {
        if (ev.AcikSahip != AyarSahibi) AyarSayfasi = null;
        if (ev.AcikSahip is null) simgeler.Birak();
        if (ev.AcikSahip is not Kategori && ev.AcikSahip != AramaSahibi) { acikZamani.Stop(); isaretler.Clear(); }
        foreach (var (k, d) in dugmeler) Parca.Sec(d, k == ev.AcikSahip);
    }

    public IEnumerable<Button> Buyukler => dugmeler.Values;

    // ---- Bırakma ----

    /// <summary>
    /// Dışarıdan gelen için yalnız "bağla" veya "kopyala" denir, hiç "taşı" denmez:
    /// "taşı" denirse Windows Gezgini asıl dosyayı silebilir.
    /// </summary>
    public static DragDropEffects Etki(DragEventArgs e) => Etki(e.AllowedEffects, e.Data.GetDataPresent(IcVeri));
    public static DragDropEffects Etki(DragDropEffects izin, bool icten) =>
        icten && izin.HasFlag(DragDropEffects.Move) ? DragDropEffects.Move : izin.HasFlag(DragDropEffects.Link) ? DragDropEffects.Link : izin.HasFlag(DragDropEffects.Copy) ? DragDropEffects.Copy : DragDropEffects.None;

    public void BirakmaYeri(FrameworkElement yer, Kategori k, Oge? onune, Control? isik = null)
    {
        yer.AllowDrop = true;
        void Isik(bool ac) { if (isik is { } c) if (ac) c.SetResourceReference(Control.BorderBrushProperty, "Vurgu"); else c.ClearValue(Control.BorderBrushProperty); }
        yer.DragOver += (_, e) => { e.Effects = Etki(e); Isik(e.Effects != DragDropEffects.None); e.Handled = true; };
        yer.DragLeave += (_, _) => Isik(false);
        yer.Drop += (_, e) =>
        {
            Isik(false);
            e.Effects = Etki(e);
            e.Handled = true;
            var gelen = e.Data.GetData(IcVeri) is Oge o ? [o] : Kabuk.VeridenOku(e.Data);
            if (e.Effects == DragDropEffects.None) return;
            // Sürükleyen program beklemesin: iş bırakma bittikten sonra yapılır.
            Dispatcher.BeginInvoke(DispatcherPriority.Background, () => Koy(gelen, k, onune));
        };
    }

    public void Koy(List<Oge> gelen, Kategori k, Oge? onune = null)
    {
        if (gelen.Count == 0) { ev.Bildir("Bu buraya eklenemiyor. Klasör, dosya, kısayol veya internet adresi bırakabilirsin."); return; }
        var yan = Yanindakiler(k);
        if (!yan.Contains(k)) return;
        var kopyalandi = true;
        foreach (var g in gelen)
        {
            var o = g;
            if (Liste.Bul(yan, o.Yol) is null)
            {
                if (Hepsi.Concat([Menu]).Any(x => x.Ogeler.Contains(o))) // öbür taraftaki yerinde kalır
                {
                    (o, var oldu) = Kabuk.Ikizi(o, Ayarlar.Klasor);
                    kopyalandi &= oldu;
                }
                else if (o.Kopya is null) kopyalandi &= Kabuk.KopyaAl(o, Ayarlar.Klasor);
            }
            Liste.Koy(yan, o, k, onune);
        }
        var yazildi = ev.Kaydet();
        if (k == Menu && ev.AcikSahip != Menu && kopyalandi) MenuDegisti?.Invoke();
        else if (ev.AcikSahip is Kategori acik) KategoriAc(acik);
        else if (ev.AcikSahip is null) KategoriAc(k);
        if (yazildi && !kopyalandi) ev.Bildir(Kopyasiz);
    }

    const string Kopyasiz = "Eklendi ama kısayolun kopyası alınamadı. Masaüstündekini silme.";

    // ---- Kategori ve arama paneli ----

    public void KategoriAc(Kategori k) => OgeSayfasi(k, k.Ad, k);
    public bool AramaAcik => ev.AcikSahip == AramaSahibi;
    public void AramaAc() => OgeSayfasi(AramaSahibi, "Bütün kategoriler", null);

    void OgeSayfasi(object sahip, string ad, Kategori? kat)
    {
        var alan = new WrapPanel();
        var (baslik, sayi) = (Parca.Yazi(ad, 17, kalin: true), Parca.Yazi("", 12.5, "SonukYazi"));
        sayi.Margin = new(10, 2, 0, 0);
        var ara = Parca.Kutu("", "Ara…", 210);
        var ust = new DockPanel { Margin = new(0, 0, 6, 0) };
        DockPanel.SetDock(ara, Dock.Right);
        ust.Children.Add(ara);
        if (kat is not null)
        {
            var ekle = Parca.Dugme("+ Ekle", "DoluDugme", "Bu kategoriye ekle", () => EkleAc(kat));
            DockPanel.SetDock(ekle, Dock.Right);
            ekle.Margin = new(0, 0, 8, 0);
            ust.Children.Add(ekle);
        }
        ust.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children = { baslik, sayi } });

        List<(Kategori K, Oge O)> liste = [];
        void Doldur()
        {
            var aranan = ara.Text.Trim();
            liste = aranan.Length > 0 ? Liste.Ara(Hepsi, aranan) : [.. from k in kat is null ? Hepsi : [kat] from o in k.Ogeler select (k, o)];
            baslik.Text = aranan.Length > 0 ? "Bulunanlar" : ad;
            sayi.Text = $"{liste.Count} öğe";
            alan.Children.Clear();
            isaretler.Clear();
            var istek = new List<(Oge, Action<bool, bool, ImageSource?>)>();
            foreach (var (k, o) in liste) alan.Children.Add(Karo(k, o, istek, aranan.Length > 0 || kat is null));
            if (liste.Count == 0)
                alan.Children.Add(Parca.Yazi(aranan.Length > 0 ? "Bu adla bir şey yok." : kat is null ? "Kategoriler henüz boş." : "Burası boş. Masaüstünden buraya sürükle veya \"+ Ekle\" düğmesine bas.", renk: "SonukYazi"));
            else if (aranan.Length > 0) Parca.Sec((Button)alan.Children[0], true); // Enter bunu açar
            simgeler.Yukle(istek, true);
            AciklaraBak();
        }
        ara.PreviewKeyDown += (_, e) => { if (e.Key == Key.Down && liste.Count > 0) { e.Handled = true; alan.Children[0].Focus(); } };
        ara.TextChanged += (_, _) => Doldur();
        ara.KeyDown += (_, e) => { if (e.Key == Key.Enter && ara.Text.Trim().Length > 0 && liste.Count > 0) { e.Handled = true; Ac(liste[0].O); } };
        Doldur();

        var sayfa = Parca.Sayfa(ust, alan);
        sayfa.Background = Brushes.Transparent; // boş yere de bırakılabilsin
        if (kat is not null) BirakmaYeri(sayfa, kat, null);
        ev.PanelAc(sahip, sayfa);
        acikZamani.Start();
        AciklaraBak();
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () => ara.Focus());
    }

    Button Karo(Kategori k, Oge o, List<(Oge, Action<bool, bool, ImageSource?>)> istek, bool kategoriYaz)
    {
        var yer = new Border { Height = 42, Child = Kabuk.Internet(o.Yol) ? Simgeler.Renkli("dunya", k.Renk, 38) : null };
        var ad = Parca.Yazi(o.Ad, 12.5);
        (ad.TextAlignment, ad.TextWrapping, ad.TextTrimming, ad.MaxHeight, ad.Margin) = (TextAlignment.Center, TextWrapping.Wrap, TextTrimming.CharacterEllipsis, 34, new(0));
        // Açık programın işareti simge ile adın arasında, görev çubuğundaki gibi
        var isaret = new Border { Width = 16, Height = 3, CornerRadius = new(1.5), Margin = new(0, 2, 0, 1), Visibility = Visibility.Hidden };
        isaret.SetResourceReference(Border.BackgroundProperty, "Vurgu");
        isaretler[o] = isaret;
        var kutu = new StackPanel { Children = { yer, isaret, ad } };
        if (kategoriYaz) ad.TextWrapping = TextWrapping.NoWrap;
        if (kategoriYaz) { var a = Parca.Yazi(k.Ad, 11, "SonukYazi"); a.HorizontalAlignment = HorizontalAlignment.Center; kutu.Children.Add(a); }
        var d = Parca.Dugme(kutu, "Karo", o.Ad, () => Ac(o));
        d.ToolTip = o.Yol;
        istek.Add((o, (var_, klasor, resim) =>
        {
            if (!var_) { d.Opacity = .45; d.ToolTip = $"Yerinde yok: {o.Yol}"; yer.Child = Simgeler.Duz("carpi", 34); }
            else if (OgeSimgesi.Ciz(o, 42) is { } secilen) yer.Child = secilen;
            else if (klasor) yer.Child = Simgeler.Klasor(k.Renk, 42);
            else if (resim is not null) yer.Child = new Image { Source = resim, Width = 42, Height = 42 };
            else yer.Child ??= Simgeler.Duz("belge", 36);
        }));

        Parca.Menu(d, () =>
        {
            var tasi = new MenuItem { Header = k == Menu ? "Kategoriye de koy" : "Kategoriye taşı" };
            foreach (var h in Hepsi) if (h != k) tasi.Items.Add(Parca.Secenek(h.Ad.Replace("_", "__"), () => Koy([o], h)));
            var (yeniPencere, goster) = (Parca.Secenek("Yeni pencere aç", () => Ac(o, true)), Parca.Secenek("Bulunduğu klasörü göster", () => { Kabuk.KlasordeGoster(o); ev.Cekil(); }));
            yeniPencere.Visibility = isaret.IsVisible ? Visibility.Visible : Visibility.Collapsed;
            if (Kabuk.Internet(o.Yol) || Kabuk.Ozel(o.Yol)) goster.IsEnabled = false;
            return
            [
                Parca.Secenek("Aç", () => Ac(o)),
                goster,
                yeniPencere,
                new Separator(),
                Parca.Secenek(o.Kisayol is { } t ? $"Kısayol tuşu: {t}…" : "Kısayol tuşu ver…", () => { AyarAc(AyarBolumu.Kisayollar); AyarSayfasi!.TusIste(o); }),
                Parca.Secenek("Simgesini değiştir…", () => OgeDuzenle(o, k)),
                Parca.Secenek("Paneldeki adını değiştir", () => AdDegistir(o, kutu, ad)),
                tasi,
                Parca.Secenek("Panelden çıkar (dosya silinmez)", () => { k.Ogeler.Remove(o); if (ev.Kaydet()) Kabuk.KopyaSil(o, Ayarlar.Klasor); Tazele(); }),
            ];
        });
        Parca.Surukle(d, () => new DataObject(IcVeri, o));
        BirakmaYeri(d, k, o, d);
        return d;
    }

    void Ac(Oge o, bool yeni = false)
    {
        if (Calistir(o, yeni) is { } hata) ev.Bildir(hata);
        else ev.Cekil();
    }

    /// <summary>Program açıksa öne getirir, değilse açar. Olmazsa söylenecek yazıyı döndürür.</summary>
    public string? Calistir(Oge o, bool yeni = false) =>
        !yeni && ev.Ayarlar.AcigiOneGetir && AcikProgramlar.OneAl(o) ? null : Kabuk.Ac(o, ev.Ayarlar.Tarayici);

    // ---- Açık programların işareti ----

    readonly Dictionary<Oge, FrameworkElement> isaretler = [];
    readonly DispatcherTimer acikZamani = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(2) };
    bool bakiliyor;

    /// <summary>Yalnız sayfa açıkken, arka planda bakılır.</summary>
    async void AciklaraBak()
    {
        if (bakiliyor || isaretler.Count == 0) return;
        bakiliyor = true;
        try
        {
            var ogeler = isaretler.Keys.ToList();
            var acik = await Task.Run(() => { var p = AcikProgramlar.Pencereler(); return ogeler.Where(o => AcikProgramlar.Bul(o, p).Count > 0).ToHashSet(); });
            foreach (var (o, i) in isaretler) i.Visibility = acik.Contains(o) ? Visibility.Visible : Visibility.Hidden;
        }
        catch (Exception h) { Kayit.Yaz("açık programlara bakılamadı", h); }
        finally { bakiliyor = false; }
    }

    public void OgeDuzenle(Oge o, Kategori k) { AyarAc(); AyarSayfasi!.OgeDuzenle(o, k, () => KategoriAc(k)); }

    void Tazele() { if (ev.AcikSahip is Kategori k) KategoriAc(k); else if (ev.AcikSahip == AramaSahibi) AramaAc(); }

    void AdDegistir(Oge o, StackPanel kutu, TextBlock ad)
    {
        var y = Parca.Kutu(o.Ad, "Ad", 96);
        y.Padding = new(4, 2, 4, 2);
        var i = kutu.Children.IndexOf(ad);
        kutu.Children[i] = y;
        var bitti = false;
        void Bitir(bool kaydet)
        {
            if (bitti) return;
            bitti = true;
            if (kaydet && y.Text.Trim() is { Length: > 0 } yeni && yeni != o.Ad) { o.Ad = yeni; ev.Kaydet(); }
            ad.Text = o.Ad;
            kutu.Children[i] = ad;
        }
        y.PreviewKeyDown += (_, e) => { if (e.Key is Key.Enter or Key.Escape) { e.Handled = true; Bitir(e.Key == Key.Enter); } else if (e.Key == Key.Space) { e.Handled = true; y.SelectedText = " "; y.Select(y.SelectionStart + 1, 0); } };
        y.LostKeyboardFocus += (_, _) => Bitir(true);
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () => { y.Focus(); y.SelectAll(); });
    }

    // ---- Ekleme sayfası ----

    public void EkleAc(Kategori k)
    {
        var alan = new StackPanel();
        var ara = Parca.Kutu("", "Program veya klasör ara…", 210);
        var ust = new DockPanel { Margin = new(0, 0, 6, 0) };
        var klasor = Parca.Dugme("Klasör seç…", "DoluDugme", null, () => { using (ev.Tut()) { var p = new Microsoft.Win32.OpenFolderDialog { Title = $"{k.Ad} için klasör seç", Multiselect = true }; if (p.ShowDialog(Window.GetWindow(this)) == true) Koy([.. p.FolderNames.Select(Kabuk.Yap)], k); } });
        var dosya = Parca.Dugme("Dosya seç…", "DoluDugme", null, () => { using (ev.Tut()) { var p = new Microsoft.Win32.OpenFileDialog { Title = $"{k.Ad} için dosya seç", Multiselect = true, DereferenceLinks = false }; if (p.ShowDialog(Window.GetWindow(this)) == true) Koy([.. p.FileNames.Select(Kabuk.Yap)], k); } });
        foreach (var x in new FrameworkElement[] { ara, dosya, klasor }) { DockPanel.SetDock(x, Dock.Right); x.Margin = new(8, 0, 0, 0); ust.Children.Add(x); }
        var geri = Parca.Dugme(Simgeler.Duz("sol", 20), "Dugme", "Geri", () => KategoriAc(k));
        ust.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children = { geri, Parca.Yazi($"{k.Ad} için seç", 17, kalin: true) } });

        List<Oge>? masaustu = null, programlar = null, yerler = null;
        void Doldur()
        {
            alan.Children.Clear();
            if (masaustu is null || programlar is null) { alan.Children.Add(Parca.Yazi("Liste hazırlanıyor…", renk: "SonukYazi")); return; }
            var istek = new List<(Oge, Action<bool, bool, ImageSource?>)>();
            var aranan = ara.Text.Trim();
            foreach (var (baslik, liste) in new[] { ("Windows'un kendi yerleri", yerler ?? []), ("Masaüstünde duranlar", masaustu), ("Kurulu programlar", programlar) })
            {
                var kalan = liste.Where(o => Liste.Bul(Yanindakiler(k), o.Yol) is null && (aranan.Length == 0 || Liste.Iceriyor(o.Ad, aranan))).ToList();
                if (kalan.Count == 0) continue;
                var b = Parca.Yazi(baslik, 12.5, "SonukYazi");
                b.Margin = new(0, 4, 0, 6);
                alan.Children.Add(b);
                var w = new WrapPanel();
                foreach (var o in kalan) w.Children.Add(SecimSatiri(k, o, istek));
                alan.Children.Add(w);
            }
            if (alan.Children.Count == 0) alan.Children.Add(Parca.Yazi("Eklenecek bir şey bulunamadı.", renk: "SonukYazi"));
            simgeler.Yukle(istek, false, boyut: 48);
        }
        ara.TextChanged += (_, _) => Doldur();
        Doldur();
        var sayfa = Parca.Sayfa(ust, alan);
        ev.PanelAc(k, sayfa);
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () => ara.Focus());

        var t = new Thread(() =>
        {
            List<Oge> m = [], p = [], y = [];
            try { m = Kabuk.Masaustundekiler(); p = Kabuk.KuruluProgramlar(); if (k == Menu) { y = Kabuk.WindowsYerleri(); p.RemoveAll(o => y.Exists(z => z.Yol == o.Yol)); } } catch (Exception h) { Kayit.Yaz("program listesi", h); }
            Dispatcher.BeginInvoke(() => { (masaustu, programlar, yerler) = (m, p, y); if (sayfa.Parent is not null) Doldur(); /* sayfa hâlâ açıksa */ });
        }) { IsBackground = true };
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
    }

    Button SecimSatiri(Kategori k, Oge o, List<(Oge, Action<bool, bool, ImageSource?>)> istek)
    {
        var yer = new Border { Width = 24, Height = 24, Margin = new(0, 0, 8, 0) };
        var ad = Parca.Yazi(o.Ad);
        (ad.TextTrimming, ad.MaxWidth) = (TextTrimming.CharacterEllipsis, 148);
        Button d = null!;
        d = Parca.Dugme(new StackPanel { Orientation = Orientation.Horizontal, Children = { yer, ad } }, "Dugme", o.Ad, () =>
        {
            var kopyalandi = Kabuk.KopyaAl(o, Ayarlar.Klasor);
            Liste.Koy(Yanindakiler(k), o, k);
            if (ev.Kaydet() && !kopyalandi) ev.Bildir(Kopyasiz);
            d.IsEnabled = false;
            ad.Text = "✓ " + o.Ad;
        });
        (d.Width, d.HorizontalContentAlignment, d.Margin) = (206, HorizontalAlignment.Left, new(0, 0, 4, 2));
        istek.Add((o, (_, klasor, resim) => yer.Child = klasor ? Simgeler.Klasor(k.Renk, 24) : resim is not null ? new Image { Source = resim } : Simgeler.Duz("belge", 22)));
        return d;
    }

    // ---- Ayarlar ----

    public AyarSayfasi? AyarSayfasi { get; private set; }
    public void AyarAc(AyarBolumu bolum) { AyarAc(); AyarSayfasi!.Goster(bolum); }

    public void KartDuzenle(Kart k) { AyarAc(); AyarSayfasi!.Duzenle(k); }

    public void AyarAc()
    {
        simgeler.Birak();
        AyarSayfasi = new AyarSayfasi(ev, Yenile, AyarAc, YeniKategori, KategoriSil);
        ev.PanelAc(AyarSahibi, AyarSayfasi.Gorunus, aracSirasi: false);
    }

    void YeniKategori()
    {
        Hepsi.Add(new Kategori { Ad = "Yeni kategori", Renk = Kategori.IlkRenk("", Hepsi.Count), Simge = "yildiz" });
        ev.Kaydet();
        Yenile();
        KartDuzenle(Hepsi[^1]);
    }

    void KategoriSil(Kategori k)
    {
        if (k.Ogeler.Count > 0)
            using (ev.Tut())
                if (MessageBox.Show(Window.GetWindow(this)!, $"\"{k.Ad}\" kategorisi ve içindeki {k.Ogeler.Count} öğe panelden çıkarılsın mı?\n\nDosyaların kendisi silinmez.", "Kategoriyi sil", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        Hepsi.Remove(k);
        if (ev.Kaydet()) foreach (var o in k.Ogeler) Kabuk.KopyaSil(o, Ayarlar.Klasor);
        Yenile();
        if (ev.AcikSahip == k) ev.PanelKapat();
        else if (ev.AcikSahip == AyarSahibi) AyarAc();
    }
}
