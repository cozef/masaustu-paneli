using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using MasaustuPaneli.Cekirdek;
using MasaustuPaneli.Ekran;
using MasaustuPaneli.Moduller.Kategoriler;
using Is = MasaustuPaneli.Cekirdek.Araclar;

namespace MasaustuPaneli.Moduller.Araclar;

/// <summary>Çubuktaki araç kutusu (ara, ekran resmi al, sesli yaz, emoji) ve panelin altındaki araç sırası.</summary>
internal sealed class AracDugmeleri
{
    static readonly object NotSahibi = new();
    readonly IPanelEvi ev;
    readonly Button simge, cop, not;
    readonly TextBlock simgeYazi, copYazi;
    Action? notKaydet;
    string? kaydedilmeyenNot; // diske yazılamadı; yazılana kadar burada durur
    readonly DispatcherTimer notYeniden = new() { Interval = TimeSpan.FromSeconds(5) };

    public StackPanel Cubukta { get; } = new() { Orientation = Orientation.Horizontal };
    public Border Kutu { get; } = new() { CornerRadius = new(12), Padding = new(2), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    public WrapPanel Altta { get; } = new();

    public AracDugmeleri(IPanelEvi ev, Action ara)
    {
        this.ev = ev;
        Kutu.SetResourceReference(Border.BackgroundProperty, "Ustunde");
        Kutu.Child = Cubukta;
        notYeniden.Tick += (_, _) => { if (kaydedilmeyenNot is { } n && !HizliNot.Yaz(Ayarlar.Klasor, n)) return; kaydedilmeyenNot = null; notYeniden.Stop(); };
        Cubukta.Children.Add(Kucuk("ara", "Ara", ara));
        Cubukta.Children.Add(Kucuk("kamera", "Ekran resmi al", () => ev.OncekineGec(() => Bas(Is.Win, Is.Shift, Is.S))));
        Cubukta.Children.Add(Kucuk("mikrofon", "Sesli yaz: önce yazacağın yere tıkla, sonra buna bas", () => ev.OncekineGec(() => Bas(Is.Win, Is.H))));

        var gulen = Kucuk("gulen", "Emoji ve hazır mesaj", ev.EmojiAc);
        gulen.Focusable = false; // nota yazarken basılınca imleç notta kalsın
        Cubukta.Children.Add(gulen);
        Cubukta.Children.Add(not = Kucuk("kalem", "Hızlı not", NotAc));

        Button pano = null!;
        (pano, _) = Alt("pano", "Pano geçmişi", () => ev.PanoGecmisi(pano));
        (simge, simgeYazi) = Alt("goz", "Simgeleri gizle", SimgeDegistir);
        Alt("kilit", "Kilitle", () => { ev.Cekil(); if (!Is.Kilitle()) Kayit.Yaz("kilitlenemedi", new Win32Exception()); });
        (cop, copYazi) = Alt("cop", "Çöpü boşalt…", CopBosalt);
        ev.SahipDegisti += () => { if (ev.AcikSahip != NotSahibi) { notKaydet?.Invoke(); notKaydet = null; } Parca.Sec(not, ev.AcikSahip == NotSahibi); if (ev.AcikSahip is not null) Yenile(); };
    }

    static Button Kucuk(string s, string ad, Action tikla)
    {
        var d = Parca.Dugme(Simgeler.Duz(s, 22), "Dugme", ad, tikla);
        (d.Width, d.Height, d.VerticalAlignment) = (38, 42, VerticalAlignment.Center);
        return d;
    }

    (Button, TextBlock) Alt(string s, string ad, Action tikla)
    {
        var y = Parca.Yazi(ad, 12.5);
        y.Margin = new(7, 0, 0, 0);
        var d = Parca.Dugme(new StackPanel { Orientation = Orientation.Horizontal, Children = { Simgeler.Duz(s, 18), y } }, "DoluDugme", null, tikla);
        System.Windows.Automation.AutomationProperties.SetName(d, ad);
        (d.Margin, d.Padding) = (new(0, 0, 8, 0), new(11, 6, 12, 6));
        Altta.Children.Add(d);
        return (d, y);
    }

    static void Bas(params ushort[] tuslar)
    {
        try { Is.TusGonder(tuslar); } catch (InvalidOperationException h) { Kayit.Yaz("araç açılamadı", h); }
    }

    async void Yenile()
    {
        SimgeYazisi();
        var c = await Task.Run(CopOku); // çok dolu çöp kutusunu saymak zaman alabilir
        (cop.IsEnabled, copYazi.Text) = c is { Adet: 0 } ? (false, "Çöp kutusu boş") : (true, "Çöpü boşalt…");
        cop.ToolTip = c is var (adet, bayt) && adet > 0 ? $"{adet} öğe, {Cekirdek.SonDosyalar.BoyutYazisi(bayt)}" : null;
    }

    void SimgeYazisi()
    {
        var g = Is.SimgelerGorunuyor;
        simge.IsEnabled = g is not null;
        simgeYazi.Text = g == false ? "Simgeleri göster" : "Simgeleri gizle";
    }

    void SimgeDegistir()
    {
        if (!Is.SimgeleriDegistir()) ev.Bildir("Masaüstü simgeleri değiştirilemedi.");
        SimgeYazisi();
    }

    async void CopBosalt()
    {
        if (await Task.Run(CopOku) is not var (adet, bayt)) { ev.Bildir("Çöp kutusuna bakılamadı."); return; }
        if (adet == 0) { Yenile(); return; }
        using (ev.Tut())
        {
            if (!Onay($"Çöp kutusundaki {adet} öğe ({Cekirdek.SonDosyalar.BoyutYazisi(bayt)}) kalıcı olarak silinsin mi?\n\nBu geri alınamaz.")) return;
            cop.IsEnabled = false;
            var oldu = await Task.Run(CopBosaltan);
            ev.Bildir(oldu ? "Çöp kutusu boşaltıldı." : "Çöp kutusu tam boşaltılamadı. Bir dosya kullanımda olabilir.");
        }
        Yenile();
    }

    // Testler gerçek çöp kutusuna dokunmasın diye değiştirilebilir.
    public Func<(long Adet, long Bayt)?> CopOku { get; set; } = Is.Cop;
    public Func<bool> CopBosaltan { get; set; } = Is.CopuBosalt;

    /// <summary>Hazır düğme "Hayır"dır; Enter'a yanlışlıkla basmak silmez. Testler yanıtı kendisi verir.</summary>
    public Func<string, bool> Onay { get; set; } = yazi =>
        MessageBox.Show(Application.Current.MainWindow!, yazi, "Çöpü boşalt", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;

    // ---- Hızlı not ----

    const string Kaydedilemedi = "Not şu an kaydedilemiyor. Disk dolu veya dosya kilitli olabilir; panel çalıştıkça yeniden denenecek.";

    void NotAc()
    {
        if (ev.AcikSahip == NotSahibi) { ev.PanelKapat(); return; }
        var metin = kaydedilmeyenNot ?? HizliNot.Oku(Ayarlar.Klasor);
        var kutu = Parca.Kutu(metin ?? "", "Aklındakini yaz, kendiliğinden kaydedilir…", double.NaN);
        (kutu.AcceptsReturn, kutu.TextWrapping, kutu.VerticalScrollBarVisibility, kutu.FontSize) = (true, TextWrapping.Wrap, ScrollBarVisibility.Auto, 14);
        (kutu.VerticalContentAlignment, kutu.IsReadOnly) = (VerticalAlignment.Top, metin is null);
        var (son, durum) = (kaydedilmeyenNot is null ? metin : null, Parca.Yazi("", 12.5, "SonukYazi"));
        durum.Margin = new(10, 2, 0, 0);

        void Kaydet()
        {
            if (metin is null || kutu.Text == son && kaydedilmeyenNot is null) return;
            if (HizliNot.Yaz(Ayarlar.Klasor, kutu.Text)) { (son, kaydedilmeyenNot) = (kutu.Text, null); durum.Text = "Kaydedildi"; }
            else { (son, kaydedilmeyenNot) = (null, kutu.Text); notYeniden.Start(); ev.Bildir(Kaydedilemedi); }
        }
        var bekle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
        bekle.Tick += (_, _) => { bekle.Stop(); Kaydet(); };
        kutu.TextChanged += (_, _) => { durum.Text = ""; bekle.Stop(); bekle.Start(); };

        var sayfa = new DockPanel { Margin = new(0, 0, 6, 0) };
        var ust = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(0, 0, 0, 10), Children = { Parca.Yazi("Hızlı not", 17, kalin: true), durum } };
        DockPanel.SetDock(ust, Dock.Top);
        sayfa.Children.Add(ust);
        sayfa.Children.Add(kutu);
        notKaydet = () => { bekle.Stop(); Kaydet(); };
        ev.PanelAc(NotSahibi, sayfa);
        if (kaydedilmeyenNot is not null) ev.Bildir(Kaydedilemedi);
        if (metin is null) ev.Bildir("Not dosyası şu an okunamıyor, bu yüzden yazmaya kapalı. Eski notun silinmedi.");
        kutu.Dispatcher.BeginInvoke(DispatcherPriority.Input, () => { kutu.Focus(); kutu.CaretIndex = kutu.Text.Length; });
    }
}
