using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using MasaustuPaneli.Cekirdek;
using MasaustuPaneli.Ekran;
using MasaustuPaneli.Moduller.Kategoriler;
using Dosyalar = MasaustuPaneli.Cekirdek.SonDosyalar;

namespace MasaustuPaneli.Moduller.SonDosyalar;

/// <summary>
/// Uzun süredir İndirilenler'de duranları listeler. Seçimi kullanıcı yapar, bir kez daha sorulur,
/// seçilenler Geri Dönüşüm Kutusu'na gider. Kendiliğinden hiçbir şey silinmez.
/// </summary>
internal sealed class EskiSayfasi(IPanelEvi ev, Action geri)
{
    static readonly (string Ad, int Gun)[] sureler = [("1 ay", 30), ("3 ay", 90), ("6 ay", 180)];
    readonly SimgeYukleyici simgeler = new();
    readonly HashSet<string> secili = new(StringComparer.OrdinalIgnoreCase);
    readonly StackPanel alan = new() { Margin = new(0, 0, 6, 0) };
    List<SonDosya>? hepsi;
    int gun = 30;
    bool kapandi;
    Button gonder = null!, tumu = null!;

    // Testler gerçek çöp kutusuna dokunmasın ve soruyu kendisi yanıtlasın diye değiştirilebilir.
    public static Action<string[], nint> CopeAt { get; set; } = Cekirdek.Araclar.CopeAt;
    public static Func<string, bool> Onay { get; set; } = yazi =>
        MessageBox.Show(Application.Current.MainWindow!, yazi, "Çöp kutusuna gönder", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;

    List<SonDosya> Eskiler => hepsi is null ? [] : Dosyalar.Eskiler(hepsi, gun, DateTime.Now);

    public void Ac()
    {
        gonder = Parca.Dugme("", "DoluDugme", null, Gonder);
        tumu = Parca.Dugme("Hepsini seç", "DoluDugme", null, () =>
        {
            var e = Eskiler;
            if (e.TrueForAll(d => secili.Contains(d.Yol))) secili.Clear(); else foreach (var d in e) secili.Add(d.Yol);
            Doldur();
        });
        var sure = new StackPanel { Orientation = Orientation.Horizontal };
        var dilimler = new List<(Button, int)>();
        foreach (var (ad, g) in sureler)
        {
            var d = Parca.Dugme(ad, "Dilim", null, () => { gun = g; secili.Clear(); foreach (var (b, x) in dilimler) Parca.Sec(b, x == gun); Doldur(); });
            AutomationProperties.SetName(d, ad + "dan eski");
            Parca.Sec(d, g == gun);
            dilimler.Add((d, g));
            sure.Children.Add(d);
        }
        var ust = new DockPanel { Margin = new(0, 0, 6, 0) };
        foreach (var x in new FrameworkElement[] { gonder, tumu, sure }) { DockPanel.SetDock(x, Dock.Right); x.Margin = new(8, 0, 0, 0); ust.Children.Add(x); }
        var baslik = Parca.Yazi("Eski indirilenler", 17, kalin: true);
        baslik.TextTrimming = TextTrimming.CharacterEllipsis;
        var don = Parca.Dugme(Simgeler.Duz("sol", 20), "Dugme", "Geri", geri);
        DockPanel.SetDock(don, Dock.Left);
        ust.Children.Add(don);
        ust.Children.Add(baslik);
        var sayfa = Parca.Sayfa(ust, alan);
        sayfa.Unloaded += (_, _) => { kapandi = true; simgeler.Birak(); };
        Doldur();
        ev.PanelAc(DosyaYeri.Indirilenler, sayfa);
        Oku();
    }

    async void Oku()
    {
        List<SonDosya> yeni = [];
        try { yeni = await Task.Run(() => Dosyalar.OlculuListe()); }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { Kayit.Yaz("klasör okunamadı", h); if (!kapandi) ev.Bildir("Klasör okunamadı."); }
        if (kapandi) return;
        hepsi = yeni;
        secili.RemoveWhere(y => !yeni.Exists(d => d.Yol.Equals(y, StringComparison.OrdinalIgnoreCase)));
        Doldur();
    }

    void Doldur()
    {
        alan.Children.Clear();
        var eskiler = Eskiler;
        var istek = new List<(Oge, Action<bool, bool, ImageSource?>)>();
        foreach (var d in eskiler) alan.Children.Add(Satir(d, istek));
        if (eskiler.Count == 0) alan.Children.Add(Parca.Yazi(hepsi is null ? "Bakılıyor…" : $"{sureler.First(s => s.Gun == gun).Ad}dan uzun süredir duran bir şey yok.", renk: "SonukYazi"));
        tumu.Visibility = gonder.Visibility = eskiler.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        Sayilar();
        simgeler.Yukle(istek, true, boyut: 48);
    }

    void Sayilar()
    {
        var e = Eskiler;
        var s = e.FindAll(d => secili.Contains(d.Yol));
        tumu.Content = s.Count > 0 && s.Count == e.Count ? "Seçimi kaldır" : "Hepsini seç";
        gonder.IsEnabled = s.Count > 0;
        gonder.Content = s.Count == 0 ? "Çöpe gönder" : $"{s.Count} öğeyi çöpe gönder ({Dosyalar.BoyutYazisi(s.Sum(d => d.Boyut))})";
    }

    Button Satir(SonDosya d, List<(Oge, Action<bool, bool, ImageSource?>)> istek)
    {
        var isaret = Parca.Yazi("✓", 13, "Zemin", true);
        isaret.HorizontalAlignment = HorizontalAlignment.Center;
        var kutu = new Border { Width = 20, Height = 20, CornerRadius = new(6), BorderThickness = new(1.5), Margin = new(2, 0, 12, 0), Child = isaret };
        var simge = new Border { Width = 26, Height = 26, Margin = new(0, 0, 12, 0) };
        var ad = Parca.Yazi(d.Ad);
        ad.TextTrimming = TextTrimming.CharacterEllipsis;
        var zaman = Parca.Yazi(d.Iniyor ? "Yarım kalmış" : d.Zaman.ToString("d MMMM yyyy", new System.Globalization.CultureInfo("tr-TR")), 12.5, "SonukYazi");
        var boyut = Parca.Yazi(Dosyalar.BoyutYazisi(d.Boyut), 12.5, "SonukYazi");
        (zaman.Width, boyut.Width) = (130, 76);
        var p = new DockPanel();
        foreach (var x in new FrameworkElement[] { kutu, simge }) { DockPanel.SetDock(x, Dock.Left); p.Children.Add(x); }
        foreach (var x in new FrameworkElement[] { boyut, zaman }) { DockPanel.SetDock(x, Dock.Right); p.Children.Add(x); }
        p.Children.Add(ad);
        Button b = null!;
        void Goster()
        {
            var s = secili.Contains(d.Yol);
            isaret.Visibility = s ? Visibility.Visible : Visibility.Hidden;
            kutu.SetResourceReference(Border.BorderBrushProperty, s ? "Vurgu" : "SonukYazi");
            if (s) kutu.SetResourceReference(Border.BackgroundProperty, "Vurgu"); else kutu.Background = null;
            AutomationProperties.SetName(b, (s ? "Seçili: " : "Seç: ") + d.Ad);
        }
        b = Parca.Dugme(p, "Dugme", null, () => { if (!secili.Remove(d.Yol)) secili.Add(d.Yol); Goster(); Sayilar(); });
        (b.HorizontalContentAlignment, b.Padding, b.Margin, b.ToolTip) = (HorizontalAlignment.Stretch, new(10, 6, 8, 6), new(0, 0, 0, 5), d.Yol);
        b.SetResourceReference(Control.BackgroundProperty, "Kutu");
        var oge = new Oge { Yol = d.Yol, Ad = d.Ad };
        b.ContextMenu = new ContextMenu { Items = { Parca.Secenek("Aç", () => { if (Kabuk.Ac(oge) is { } hata) ev.Bildir(hata); else ev.Cekil(); }), Parca.Secenek("Yerini göster", () => { Kabuk.KlasordeGoster(oge); ev.Cekil(); }) } };
        istek.Add((oge, (_, k, resim) => simge.Child = k ? Simgeler.Klasor(ev.Ayarlar.Renkler.IndirilenlerKarti.Renk, 26) : resim is not null ? new Image { Source = resim } : Simgeler.Duz(d.Iniyor ? "indir" : "belge", 24)));
        Goster();
        return b;
    }

    void Gonder()
    {
        var giden = Eskiler.FindAll(d => secili.Contains(d.Yol) && (File.Exists(d.Yol) || Directory.Exists(d.Yol)));
        if (giden.Count == 0) { Oku(); return; }
        using (ev.Tut())
        {
            var adlar = string.Join("\n", giden.Take(8).Select(d => "•  " + d.Ad)) + (giden.Count > 8 ? $"\n…ve {giden.Count - 8} öğe daha" : "");
            if (!Onay($"Bu {giden.Count} öğe Geri Dönüşüm Kutusu'na gönderilsin mi?\n\n{adlar}\n\nVazgeçersen çöp kutusundan geri alabilirsin.")) return;
            try { CopeAt([.. giden.Select(d => d.Yol)], PresentationSource.FromVisual(alan) is HwndSource h ? h.Handle : 0); }
            catch (Exception h) { Kayit.Yaz("çöpe gönderilemedi", h); }
        }
        // Sonuç Windows'un yanıtından değil, diske bakılarak söylenir.
        var kalan = giden.Count(d => File.Exists(d.Yol) || Directory.Exists(d.Yol));
        ev.Bildir(kalan == 0 ? $"{giden.Count} öğe çöp kutusuna gönderildi. Geri almak istersen orada duruyor." : $"{giden.Count - kalan} öğe gönderildi, {kalan} öğe yerinde kaldı. Açık veya kullanımda olabilir.");
        Oku();
    }
}
