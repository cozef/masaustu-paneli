using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using MasaustuPaneli.Cekirdek;
using MasaustuPaneli.Ekran;

namespace MasaustuPaneli.Moduller.Kategoriler;

internal enum AyarBolumu { Gorunum, Kutu, Konum, Davranis, Tarayici, Emoji, Kisayollar, Kartlar, Renkler }

/// <summary>Solda bölümler, sağda yalnız seçilen bölüm. Her değişiklik hemen uygulanır ve kaydedilir.</summary>
internal sealed class AyarSayfasi
{
    const double EnCokEn = 860, DuzenlemeEni = 1180; // geniş ekranda satırlar dağılmasın
    static AyarBolumu sonBolum = AyarBolumu.Gorunum; // sayfa yeniden kurulunca aynı yerde kalsın

    readonly IPanelEvi ev;
    readonly Action seritYenile, tazele, yeni;
    readonly Func<Kategori, bool> sil;
    readonly DockPanel baslik = new() { Margin = new(0, 0, 6, 0), MinHeight = 32 };
    readonly StackPanel govde = new() { Margin = new(0, 0, 8, 0) };
    readonly ScrollViewer kayan;
    readonly DockPanel sag = new() { HorizontalAlignment = HorizontalAlignment.Left };
    readonly ContentControl alan = new() { Focusable = false, Margin = new(0, 10, 0, 0) };
    readonly Grid yer = new();
    double enCok = EnCokEn;
    readonly Dictionary<AyarBolumu, Button> bolumler = [];
    readonly SimgeYukleyici simgeler = new();

    public FrameworkElement Gorunus { get; }
    Ayarlar A => ev.Ayarlar;

    public AyarSayfasi(IPanelEvi ev, Action seritYenile, Action tazele, Action yeni, Func<Kategori, bool> sil)
    {
        (this.ev, this.seritYenile, this.tazele, this.yeni, this.sil) = (ev, seritYenile, tazele, yeni, sil);
        var sol = new StackPanel { Width = 158 };
        var ad = Parca.Yazi("Ayarlar", 17, kalin: true);
        ad.Margin = new(10, 4, 0, 12);
        sol.Children.Add(ad);
        foreach (var (b, yazi, simge) in new[] { (AyarBolumu.Gorunum, "Görünüm", "goz"), (AyarBolumu.Kutu, "Kutu", "cerceve"), (AyarBolumu.Konum, "Konum", "konum"), (AyarBolumu.Davranis, "Davranış", "pencere"), (AyarBolumu.Tarayici, "Tarayıcı", "dunya"), (AyarBolumu.Emoji, "Emoji ve mesaj", "gulen"), (AyarBolumu.Kisayollar, "Kısayollar", "E765"), (AyarBolumu.Kartlar, "Kartlar", "kare"), (AyarBolumu.Renkler, "Renkler", "palet") })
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
        kayan = new ScrollViewer { Content = govde, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
        sag.Children.Add(baslik);
        sag.Children.Add(alan);
        yer.Children.Add(sag);
        yer.SizeChanged += (_, _) => Genislik();
        sayfa.Children.Add(yer);
        Gorunus = sayfa;
        Goster(sonBolum);
    }

    void Genislik() { if (yer.ActualWidth > 0) sag.Width = Math.Min(enCok, yer.ActualWidth); }

    public void Goster(AyarBolumu b)
    {
        (enCok, alan.Content) = (EnCokEn, kayan);
        Genislik();
        sonBolum = b;
        foreach (var (k, d) in bolumler) Parca.Sec(d, k == b);
        baslik.Children.Clear();
        govde.Children.Clear();
        ev.Bildir("");
        switch (b)
        {
            case AyarBolumu.Gorunum: Gorunum(); break;
            case AyarBolumu.Kutu: KutuTasarimi(); break;
            case AyarBolumu.Konum: Konum(); break;
            case AyarBolumu.Davranis: Davranis(); break;
            case AyarBolumu.Tarayici: TarayiciSecimi(); break;
            case AyarBolumu.Emoji: EmojiVeMesaj(); break;
            case AyarBolumu.Kisayollar: KisayolListesi(); break;
            case AyarBolumu.Kartlar: KartListesi(); break;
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
            Satir("Kartların adı", "Kapalıyken yalnız simgeler kalır, üstüne gelince adı çıkar.", Anahtar("Kartların adı", A.Adlar, x => { A.Adlar = x; Kur(); })),
            Satir("Büyüyünce CPU, RAM, GPU gizlensin", "Çubuk küçükken hep görünürler. Büyüyünce yerlerini kartlara bırakırlar.", Anahtar("Büyüyünce göstergeleri gizle", A.OlcerleriGizle, x => { A.OlcerleriGizle = x; Kur(); })));
    }

    // Hazır tasarımlar: köşe, çerçeve kalınlığı ve rengi, çizgi kalınlığı ve rengi
    static readonly (string Ad, int Kose, int Kalin, string? Cerceve, int Cizgi, string? CizgiRengi)[] Hazirlar =
        [("Sade", 18, 1, null, 1, null), ("Kare", 0, 1, null, 1, null), ("Neon kurt", 18, 2, "#FF2A8C", 2, "#FF7A32"), ("Turkuaz", 30, 2, "#3FD8E8", 1, null), ("Altın", 8, 3, "#E8B84A", 1, null), ("Çizgisiz", 30, 0, null, 0, null)];
    static readonly string[] CizgiRenkleri = ["#FFFFFF", "#8A93A8", "#FF2A8C", "#FF5C5C", "#FF7A32", "#FFC65C", "#5DDC8A", "#3FD8E8", "#5B9DFF", "#A56BFF"];

    /// <summary>Küçük kutunun köşesi, çerçevesi ve ara çizgileri. Üstte canlı bir örneği durur, çünkü ayar açıkken çubuk büyümüştür.</summary>
    void KutuTasarimi()
    {
        Baslik("Kutu", "Küçük çubuğu kendine göre tasarla. Örnek sen seçtikçe değişir.");
        var r = A.Renkler;
        var ornek = new ContentControl { Focusable = false, HorizontalAlignment = HorizontalAlignment.Center, Margin = new(0, 12, 0, 4) };
        void Uygula() { Renkler.Uygula(r); Kur(); ornek.Content = KutuOrnegi(); }
        ornek.Content = KutuOrnegi();
        DockPanel.SetDock(ornek, Dock.Bottom); // başlıkta durur, sayfa kaydırılınca da görünür
        baslik.Children.Insert(0, ornek);

        var hazir = new WrapPanel { Margin = new(0, 0, 0, 4), HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var h in Hazirlar)
        {
            var d = Parca.Dugme(h.Ad, "DoluDugme", null, () =>
            {
                (A.Kose, A.CerceveKalinligi, r.Cerceve, A.CizgiKalinligi, r.Cizgi) = (h.Kose, h.Kalin, h.Cerceve, h.Cizgi, h.CizgiRengi);
                Uygula();
                var yer = kayan.VerticalOffset;
                Goster(AyarBolumu.Kutu);
                kayan.ScrollToVerticalOffset(yer);
            });
            AutomationProperties.SetName(d, "Hazır tasarım: " + h.Ad);
            d.Margin = new(4, 0, 4, 8);
            hazir.Children.Add(d);
        }
        govde.Children.Add(hazir);

        Grup(
            Satir("Köşeler", "Kare de olur, tam yuvarlak da.", Dilimler("Köşeler", [("Kare", 0), ("Az", 8), ("Yuvarlak", 18), ("Tam", 30)], () => A.Kose, x => { A.Kose = x; Uygula(); })),
            Satir("Ekrana değen köşeler de", "Çubuk kenara yapışıkken o taraf düz durur. Açarsan orası da yuvarlanır.", Anahtar("Ekrana değen köşeler de", A.KenardaYuvarlak, x => { A.KenardaYuvarlak = x; Uygula(); })));
        AltBaslik("Çerçeve");
        Grup(
            Satir("Kalınlık", "Kutunun çevresindeki çizgi.", Dilimler("Çerçeve kalınlığı", [("Yok", 0), ("İnce", 1), ("Orta", 2), ("Kalın", 3), ("Çok", 5)], () => A.CerceveKalinligi ?? 1, x => { A.CerceveKalinligi = x; Uygula(); })),
            RenkSecimi("Çerçeve rengi", "Kendiliğinden", () => r.Cerceve, x => { r.Cerceve = x; Uygula(); }));
        AltBaslik("Ara çizgiler");
        Grup(
            Satir("Kalınlık", "GPU ile saatin arasındaki gibi çizgiler.", Dilimler("Çizgi kalınlığı", [("Yok", 0), ("İnce", 1), ("Orta", 2), ("Kalın", 3)], () => A.CizgiKalinligi, x => { A.CizgiKalinligi = x; Uygula(); })),
            RenkSecimi("Çizgi rengi", "Çerçeveyle aynı", () => r.Cizgi, x => { r.Cizgi = x; Uygula(); }));
    }

    /// <summary>Hazır renkler ve altında renk kodu; boş bırakılırsa kendiliğinden seçilir.</summary>
    StackPanel RenkSecimi(string ad, string bos, Func<string?> oku, Action<string?> yaz)
    {
        var satir = RenkSatiri(ad, bos, oku, yaz);
        satir.Margin = new(8, 6, 8, 2);
        satir.Background = Brushes.Transparent;
        var kod = ((DockPanel)satir.Child).Children.OfType<StackPanel>().First().Children.OfType<TextBox>().First();
        var renkler = new WrapPanel { Margin = new(14, 0, 14, 10) };
        foreach (var renk in CizgiRenkleri)
        {
            var kutucuk = new Border { Width = 26, Height = 26, CornerRadius = new(8), BorderThickness = new(1), Background = Renkler.Firca(renk) };
            kutucuk.SetResourceReference(Border.BorderBrushProperty, "Kenar");
            var d = Parca.Dugme(kutucuk, "Dugme", null, () => kod.Text = renk);
            AutomationProperties.SetName(d, $"{ad}: {renk}");
            (d.Padding, d.Margin) = (new(3), new(0, 0, 4, 0));
            renkler.Children.Add(d);
        }
        return new() { Children = { satir, renkler } };
    }

    Border KutuOrnegi()
    {
        Border Cizgi()
        {
            var c = new Border { Width = A.CizgiKalinligi, Height = 32, Margin = new(9, 0, 9, 0) };
            c.SetResourceReference(Border.BackgroundProperty, "CubukCizgisi");
            return c;
        }
        StackPanel Yazili(string ust, string alt, double boy) => new() { VerticalAlignment = VerticalAlignment.Center, Margin = new(8, 0, 8, 0), Children = { Ortali(Parca.Yazi(ust, boy, kalin: true)), Ortali(Parca.Yazi(alt, 11, "SonukYazi")) } };
        static TextBlock Ortali(TextBlock y) { y.HorizontalAlignment = HorizontalAlignment.Center; return y; }
        var kurt = new Image { Width = 50, Height = 50, Source = new System.Windows.Media.Imaging.BitmapImage(new("pack://application:,,,/MasaustuPaneli;component/Resimler/kurt.png")) };
        RenderOptions.SetBitmapScalingMode(kurt, BitmapScalingMode.HighQuality);
        var ic = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(8, 5, 12, 5), Children = { kurt, Cizgi(), Yazili("12", "CPU", 14), Yazili("48", "RAM", 14), Yazili("5", "GPU", 14), Cizgi(), Yazili(DateTime.Now.ToString("HH:mm"), "Saat", 17) } };
        var y = A.Kose;
        CornerRadius kose = (A.KenardaYuvarlak ? null : A.Kenar) switch { "Ust" => new(0, 0, y, y), "Alt" => new(y, y, 0, 0), "Sol" => new(0, y, y, 0), "Sag" => new(y, 0, 0, y), _ => new(y) };
        var cerceve = new Border { CornerRadius = kose, BorderThickness = new(A.CerceveKalinligi ?? 1) };
        cerceve.SetResourceReference(Border.BorderBrushProperty, "PanelKenari");
        var kutu = new Border { CornerRadius = kose, Child = new Grid { Children = { ic, cerceve } } };
        kutu.SetResourceReference(Border.BackgroundProperty, "Zemin");
        AutomationProperties.SetName(kutu, "Kutunun örneği");
        return kutu;
    }

    void Davranis()
    {
        Baslik("Davranış", "Panel ne zaman gelsin, programlar nasıl açılsın?");
        var bekleme = Satir("Kenarda bekleme", "Çubuk çıkana kadar fare kenarda ne kadar beklesin?",
            Dilimler("Kenarda bekleme", [("0,4 sn", 400), ("0,8 sn", 800), ("1,5 sn", 1500)], () => A.KenarBekleme, ms => { A.KenarBekleme = ms; ev.Kaydet(); }));
        void Ac(bool acik) => (bekleme.IsEnabled, bekleme.Opacity) = (acik, acik ? 1 : .4);
        Ac(!A.HepUstte);
        Grup(
            Satir("Bilgisayarla birlikte başlasın", "Windows açılınca panel kendiliğinden gelir.", Anahtar("Bilgisayarla birlikte başlasın", Acilis.Acik, x => { if (!Acilis.Ayarla(x)) ev.Bildir("Açılış ayarı değiştirilemedi."); })),
            Satir("Açık programı öne getirsin", "Açık programa basınca ikinci kez açılmaz, penceresi gelir. Yenisi için sağ tıkla.", Anahtar("Açık programı öne getirsin", A.AcigiOneGetir, x => { A.AcigiOneGetir = x; ev.Kaydet(); })),
            Satir("Raftan sürükleyince çıksın", "Bir yere bıraktığın dosya raftan kalkar. Kapatırsan sen çıkarana kadar durur.", Anahtar("Raftan sürükleyince çıksın", A.RaftanCiksin, x => { A.RaftanCiksin = x; ev.Kaydet(); })),
            Satir("Pencerelerin önünde kalsın", "Kapalıyken arkada durur, fare kenarda bekleyince öne çıkar.", Anahtar("Pencerelerin önünde kalsın", A.HepUstte, x => { ev.OndeKalsin(x); Ac(!x); })),
            bekleme);
    }

    void TarayiciSecimi()
    {
        Baslik("Tarayıcı", "Panelden açtığın internet adresleri de burada seçtiğinle açılır. Windows'un ayarı değişmez.");
        var kurulu = Tarayicilar.Kurulu();
        var sira = new WrapPanel { Margin = new(0, 0, -8, 0) };
        var hepsi = new List<(Button D, string? Yol)>();
        void Isaretle() { foreach (var (d, y) in hepsi) Parca.Sec(d, y is null ? A.Tarayici is null : A.Tarayici is { } s && Cekirdek.Kategoriler.AyniYer(s, y)); }
        var istek = new List<(Oge, Action<bool, bool, ImageSource?>)>();
        void Ekle(string ad, string alt, string? secim, string? simgeYolu)
        {
            var yer = new Border { Width = 30, Height = 30, Child = simgeYolu is null ? Simgeler.Duz("dunya", 30) : null };
            var yazi = new StackPanel { Margin = new(11, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center, Children = { Parca.Yazi(ad, 13.5), Aciklama(alt) } };
            var d = Parca.Dugme(new StackPanel { Orientation = Orientation.Horizontal, Children = { yer, yazi } }, "DoluDugme", null, () => { A.Tarayici = secim; ev.Kaydet(); Isaretle(); });
            AutomationProperties.SetName(d, "Tarayıcı: " + ad);
            (d.Padding, d.Margin, d.MinWidth, d.HorizontalContentAlignment) = (new(12, 9, 14, 9), new(0, 0, 8, 8), 200, HorizontalAlignment.Left);
            if (simgeYolu is not null) istek.Add((new Oge { Yol = simgeYolu, Ad = ad }, (_, _, r) => yer.Child = r is null ? Simgeler.Duz("dunya", 30) : new Image { Source = r }));
            hepsi.Add((d, secim));
            sira.Children.Add(d);
        }
        var varsayilan = Tarayicilar.Varsayilan(kurulu);
        Ekle("Windows'un varsayılanı", varsayilan is null ? "Bulunamadı" : $"Şu an {varsayilan.Ad}", null, null);
        foreach (var t in kurulu) Ekle(t.Ad, "Kurulu", t.Yol, t.Yol);
        Isaretle();
        simgeler.Yukle(istek, sakla: false, boyut: 64);
        govde.Children.Add(sira);
        var tus = TusKutusu(Bul(Kisayol.Tarayici));
        var dene = Parca.Dugme("Şimdi dene", "DoluDugme", null, () => { if (Tarayicilar.AramayaGit(A.Tarayici) is { } h) ev.Bildir(h); else ev.Cekil(); });
        Grup(
            Satir("Kısayol tuşu", "Hangi programda olursan ol basınca tarayıcı açılır, imleç arama çubuğunda hazır bekler.", tus),
            Satir("Dene", "Kısayola basmışsın gibi açar.", dene));
        ((Border)govde.Children[^1]).Margin = new(0, 6, 0, 0);
        if (A.TarayiciTusu is { } tt && ev.Alinamayan.Contains(tt)) ev.Bildir($"{tt} şu an başka bir programda kullanılıyor, burada çalışmaz. Başka bir tuş seç.");
    }

    void EmojiVeMesaj()
    {
        Baslik("Emoji ve mesaj", "Yazı yazarken tuşa bas: kart yazdığın yerin üstünde açılır, seçtiğin oraya girer.");
        Grup(Satir("Kısayol tuşu", "Aynı tuş kartı kapatır. Resim ve GIF'leri kartın içinden yüklersin.", TusKutusu(Bul(Kisayol.Emoji))));
        AltBaslik("Hazır mesajlar. Tuş verirsen kart açılmadan yazılır, kendiliğinden gönderilmez.");
        var liste = new StackPanel();
        govde.Children.Add(liste);
        TextBox Ekle(Mesaj m)
        {
            var kutu = Parca.Kutu(m.Metin, "Mesajını yaz…", double.NaN);
            (kutu.AcceptsReturn, kutu.TextWrapping, kutu.MaxHeight, kutu.VerticalScrollBarVisibility) = (true, TextWrapping.Wrap, 110, ScrollBarVisibility.Auto);
            // Boş mesaj saklanmaz; yazılınca listeye girer
            kutu.TextChanged += (_, _) => { m.Metin = kutu.Text; if (!A.Mesajlar.Contains(m) && kutu.Text.Trim().Length > 0) A.Mesajlar.Add(m); };
            kutu.LostKeyboardFocus += (_, _) => { if (kutu.Text.Trim().Length == 0) A.Mesajlar.Remove(m); ev.Kaydet(); };
            var satir = new DockPanel();
            var sagda = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new(10, 0, 0, 0) };
            var kap = Cerceveli(satir, new(10, 8, 4, 8), new(0, 0, 0, 8));
            sagda.Children.Add(TusKutusu(new Kisayol("Mesaj: " + m.Metin, m, () => m.Kisayol, t => m.Kisayol = t, () => { }), 118));
            sagda.Children.Add(Dugmecik("cop", "Mesajı sil", () => { A.Mesajlar.Remove(m); liste.Children.Remove(kap); ev.Kaydet(); }, true));
            DockPanel.SetDock(sagda, Dock.Right);
            satir.Children.Add(sagda);
            satir.Children.Add(kutu);
            liste.Children.Add(kap);
            return kutu;
        }
        foreach (var m in A.Mesajlar) Ekle(m);
        var yeniDugme = Parca.Dugme("Yeni mesaj", "DoluDugme", null, () => { var k = Ekle(new()); Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Input, () => { k.Focus(); k.BringIntoView(); }); });
        yeniDugme.HorizontalAlignment = HorizontalAlignment.Left;
        govde.Children.Add(yeniDugme);
    }

    Kisayol Bul(object sahip) => ev.Kisayollar().First(k => Equals(k.Sahip, sahip));

    /// <summary>Genel işler, kartlar ve tuş verilmiş programlar tek yerde.</summary>
    void KisayolListesi()
    {
        Baslik("Kısayollar", "Hangi programda olursan ol çalışır. Kutuya bas, sonra tuşlara bas. Aynı tuş açık kartı kapatır.");
        Grup(
            Satir("Panelde ara", "Panel arama kutusu hazır açılır. İki harf yaz, Enter'a bas.", TusKutusu(Bul(Kisayol.Ara))),
            Satir("Seçili yazıyı ara", "Seçtiğin yazıyı tarayıcıda arar. Seçili bir şey yoksa boş arama açılır.", TusKutusu(Bul(Kisayol.Secili))),
            Satir("Tarayıcıyı aç", "İmleç arama çubuğunda hazır bekler.", TusKutusu(Bul(Kisayol.Tarayici))),
            Satir("Emoji ve mesaj kartı", "Yazdığın yerin üstünde açılır.", TusKutusu(Bul(Kisayol.Emoji))));
        AltBaslik("Kartlar");
        var liste = IkiSutun();
        foreach (var k in ev.Kisayollar().Where(k => k.Sahip is Kart)) liste.Children.Add(TusSatiri(k, Resmi((Kart)k.Sahip, 28)));
        govde.Children.Add(liste);

        AltBaslik("Programlar ve klasörler");
        programlar = IkiSutun();
        govde.Children.Add(programlar);
        foreach (var k in ev.Kisayollar().Where(k => k.Sahip is Oge { Kisayol: not null })) ProgramSatiri((Oge)k.Sahip);
        var bulunan = new WrapPanel { Margin = new(0, 8, 0, 0) };
        var ara = Parca.Kutu("", "Tuş vermek için paneldeki bir programın adını yaz…", 340);
        ara.HorizontalAlignment = HorizontalAlignment.Left;
        ara.TextChanged += (_, _) =>
        {
            bulunan.Children.Clear();
            if (ara.Text.Trim().Length == 0) return;
            var sonuc = Cekirdek.Kategoriler.Ara([.. A.Kategoriler, A.Menu], ara.Text).Take(8).ToList();
            foreach (var (_, o) in sonuc)
            {
                var d = Parca.Dugme(o.Ad, "DoluDugme", null, () => { ara.Text = ""; TusIste(o); });
                AutomationProperties.SetName(d, "Tuş ver: " + o.Ad);
                d.Margin = new(0, 0, 8, 8);
                bulunan.Children.Add(d);
            }
            if (sonuc.Count == 0) bulunan.Children.Add(Parca.Yazi("Panelde bu adla bir şey yok.", 12.5, "SonukYazi"));
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Loaded, () => bulunan.BringIntoView());
        };
        govde.Children.Add(ara);
        govde.Children.Add(bulunan);
        if (ev.Alinamayan.Count > 0) ev.Bildir($"{string.Join(", ", ev.Alinamayan)} başka bir programda kullanılıyor, burada çalışmaz. Başka bir tuş seç.");
    }

    UniformGrid programlar = null!;

    Button ProgramSatiri(Oge o)
    {
        var yer = new Border { Width = 28, Height = 28 };
        simgeler.Yukle([(o, (_, klasor, r) => yer.Child = OgeSimgesi.Ciz(o, 28) ?? (FrameworkElement)(klasor ? Simgeler.Klasor("#5B9DFF", 28) : r is not null ? new Image { Source = r } : Simgeler.Duz("belge", 26)))], sakla: false, boyut: 48);
        var satir = TusSatiri(Bul(o), yer);
        satir.Tag = o;
        programlar.Children.Add(satir);
        return (Button)((StackPanel)((DockPanel)satir.Child).Children[0]).Children[0];
    }

    /// <summary>Öğenin satırını gösterir ve hemen tuş bekler.</summary>
    public void TusIste(Oge o)
    {
        var eski = programlar.Children.OfType<Border>().FirstOrDefault(b => b.Tag == o);
        if (eski is not null) programlar.Children.Remove(eski);
        var d = ProgramSatiri(o);
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            d.BringIntoView();
            d.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        });
    }

    Border TusSatiri(Kisayol k, FrameworkElement simge)
    {
        var satir = new DockPanel();
        var kutu = TusKutusu(k, 118);
        DockPanel.SetDock(kutu, Dock.Right);
        DockPanel.SetDock(simge, Dock.Left);
        satir.Children.Add(kutu);
        satir.Children.Add(simge);
        var y = Parca.Yazi(k.Ad, 13.5);
        (y.Margin, y.TextTrimming, y.ToolTip) = (new(11, 0, 6, 0), TextTrimming.CharacterEllipsis, k.Ad);
        satir.Children.Add(y);
        return Cerceveli(satir, new(11, 6, 4, 6), new(0, 0, 8, 8));
    }

    void AltBaslik(string ad)
    {
        var y = Parca.Yazi(ad, 12.5, "SonukYazi");
        y.Margin = new(4, 14, 0, 7);
        govde.Children.Add(y);
    }

    /// <summary>Basınca bir sonraki tuşları dinler ve kısayol yapar.</summary>
    StackPanel TusKutusu(Kisayol is_, double en = 170)
    {
        var yazi = Parca.Yazi("", 13.5);
        var d = Parca.Dugme(yazi, "DoluDugme", null, () => { });
        AutomationProperties.SetName(d, "Kısayol tuşu: " + is_.Ad);
        (d.MinWidth, d.Padding) = (en, new(14, 7, 14, 7));
        Button kaldir = null!;
        var dinliyor = false; // sayfada birçok kutu var; biri odağı bırakınca öbürünün beklemesi bozulmasın
        void Goster_() { yazi.Text = is_.Oku()?.ToString() ?? "Tuş seç"; yazi.SetResourceReference(TextBlock.ForegroundProperty, is_.Oku() is not { } t ? "SonukYazi" : ev.Alinamayan.Contains(t) ? "Uyari" : "Yazi"); kaldir.Visibility = is_.Oku() is null ? Visibility.Hidden : Visibility.Visible; Parca.Sec(d, false); }
        void Bitir() { if (dinliyor) dinliyor = ev.TusDinleniyor = false; Goster_(); }
        kaldir = Dugmecik("carpi", "Kısayolu kaldır: " + is_.Ad, () => { is_.Yaz(null); ev.Kaydet(); ev.Bildir(""); Goster_(); }, true);
        d.Click += (_, _) =>
        {
            if (dinliyor) { Bitir(); return; }
            d.Focus();
            dinliyor = ev.TusDinleniyor = true;
            ev.Bildir("");
            yazi.Text = en < 170 ? "Tuşa bas…" : "Tuşlara bas… (Esc vazgeçer)";
            Parca.Sec(d, true);
        };
        d.PreviewKeyDown += (_, e) =>
        {
            if (!dinliyor) return;
            e.Handled = true;
            var k = e.Key == Key.System ? e.SystemKey : e.Key == Key.ImeProcessed ? e.ImeProcessedKey : e.Key;
            if (k is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin or Key.None or Key.DeadCharProcessed) return;
            var m = Keyboard.Modifiers;
            var ek = (m.HasFlag(ModifierKeys.Alt) ? KisayolTusu.Alt : 0) | (m.HasFlag(ModifierKeys.Control) ? KisayolTusu.Ctrl : 0) | (m.HasFlag(ModifierKeys.Shift) ? KisayolTusu.Shift : 0)
                | (Keyboard.IsKeyDown(Key.LWin) || Keyboard.IsKeyDown(Key.RWin) ? KisayolTusu.Win : 0);
            if (k == Key.Escape && ek == 0) { Bitir(); return; }
            TusSecildi(new KisayolTusu(ek, KeyInterop.VirtualKeyFromKey(k)));
        };
        void TusSecildi(KisayolTusu yeni)
        {
            if (yeni.Sorun() is { } neden) { ev.Bildir(neden); return; } // dinlemeye devam
            if (ev.Kisayollar().FirstOrDefault(k => k.Oku() == yeni && !Equals(k.Sahip, is_.Sahip)) is { } dolu) { ev.Bildir($"{yeni} zaten \"{dolu.Ad}\" için kullanılıyor. Başka bir şey dene."); return; }
            var eski = is_.Oku();
            is_.Yaz(yeni);
            ev.TusDinleniyor = false; // tuş Windows'a burada bildirilir
            if (ev.Alinamayan.Contains(yeni)) { is_.Yaz(eski); ev.TusDinleniyor = true; ev.Bildir($"{yeni} başka bir programda kullanılıyor. Başka bir şey dene."); return; }
            dinliyor = false;
            ev.Kaydet();
            ev.Bildir("");
            Goster_();
        }
        d.LostKeyboardFocus += (_, _) => Bitir();
        d.Unloaded += (_, _) => { if (dinliyor) dinliyor = ev.TusDinleniyor = false; };
        Goster_();
        return new StackPanel { Orientation = Orientation.Horizontal, Children = { d, kaldir } };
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
        var kilit = Satir("Yerini kilitle", "Elin takılsa da çubuk yerinden oynamaz. Kapatınca tutup istediğin yere sürüklersin.", Anahtar("Yerini kilitle", A.YeriKilitli, x => { A.Kilit = x; ev.Kaydet(); }));
        Grup(kilit);
        ((Border)govde.Children[^1]).Margin = new(0, 14, 0, 0);
    }

    void KartListesi()
    {
        Baslik("Kartlar", "Rengini, çerçevesini ve simgesini değiştirmek için karta bas. Oklar sırasını değiştirir.", Parca.Dugme("+ Yeni kategori", "DoluDugme", null, yeni));
        var hepsi = A.Kategoriler;
        var liste = IkiSutun();
        for (var i = 0; i < hepsi.Count; i++)
        {
            var (k, sira) = (hepsi[i], i);
            liste.Children.Add(KartSatiri(k, k.Ad,
                Dugmecik("sol", "Öne al", () => Kaydir(sira, -1), sira > 0),
                Dugmecik("sag", "Arkaya al", () => Kaydir(sira, 1), sira < hepsi.Count - 1),
                Dugmecik("carpi", "Kategoriyi sil", () => sil(k), true)));
        }
        liste.Children.Add(KartSatiri(A.Renkler.IndirilenlerKarti, "İndirilenler"));
        liste.Children.Add(KartSatiri(A.Renkler.EkranKarti, "Ekran resmi"));
        liste.Children.Add(KartSatiri(A.Renkler.RafKarti, "Raf"));
        govde.Children.Add(liste);
    }

    /// <summary>Rafın simgesi sabittir, yalnız renkleri değişir.</summary>
    FrameworkElement Resmi(Kart k, double boy) => k == A.Renkler.RafKarti ? Simgeler.Raf(k, boy) : Simgeler.Kart(k, boy);

    Border KartSatiri(Kart k, string ad, params UIElement[] sagda)
    {
        var satir = new DockPanel();
        var s = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var x in sagda) s.Children.Add(x);
        DockPanel.SetDock(s, Dock.Right);
        satir.Children.Add(s);
        var y = Parca.Yazi(ad, 13.5);
        (y.Margin, y.TextTrimming) = (new(12, 0, 6, 0), TextTrimming.CharacterEllipsis);
        var ic = new DockPanel();
        var resim = Resmi(k, 30);
        DockPanel.SetDock(resim, Dock.Left);
        ic.Children.Add(resim);
        ic.Children.Add(y);
        var d = Parca.Dugme(ic, "Dugme", null, () => Duzenle(k));
        AutomationProperties.SetName(d, "Düzenle: " + ad);
        (d.HorizontalContentAlignment, d.Padding) = (HorizontalAlignment.Stretch, new(7, 6, 7, 6));
        satir.Children.Add(d);
        return Cerceveli(satir, new(4), new(0, 0, 8, 8));
    }

    /// <summary>Tek kartın sayfası: solda önizleme ve üç renk, sağda simgeler.</summary>
    public void Duzenle(Kart k)
    {
        Goster(AyarBolumu.Kartlar);
        baslik.Children.Clear();
        govde.Children.Clear();
        enCok = DuzenlemeEni;
        Genislik();
        var kategori = k as Kategori;
        var sabitAd = k == A.Renkler.IndirilenlerKarti ? "İndirilenler" : k == A.Renkler.RafKarti ? "Raf" : "Ekran resmi";
        Baslik(kategori?.Ad ?? sabitAd, "Her değişiklik çubukta hemen görünür.", Parca.Dugme("‹ Bütün kartlar", "DoluDugme", null, () => Goster(AyarBolumu.Kartlar)));
        var baslikYazisi = (TextBlock)((StackPanel)baslik.Children[1]).Children[0];

        var onizleme = new Border { Width = 58, Height = 58 };
        void Yenile()
        {
            onizleme.Child = Resmi(k, 58);
            if (kategori is not null) seritYenile(); else Renkler.Uygula(A.Renkler);
            ev.Kaydet();
            ev.Bildir(RenkKodu.Karsitlik(k.Isaret ?? RenkKodu.SimgeCizgisi(k.Renk), k.Renk) < 1.6 ? "İşaret bu içte zor seçiliyor." : "");
        }
        onizleme.Child = Resmi(k, 58);

        FrameworkElement ad;
        if (kategori is null) ad = Parca.Yazi(sabitAd, 15, kalin: true);
        else
        {
            var kutu = Parca.Kutu(kategori.Ad, "Kategori adı", double.NaN);
            kutu.MaxLength = 30;
            kutu.TextChanged += (_, _) => { if (kutu.Text.Trim() is { Length: > 0 } y) { kategori.Ad = baslikYazisi.Text = y; Yenile(); } };
            ad = kutu;
        }
        (ad.VerticalAlignment, ad.Margin) = (VerticalAlignment.Center, new(14, 0, 4, 0));
        var ust = new DockPanel();
        DockPanel.SetDock(onizleme, Dock.Left);
        ust.Children.Add(onizleme);
        ust.Children.Add(ad);
        var sol = new StackPanel { Width = 290, Children =
        {
            Cerceveli(ust, new(12), new(0, 0, 0, 8)),
            RenkSatiri("İçi", null, () => k.Renk, r => { k.Renk = r!; Yenile(); }),
            RenkSatiri("Çerçevesi", "Yok", () => k.Cerceve, r => { k.Cerceve = r; Yenile(); }),
            RenkSatiri("İşareti", "Kendiliğinden", () => k.Isaret, r => { k.Isaret = r; Yenile(); }),
        } };
        var solKayan = new ScrollViewer { Content = sol, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
        DockPanel.SetDock(solKayan, Dock.Left);
        var sayfa = new DockPanel();
        sayfa.Children.Add(solKayan);
        if (k == A.Renkler.RafKarti) sayfa.LastChildFill = false; else sayfa.Children.Add(SimgeSecimi(k, Yenile));
        alan.Content = sayfa;
    }

    /// <summary>Tek programın veya klasörün simgesi: kendi simgesi, hazır çizim veya kullanıcının resmi.</summary>
    public void OgeDuzenle(Oge o, Kategori kat, Action geri)
    {
        Goster(AyarBolumu.Kartlar);
        baslik.Children.Clear();
        govde.Children.Clear();
        enCok = DuzenlemeEni;
        Genislik();
        Baslik(o.Ad, "Sağdan bir simge seç veya kendi resmini koy. Dosyanın kendisi değişmez.", Parca.Dugme("‹ " + kat.Ad, "DoluDugme", null, geri));
        var kart = o.Gorunus ?? new Kart { Renk = kat.Renk, Simge = "" };
        var yer = new Border { Width = 58, Height = 58 };
        void Kendisi() => simgeler.Yukle([(o, (_, klasor, r) => yer.Child = klasor ? Simgeler.Klasor(kat.Renk, 58) : r is not null ? new Image { Source = r } : Simgeler.Duz(Kabuk.Internet(o.Yol) ? "dunya" : "belge", 50))], sakla: false);
        void Yenile()
        {
            if (OgeSimgesi.Ciz(o, 58) is { } s) { simgeler.Birak(); yer.Child = s; } else Kendisi();
            ev.Kaydet();
            ev.Bildir("");
        }
        void Cizim() // hazır simge veya renk seçildi
        {
            if (kart.Simge.Length == 0) kart.Simge = "kare";
            Kabuk.ResimSil(o, Ayarlar.Klasor);
            o.Gorunus = kart;
            Yenile();
        }
        if (OgeSimgesi.Ciz(o, 58) is { } ilk) yer.Child = ilk; else Kendisi();

        var ad = Parca.Yazi(o.Ad, 15, kalin: true);
        (ad.Margin, ad.TextTrimming) = (new(14, 0, 4, 0), TextTrimming.CharacterEllipsis);
        var ust = new DockPanel();
        DockPanel.SetDock(yer, Dock.Left);
        ust.Children.Add(yer);
        ust.Children.Add(ad);
        var resim = Parca.Dugme("Resim seç…", "DoluDugme", null, () =>
        {
            using (ev.Tut())
            {
                var p = new Microsoft.Win32.OpenFileDialog { Title = $"{o.Ad} için simge seç", Filter = "Resim, simge veya program|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.ico;*.webp;*.exe;*.lnk|Bütün dosyalar|*.*", DereferenceLinks = false };
                if (p.ShowDialog(Window.GetWindow(yer)) != true) return;
                if (OgeSimgesi.ResimKoy(o, p.FileName, Ayarlar.Klasor)) Yenile(); else ev.Bildir("Bu dosyadan simge alınamadı. PNG, JPG, ICO veya bir program seç.");
            }
        });
        var don = Parca.Dugme("Kendi simgesi", "DoluDugme", null, () => { Kabuk.ResimSil(o, Ayarlar.Klasor); (o.Gorunus, o.Resim) = (null, null); Yenile(); });
        foreach (var b in new[] { resim, don }) (b.Padding, b.Margin) = (new(4, 8, 4, 8), new(0, 0, 8, 8));
        var dugmeler = new UniformGrid { Columns = 2, Margin = new(0, 0, -8, 0), Children = { resim, don } };
        var sol = new StackPanel { Width = 290, Children =
        {
            Cerceveli(ust, new(12), new(0, 0, 0, 8)), dugmeler,
            RenkSatiri("İçi", null, () => kart.Renk, r => { kart.Renk = r!; Cizim(); }),
            RenkSatiri("Çerçevesi", "Yok", () => kart.Cerceve, r => { kart.Cerceve = r; Cizim(); }),
            RenkSatiri("İşareti", "Kendiliğinden", () => kart.Isaret, r => { kart.Isaret = r; Cizim(); }),
        } };
        var solKayan = new ScrollViewer { Content = sol, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
        DockPanel.SetDock(solKayan, Dock.Left);
        var sayfa = new DockPanel();
        sayfa.Children.Add(solKayan);
        sayfa.Children.Add(SimgeSecimi(kart, Cizim));
        alan.Content = sayfa;
    }

    /// <summary>Gruplu, aranabilen simge listesi.</summary>
    static DockPanel SimgeSecimi(Kart k, Action degisti)
    {
        var liste = new StackPanel { Margin = new(0, 0, 8, 0) };
        var yok = Parca.Yazi("Bu adla simge yok. Başka bir söz dene: ev, müzik, bulut…", 12.5, "SonukYazi");
        (yok.Visibility, yok.Margin) = (Visibility.Collapsed, new(4, 8, 0, 0));
        liste.Children.Add(yok);
        var gruplar = new List<(TextBlock Baslik, WrapPanel Alan, List<(Button D, string Ad)> Simgeler)>();
        Button? secili = null;
        foreach (var (grup, simgeler) in SimgeListesi.Hepsi)
        {
            var b = Parca.Yazi(grup, 12, "SonukYazi");
            b.Margin = new(4, gruplar.Count == 0 ? 0 : 8, 0, 3);
            var (w, hepsi) = (new WrapPanel(), new List<(Button, string)>());
            var kendi = gruplar.Count == 0; // bizim çizimlerin çevresi boş, büyük gösterilir
            foreach (var (kod, ad) in simgeler)
            {
                if (!Simgeler.Var(kod)) continue; // eski Windows'ta olmayan
                Button d = null!;
                d = Parca.Dugme(Simgeler.Duz(kod, kendi ? 30 : 22), "Dugme", ad, () =>
                {
                    if (secili is not null) Parca.Sec(secili, false);
                    Parca.Sec(secili = d, true);
                    k.Simge = kod;
                    degisti();
                });
                d.Padding = new(kendi ? 4 : 8);
                if (kod == k.Simge) Parca.Sec(secili = d, true);
                w.Children.Add(d);
                hepsi.Add((d, ad));
            }
            gruplar.Add((b, w, hepsi));
            liste.Children.Add(b);
            liste.Children.Add(w);
        }
        var ara = Parca.Kutu("", "Simge ara: ev, müzik, bulut…", double.NaN);
        ara.Margin = new(0, 0, 8, 8);
        ara.TextChanged += (_, _) =>
        {
            var toplam = 0;
            foreach (var (b, w, hepsi) in gruplar)
            {
                var n = 0;
                foreach (var (d, ad) in hepsi) { var uyar = ara.Text.Trim().Length == 0 || Cekirdek.Kategoriler.Iceriyor(ad, ara.Text) || Cekirdek.Kategoriler.Iceriyor(b.Text, ara.Text); d.Visibility = uyar ? Visibility.Visible : Visibility.Collapsed; if (uyar) n++; }
                b.Visibility = w.Visibility = n > 0 ? Visibility.Visible : Visibility.Collapsed;
                toplam += n;
            }
            yok.Visibility = toplam == 0 ? Visibility.Visible : Visibility.Collapsed;
        };
        var p = new DockPanel { Margin = new(18, 0, 0, 0) };
        DockPanel.SetDock(ara, Dock.Top);
        p.Children.Add(ara);
        liste.Loaded += (_, _) => secili?.BringIntoView();
        p.Children.Add(new ScrollViewer { Content = liste, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false });
        return p;
    }

    void RenkListesi()
    {
        var emin = false;
        Button don = null!;
        don = Parca.Dugme("İlk renklere dön", "DoluDugme", "Kartların renkleri de ilk hâline döner, simgeler kalır", () =>
        {
            if (emin) { IlkRenkler(); return; }
            (emin, don.Content) = (true, "Bütün renkler sıfırlansın mı? Evet");
        });
        Baslik("Renkler", "Panelin kendi renkleri. Kutucuğa bas veya renk kodunu yaz.", don);
        var r = A.Renkler;
        var liste = IkiSutun();
        void Ekle(string ad, string? bos, Func<string?> oku, Action<string?> yaz)
        {
            var s = RenkSatiri(ad, bos, oku, x => { yaz(x); Renkler.Uygula(A.Renkler); Degisti(); OkunurMu(); });
            s.Margin = new(0, 0, 8, 8);
            liste.Children.Add(s);
        }
        Ekle("Panelin içi", null, () => r.Zemin, x => r.Zemin = x!);
        Ekle("Vurgu", null, () => r.Vurgu, x => r.Vurgu = x!);
        Ekle("Uyarı (%65 üstü)", null, () => r.Uyari, x => r.Uyari = x!);
        Ekle("Çok yüksek (%85 üstü)", null, () => r.CokYuksek, x => r.CokYuksek = x!);
        govde.Children.Add(liste);
        var not = Aciklama("Kartların renkleri için soldan Kartlar'a, sonra istediğin karta bas. Çerçeve ve çizgi rengi soldaki Kutu'da.");
        not.Margin = new(4, 4, 0, 0);
        govde.Children.Add(not);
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

    static Border Cerceveli(UIElement ic, Thickness bosluk, Thickness dis)
    {
        var b = new Border { CornerRadius = new(12), Padding = bosluk, Margin = dis, Child = ic };
        b.SetResourceReference(Border.BackgroundProperty, "Kutu");
        return b;
    }

    /// <summary>Kutucuk, ad ve renk kodu. bos verilirse renk kaldırılabilir; boşken o yazı görünür.</summary>
    Border RenkSatiri(string ad, string? bos, Func<string?> oku, Action<string?> yaz)
    {
        var kod = Parca.Kutu(oku() ?? "", bos ?? "#3A86F0", bos is null ? 84 : 112);
        AutomationProperties.SetName(kod, ad);
        kod.MaxLength = 7;
        var renk = new Border { Width = 26, Height = 26, CornerRadius = new(8), BorderThickness = new(1) };
        renk.SetResourceReference(Border.BorderBrushProperty, "Kenar");
        var kaldir = Dugmecik("carpi", $"{ad}: rengi kaldır", () => kod.Text = "", true);
        void Boya() { renk.Background = oku() is { } r ? Renkler.Firca(r) : Brushes.Transparent; kaldir.Visibility = bos is null || oku() is null ? Visibility.Hidden : Visibility.Visible; }
        Boya();
        kod.TextChanged += (_, _) =>
        {
            ev.Bildir("");
            var r = RenkKodu.Duzelt(kod.Text);
            if (r is null && (bos is null || kod.Text.Trim().Length > 0)) return;
            if (r != oku()) yaz(r);
            Boya();
        };
        kod.LostKeyboardFocus += (_, _) =>
        {
            if (RenkKodu.Duzelt(kod.Text) is null && (bos is null || kod.Text.Trim().Length > 0)) ev.Bildir($"\"{kod.Text}\" bir renk kodu değil. Örneğin #3A86F0 yaz. Renk değişmedi.");
            kod.Text = oku() ?? "";
        };
        var sec = Parca.Dugme(renk, "Dugme", ad + ": renk seç", () =>
        {
            using (ev.Tut())
                if (Win.RenkSec(new WindowInteropHelper(Window.GetWindow(kod)!).Handle, oku() ?? "#FFFFFF") is { } r) kod.Text = r;
        });
        sec.Padding = new(3);
        var y = Parca.Yazi(ad, 13.5);
        y.Margin = new(8, 0, 6, 0);
        var satir = new DockPanel();
        var sagda = new StackPanel { Orientation = Orientation.Horizontal, Children = { kod } };
        if (bos is not null) sagda.Children.Add(kaldir);
        DockPanel.SetDock(sagda, Dock.Right);
        DockPanel.SetDock(sec, Dock.Left);
        satir.Children.Add(sagda);
        satir.Children.Add(sec);
        satir.Children.Add(y);
        return Cerceveli(satir, new(8, 6, bos is null ? 8 : 2, 6), new(0, 0, 0, 8));
    }

    static Button Dugmecik(string simge, string ad, Action tikla, bool acik)
    {
        var d = Parca.Dugme(Simgeler.Duz(simge, 16), "Dugme", ad, tikla);
        (d.IsEnabled, d.Padding) = (acik, new(4));
        return d;
    }

    // ---- Değiştirme ----

    void Kaydir(int i, int yon)
    {
        var l = A.Kategoriler;
        (l[i], l[i + yon]) = (l[i + yon], l[i]);
        Degisti();
        Goster(AyarBolumu.Kartlar);
    }

    void IlkRenkler()
    {
        var l = A.Kategoriler;
        for (var i = 0; i < l.Count; i++) l[i].IlkRengeDon(Kategori.IlkRenk(l[i].Ad, i));
        var (ind, ekr, raf) = (A.Renkler.IndirilenlerKarti, A.Renkler.EkranKarti, A.Renkler.RafKarti);
        ind.IlkRengeDon(PanelRenkleri.IndirilenlerIlk);
        ekr.IlkRengeDon(PanelRenkleri.EkranIlk);
        raf.IlkRengeDon(PanelRenkleri.RafIlk);
        A.Renkler = new PanelRenkleri { IndirilenlerKarti = ind, EkranKarti = ekr, RafKarti = raf };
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
