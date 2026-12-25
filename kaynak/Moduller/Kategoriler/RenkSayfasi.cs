using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using MasaustuPaneli.Cekirdek;
using MasaustuPaneli.Ekran;

namespace MasaustuPaneli.Moduller.Kategoriler;

/// <summary>Her kategori ve panel rengi için bir kutucuk: tıkla veya kodunu yaz, hemen değişir.</summary>
internal sealed class RenkSayfasi
{
    readonly IPanelEvi ev;
    readonly Action seritYenile;
    readonly WrapPanel kategoriler = new(), panel = new();
    public FrameworkElement Gorunus { get; }

    public RenkSayfasi(IPanelEvi ev, Action seritYenile, Action yeni, Func<Kategori, bool> sil)
    {
        (this.ev, this.seritYenile) = (ev, seritYenile);
        var ust = new DockPanel { Margin = new(0, 0, 6, 0) };
        var ilk = Parca.Dugme("İlk renklere dön", "DoluDugme", null, IlkRenkler);
        var ekle = Parca.Dugme("+ Yeni kategori", "DoluDugme", null, yeni);
        foreach (var x in new[] { ilk, ekle }) { DockPanel.SetDock(x, Dock.Right); x.Margin = new(8, 0, 0, 0); ust.Children.Add(x); }
        ust.Children.Add(Parca.Yazi("Ayarlar", 17, kalin: true));

        var hepsi = ev.Ayarlar.Kategoriler;
        for (var i = 0; i < hepsi.Count; i++)
        {
            var (k, sira) = (hepsi[i], i);
            var ad = Parca.Kutu(k.Ad, "Kategori adı", 116);
            ad.MaxLength = 30;
            ad.TextChanged += (_, _) => { if (ad.Text.Trim() is { Length: > 0 } y) { k.Ad = y; Degisti(); } };
            var simge = new Button { ToolTip = "Simgesini değiştir", Content = Simgeler.Duz(k.Simge, 20) };
            simge.SetResourceReference(FrameworkElement.StyleProperty, "Dugme");
            simge.Click += (_, _) => SimgeMenusu(k, simge);
            kategoriler.Children.Add(Kart(simge, ad, () => k.Renk, r => { k.Renk = r; Degisti(); },
                Dugmecik("sol", "Sola al", () => Kaydir(sira, -1), sira > 0),
                Dugmecik("sag", "Sağa al", () => Kaydir(sira, 1), sira < hepsi.Count - 1),
                Dugmecik("carpi", "Kategoriyi sil", () => sil(k), true)));
        }

        var r = ev.Ayarlar.Renkler;
        PanelKarti("Zemin", () => r.Zemin, x => r.Zemin = x);
        PanelKarti("Vurgu", () => r.Vurgu, x => r.Vurgu = x);
        PanelKarti("Uyarı (%65 üstü)", () => r.Uyari, x => r.Uyari = x);
        PanelKarti("Çok yüksek (%85 üstü)", () => r.CokYuksek, x => r.CokYuksek = x);

        PanelKarti("İndirilenler düğmesi", () => r.Indirilenler, x => r.Indirilenler = x);
        PanelKarti("Ekran resmi düğmesi", () => r.EkranResimleri, x => r.EkranResimleri = x);

        var (b1, b2) = (Parca.Yazi("Kategoriler", 12.5, "SonukYazi"), Parca.Yazi("Panel", 12.5, "SonukYazi"));
        b1.Margin = b2.Margin = new(0, 2, 0, 6);
        Gorunus = Parca.Sayfa(ust, new StackPanel { Children = { CubukAyari(), b1, kategoriler, b2, panel } });
    }

    /// <summary>Çubuğun kenarı, kartların arası ve adların görünmesi.</summary>
    WrapPanel CubukAyari()
    {
        var a = ev.Ayarlar;
        var w = new WrapPanel { Margin = new(0, 0, 0, 6) };
        void Sira(string baslik, (string Ad, Func<bool> Secili, Action Yap)[] secenekler)
        {
            var y = Parca.Yazi(baslik, 12.5, "SonukYazi");
            y.Margin = new(0, 0, 8, 0);
            var s = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(0, 0, 22, 8), Children = { y } };
            var dugmeler = new List<(Button, Func<bool>)>();
            foreach (var (ad, secili, yap) in secenekler)
            {
                var d = Parca.Dugme(ad, "DoluDugme", null, () => { yap(); foreach (var (x, f) in dugmeler) Parca.Sec(x, f()); });
                System.Windows.Automation.AutomationProperties.SetName(d, $"{baslik}: {ad}");
                d.Margin = new(0, 0, 4, 0);
                Parca.Sec(d, secili());
                dugmeler.Add((d, secili));
                s.Children.Add(d);
            }
            w.Children.Add(s);
        }
        (string, Func<bool>, Action) Ayar(string ad, Func<bool> secili, Action yap) => (ad, secili, () => { yap(); ev.CubuguKur(); ev.Kaydet(); });
        (string, Func<bool>, Action) Yer(string ad, string kenar) => (ad, () => a.Kenar == kenar, () => { ev.Yapistir(kenar); TazeleIste?.Invoke(); });
        var ekranlar = Win.Ekranlar();
        var simdiki = ekranlar.Find(e => e.Ad == a.Ekran) is { Boyut: > 0 } s0 ? s0.Ad : ekranlar.Find(e => e.Ana).Ad;
        (string, Func<bool>, Action) Bekle(string ad, int ms) => (ad, () => a.KenarBekleme == ms, () => { a.KenarBekleme = ms; ev.Kaydet(); });
        Sira("Kartların arası", [.. new[] { "Bitişik", "Dar", "Orta", "Geniş" }.Select((ad, i) => Ayar(ad, () => a.Aralik == i, () => a.Aralik = i))]);
        Sira("Adları", [Ayar("Görünsün", () => a.Adlar, () => a.Adlar = true), Ayar("Gizlensin", () => !a.Adlar, () => a.Adlar = false)]);
        if (ekranlar.Count > 1) Sira("Ekran", [.. ekranlar.Select(e => ((string, Func<bool>, Action))(Win.EkranAdi(ekranlar, e), () => e.Ad == simdiki, () => { ev.Yapistir(a.Kenar ?? "Ust", e.Ad); TazeleIste?.Invoke(); }))]);
        Sira("Yapışsın", [Yer("Üste", "Ust"), Yer("Alta", "Alt"), Yer("Sola", "Sol"), Yer("Sağa", "Sag")]);
        Sira("Pencerelerin", [("Önünde kalsın", () => a.HepUstte, () => ev.OndeKalsin(true)), ("Arkasında dursun, kenarda bekleyince çıksın", () => !a.HepUstte, () => ev.OndeKalsin(false))]);
        Sira("Kenarda bekleme", [Bekle("Kısa", 400), Bekle("Orta", 800), Bekle("Uzun", 1500)]);
        return w;
    }

    void PanelKarti(string ad, Func<string> oku, Action<string> yaz)
    {
        var y = Parca.Yazi(ad);
        y.Margin = new(4, 0, 0, 4);
        panel.Children.Add(Kart(null, y, oku, x => { yaz(x); Renkler.Uygula(ev.Ayarlar.Renkler); Degisti(); OkunurMu(); }));
    }

    Border Kart(UIElement? sol, FrameworkElement ad, Func<string> oku, Action<string> yaz, params UIElement[] sag)
    {
        var kod = Parca.Kutu(oku(), "#3A86F0", 82);
        (kod.MaxLength, kod.FontFamily) = (7, new("Consolas"));
        var renk = new Border { Width = 34, Height = 34, CornerRadius = new(9), Background = Renkler.Firca(oku()), BorderThickness = new(1) };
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
        var alt = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(0, 4, 0, 0), Children = { kod } };
        foreach (var x in sag) alt.Children.Add(x);
        var orta = new StackPanel { Children = { sol is null ? ad : new StackPanel { Orientation = Orientation.Horizontal, Children = { ad, sol } }, alt } };
        var kart = new Border { CornerRadius = new(12), Padding = new(5, 7, 5, 7), Margin = new(0, 0, 8, 8), Width = 222, Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { sec, orta } } };
        kart.SetResourceReference(Border.BackgroundProperty, "Kutu");
        return kart;
    }

    static Button Dugmecik(string simge, string ad, Action tikla, bool acik)
    {
        var d = Parca.Dugme(Simgeler.Duz(simge, 16), "Dugme", ad, tikla);
        (d.IsEnabled, d.Padding) = (acik, new(3));
        return d;
    }

    void SimgeMenusu(Kategori k, Button d)
    {
        var w = new WrapPanel { Width = 216 };
        var p = new System.Windows.Controls.Primitives.Popup { PlacementTarget = d, StaysOpen = false, AllowsTransparency = true };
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

    void Kaydir(int i, int yon)
    {
        var l = ev.Ayarlar.Kategoriler;
        (l[i], l[i + yon]) = (l[i + yon], l[i]);
        Degisti();
        Tazele();
    }

    void IlkRenkler()
    {
        var l = ev.Ayarlar.Kategoriler;
        for (var i = 0; i < l.Count; i++) l[i].Renk = Kategori.IlkRenk(l[i].Ad, i);
        ev.Ayarlar.Renkler = new PanelRenkleri();
        Renkler.Uygula(ev.Ayarlar.Renkler);
        Degisti();
        Tazele();
    }

    /// <summary>Sayfayı yeniden kurar; çubuktaki şerit sayfayı bize geri açtırır.</summary>
    void Tazele() => TazeleIste?.Invoke();
    public Action? TazeleIste { get; set; }

    void Degisti() { seritYenile(); ev.Kaydet(); }

    void OkunurMu()
    {
        var r = ev.Ayarlar.Renkler;
        var zor = new[] { ("Vurgu", r.Vurgu), ("Uyarı", r.Uyari), ("Çok yüksek", r.CokYuksek) }.Where(x => RenkKodu.Karsitlik(x.Item2, r.Zemin) < 1.8).Select(x => x.Item1).ToList();
        ev.Bildir(zor.Count == 0 ? "" : $"{string.Join(", ", zor)} rengi bu zeminde zor seçiliyor.");
    }
}
