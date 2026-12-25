// README'deki resimleri ve kısa gösterimi örnek kartlarla üretir; kullanıcının ekranından veya dosyalarından bir şey almaz.
// Çalıştır: dotnet run --project testler -c Release -- tanitim <klasör>
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using MasaustuPaneli.Cekirdek;
using MasaustuPaneli.Ekran;
using MasaustuPaneli.Moduller;
using MasaustuPaneli.Moduller.Kategoriler;

static partial class EkranDenemesi
{
    const int TanitimEn = 1100, TanitimBoy = 520, KareArasi = 80;

    public static int Tanitim(string klasor, string cikti)
    {
        Directory.CreateDirectory(klasor); Directory.CreateDirectory(Path.Combine(cikti, "kareler"));
        var t = new Thread(() => { try { TanitimCek(klasor, cikti); } catch (Exception h) { kalan++; Console.WriteLine(h); } });
        t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join();
        Directory.Delete(klasor, true);
        return kalan;
    }

    static void TanitimCek(string klasor, string cikti)
    {
        Acilis.Kok = @"Software\MasaustuPaneliTestYok"; AcikProgramlar.Pencereler = () => []; TamEkran.Bakilsin = false;
        var u = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        u.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/MasaustuPaneli;component/Ekran/Stiller.xaml", UriKind.Relative) });
        var masa = Path.Combine(klasor, "masa"); Directory.CreateDirectory(masa); Kabuk.MasaustuYerleri = () => [masa];

        var ayar = Ayarlar.Oku(klasor);
        (ayar.EmojiTusu, ayar.HepUstte, ayar.OranX, ayar.OranY) = (null, false, .5, .35);
        Oge Klasor_(string ad) { var y = Path.Combine(klasor, "örnek", ad); Directory.CreateDirectory(y); return new() { Ad = ad, Yol = y }; }
        Oge Program(string ad, string dosya) => new() { Ad = ad, Yol = Path.Combine(Environment.SystemDirectory, dosya) };
        Oge Site(string ad, string renk, string simge) => new() { Ad = ad, Yol = "https://example.com/" + simge, Gorunus = new() { Renk = renk, Simge = simge } };
        Oge Belge(string ad) { var y = Path.Combine(klasor, "örnek", ad); File.WriteAllText(y, "örnek"); return new() { Ad = ad, Yol = y }; }
        void Doldur(string kat, params Oge[] o) => ayar.Kategoriler.First(k => k.Ad == kat).Ogeler.AddRange(o);
        Doldur("Projeler", Klasor_("Web sitesi"), Klasor_("Bahçe planı"), Klasor_("Tez"), Klasor_("Fotoğraf arşivi"), Site("Yapılacaklar", "#22A873", "imi"), Belge("Toplantı notu.txt"));
        Doldur("Uygulamalar", Program("Not Defteri", "notepad.exe"), Program("Karakter Eşlem", "charmap.exe"), Program("Uzak Masaüstü", "mstsc.exe"), Program("Görev Yöneticisi", "Taskmgr.exe"), Program("Sistem Bilgisi", "msinfo32.exe"), Program("Disk Temizleme", "cleanmgr.exe"));
        Doldur("Medya", Klasor_("Müzik"), Klasor_("Tatil videoları"), Site("Radyo", "#E0559F", "nota"));
        Doldur("İnternet", Site("Haberler", "#3A86F0", "dunya"), Site("Hava durumu", "#1FA9BD", "bulut"), Site("Forum", "#8B63F5", "balon"));
        Doldur("Notlar", Belge("Alışveriş.txt"), Belge("Fikirler.txt"));
        ayar.Menu.Ogeler.RemoveAll(o => o.Yol.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), StringComparison.OrdinalIgnoreCase));
        ayar.Raf.AddRange([Belge("rapor.txt"), Belge("bütçe notu.txt")]);

        Renkler.Uygula(ayar.Renkler);
        var c = new Cubuk(ayar, new ModulListesi(ModulListesi.Hepsi()));
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
        (double X, double Y) imlec = (820, 400); long tik = -9999; var acik = false;
        c.FareYeri = () => acik ? Ekranda(imlec) : (-9999, -9999); c.FareBasili = () => false;
        (int, int) Ekranda((double X, double Y) i) { Win.GetWindowRect(new WindowInteropHelper(c).Handle, out var d); var k = VisualTreeHelper.GetDpi(c).DpiScaleX; return ((int)((d.Sol + d.Sag) / 2 + (i.X - TanitimEn / 2) * k), (int)(d.Ust + (i.Y - 14) * k)); }
        c.PreviewMouseLeftButtonDown += (_, e) => e.Handled = true;
        c.Show(); Bekle(2600);

        double Olcek() => Math.Min(1, (TanitimEn - 20) / c.ActualWidth);
        void Kaydet(BitmapSource r, string yol) { var e = new PngBitmapEncoder { Frames = { BitmapFrame.Create(r) } }; using var f = File.Create(yol); e.Save(f); }
        var arka = new LinearGradientBrush([new(Color.FromRgb(0x2B, 0x3A, 0x67), 0), new(Color.FromRgb(0x6B, 0x4E, 0x8E), .6), new(Color.FromRgb(0xD9, 0x7B, 0x6C), 1)], new Point(0, 0), new Point(1, 1));
        var ok = Geometry.Parse("M0,0 L0,17 L4,13.5 L6.6,19.5 L9.2,18.4 L6.7,12.6 L12,12.2 Z");
        RenderTargetBitmap Cek(double kat, bool imlecli, double boy)
        {
            c.UpdateLayout();
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                dc.DrawRectangle(arka, null, new(0, 0, TanitimEn, boy));
                var olcek = Olcek();
                var ic = new RenderTargetBitmap((int)(c.ActualWidth * kat), (int)(c.ActualHeight * kat), 96 * kat, 96 * kat, PixelFormats.Pbgra32); ic.Render((Visual)c.Content);
                dc.DrawImage(ic, new((TanitimEn - c.ActualWidth * olcek) / 2, 14, c.ActualWidth * olcek, c.ActualHeight * olcek));
                if (imlecli)
                {
                    var g = Environment.TickCount64 - tik;
                    if (g < 400) dc.DrawEllipse(null, new Pen(new SolidColorBrush(Color.FromArgb((byte)(220 - g / 2), 255, 255, 255)), 2.5), new(imlec.X, imlec.Y), 6 + g / 18.0, 6 + g / 18.0);
                    dc.PushTransform(new TranslateTransform(imlec.X, imlec.Y)); dc.DrawGeometry(Brushes.White, new Pen(Brushes.Black, 1.2), ok); dc.Pop();
                }
            }
            var r = new RenderTargetBitmap((int)(TanitimEn * kat), (int)(boy * kat), 96 * kat, 96 * kat, PixelFormats.Pbgra32); r.Render(dv); return r;
        }
        void Resim(string ad) { Bekle(400); Kaydet(Cek(2, false, Math.Ceiling(c.ActualHeight * Olcek()) + 28), Path.Combine(cikti, ad + ".png")); }
        Button Dugme(string ad) => Altlar<Button>(c).First(b => b.IsVisible && (b.ToolTip as string == ad || AutomationProperties.GetName(b) == ad));

        // Gösterim: belli aralıkla kare alınır
        var n = 0; var sayac = new DispatcherTimer(DispatcherPriority.Send) { Interval = TimeSpan.FromMilliseconds(KareArasi) };
        var kareler = new List<(long Zaman, BitmapSource Resim)>();
        sayac.Tick += (_, _) => { var r = Cek(1, true, TanitimBoy); r.Freeze(); kareler.Add((Environment.TickCount64, r)); };
        void Git(double x, double y, int ms = 600) { var (b, bas) = (imlec, Environment.TickCount64); double o; do { o = Math.Min(1, (Environment.TickCount64 - bas) / (double)ms); var s = o * o * (3 - 2 * o); imlec = (b.X + (x - b.X) * s, b.Y + (y - b.Y) * s); Bekle(15); } while (o < 1); }
        void Uzerine(FrameworkElement d) { var p = d.TranslatePoint(new(d.ActualWidth / 2, d.ActualHeight / 2), (UIElement)c.Content); var o = Olcek(); Git(p.X * o + (TanitimEn - c.ActualWidth * o) / 2, p.Y * o + 14); }
        void Bas(FrameworkElement d) { Uzerine(d); Bekle(200); tik = Environment.TickCount64; if (d is Button b) Tikla(b); else d.Focus(); }

        Resim("kucuk");
        acik = true; sayac.Start(); Bekle(700);
        Git(550, 44, 900); c.Genislet(); Bekle(900);
        Bas(Dugme("Projeler")); Bekle(1500);
        Bas(Dugme("Uygulamalar")); Bekle(1500);
        Bas(Dugme("Ara")); Bekle(500);
        var kutu = Altlar<TextBox>(c).First(x => x.IsVisible); foreach (var h in "not") { kutu.Text += h; Bekle(230); }
        Bekle(1500); acik = false; imlec = (imlec.X, imlec.Y); c.PanelKapat(); Git(860, 420, 700); Bekle(1600);
        sayac.Stop();
        using (var liste = new StreamWriter(Path.Combine(cikti, "kareler", "liste.txt")))
            for (; n < kareler.Count; n++)
            {
                Kaydet(kareler[n].Resim, Path.Combine(cikti, "kareler", $"{n:000}.png"));
                liste.WriteLine($"file '{n:000}.png'\nduration {((n + 1 < kareler.Count ? kareler[n + 1].Zaman - kareler[n].Zaman : 80) / 1000.0).ToString(CultureInfo.InvariantCulture)}");
            }
        Console.WriteLine($"{n} kare");

        // Durağan resimler
        var tut = c.Tut(); c.Genislet(); Bekle(400); Resim("genis");
        Tikla(Dugme("Projeler")); Bekle(900); Resim("kategori");
        c.PanelKapat(); c.Genislet(); Altlar<MasaustuPaneli.Moduller.Raf.RafSeridi>(c).First().Ac(); Bekle(900); Resim("raf");
        c.PanelKapat(); c.Genislet(); Bekle(200); Tikla(Dugme("Hızlı not")); Bekle(300); Altlar<TextBox>(c).First(x => x.AcceptsReturn).Text = "Yarın:\n• Kargoyu gönder\n• Saat 14.00 toplantı\n• Fotoğrafları yedekle"; Bekle(900); Resim("not");
        c.PanelKapat(); c.Genislet(); Bekle(200); var serit = Altlar<KategoriSeridi>(c).First();
        serit.AyarAc(AyarBolumu.Kutu); Bekle(300); Tikla(Dugme("Hazır tasarım: Neon kurt")); Bekle(500); Resim("ayar-kutu"); Tikla(Dugme("Hazır tasarım: Sade")); Bekle(200);
        serit.AyarAc(AyarBolumu.Kisayollar); Bekle(500); Resim("ayar-kisayollar");
        serit.AyarAc(AyarBolumu.Kartlar); Bekle(500); Resim("ayar-kartlar");
        tut.Dispose(); c.Close();
    }
}
