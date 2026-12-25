using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MasaustuPaneli.Cekirdek;
using MasaustuPaneli.Ekran;
using MasaustuPaneli.Moduller.Kategoriler;
using MasaustuPaneli.Moduller.SonDosyalar;

namespace MasaustuPaneli.Moduller.Raf;

/// <summary>
/// Klasör simgesine bırakılan dosyaların beklediği yer. Dosya taşınmaz, yalnız yeri akılda tutulur;
/// raftan başka yere sürüklenince de kopyası gider, aslı yerinde kalır.
/// </summary>
internal sealed class RafSeridi : StackPanel
{
    /// <summary>Raftan sürüklenen yeniden rafa bırakılmasın diye konan işaret.</summary>
    const string RafVeri = "MasaustuPaneli.Raf";
    static readonly object Sahip = new();
    readonly IPanelEvi ev;
    readonly SimgeYukleyici simgeler = new(), resimler = new();
    List<Oge> sonCikan = [];
    Button dugme = null!;
    Border simge = null!;
    double boy = 48;
    bool isik;

    public RafSeridi(IPanelEvi ev)
    {
        this.ev = ev;
        (VerticalAlignment, AllowDrop) = (VerticalAlignment.Center, true);
        DragOver += (_, e) => { e.Effects = Etki(e); Isik(e.Effects != DragDropEffects.None); e.Handled = true; };
        DragLeave += (_, _) => Isik(false);
        Drop += (_, e) =>
        {
            Isik(false);
            (e.Effects, e.Handled) = (Etki(e), true);
            if (e.Effects == DragDropEffects.None) return;
            var gelen = Kabuk.VeridenOku(e.Data);
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, () => Koy(gelen)); // sürükleyen program beklemesin
        };
        Yenile();
        Renkler.Degisti += Yenile;
        ev.SahipDegisti += () => { Parca.Sec(dugme, Acik); if (!Acik) { simgeler.Birak(); resimler.Birak(); sonCikan = []; } };
    }

    List<Oge> Raf => ev.Ayarlar.Raf;
    public bool Acik => ev.AcikSahip == Sahip;

    void Yenile()
    {
        Children.Clear();
        simge = new Border { RenderTransformOrigin = new(.5, .5), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var ic = new Grid { Children = { simge } };
        dugme = Parca.Dugme(ic, "Dugme", Raf.Count > 0 ? "Raf: hepsini götürmek için tutup sürükle, tek tek görmek için tıkla" : "Raf: dosyayı buraya bırak, sonra istediğin yere sürükle", () => { if (Acik) ev.PanelKapat(); else Ac(); });
        dugme.HorizontalAlignment = HorizontalAlignment.Center;
        HepsiniSurukle(dugme);
        Ciz();
        if (Raf.Count > 0)
        {
            var sayi = Parca.Yazi(Raf.Count > 99 ? "99+" : $"{Raf.Count}", 10.5, "Zemin", true);
            sayi.HorizontalAlignment = HorizontalAlignment.Center;
            var isaret = new Border { MinWidth = 17, Height = 17, CornerRadius = new(8.5), Padding = new(4, 0, 4, 0), Margin = new(0, -1, -9, 0), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Child = sayi };
            isaret.SetResourceReference(Border.BackgroundProperty, "Yazi");
            ic.Children.Add(isaret);
        }
        System.Windows.Automation.AutomationProperties.SetName(dugme, "Raf");
        Children.Add(dugme);
        Parca.Sec(dugme, Acik);
        ev.CubuguKur();
    }

    // ---- Rafa bırakma ----

    /// <summary>Dışarıya yalnız "bağla" veya "kopyala" denir; "taşı" denirse Gezgin asıl dosyayı silebilir.</summary>
    static DragDropEffects Etki(DragEventArgs e) =>
        e.Data.GetDataPresent(RafVeri) || (e.Data.GetDataPresent(KategoriSeridi.IcVeri) && !e.Data.GetDataPresent(DataFormats.FileDrop)) ? DragDropEffects.None : KategoriSeridi.Etki(e.AllowedEffects, false);

/// <summary>
    /// Dosya klasörün üstündeyken klasör büyür ve maviye döner. Fare klasörün içinde gezerken "çıktı, girdi" haberleri
    /// art arda gelir; titremesin diye sönme ancak yeni haber gelmezse yapılır.
    /// </summary>
    internal void Isik(bool ac)
    {
        isik = ac;
        if (ac) IsikGoster(); else Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, IsikGoster);
    }

    public bool Yaniyor { get; private set; }

    void IsikGoster()
    {
        if (Yaniyor == isik) return;
        Yaniyor = isik;
        if (isik) dugme.SetResourceReference(Control.BorderBrushProperty, "Vurgu"); else dugme.ClearValue(Control.BorderBrushProperty);
        Parca.Sec(dugme, isik || Acik);
        Ciz();
    }

    void Ciz()
    {
        simge.Child = Simgeler.Raf(ev.Ayarlar.Renkler.RafKarti, boy, Raf.Count, Yaniyor);
        simge.RenderTransform = Yaniyor ? new ScaleTransform(1.12, 1.12) : Transform.Identity; // çubuğun boyu değişmez
    }

    /// <summary>Öbür kartlardan büyüktür ve adı yazmaz; adlar kapalıyken çubuk alçalır, o da küçülür.</summary>
    public void Boyla(double bosluk, bool adlar, bool dik)
    {
        var yeni = adlar ? 48 : 38;
        if (boy != yeni) { boy = yeni; Ciz(); }
        dugme.Padding = dik ? new(4, 3 + bosluk / 4, 4, 3 + bosluk / 4) : new(4 + bosluk / 2, 3, 4 + bosluk / 2, 3);
    }

    public void Koy(List<Oge> gelen)
    {
        if (gelen.Count == 0) { ev.Bildir("Bu rafa konamıyor. Dosya, klasör veya internet adresi bırakabilirsin."); return; }
        foreach (var o in gelen)
            if (!Raf.Exists(r => Cekirdek.Kategoriler.AyniYer(r.Yol, o.Yol))) Raf.Add(new Oge { Ad = o.Ad, Yol = o.Yol });
        Degisti();
    }

    void Degisti()
    {
        ev.Kaydet();
        Yenile();
        if (Acik) Ac();
    }

    void Cikar(List<Oge> gidenler)
    {
        sonCikan = [.. gidenler];
        Raf.RemoveAll(gidenler.Contains);
        Degisti();
    }

    // ---- Raftan alma ----

    /// <param name="pano">Panoya konacak: başka programların okuyamayacağı, yalnız panelin anladığı parçalar eklenmez.</param>
    internal static DataObject Veri(List<Oge> ogeler, bool pano = false)
    {
        var v = new DataObject();
        if (!pano) v.SetData(RafVeri, true);
        if (!pano && ogeler.Count == 1) v.SetData(KategoriSeridi.IcVeri, new Oge { Ad = ogeler[0].Ad, Yol = ogeler[0].Yol }); // kategoriye bırakılırsa oraya eklenir
        var dosyalar = ogeler.Where(o => !Kabuk.Internet(o.Yol) && Path.Exists(o.Yol)).Select(o => o.Yol).ToArray();
        if (dosyalar.Length > 0) v.SetData(DataFormats.FileDrop, dosyalar);
        var adresler = ogeler.Where(o => Kabuk.Internet(o.Yol)).Select(o => o.Yol).ToArray();
        if (dosyalar.Length == 0 && adresler.Length > 0) v.SetData(DataFormats.UnicodeText, string.Join(Environment.NewLine, adresler));
        return v;
    }

    /// <summary>Birlikte gidebilenler: yerinde duran dosyalar, hiç dosya yoksa adresler. Gitmeyen raftan da çıkmaz.</summary>
    public List<Oge> Gidecek()
    {
        var dosyalar = Raf.FindAll(o => !Kabuk.Internet(o.Yol) && Var(o));
        return dosyalar.Count > 0 ? dosyalar : Raf.FindAll(o => Kabuk.Internet(o.Yol));
    }

    void HepsiniSurukle(Button d)
    {
        List<Oge> giden = [];
        Parca.Surukle(d, () => (giden = Gidecek()).Count > 0 ? Veri(giden) : null, DragDropEffects.Copy | DragDropEffects.Link, e => Bitti(giden, e));
    }

    /// <summary>Sürükleme bitti. Bir yere bırakıldıysa raftan çıkar; vazgeçildiyse kalır.</summary>
    public void Bitti(List<Oge> ogeler, DragDropEffects etki)
    {
        if (etki == DragDropEffects.None || !ev.Ayarlar.RaftanCiksin) return;
        Cikar(ogeler);
        if (Raf.Count == 0 && Acik) ev.Cekil();
    }

    static bool Var(Oge o) => Kabuk.Internet(o.Yol) || Path.Exists(o.Yol);

    /// <param name="kes">Yapıştırılan yere taşınır, eski yerinde kalmaz.</param>
    void Panoya(List<Oge> ogeler, bool kes)
    {
        var v = Veri(ogeler, true);
        if (kes) v.SetData("Preferred DropEffect", new MemoryStream([2, 0, 0, 0]));
        try { Clipboard.SetDataObject(v, true); }
        catch (Exception h) when (SonDosyalarSeridi.Beklenen(h)) { Kayit.Yaz("raftan kopyalanamadı", h); ev.Bildir("Pano o an meşgul, bir daha dene."); return; }
        if (kes) Cikar(ogeler);
        ev.Bildir(kes ? "Hazır. Gideceği klasörü aç, Ctrl + V ile yapıştır; dosya oraya taşınır." : "Kopyalandı. İstediğin yere Ctrl + V ile yapıştır.");
    }

    // ---- Sayfa ----

    public void Ac()
    {
        var alan = new WrapPanel();
        var sayi = Parca.Yazi($"{Raf.Count} öğe", 12.5, "SonukYazi");
        sayi.Margin = new(10, 2, 0, 0);
        var ust = new DockPanel { Margin = new(0, 0, 6, 0) };
        void Sagda(Button d) { DockPanel.SetDock(d, Dock.Right); d.Margin = new(8, 0, 0, 0); ust.Children.Add(d); }
        if (Raf.Count > 0) Sagda(Parca.Dugme("Rafı boşalt", "DoluDugme", "Dosyalar silinmez, yalnız raftan çıkar", () => Cikar([.. Raf])));
        if (sonCikan.Count > 0) Sagda(Parca.Dugme("Geri koy", "DoluDugme", "Son çıkanları rafa geri koyar", () => { var g = sonCikan; sonCikan = []; Koy(g); }));
        if (Raf.Count > 1)
        {
            var hepsi = Parca.Dugme("Hepsini birden sürükle", "DoluDugme", "Buradan tutup sürükle. Tıklarsan hepsi kopyalanır.", () => Panoya([.. Raf], false));
            HepsiniSurukle(hepsi);
            Sagda(hepsi);
        }
        ust.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children = { Parca.Yazi("Raf", 17, kalin: true), sayi } });

        var (normal, resimli) = (new List<(Oge, Action<bool, bool, ImageSource?>)>(), new List<(Oge, Action<bool, bool, ImageSource?>)>());
        foreach (var o in Raf) alan.Children.Add(Karo(o, normal, resimli));
        if (Raf.Count == 0)
        {
            var bos = Parca.Yazi("Raf boş. Bir dosyayı tutup çubuktaki klasör simgesinin üstüne bırak, burada beklesin.\nSonra buradan WhatsApp'a, bir klasöre veya başka bir yere sürükle. Dosyanın aslı yerinde kalır.", renk: "SonukYazi");
            (bos.TextWrapping, bos.LineHeight) = (TextWrapping.Wrap, 21);
            alan.Children.Add(bos);
        }
        simgeler.Yukle(normal, sakla: false);
        resimler.Yukle(resimli, sakla: false, kucukResim: true);
        ev.PanelAc(Sahip, Parca.Sayfa(ust, alan));
    }

    static bool ResimMi(string yol) => Path.GetExtension(yol).ToLowerInvariant() is ".png" or ".jpg" or ".jpeg" or ".webp" or ".gif" or ".bmp" or ".heic" or ".mp4" or ".mov" or ".mkv" or ".webm";

    Grid Karo(Oge o, List<(Oge, Action<bool, bool, ImageSource?>)> normal, List<(Oge, Action<bool, bool, ImageSource?>)> resimli)
    {
        var resim = !Kabuk.Internet(o.Yol) && ResimMi(o.Yol);
        var yer = new Border { Height = 52, CornerRadius = new(7), Child = Kabuk.Internet(o.Yol) ? Simgeler.Renkli("dunya", ev.Ayarlar.Renkler.RafKarti.Renk, 38) : null };
        var ad = Parca.Yazi(o.Ad, 12.5);
        (ad.TextAlignment, ad.TextTrimming, ad.Margin) = (TextAlignment.Center, TextTrimming.CharacterEllipsis, new(0, 7, 0, 0));
        var d = Parca.Dugme(new StackPanel { Children = { yer, ad } }, "Karo", o.Ad, () => { if (Kabuk.Ac(o, ev.Ayarlar.Tarayici) is { } hata) ev.Bildir(hata); else ev.Cekil(); });
        (d.ToolTip, d.Width, d.HorizontalContentAlignment) = (o.Yol, 126, HorizontalAlignment.Stretch);
        (resim ? resimli : normal).Add((o, (var_, klasor, r) =>
        {
            if (!var_) { d.Opacity = .45; d.ToolTip = $"Yerinde yok: {o.Yol}"; yer.Child = Simgeler.Duz("carpi", 34); }
            else if (klasor) yer.Child = Simgeler.Klasor(ev.Ayarlar.Renkler.RafKarti.Renk, 42);
            else if (r is not null && resim) (yer.Child, yer.Background) = (null, new ImageBrush(r) { Stretch = Stretch.UniformToFill });
            else if (r is not null) yer.Child = new Image { Source = r, Width = 42, Height = 42 };
            else yer.Child ??= Simgeler.Duz("belge", 36);
        }));
        List<Oge> bu = [o];
        d.ContextMenu = new ContextMenu { Items =
        {
            Parca.Secenek("Aç", () => d.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent))),
            Parca.Secenek("Yerini göster", () => { Kabuk.KlasordeGoster(o); ev.Cekil(); }),
            new Separator(),
            Parca.Secenek("Kopyala", () => Panoya(bu, false)),
            Parca.Secenek("Taşımak için kes", () => Panoya(bu, true)),
            Parca.Secenek("Raftan çıkar (dosya silinmez)", () => Cikar(bu)),
        } };
        if (Kabuk.Internet(o.Yol)) foreach (var i in new[] { 1, 4 }) ((MenuItem)d.ContextMenu.Items[i]).IsEnabled = false;
        Parca.Surukle(d, () => Var(o) ? Veri(bu) : null, DragDropEffects.Copy | DragDropEffects.Link, e => Bitti(bu, e));

        var cikar = Parca.Dugme(Simgeler.Duz("carpi", 13), "DoluDugme", "Raftan çıkar: " + o.Ad, () => Cikar(bu));
        (cikar.HorizontalAlignment, cikar.VerticalAlignment, cikar.Padding, cikar.Margin) = (HorizontalAlignment.Right, VerticalAlignment.Top, new(4), new(0, 4, 12, 0));
        return new Grid { Children = { d, cikar } };
    }
}
