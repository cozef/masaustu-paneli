using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using MasaustuPaneli.Cekirdek;
using MasaustuPaneli.Ekran;
using MasaustuPaneli.Moduller.Kategoriler;
using Liste = MasaustuPaneli.Cekirdek.Kategoriler;

namespace MasaustuPaneli.Moduller.Masaustu;

/// <summary>
/// Kurdun menüsünden açılan masaüstü: önce kategorisi olmayan yeni gelenler, altında ötekiler.
/// Klasör Windows'un haberiyle izlenir, sürekli bakılmaz. Dosyalar taşınmaz ve silinmez.
/// </summary>
internal sealed class MasaustuSayfasi : IDisposable
{
    readonly IPanelEvi ev;
    readonly KategoriSeridi serit;
    readonly SimgeYukleyici simgeler = new();
    readonly List<FileSystemWatcher> izleyiciler = [];
    readonly DispatcherTimer bekle = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(400) };
    List<Oge>? hepsi;
    Action? doldur; // yalnız sayfa açıkken dolu
    readonly DispatcherTimer yeniden = new() { Interval = TimeSpan.FromSeconds(30) };
    bool digerleri, bastan;
    int okuma, enCok;

    /// <summary>Kategorisi olmayanların sayısı.</summary>
    public event Action<int>? YeniSayisi;

    public MasaustuSayfasi(IPanelEvi ev, KategoriSeridi serit)
    {
        (this.ev, this.serit) = (ev, serit);
        bekle.Tick += (_, _) => { bekle.Stop(); if (bastan) Izle(); else Oku(); };
        yeniden.Tick += (_, _) => Izle();
        ev.Kaydedildi += Goster; // kategoriye konmuş veya oradan çıkarılmış olabilir
    }

    /// <summary>Pencere göründükten sonra çağrılır: daha önce, arka plandan ekranın iş parçacığına dönülemez.</summary>
    public void Izle()
    {
        bastan = false;
        yeniden.Stop();
        Birak();
        foreach (var yol in Kabuk.MasaustuYerleri())
            try
            {
                var i = new FileSystemWatcher(yol) { NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName };
                void Degisti(object s, FileSystemEventArgs e) => bekle.Dispatcher.BeginInvoke(() => { simgeler.Unut(e.FullPath); bekle.Stop(); bekle.Start(); });
                i.Created += Degisti;
                i.Deleted += Degisti;
                i.Renamed += Degisti;
                i.Error += (_, _) => bekle.Dispatcher.BeginInvoke(() => { bastan = true; bekle.Start(); }); // çok değişiklik birden geldi veya klasör bir an gitti
                i.EnableRaisingEvents = true;
                izleyiciler.Add(i);
            }
            catch (Exception h) when (h is IOException or ArgumentException or UnauthorizedAccessException) { Kayit.Yaz("masaüstü izlenemedi", h); }
        enCok = Math.Max(enCok, izleyiciler.Count);
        if (izleyiciler.Count < enCok) yeniden.Start(); // klasör şu an yok: dönünce yine izlensin
        Oku();
    }

    void Birak() { foreach (var i in izleyiciler) i.Dispose(); izleyiciler.Clear(); }
    public void Dispose() { bekle.Stop(); yeniden.Stop(); Birak(); simgeler.Birak(); }

    async void Oku()
    {
        var bu = ++okuma;
        try
        {
            // Panelin kendi kısayolu listede durmaz
            var liste = await Task.Run(() => Kabuk.Masaustundekiler().FindAll(o => !(o.Yol.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) && string.Equals(AcikProgramlar.Hedef(o)?.Exe, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase))));
            if (bu != okuma) return; // sonradan başlayan okuma daha yenidir
            hepsi = liste;
            Goster();
        }
        catch (Exception h) { Kayit.Yaz("masaüstü okunamadı", h); }
    }

    Kategori? Yeri(Oge o) => Liste.Bul(ev.Ayarlar.Kategoriler.Append(ev.Ayarlar.Menu), o.Yol);

    void Goster()
    {
        if (hepsi is null) return;
        YeniSayisi?.Invoke(hepsi.Count(o => Yeri(o) is null));
        doldur?.Invoke();
    }

    public void Ac()
    {
        var alan = new StackPanel();
        var sayi = Parca.Yazi("", 12.5, "SonukYazi");
        sayi.Margin = new(10, 2, 0, 0);
        void Doldur()
        {
            alan.Children.Clear();
            if (hepsi is null) { alan.Children.Add(Parca.Yazi("Bakılıyor…", renk: "SonukYazi")); return; }
            var ayrik = hepsi.ToLookup(o => Yeri(o) is null);
            var (yeni, diger) = (ayrik[true].ToList(), ayrik[false].ToList());
            sayi.Text = $"{hepsi.Count} öğe";
            var istek = new List<(Oge, Action<bool, bool, ImageSource?>)>();
            void Dizi(List<Oge> liste) { var w = new WrapPanel(); foreach (var o in liste) w.Children.Add(Karo(o, istek)); alan.Children.Add(w); }
            var not = Parca.Yazi(yeni.Count == 0 ? "Yeni bir şey yok, masaüstündeki her şey yerleşmiş." : "Yeni gelenler: tut, çubuktaki kategorisine bırak.", 12.5, "SonukYazi");
            not.Margin = new(0, 0, 0, 8);
            alan.Children.Add(not);
            if (yeni.Count > 0) Dizi(yeni);
            if (diger.Count > 0)
            {
                var ad = Parca.Yazi($"Yerleşmiş olanlar ({diger.Count})", 12.5);
                ad.Margin = new(6, 0, 0, 0);
                var ok = Simgeler.Duz("sag", 16);
                (ok.RenderTransformOrigin, ok.RenderTransform) = (new(.5, .5), new RotateTransform(digerleri ? 90 : 0));
                var d = Parca.Dugme(new StackPanel { Orientation = Orientation.Horizontal, Children = { ok, ad } }, "DoluDugme", null, () => { digerleri = !digerleri; Doldur(); });
                System.Windows.Automation.AutomationProperties.SetName(d, digerleri ? "Yerleşmiş olanları gizle" : "Yerleşmiş olanları göster");
                (d.HorizontalAlignment, d.Margin) = (HorizontalAlignment.Left, new(0, 6, 0, 8));
                alan.Children.Add(d);
                if (digerleri) Dizi(diger);
            }
            simgeler.Yukle(istek, true);
        }
        var sayfa = Parca.Sayfa(new StackPanel { Orientation = Orientation.Horizontal, Children = { Parca.Yazi("Masaüstü", 17, kalin: true), sayi } }, alan);
        Action bu = Doldur;
        sayfa.Unloaded += (_, _) => { if (doldur != bu) return; doldur = null; simgeler.Birak(); };
        doldur = bu;
        Doldur();
        ev.PanelAc(this, sayfa);
    }

    Button Karo(Oge o, List<(Oge, Action<bool, bool, ImageSource?>)> istek)
    {
        var kategori = Yeri(o);
        var renk = kategori?.Renk ?? ev.Ayarlar.Renkler.Vurgu;
        var yer = new Border { Height = 42, Margin = new(0, 0, 0, 5) };
        var ad = Parca.Yazi(o.Ad, 12.5);
        (ad.TextAlignment, ad.TextWrapping, ad.TextTrimming, ad.MaxHeight) = (TextAlignment.Center, kategori is null ? TextWrapping.Wrap : TextWrapping.NoWrap, TextTrimming.CharacterEllipsis, 34);
        var kutu = new StackPanel { Children = { yer, ad } };
        if (kategori is not null) { var k = Parca.Yazi(kategori.Ad, 11, "SonukYazi"); k.HorizontalAlignment = HorizontalAlignment.Center; kutu.Children.Add(k); }
        void Calistir() { if (serit.Calistir(o) is { } hata) ev.Bildir(hata); else ev.Cekil(); }
        var d = Parca.Dugme(kutu, "Karo", o.Ad, Calistir);
        d.ToolTip = o.Yol;
        istek.Add((o, (_, klasor, resim) => yer.Child = klasor ? Simgeler.Klasor(renk, 42) : resim is not null ? new Image { Source = resim, Width = 42, Height = 42 } : Simgeler.Duz("belge", 36)));
        Parca.Menu(d, () =>
        {
            var koy = new MenuItem { Header = kategori is null || kategori == ev.Ayarlar.Menu ? "Kategoriye koy" : "Kategoriye taşı" };
            foreach (var h in ev.Ayarlar.Kategoriler) if (h != kategori) koy.Items.Add(Parca.Secenek(h.Ad.Replace("_", "__"), () => serit.Koy([o], h)));
            return [Parca.Secenek("Aç", Calistir), Parca.Secenek("Bulunduğu klasörü göster", () => { Kabuk.KlasordeGoster(o); ev.Cekil(); }), koy];
        });
        Parca.Surukle(d, () => new DataObject(KategoriSeridi.IcVeri, o)); // yalnız panelin içine: asıl dosya taşınmaz
        return d;
    }
}
