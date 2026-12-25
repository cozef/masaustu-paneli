using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using MasaustuPaneli.Cekirdek;
using MasaustuPaneli.Ekran;
using MasaustuPaneli.Moduller.Kategoriler;
using MasaustuPaneli.Moduller.Masaustu;

namespace MasaustuPaneli.Moduller.Menu;

/// <summary>
/// Dört kareye tıklayınca açılan küçük menü: bilgisayar, oturum klasörü, ayarlar gibi hep el altında duracaklar.
/// Ayrı bir pencerede açılır, çubuk büyümez.
/// </summary>
internal sealed class KareMenu
{
    readonly IPanelEvi ev;
    readonly KategoriSeridi serit;
    readonly SimgeYukleyici simgeler = new();
    readonly StackPanel satirlar = new();
    readonly Popup pencere;

    /// <summary>Bir satıra veya alttaki düğmelere basıldı; menü kapanıp iş yapılmalı.</summary>
    public event Action<Action>? Secildi;

    public KareMenu(IPanelEvi ev, FrameworkElement cubuk, KategoriSeridi serit, MasaustuSayfasi masaustu)
    {
        (this.ev, this.serit) = (ev, serit);
        var cizgi = new Border { Height = 1, Margin = new(8, 6, 8, 6) };
        cizgi.SetResourceReference(Border.BackgroundProperty, "Ayrac");
        var kutu = new StackPanel { Children = { satirlar, cizgi, AltSatir("arti", "Ekle", () => serit.EkleAc(Menu)), AltSatir("kalem", "Düzenle", () => serit.KategoriAc(Menu)), MasaustuSatiri(masaustu) } };
        Gorunus = new Border { CornerRadius = new(16), BorderThickness = new(1), Padding = new(7), Margin = new(6), MinWidth = 220, MaxWidth = 300, Child = new ScrollViewer { Content = kutu, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false } };
        Gorunus.SetResourceReference(Border.BackgroundProperty, "Zemin");
        Gorunus.SetResourceReference(Border.BorderBrushProperty, "Kenar");
        Gorunus.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "Yazi");
        KeyboardNavigation.SetDirectionalNavigation(Gorunus, KeyboardNavigationMode.Cycle);
        serit.BirakmaYeri(Gorunus, Menu, null, () => null);
        pencere = new Popup { Child = Gorunus, PlacementTarget = cubuk, StaysOpen = true, AllowsTransparency = true, PopupAnimation = PopupAnimation.None };
    }

    Kategori Menu => ev.Ayarlar.Menu;
    public Border Gorunus { get; }
    public bool Acik => pencere.IsOpen;
    /// <summary>Satır sürüklenirken menü kapanmaz.</summary>
    public bool Surukleniyor { get; private set; }

    public bool FareUstunde(int x, int y) =>
        PresentationSource.FromVisual(Gorunus) is HwndSource h && Win.GetWindowRect(h.Handle, out var c) && x >= c.Sol && x < c.Sag && y >= c.Ust && y < c.Alt;

    public void Ac(string? kenar, double olcek, double enCokBoy)
    {
        pencere.IsOpen = false; // açıkken yer değişmez, içi yenilenirken baştan açılır
        pencere.Placement = kenar switch { "Alt" => PlacementMode.Top, "Sol" => PlacementMode.Right, "Sag" => PlacementMode.Left, _ => PlacementMode.Bottom };
        (pencere.VerticalOffset, pencere.HorizontalOffset) = kenar switch { "Alt" => (-3, 0), "Sol" => (0, 3), "Sag" => (0, -3), _ => (3d, 0d) };
        Gorunus.LayoutTransform = new ScaleTransform(olcek, olcek);
        Gorunus.MaxHeight = enCokBoy;
        Gorunus.CornerRadius = new(Math.Min(16, ev.Ayarlar.Kose)); // çubuğun köşesine uyar
        Doldur();
        pencere.IsOpen = true;
        (satirlar.Children.Count > 0 ? satirlar.Children[0] : null)?.Focus();
    }

    public void Kapat()
    {
        pencere.IsOpen = false;
        simgeler.Birak();
    }

    void Doldur()
    {
        satirlar.Children.Clear();
        var istek = new List<(Oge, Action<bool, bool, ImageSource?>)>();
        foreach (var o in Menu.Ogeler) satirlar.Children.Add(Satir(o, istek));
        if (Menu.Ogeler.Count == 0)
        {
            var y = Parca.Yazi("Menü boş. \"Ekle\"ye bas veya buraya bir şey bırak.", renk: "SonukYazi");
            (y.TextWrapping, y.Margin) = (TextWrapping.Wrap, new(10, 6, 10, 4));
            satirlar.Children.Add(y);
        }
        simgeler.Yukle(istek, true);
    }

    static Button Duzen(FrameworkElement simge, string ad, string renk, Action tikla)
    {
        var y = Parca.Yazi(ad, 13.5, renk);
        (y.Margin, y.TextTrimming) = (new(12, 0, 8, 0), TextTrimming.CharacterEllipsis);
        var p = new DockPanel();
        DockPanel.SetDock(simge, Dock.Left);
        p.Children.Add(simge);
        p.Children.Add(y);
        var d = Parca.Dugme(p, "Dugme", null, tikla);
        AutomationProperties.SetName(d, ad);
        (d.HorizontalContentAlignment, d.Padding) = (HorizontalAlignment.Stretch, new(8, 6, 8, 6));
        return d;
    }

    Button AltSatir(string simge, string ad, Action is_)
    {
        var s = Simgeler.Duz(simge, 18);
        s.Margin = new(5, 0, 5, 0);
        return Duzen(s, ad, "SonukYazi", () => Secildi?.Invoke(is_));
    }

    /// <summary>Sağında, kategorisi olmayan yeni gelenlerin sayısı durur.</summary>
    Button MasaustuSatiri(MasaustuSayfasi masaustu)
    {
        var d = AltSatir("ekran", "Masaüstü", masaustu.Ac);
        var sayi = Parca.Yazi("", 12, "Uyari", true);
        sayi.Margin = new(0, 0, 4, 0);
        DockPanel.SetDock(sayi, Dock.Right);
        ((DockPanel)d.Content).Children.Insert(1, sayi);
        masaustu.YeniSayisi += n => sayi.Text = n > 0 ? $"{n} yeni" : "";
        return d;
    }

    void Calistir(Oge o, bool yeni = false) => Secildi?.Invoke(() =>
    {
        if (serit.Calistir(o, yeni) is not { } hata) return;
        serit.KategoriAc(Menu); // açılamadı: nedeni yazılsın, oradan düzeltilsin
        ev.Bildir(hata);
    });

    Button Satir(Oge o, List<(Oge, Action<bool, bool, ImageSource?>)> istek)
    {
        var yer = new Border { Width = 28, Height = 28, Child = Kabuk.Internet(o.Yol) ? Simgeler.Renkli("dunya", Menu.Renk, 28) : null };
        var d = Duzen(yer, o.Ad, "Yazi", () => Calistir(o));
        istek.Add((o, (var_, klasor, resim) =>
        {
            if (!var_) { d.Opacity = .45; d.ToolTip = $"Yerinde yok: {o.Yol}"; yer.Child = Simgeler.Duz("carpi", 24); }
            else if (OgeSimgesi.Ciz(o, 28) is { } secilen) yer.Child = secilen;
            else if (klasor) yer.Child = Simgeler.Klasor(Menu.Renk, 28);
            else if (resim is not null) yer.Child = new Image { Source = resim, Width = 28, Height = 28 };
            else yer.Child ??= Simgeler.Duz("belge", 24);
        }));
        d.ContextMenu = new ContextMenu { Items =
        {
            Parca.Secenek("Aç", () => Calistir(o)),
            Parca.Secenek("Simgesini değiştir…", () => Secildi?.Invoke(() => serit.OgeDuzenle(o, Menu))),
            Parca.Secenek("Menüden çıkar (dosya silinmez)", () => { Menu.Ogeler.Remove(o); Kabuk.KopyaSil(o, Ayarlar.Klasor); ev.Kaydet(); Doldur(); }),
        } };
        Parca.Surukle(d, () => { Surukleniyor = true; return new DataObject(KategoriSeridi.IcVeri, o); }, bitti: _ => Surukleniyor = false);
        serit.BirakmaYeri(d, Menu, o, () => d);
        return d;
    }
}
