using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using MasaustuPaneli.Cekirdek;
using MasaustuPaneli.Ekran;

namespace MasaustuPaneli.Moduller.Kategoriler;

internal enum AyarBolumu { Gorunum, Konum, Davranis, Kategoriler, Renkler }

/// <summary>Solda bölümler, sağda yalnız seçilen bölüm. Her değişiklik hemen uygulanır ve kaydedilir.</summary>
internal sealed class AyarSayfasi
{
    const double EnCokEn = 860;
    static AyarBolumu sonBolum = AyarBolumu.Gorunum; // sayfa yeniden kurulunca aynı yerde kalsın

    readonly IPanelEvi ev;
    readonly Action seritYenile, tazele, yeni;
    readonly Func<Kategori, bool> sil;
    readonly DockPanel baslik = new() { Margin = new(0, 0, 6, 0), MinHeight = 32 };
    readonly StackPanel govde = new() { Margin = new(0, 0, 8, 0), MaxWidth = EnCokEn, HorizontalAlignment = HorizontalAlignment.Stretch };
    readonly Dictionary<AyarBolumu, Button> bolumler = [];

    public FrameworkElement Gorunus { get; }
    Ayarlar A => ev.Ayarlar;

    public AyarSayfasi(IPanelEvi ev, Action seritYenile, Action tazele, Action yeni, Func<Kategori, bool> sil)
    {
        (this.ev, this.seritYenile, this.tazele, this.yeni, this.sil) = (ev, seritYenile, tazele, yeni, sil);
        var sol = new StackPanel { Width = 158 };
        var ad = Parca.Yazi("Ayarlar", 17, kalin: true);
        ad.Margin = new(10, 4, 0, 12);
        sol.Children.Add(ad);
        foreach (var (b, yazi, simge) in new[] { (AyarBolumu.Gorunum, "Görünüm", "goz"), (AyarBolumu.Konum, "Konum", "konum"), (AyarBolumu.Davranis, "Davranış", "pencere"), (AyarBolumu.Kategoriler, "Kategoriler", "kare"), (AyarBolumu.Renkler, "Renkler", "palet") })
        {
            var y = Parca.Yazi(yazi, 13.5);
            y.Margin = new(9, 0, 0, 0);
            var d = Parca.Dugme(new StackPanel { Orientation = Orientation.Horizontal, Children = { Simgeler.Duz(simge, 19), y } }, "Dugme", null, () => Goster(b));
            AutomationProperties.SetName(d, yazi);
            (d.HorizontalContentAlignment, d.Padding, d.Margin) = (HorizontalAlignment.Left, new(9, 7, 9, 7), new(0, 0, 0, 3));
            bolumler[b] = d;
            sol.Children.Add(d);
        }
        var cizgi = new Border { Width = 1, Margin = new(14, 0, 20, 0) };
        cizgi.SetResourceReference(Border.BackgroundProperty, "Ayrac");
        var sayfa = new DockPanel();
        DockPanel.SetDock(sol, Dock.Left);
        DockPanel.SetDock(cizgi, Dock.Left);
        DockPanel.SetDock(baslik, Dock.Top);
        sayfa.Children.Add(sol);
        sayfa.Children.Add(cizgi);
        sayfa.Children.Add(baslik);
        sayfa.Children.Add(new ScrollViewer { Content = govde, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false, Margin = new(0, 10, 0, 0) });
        Gorunus = sayfa;
        Goster(sonBolum);
    }

    public void Goster(AyarBolumu b)
    {
        sonBolum = b;
        foreach (var (k, d) in bolumler) Parca.Sec(d, k == b);
        baslik.Children.Clear();
        govde.Children.Clear();
        ev.Bildir("");
        switch (b)
        {
            case AyarBolumu.Gorunum: Gorunum(); break;
            case AyarBolumu.Konum: Konum(); break;
            case AyarBolumu.Davranis: Davranis(); break;
            case AyarBolumu.Kategoriler: KategoriListesi(); break;
            default: RenkListesi(); break;
        }
    }

    void Baslik(string ad, string aciklama, Button? sag = null)
    {
        if (sag is not null) { DockPanel.SetDock(sag, Dock.Right); sag.VerticalAlignment = VerticalAlignment.Center; baslik.Children.Add(sag); }
        baslik.Children.Add(new StackPanel { Children = { Parca.Yazi(ad, 16, kalin: true), Aciklama(aciklama) } });
    }

    static TextBlock Aciklama(string metin)
    {
        var y = Parca.Yazi(metin, 12, "SonukYazi");
        (y.TextWrapping, y.Margin) = (TextWrapping.Wrap, new(0, 2, 0, 0));
        return y;
    }

    // ---- Bölümler ----

    void Gorunum()
    {
        Baslik("Görünüm", "Çubuğun üstündeki kartlar nasıl dursun?");
        Grup(
            Satir("Kartların arası", "Daraltınca çubuk kısalır.", Dilimler("Kartların arası", [.. new[] { "Bitişik", "Dar", "Orta", "Geniş" }.Select((ad, i) => (ad, i))], () => A.Aralik, i => { A.Aralik = i; Kur(); })),
            Satir("Kartların adı", "Kapalıyken yalnız simgeler kalır, üstüne gelince adı çıkar.", Anahtar("Kartların adı", A.Adlar, x => { A.Adlar = x; Kur(); })));
    }

    void Davranis()
    {
        Baslik("Davranış", "Çubuk ne zaman görünsün?");
        var bekleme = Satir("Kenarda bekleme", "Çubuk çıkana kadar fare kenarda ne kadar beklesin?",
            Dilimler("Kenarda bekleme", [("0,4 sn", 400), ("0,8 sn", 800), ("1,5 sn", 1500)], () => A.KenarBekleme, ms => { A.KenarBekleme = ms; ev.Kaydet(); }));
        void Ac(bool acik) => (bekleme.IsEnabled, bekleme.Opacity) = (acik, acik ? 1 : .4);
        Ac(!A.HepUstte);
        Grup(
            Satir("Pencerelerin önünde kalsın", "Kapalıyken arkada durur, fare kenarda bekleyince öne çıkar.", Anahtar("Pencerelerin önünde kalsın", A.HepUstte, x => { ev.OndeKalsin(x); Ac(!x); })),
            bekleme);
    }

    /// <summary>Ekranların gerçek oranında küçük resmi. Kenara basınca çubuk oraya gider.</summary>
    void Konum()
    {
        Baslik("Konum", "Çubuk nereye yapışsın? Ekranın o kenarına bas.");
        var ekranlar = Win.Ekranlar();
        if (ekranlar.Count == 0) return;
        var (sol, ust) = (ekranlar.Min(e => e.Tamami.Sol), ekranlar.Min(e => e.Tamami.Ust));
        var (en, boy) = (ekranlar.Max(e => e.Tamami.Sag) - sol, ekranlar.Max(e => e.Tamami.Alt) - ust);
        var k = Math.Min(540.0 / en, 214.0 / boy);
        var simdiki = ekranlar.Exists(e => e.Ad == A.Ekran) ? A.Ekran : ekranlar.Find(e => e.Ana).Ad;
        var harita = new Canvas { Width = en * k, Height = boy * k, HorizontalAlignment = HorizontalAlignment.Left, Margin = new(0, 4, 0, 0) };
        foreach (var e in ekranlar)
        {
            var ad = Win.EkranAdi(ekranlar, e);
            var ic = new Grid();
            var yazi = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { Parca.Yazi($"{ad.Split(',', ' ')[0]} ekran", 13, kalin: true), Parca.Yazi(e.Ana ? "Ana ekran" : $"{e.Tamami.En} × {e.Tamami.Boy}", 11.5, "SonukYazi") } };
            foreach (TextBlock t in yazi.Children) t.HorizontalAlignment = HorizontalAlignment.Center;
            ic.Children.Add(yazi);
            foreach (var (kenar, kisa, yatay, dikey) in new[]
            {
                ("Ust", "Üst", HorizontalAlignment.Center, VerticalAlignment.Top), ("Alt", "Alt", HorizontalAlignment.Center, VerticalAlignment.Bottom),
                ("Sol", "Sol", HorizontalAlignment.Left, VerticalAlignment.Center), ("Sag", "Sağ", HorizontalAlignment.Right, VerticalAlignment.Center),
            })
            {
                var d = Parca.Dugme(kisa, "DoluDugme", null, () => { ev.Yapistir(kenar, e.Ad); tazele(); });
                AutomationProperties.SetName(d, $"{ad}: {kisa}");
                (d.HorizontalAlignment, d.VerticalAlignment, d.Margin, d.Padding, d.FontSize) = (yatay, dikey, new(6), new(0), 12);
                (d.Width, d.Height) = kenar is "Ust" or "Alt" ? (Math.Max(60, e.Tamami.En * k * .42), 24d) : (40d, Math.Max(36, e.Tamami.Boy * k * .4));
                if (e.Ad == simdiki && kenar == A.Kenar) d.SetResourceReference(Control.BackgroundProperty, "Vurgulu");
                ic.Children.Add(d);
            }
            var kutu = new Border { Width = Math.Max(120, e.Tamami.En * k - 8), Height = Math.Max(90, e.Tamami.Boy * k - 4), CornerRadius = new(12), BorderThickness = new(e.Ad == simdiki ? 2 : 1), Child = ic };
            kutu.SetResourceReference(Border.BackgroundProperty, "Kutu");
            kutu.SetResourceReference(Border.BorderBrushProperty, e.Ad == simdiki ? "Vurgu" : "Kenar");
            Canvas.SetLeft(kutu, (e.Tamami.Sol - sol) * k);
            Canvas.SetTop(kutu, (e.Tamami.Ust - ust) * k);
            harita.Children.Add(kutu);
        }
        govde.Children.Add(harita);
        var not = Aciklama(A.Kenar is null ? "Çubuk şu an serbest: tutup sürüklediğin yerde durur." : "Çubuğu tutup kenardan uzağa sürüklersen serbest kalır.");
        not.Margin = new(0, 12, 0, 0);
        govde.Children.Add(not);
    }

    void KategoriListesi()
    {
        Baslik("Kategoriler", "Adını yaz, rengine veya simgesine basıp değiştir. Oklar sırasını değiştirir.", Parca.Dugme("+ Yeni kategori", "DoluDugme", null, yeni));
        var hepsi = A.Kategoriler;
        var liste = IkiSutun();
        for (var i = 0; i < hepsi.Count; i++)
        {
            var (k, sira) = (hepsi[i], i);
            var ad = Parca.Kutu(k.Ad, "Kategori adı", double.NaN);
            (ad.MaxLength, ad.Margin) = (30, new(4, 0, 6, 0));
            ad.TextChanged += (_, _) => { if (ad.Text.Trim() is { Length: > 0 } y) { k.Ad = y; Degisti(); } };
            var simge = Parca.Dugme(Simgeler.Duz(k.Simge, 20), "Dugme", "Simgesini değiştir", () => { });
            simge.Click += (_, _) => SimgeMenusu(k, simge);
            liste.Children.Add(RenkSatiri(ad, simge, () => k.Renk, r => { k.Renk = r; Degisti(); },
                Dugmecik("sol", "Öne al", () => Kaydir(sira, -1), sira > 0),
                Dugmecik("sag", "Arkaya al", () => Kaydir(sira, 1), sira < hepsi.Count - 1),
                Dugmecik("carpi", "Kategoriyi sil", () => sil(k), true)));
        }
        govde.Children.Add(liste);
    }

    void RenkListesi()
    {
        Baslik("Renkler", "Kutucuğa bas veya renk kodunu yaz, hemen değişir.", Parca.Dugme("İlk renklere dön", "DoluDugme", "Kategori renkleri de ilk hâline döner", IlkRenkler));
        var r = A.Renkler;
        var liste = IkiSutun();
        void Ekle(string ad, Func<string> oku, Action<string> yaz)
        {
            var y = Parca.Yazi(ad, 13.5);
            y.Margin = new(8, 0, 6, 0);
            liste.Children.Add(RenkSatiri(y, null, oku, x => { yaz(x); Renkler.Uygula(A.Renkler); Degisti(); OkunurMu(); }));
        }
        Ekle("Zemin", () => r.Zemin, x => r.Zemin = x);
        Ekle("Vurgu", () => r.Vurgu, x => r.Vurgu = x);
        Ekle("Uyarı (%65 üstü)", () => r.Uyari, x => r.Uyari = x);
        Ekle("Çok yüksek (%85 üstü)", () => r.CokYuksek, x => r.CokYuksek = x);
        Ekle("İndirilenler kartı", () => r.Indirilenler, x => r.Indirilenler = x);
        Ekle("Ekran resmi kartı", () => r.EkranResimleri, x => r.EkranResimleri = x);
        govde.Children.Add(liste);
    }

    // ---- Parçalar ----

    /// <summary>Satırları tek kutuda toplar, aralarına ince çizgi çeker.</summary>
    void Grup(params FrameworkElement[] satirlar)
    {
        var s = new StackPanel();
        for (var i = 0; i < satirlar.Length; i++)
        {
            if (i > 0)
            {
                var c = new Border { Height = 1, Margin = new(16, 0, 16, 0) };
                c.SetResourceReference(Border.BackgroundProperty, "Ayrac");
                s.Children.Add(c);
            }
            s.Children.Add(satirlar[i]);
        }
        var g = new Border { CornerRadius = new(14), Child = s };
        g.SetResourceReference(Border.BackgroundProperty, "Kutu");
        govde.Children.Add(g);
    }

    static DockPanel Satir(string ad, string aciklama, FrameworkElement sag)
    {
        var d = new DockPanel { Margin = new(16, 13, 16, 13) };
        DockPanel.SetDock(sag, Dock.Right);
        (sag.VerticalAlignment, sag.Margin) = (VerticalAlignment.Center, new(18, 0, 0, 0));
        d.Children.Add(sag);
        d.Children.Add(new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { Parca.Yazi(ad, 14), Aciklama(aciklama) } });
        return d;
    }

    /// <summary>Yan yana duran seçeneklerden biri.</summary>
    static Border Dilimler(string ad, (string Yazi, int Deger)[] secenekler, Func<int> oku, Action<int> yaz)
    {
        var s = new StackPanel { Orientation = Orientation.Horizontal };
        var hepsi = new List<(Button D, int Deger)>();
        void Isaretle() { foreach (var (d, v) in hepsi) d.SetResourceReference(Control.BackgroundProperty, v == oku() ? "Vurgulu" : "Bos"); }
        foreach (var (yazi, deger) in secenekler)
        {
            var d = Parca.Dugme(yazi, "Dilim", null, () => { yaz(deger); Isaretle(); });
            AutomationProperties.SetName(d, $"{ad}: {yazi}");
            hepsi.Add((d, deger));
            s.Children.Add(d);
        }
        Isaretle();
        var k = new Border { CornerRadius = new(11), Padding = new(3), Child = s };
        k.SetResourceReference(Border.BackgroundProperty, "Ustunde");
        return k;
    }

    static CheckBox Anahtar(string ad, bool acik, Action<bool> yaz)
    {
        var c = new CheckBox { IsChecked = acik };
        c.SetResourceReference(FrameworkElement.StyleProperty, "Anahtar");
        AutomationProperties.SetName(c, ad);
        c.Click += (_, _) => yaz(c.IsChecked == true);
        return c;
    }

    /// <summary>Yer varsa iki, yoksa tek sütun.</summary>
    static UniformGrid IkiSutun()
    {
        var g = new UniformGrid { Columns = 2, Margin = new(0, 0, -8, 0) };
        g.SizeChanged += (_, e) => g.Columns = e.NewSize.Width < 620 ? 1 : 2;
        return g;
    }

    Border RenkSatiri(FrameworkElement ad, UIElement? simge, Func<string> oku, Action<string> yaz, params UIElement[] sag)
    {
        var kod = Parca.Kutu(oku(), "#3A86F0", 80);
        (kod.MaxLength, kod.FontFamily) = (7, new("Consolas"));
        var renk = new Border { Width = 26, Height = 26, CornerRadius = new(8), Background = Renkler.Firca(oku()), BorderThickness = new(1) };
        renk.SetResourceReference(Border.BorderBrushProperty, "Kenar");
        void Ver(string r) { renk.Background = Renkler.Firca(r); if (r != oku()) yaz(r); }
        kod.TextChanged += (_, _) => { ev.Bildir(""); if (RenkKodu.Duzelt(kod.Text) is { } r) Ver(r); };
        kod.LostKeyboardFocus += (_, _) =>
        {
            if (RenkKodu.Duzelt(kod.Text) is null) ev.Bildir($"\"{kod.Text}\" bir renk kodu değil. Örneğin #3A86F0 yaz. Renk değişmedi.");
            kod.Text = oku();
        };
        var sec = Parca.Dugme(renk, "Dugme", "Renk seç", () =>
        {
            using (ev.Tut())
                if (Win.RenkSec(new WindowInteropHelper(Window.GetWindow(kod)!).Handle, oku()) is { } r) kod.Text = r;
        });
        sec.Padding = new(3);
        var satir = new DockPanel { VerticalAlignment = VerticalAlignment.Center };
        var sagda = new StackPanel { Orientation = Orientation.Horizontal, Children = { kod } };
        foreach (var x in sag) sagda.Children.Add(x);
        DockPanel.SetDock(sagda, Dock.Right);
        satir.Children.Add(sagda);
        foreach (var x in new[] { sec, simge }) if (x is not null) { DockPanel.SetDock(x, Dock.Left); satir.Children.Add(x); }
        satir.Children.Add(ad);
        var kart = new Border { CornerRadius = new(12), Padding = new(8, 6, 8, 6), Margin = new(0, 0, 8, 8), Child = satir };
        kart.SetResourceReference(Border.BackgroundProperty, "Kutu");
        return kart;
    }

    static Button Dugmecik(string simge, string ad, Action tikla, bool acik)
    {
        var d = Parca.Dugme(Simgeler.Duz(simge, 16), "Dugme", ad, tikla);
        (d.IsEnabled, d.Padding) = (acik, new(4));
        return d;
    }

    void SimgeMenusu(Kategori k, Button d)
    {
        var w = new WrapPanel { Width = 216 };
        var p = new Popup { PlacementTarget = d, StaysOpen = false, AllowsTransparency = true };
        foreach (var s in Simgeler.Secilebilir)
        {
            var ad = s;
            w.Children.Add(Parca.Dugme(Simgeler.Renkli(ad, k.Renk, 26), "Dugme", ad, () => { k.Simge = ad; d.Content = Simgeler.Duz(ad, 20); p.IsOpen = false; Degisti(); }));
        }
        var z = new Border { CornerRadius = new(12), BorderThickness = new(1), Padding = new(6), Child = w };
        z.SetResourceReference(Border.BackgroundProperty, "Zemin");
        z.SetResourceReference(Border.BorderBrushProperty, "Kenar");
        p.Child = z;
        var tut = ev.Tut();
        p.Closed += (_, _) => tut.Dispose();
        p.IsOpen = true;
    }

    // ---- Değiştirme ----

    void Kaydir(int i, int yon)
    {
        var l = A.Kategoriler;
        (l[i], l[i + yon]) = (l[i + yon], l[i]);
        Degisti();
        Goster(AyarBolumu.Kategoriler);
    }

    void IlkRenkler()
    {
        var l = A.Kategoriler;
        for (var i = 0; i < l.Count; i++) l[i].Renk = Kategori.IlkRenk(l[i].Ad, i);
        A.Renkler = new PanelRenkleri();
        Renkler.Uygula(A.Renkler);
        Degisti();
        Goster(AyarBolumu.Renkler);
    }

    void Kur() { ev.CubuguKur(); ev.Kaydet(); }
    void Degisti() { seritYenile(); ev.Kaydet(); }

    void OkunurMu()
    {
        var r = A.Renkler;
        var zor = new[] { ("Vurgu", r.Vurgu), ("Uyarı", r.Uyari), ("Çok yüksek", r.CokYuksek) }.Where(x => RenkKodu.Karsitlik(x.Item2, r.Zemin) < 1.8).Select(x => x.Item1).ToList();
        ev.Bildir(zor.Count == 0 ? "" : $"{string.Join(", ", zor)} rengi bu zeminde zor seçiliyor.");
    }
}
