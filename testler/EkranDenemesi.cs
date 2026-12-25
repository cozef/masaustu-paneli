// Gerçek pencereyi açar, bırakmayı Windows'un kendi yolundan yapar, resimlerini kaydeder.
// Çalıştır: dotnet run --project testler -- ekran <klasör>
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using MasaustuPaneli.Cekirdek;
using MasaustuPaneli.Ekran;
using MasaustuPaneli.Moduller.Kategoriler;
using MasaustuPaneli.Moduller;
using MasaustuPaneli.Moduller.Raf;
using ComVeri = System.Runtime.InteropServices.ComTypes.IDataObject;

static partial class EkranDenemesi
{
    // Windows'un bırakma arayüzü (IDropTarget), sürükleyen programın çağırdığı gibi çağrılır.
    delegate int GirdiCagri(nint bu, nint veri, int tus, long yer, ref int etki);
    delegate int UstundeCagri(nint bu, int tus, long yer, ref int etki);
    /// <summary>Karonun sağ tık menüsü; fare olmadan da içi kurulur.</summary>
    static ContextMenu MenuKur(FrameworkElement d) { (d.ContextMenu!.Tag as Action)?.Invoke(); return d.ContextMenu; }

    static T Cagri<T>(nint nesne, int sira) where T : Delegate => Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(nesne), sira * nint.Size));
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern nint GetPropW(nint p, string ad);

    static int kalan, gecen;

    /// <summary>Gerçek bir programı (Karakter Eşlem) simge durumunda açar, öne getirir, sonra kapatır. Klavye boşta kalınca başlar.</summary>
    public static int GercekOneGetir()
    {
        var t = new Thread(() =>
        {
            var son = new SonGirdi { Boyut = 8 }; var bas = Environment.TickCount64;
            while (true) { GetLastInputInfo(ref son); if ((uint)Environment.TickCount - son.Zaman > 3000) break; if (Environment.TickCount64 - bas > 40000) { Console.WriteLine("kullanıcı çalışıyor, denenmedi"); return; } Thread.Sleep(300); }
            const string exe = @"C:\Windows\System32\charmap.exe"; var o = new Oge { Ad = "Karakter Eşlem", Yol = exe };
            if (AcikProgramlar.Bul(o).Count > 0) { Console.WriteLine("zaten açık, denenmedi"); return; }
            using var s = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe) { UseShellExecute = true, WindowStyle = System.Diagnostics.ProcessWindowStyle.Minimized })!;
            try
            {
                for (var i = 0; i < 40 && AcikProgramlar.Bul(o).Count == 0; i++) Bekle(100);
                Bak("simge durumundaki program açık sayılır", AcikProgramlar.Bul(o).Count == 1);
                var w = new Window { Width = 200, Height = 100 }; w.Show(); w.Activate(); Bekle(400);
                var oldu = AcikProgramlar.OneAl(o); Bekle(700);
                Win.GetWindowRect(s.MainWindowHandle, out var r); Bak("öne gelir ve büyür", oldu && Win.GetForegroundWindow() == s.MainWindowHandle && r.Sol > -30000); w.Close();
            }
            finally { s.Kill(); }
        });
        t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join(); Console.WriteLine($"öne getirme: {gecen} geçti, {kalan} kaldı"); return kalan;
    }

    /// <summary>Verilen ayar dosyasındaki programların gerçekte neyi açtığını ve şu an açık olup olmadığını yazar. Hiçbir şeyi değiştirmez.</summary>
    public static int Programlar(string dosya)
    {
        var liste = System.Text.Json.JsonSerializer.Deserialize(File.ReadAllBytes(dosya), AyarJson.Default.Ayarlar)!.Kategoriler;
        var t = new Thread(() =>
        {
            var bas = System.Diagnostics.Stopwatch.StartNew(); var p = AcikProgramlar.Pencereler(); Console.WriteLine($"{p.Count} pencere, {bas.ElapsedMilliseconds} ms");
            foreach (var w in p) Console.WriteLine($"  {w.Exe} | {w.Kimlik}");
            foreach (var o in liste.SelectMany(k => k.Ogeler)) { bas.Restart(); var h = AcikProgramlar.Hedef(o); if (h is not null) Console.WriteLine($"{(AcikProgramlar.Bul(o, p).Count is var n and > 0 ? "AÇIK " + n : "-")} {o.Ad}: {h} {bas.ElapsedMilliseconds} ms"); }
        });
        t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join(); return 0;
    }
    public static bool TusDenemesi;
    static void Bak(string ad, bool d) { if (d) gecen++; else { kalan++; Console.WriteLine("KALDI: " + ad); } }
    static void Bekle(int ms) { var f = new DispatcherFrame(); var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) }; t.Tick += (_, _) => { t.Stop(); f.Continue = false; }; t.Start(); Dispatcher.PushFrame(f); }
    static IEnumerable<T> Altlar<T>(DependencyObject o) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var c = VisualTreeHelper.GetChild(o, i); if (c is T t) yield return t; foreach (var a in Altlar<T>(c)) yield return a; }
    }
    static void Tikla(Button b) => b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    static bool Yazar(DependencyObject o, string s) => Altlar<TextBlock>(o).Any(t => t.IsVisible && t.Text == s);

    public static int Calistir(string klasor, string cikti, bool fare = false, bool kenar = false)
    {
        Directory.CreateDirectory(klasor); if (cikti != "") Directory.CreateDirectory(cikti);
        var t = new Thread(() => { try { Dene(klasor, cikti, fare, kenar); } catch (Exception h) { kalan++; Console.WriteLine(h); } });
        t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join();
        var log = Path.Combine(klasor, "hata.log");
        if (File.Exists(log)) { kalan++; Console.WriteLine(File.ReadAllText(log)); }
        Directory.Delete(klasor, true);
        Console.WriteLine($"ekran: {gecen} geçti, {kalan} kaldı");
        return kalan;
    }

    [StructLayout(LayoutKind.Sequential)] struct SonGirdi { public int Boyut; public uint Zaman; }
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref SonGirdi s);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out Win.Dikdortgen p);
    [DllImport("user32.dll")] static extern void mouse_event(int f, int x, int y, int v, nint e);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(nint p);
    [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();

    [DllImport("user32.dll")] static extern nint GetWindow(nint p, uint yon);
    [DllImport("user32.dll")] static extern nint SendMessageW(nint p, uint m, nint w, nint l);

    /// <summary>Gerçek tarayıcıyı boş, geçici bir profille kısayoldan açar ve imlecin nerede olduğuna bakar. Klavye boşta kalmadan başlamaz.</summary>
    public static int GercekTarayici(string klasor, string profil)
    {
        var t = new Thread(() =>
        {
            var son = new SonGirdi { Boyut = 8 }; var bas = Environment.TickCount64;
            while (true) { GetLastInputInfo(ref son); if ((uint)Environment.TickCount - son.Zaman > 8000) break; if (Environment.TickCount64 - bas > 60000) { Console.WriteLine("klavye boşta kalmadı, denenmedi"); return; } Thread.Sleep(500); }
            var u = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            u.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/MasaustuPaneli;component/Ekran/Stiller.xaml", UriKind.Relative) });
            var ayar = Ayarlar.Oku(klasor); ayar.TarayiciTusu = new KisayolTusu(0, 0x85); ayar.SeciliTusu = new KisayolTusu(0, 0x84); // F22, F21
            using var moduller = new ModulListesi(ModulListesi.Hepsi());
            var c = new Cubuk(ayar, moduller); c.Show(); Bekle(1200);
            var asil = Kabuk.Baslat;
            Kabuk.Baslat = b =>
            {
                var d = Path.Combine(profil, Path.GetFileNameWithoutExtension(b.FileName)); Directory.CreateDirectory(d);
                if (Tarayicilar.FirefoxMu(b.FileName)) { b.ArgumentList.Insert(0, "-profile"); b.ArgumentList.Insert(1, d); }
                else { b.ArgumentList.Insert(0, "--user-data-dir=" + d); b.ArgumentList.Insert(1, "--no-first-run"); b.ArgumentList.Insert(2, "--no-default-browser-check"); }
                asil(b);
            };
            string Odak() { try { var e = System.Windows.Automation.AutomationElement.FocusedElement; return $"{System.Diagnostics.Process.GetProcessById(e.Current.ProcessId).ProcessName} | {e.Current.ControlType.ProgrammaticName} | {e.Current.Name} | {e.Current.AutomationId}"; } catch (Exception h) { return "okunamadı: " + h.Message; } }
            foreach (var x in Tarayicilar.Kurulu().Where(x => Environment.GetEnvironmentVariable("YALNIZ") is not { } y || x.Yol.Contains(y)))
            {
                ayar.Tarayici = x.Yol; Console.WriteLine(x.Ad);
                foreach (var (hal, sure) in new[] { ("kapalıyken", 6000), ("açıkken", 1500) })
                {
                    if (hal == "açıkken") { var baska = new Window { Width = 300, Height = 200 }; baska.Show(); baska.Activate(); Bekle(500); Araclar.TusGonder([0x85]); Bekle(sure); baska.Close(); }
                    else { Araclar.TusGonder([0x85]); Bekle(sure); }
                    Console.WriteLine($"  {hal}: {Odak()}");
                }
                // Seçili yazı: gerçek pencere, gerçek pano, gerçek tuş
                var k = new TextBox { Text = "panel deneme yazisi", FontSize = 20 }; var yazan = new Window { Width = 400, Height = 200, Content = k, Topmost = true }; yazan.Show(); yazan.Activate(); k.Focus(); k.SelectAll(); Bekle(500);
                uint once = GetClipboardSequenceNumber(); var (e1, f1) = (Clipboard.ContainsText() ? Clipboard.GetText().Length : -1, string.Join(",", Clipboard.GetDataObject()?.GetFormats(false) ?? []));
                Araclar.TusGonder([0x84]); Bekle(5000); // F21
                Console.WriteLine($"  seçili: {Odak()} | pano değişti {GetClipboardSequenceNumber() - once} kez, yazı boyu {e1} -> {(Clipboard.ContainsText() ? Clipboard.GetText().Length : -1)}, türler {f1.Split(',').Length} -> {string.Join(",", Clipboard.GetDataObject()?.GetFormats(false) ?? [])}");
                foreach (var pr in System.Diagnostics.Process.GetProcessesByName(Path.GetFileNameWithoutExtension(x.Yol)).Where(q => q.MainWindowHandle != 0)) { if (pr.MainWindowTitle.Contains("panel deneme")) Console.WriteLine("  pencere başlığı: " + pr.MainWindowTitle); }
                yazan.Close();
            }
            c.Close();
        });
        t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join();
        return 0;
    }

    /// <summary>Arkada durma, kenarda bekleyince öne çıkma ve Konum menüsü; sahte fareyle, bütün ekranlarda.</summary>
    static void ArkadaDene(Cubuk c, Ayarlar ayar, string klasor, string cikti)
    {
        var f = (X: -9999, Y: -9999); c.FareYeri = () => f;
        c.PreviewMouseLeftButtonDown += (_, e) => e.Handled = true;
        c.Show(); Bekle(1300);
        var p = new WindowInteropHelper(c).Handle;
        Win.Dikdortgen Yer() { Win.GetWindowRect(p, out var d); return d; }
        var ekranlar = Win.Ekranlar();
        var basili = false; c.FareBasili = () => basili;
        ayar.KenarBekleme = 500; c.OndeKalsin(false);
        var ortu = new Window { WindowStyle = WindowStyle.None, ShowActivated = false, ShowInTaskbar = false, Background = Brushes.DarkSlateGray, Width = 60, Height = 60, Left = -5000 };
        ortu.Show(); var o = new WindowInteropHelper(ortu).Handle;
        bool Onde() { for (var h = GetWindow(p, 2); h != 0; h = GetWindow(h, 2)) if (h == o) return true; return false; } // çubuktan sonra örtü geliyorsa çubuk öndedir
        foreach (var e in ekranlar)
            foreach (var k in new[] { "Ust", "Alt", "Sol", "Sag" })
            {
                var ad = $"{Win.EkranAdi(ekranlar, e)} {k}";
                f = (-9999, -9999); c.Yapistir(k, e.Ad); Bekle(1000);
                var y = Yer(); Win.SetWindowPos(o, 0, y.Sol, y.Ust, y.En, y.Boy, Win.Etkinlestirme); Bekle(60);
                Bak($"{ad}: istenen ekranda", y.Sol >= e.Calisma.Sol && y.Sag <= e.Calisma.Sag && y.Ust >= e.Calisma.Ust && y.Alt <= e.Calisma.Alt);
                Bak($"{ad}: pencerenin arkasında", !Onde() && !c.Genis);
                var (ox, oy) = ((y.Sol + y.Sag) / 2, (y.Ust + y.Alt) / 2);
                f = k switch { "Ust" => (ox, e.Tamami.Ust), "Alt" => (ox, e.Tamami.Alt - 1), "Sol" => (e.Tamami.Sol, oy), _ => (e.Tamami.Sag - 1, oy) };
                Bekle(250); Bak($"{ad}: hemen çıkmaz", !c.Genis);
                Bekle(650); Bak($"{ad}: bekleyince öne çıkar ({c.Genis}, {Onde()})", c.Genis && Onde());
                f = (ox, oy); Bekle(1500); Bak($"{ad}: üstündeyken kalır", c.Genis && Onde());
                f = (-9999, -9999); Bekle(1000); Bak($"{ad}: çekilince arkaya geçer", !c.Genis && !Onde());
            }
        // Kısa uğrama ve geçiş
        var ana = ekranlar.Find(e => e.Ana); c.Yapistir("Ust", ana.Ad); Bekle(1000); var q = Yer();
        for (var i = 0; i < 4; i++) { f = (q.Sol + 260, 0); Bekle(250); f = (q.Sol + 260, 300); Bekle(200); }
        Bak("kenara uğrayıp geçince çıkmaz", !c.Genis);
        basili = true; f = (q.Sol + 260, 0); Bekle(1000); Bak("bir şey sürüklerken daha uzun bekler", !c.Genis);
        Bekle(900); Bak("dosya sürüklerken de çıkar", c.Genis); basili = false; f = (-9999, -9999); Bekle(1900);
        Win.SetWindowPos(o, 0, q.Sol, q.Ust, q.En, q.Boy, Win.Etkinlestirme); Bekle(100); f = (q.Sol + 40, 0); Bekle(1000); Bak("kenarda karelerin üstünde beklenince öne gelir, gözler yanar, büyümez", Onde() && !c.Genis && c.Ates.Yaniyor);
        f = (-9999, -9999); Bekle(500); Bekle(500); Bak("tıklanmazsa arkaya döner, ateş söner", !Onde() && !c.Genis && !c.Ates.Yaniyor);
        c.OneGel(); Bekle(100); Bak("kısayola basınca öne gelir", Onde() && c.Genis); Bekle(3000); Bak("sonra arkaya döner", !Onde() && !c.Genis);
        c.OndeKalsin(true); Bekle(100); Bak("önde kalsın seçilince hep önde", Onde() && !c.Genis);
        f = (q.Sol + 260, 0); Bekle(900); Bak("önde kalırken kenar beklemesi çalışmaz", !c.Genis); f = (-9999, -9999);
        Bak("saklanır", Ayarlar.Oku(klasor) is { HepUstte: true, KenarBekleme: 500 });

        // Bir şey açınca hemen küçülme
        var acilan = new List<string>(); Kabuk.Baslat = b => acilan.Add(b.FileName + b.Arguments);
        ayar.Kategoriler[0].Ogeler.Add(new Oge { Ad = "Windows", Yol = @"C:\Windows" });
        var sr = Altlar<MasaustuPaneli.Moduller.Kategoriler.KategoriSeridi>(c).First();
        foreach (var onde in new[] { true, false })
        {
            c.OndeKalsin(onde); var hal = onde ? "önde" : "arkada";
            Button Karo() => Altlar<Button>(c).First(b => b.ToolTip as string == @"C:\Windows");
            f = (q.Sol + 50, 0); sr.KategoriAc(ayar.Kategoriler[0]); Bekle(300);
            Tikla(Karo()); Bekle(60);
            Bak($"{hal}: açınca hemen küçülür", acilan.Count == 1 && !c.Genis && c.AcikSahip is null);
            Bekle(3000); Bak($"{hal}: fare kenarda kalsa da yeniden çıkmaz", !c.Genis);
            f = (-9999, -9999); Bekle(300);
            foreach (var sira in new[] { 0, 1 }) // sağ tık menüsünden: Aç, Yerini göster
            {
                sr.KategoriAc(ayar.Kategoriler[0]); Bekle(300);
                var menu = MenuKur(Karo()); menu.PlacementTarget = Karo(); var acildi = Environment.TickCount; menu.IsOpen = true; Bekle(1100);
                // Kullanıcı o sırada bir yere tıklar veya yazarsa Windows menüyü kapatır; bu panelin hatası değildir.
                var sg = new SonGirdi { Boyut = 8 }; GetLastInputInfo(ref sg); var dokunuldu = (int)(sg.Zaman - (uint)acildi) > 0;
                if (!c.Genis || !menu.IsOpen) Console.WriteLine($"  {hal}: menü {menu.IsOpen}, çubuk {c.Genis}, kullanıcı dokundu {dokunuldu}, etkin {c.IsActive}");
                Bak($"{hal}: menü açıkken bekler", c.Genis && c.AcikSahip is not null || dokunuldu && !menu.IsOpen);
                ((MenuItem)menu.Items[sira]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); menu.IsOpen = false; Bekle(60);
                Bak($"{hal}: menüden '{((MenuItem)menu.Items[sira]).Header}' deyince hemen küçülür", acilan.Count == 2 + sira && !c.Genis);
                Bekle(1600); c.Genislet(); var gb = Environment.TickCount64; while (c.Genis && Environment.TickCount64 - gb < 2500) Bekle(50); Bak($"{hal}: sonrasında takılı kalmaz", !c.Genis); if (Environment.TickCount64 - gb > 1000) Console.WriteLine($"  küçülme {Environment.TickCount64 - gb} ms");
            }
            acilan.Clear();
        }
        ayar.Kategoriler[0].Ogeler.Add(new Oge { Ad = "Yok", Yol = @"C:\yok\yok.lnk" });
        sr.KategoriAc(ayar.Kategoriler[0]); Bekle(300); Tikla(Altlar<Button>(c).First(b => Yazar(b, "Yok"))); Bekle(100);
        Bak("açılamayınca açık kalır ve söyler", c.Genis && c.AcikSahip is not null); c.PanelKapat(); Bekle(1000);

        // Sağ tık menüsü: yalnız Ayarlar ve Kapat
        Bak("sağ tıkta yalnız Ayarlar ve Kapat var", c.ContextMenu!.Items.OfType<MenuItem>().Select(x => (string)x.Header).SequenceEqual(["Ayarlar…", "Kapat"]));

        // Tarayıcı: gerçekten açmadan
        var baslayan = new List<System.Diagnostics.ProcessStartInfo>(); Kabuk.Baslat = baslayan.Add;
        var kurulu = Tarayicilar.Kurulu(); var sec = kurulu[^1];
        Button Adli(string ad) => Altlar<Button>(c).First(b => b.IsVisible && System.Windows.Automation.AutomationProperties.GetName(b) == ad);
        sr.AyarAc(AyarBolumu.Tarayici); Bekle(700); Tikla(Adli("Tarayıcı: " + sec.Ad)); Bekle(100);
        Bak("seçilen tarayıcı saklanır", Ayarlar.Oku(klasor).Tarayici == sec.Yol);
        var tusKutusu = Adli("Kısayol tuşu: Tarayıcıyı aç"); var ilk = int.TryParse(Environment.GetEnvironmentVariable("TUS"), out var tn) ? Key.F13 + tn : Key.F22;
        void TusBas(Key k) { tusKutusu.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(c)!, 0, k) { RoutedEvent = Keyboard.PreviewKeyDownEvent }); Bekle(80); }
        Tikla(tusKutusu); Bekle(100); if (c.TusDinleniyor) TusBas(Key.B);
        Bak("tek harf kabul edilmez, sebebi yazar", ayar.TarayiciTusu is null && Altlar<TextBlock>(c).Any(x => x.IsVisible && x.Text.Contains("tek başına olmaz")));
        if (!c.TusDinleniyor) Tikla(tusKutusu); TusBas(Key.Escape); Bak("Esc yalnız dinlemeyi bitirir", !c.TusDinleniyor && c.AcikSahip is not null);
        Tikla(tusKutusu); TusBas(ilk); Bak("kısayol saklanır", !c.TusDinleniyor && Ayarlar.Oku(klasor).TarayiciTusu == new KisayolTusu(0, KeyInterop.VirtualKeyFromKey(ilk)) && Yazar(c, ilk.ToString()));
        Bak("tuş gerçekten bizde", !new KisayolTusu(0, KeyInterop.VirtualKeyFromKey(ilk)).Kur(o, 7));
        { c.UpdateLayout(); Bekle(200); var s = new RenderTargetBitmap((int)(c.ActualWidth * 1.5), (int)(c.ActualHeight * 1.5), 144, 144, PixelFormats.Pbgra32); s.Render((Visual)c.Content); var en = new PngBitmapEncoder(); en.Frames.Add(BitmapFrame.Create(s)); using var w = File.Create(Path.Combine(cikti, "tarayici.png")); en.Save(w); }
        SendMessageW(p, 0x0312, 1, 0); Bekle(100);
        Bak("kısayol seçilen tarayıcıda yeni sekme açar, panel çekilir", baslayan is [{ } b0] && b0.FileName == sec.Yol && b0.ArgumentList[^1].Contains("newtab") && c.AcikSahip is null && !c.Genis);
        Bak("internet adresi seçilen tarayıcıda", Kabuk.Ac(new Oge { Ad = "x", Yol = "https://example.com/a b?c=\"d" }, ayar.Tarayici) is null && baslayan[^1].FileName == sec.Yol && baslayan[^1].ArgumentList is ["https://example.com/a%20b?c=%22d"]);
        ayar.Tarayici = @"C:\yok\yok.exe"; Bak("tarayıcı kaldırılmışsa varsayılan açılır", Kabuk.Ac(new Oge { Ad = "x", Yol = "https://example.com" }, ayar.Tarayici) is null && baslayan[^1].FileName == "https://example.com" && Tarayicilar.AramayaGit(ayar.Tarayici) is null && File.Exists(baslayan[^1].FileName));
        Bekle(1700); sr.AyarAc(AyarBolumu.Tarayici); Bekle(300); Tikla(Adli("Kısayolu kaldır: Tarayıcıyı aç")); Bekle(100);
        Bak("kısayol kaldırılır", Ayarlar.Oku(klasor).TarayiciTusu is null && new KisayolTusu(0, KeyInterop.VirtualKeyFromKey(ilk)).Kur(o, 7)); KisayolTusu.Kaldir(o, 7);
        ortu.Close(); c.Close();
    }

    /// <summary>Dört kenara yapışma, aralık ayarı ve ad gizleme; bütün ekranlarda.</summary>
    static void KenarlarDene(Cubuk c, Ayarlar ayar, string klasor, string cikti)
    {
        var f = (X: -9999, Y: -9999); c.FareYeri = () => f; c.Topmost = false;
        c.PreviewMouseLeftButtonDown += (_, e) => e.Handled = true;
        using var tut = c.Tut();
        c.Show(); Bekle(1500);
        var p = new WindowInteropHelper(c).Handle;
        Win.Dikdortgen Yer() { Win.GetWindowRect(p, out var d); return d; }
        static string Y(Win.Dikdortgen d) => $"{d.Sol},{d.Ust},{d.Sag},{d.Alt}";
        static bool Icinde(Win.Dikdortgen i, Win.Dikdortgen d, int pay = 0) => i.Sol >= d.Sol - pay && i.Ust >= d.Ust - pay && i.Sag <= d.Sag + pay && i.Alt <= d.Alt + pay;
        var serit = Altlar<MasaustuPaneli.Moduller.Kategoriler.KategoriSeridi>(c).First();
        void Resim(string ad)
        {
            c.UpdateLayout(); Bekle(200);
            var r = new RenderTargetBitmap((int)(c.ActualWidth * 1.5), (int)(c.ActualHeight * 1.5), 144, 144, PixelFormats.Pbgra32); r.Render((Visual)c.Content);
            var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using var w = File.Create(Path.Combine(cikti, ad + ".png")); e.Save(w);
        }
        void Kucult() { c.PanelKapat(); c.OncekineGec(() => { }); Bekle(350); }
        bool Yapisik(string k, Win.Dikdortgen y, Win.Dikdortgen a) => k switch { "Ust" => y.Ust == a.Ust, "Alt" => y.Alt == a.Alt, "Sol" => y.Sol == a.Sol, _ => y.Sag == a.Sag };
        static bool dikMi(string k) => k is "Sol" or "Sag";
        var no = 0;
        foreach (var e in Win.Ekranlar())
        {
            no++;
            foreach (var k in new[] { "Ust", "Alt", "Sol", "Sag" })
            {
                ayar.Ekran = e.Ad; Kucult(); c.Yapistir(k); Bekle(200);
                var ad = $"ekran {no} {k}"; var kucuk = Yer();
                Bak($"{ad}: küçük hâli yapışık ({Y(kucuk)})", Yapisik(k, kucuk, e.Calisma) && Icinde(kucuk, e.Calisma));
                Bak($"{ad}: yönü doğru", kucuk.En > kucuk.Boy == k is "Ust" or "Alt" == true);
                c.MenuAc(); Bekle(250); var mg = c.KareMenu.Gorunus; Win.GetWindowRect(((HwndSource)PresentationSource.FromVisual(mg)!).Handle, out var my);
                Bak($"{ad}: karelerin menüsü ekranda, çubuğun yanında, üstünü örtmez ({Y(my)} çubuk {Y(kucuk)} şimdi {Y(Yer())} alan {Y(e.Calisma)} {c.Genis})", Icinde(my, e.Calisma, 12) && (k switch { "Ust" => my.Ust >= kucuk.Alt - 6, "Alt" => my.Alt <= kucuk.Ust + 6, "Sol" => my.Sol >= kucuk.Sag - 6, _ => my.Sag <= kucuk.Sol + 6 }) && Y(Yer()) == Y(kucuk) && !c.Genis);
                if (no == 1) { var kr = new RenderTargetBitmap(my.En, my.Boy, 96 * my.En / mg.DesiredSize.Width, 96 * my.En / mg.DesiredSize.Width, PixelFormats.Pbgra32); kr.Render(mg); var en = new PngBitmapEncoder(); en.Frames.Add(BitmapFrame.Create(kr)); using var w = File.Create(Path.Combine(cikti, $"menu-{k}.png")); en.Save(w); }
                c.Cekil(); Bekle(100);
                c.Genislet(); Bekle(200); var genis = Yer();
                Bak($"{ad}: açılınca yapışık, taşmaz, farenin altından kaçmaz ({Y(genis)})", Yapisik(k, genis, e.Calisma) && Icinde(genis, e.Calisma) && Icinde(kucuk, genis));
                Resim($"{no}-{k}-cubuk");
                var disarda = Altlar<Button>(c).Where(b => b.IsVisible && b.ActualWidth > 0).Count(b => { var (s, t) = (b.PointToScreen(new Point(0, 0)), b.PointToScreen(new Point(b.ActualWidth, b.ActualHeight))); return s.X < genis.Sol - 1 || s.Y < genis.Ust - 1 || t.X > genis.Sag + 1 || t.Y > genis.Alt + 1; });
                Bak($"{ad}: bütün düğmeler görünür ({disarda} dışarıda)", disarda == 0);
                if (dikMi(k)) { double Orta(FrameworkElement b) => b.PointToScreen(new Point(b.ActualWidth / 2, 0)).X; var o1 = Orta(Altlar<Halka>(c).First()); Bak($"{ad}: dikeyde hepsi ortada", serit.Children.OfType<Button>().All(b => Math.Abs(Orta(b) - o1) < 3)); }
                var kat = serit.Buyukler.First(); var once = kat.PointToScreen(new Point(0, 0));
                serit.AyarAc(); Bekle(300); var acik = Yer(); var sonra = kat.PointToScreen(new Point(0, 0));
                Bak($"{ad}: sayfa açılınca taşmaz ({Y(acik)})", Icinde(acik, e.Calisma) && Yapisik(k, acik, e.Calisma));
                Bak($"{ad}: sayfa açılınca düğme yerinden oynamaz ({once} → {sonra})", Math.Abs(once.X - sonra.X) <= 3 && Math.Abs(once.Y - sonra.Y) <= 3);
                Resim($"{no}-{k}-sayfa"); c.PanelKapat(); Bekle(150);
            }
        }
        // Ayarlar: her bölüm, yatay ve dikey
        foreach (var k in new[] { "Ust", "Sag" })
        {
            var a0 = Win.Ekranlar().Find(e => e.Ana); Kucult(); c.Yapistir(k, a0.Ad); c.Genislet();
            foreach (var b in Enum.GetValues<AyarBolumu>())
            {
                serit.AyarAc(b); Bekle(250); Resim($"ayar-{k}-{(int)b}-{b}");
                var y = Yer(); var tasan = Altlar<FrameworkElement>(c).Where(x => x is Button or TextBox or CheckBox && x.IsVisible).Count(x => { var (s, t) = (x.PointToScreen(new Point(0, 0)), x.PointToScreen(new Point(x.ActualWidth, x.ActualHeight))); return s.X < y.Sol - 1 || t.X > y.Sag + 1; });
                Bak($"ayar {k} {b}: yana taşan yok ({tasan})", tasan == 0 && Icinde(y, a0.Calisma));
            }
            var ornek = ayar.Kategoriler[1]; (ornek.Cerceve, ornek.Isaret, ornek.Simge) = ("#FFC65C", null, "E794"); ayar.Renkler.IndirilenlerKarti.Cerceve = "#7FE3FF"; ayar.Kategoriler[3].Simge = "EC4F"; ayar.Kategoriler[5].Simge = "EC7A"; ayar.Kategoriler[4].Isaret = "#FFC65C"; ayar.Renkler.Cerceve = "#5B9DFF"; Renkler.Uygula(ayar.Renkler);
            serit.KartDuzenle(ornek); Bekle(400); Resim($"ayar-{k}-5-Duzenle");
            Bak($"ayar {k} kart sayfası: yana taşan yok", !Altlar<FrameworkElement>(c).Where(x => x is Button or TextBox && x.IsVisible).Any(x => { var (s, t) = (x.PointToScreen(new Point(0, 0)), x.PointToScreen(new Point(x.ActualWidth, x.ActualHeight))); return s.X < Yer().Sol - 1 || t.X > Yer().Sag + 1; }));
            c.PanelKapat();
        }
        serit.AyarAc(AyarBolumu.Konum); Bekle(200);
        var hd = Win.Ekranlar()[^1]; Tikla(Altlar<Button>(c).First(b => System.Windows.Automation.AutomationProperties.GetName(b) == Win.EkranAdi(Win.Ekranlar(), hd) + ": Alt")); Bekle(300);
        Bak("haritadan kenar seçilir, sayfa Konum'da kalır", ayar.Kenar == "Alt" && ayar.Ekran == hd.Ad && Yer().Alt == hd.Calisma.Alt && Yazar(c, "Konum")); c.PanelKapat();

        // Yer kilidi ve göstergeler
        CheckBox An(string ad) => Altlar<CheckBox>(c).First(b => System.Windows.Automation.AutomationProperties.GetName(b) == ad);
        void Cevir(string ad) { var a = An(ad); a.IsChecked = a.IsChecked != true; a.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent)); Bekle(150); }
        Bak("yapışıkken kilitli gelir", ayar.Kilit is null && ayar.YeriKilitli && new Ayarlar().YeriKilitli == false);
        serit.AyarAc(AyarBolumu.Konum); Bekle(200); Resim("kilit"); Cevir("Yerini kilitle"); Bak("kilit açılır ve saklanır", !ayar.YeriKilitli && Ayarlar.Oku(klasor).Kilit == false);
        Cevir("Yerini kilitle"); Bak("yeniden kilitlenir", ayar.YeriKilitli); c.PanelKapat();
        var olcer = Altlar<StackPanel>(c).First(x => x.Name == "Olcerler");
        c.Genislet(); Bekle(150); Bak("büyükken CPU, RAM, GPU görünmez, saat durur", c.Genis && !olcer.IsVisible && Altlar<TextBlock>(c).Any(x => x.IsVisible && System.Text.RegularExpressions.Regex.IsMatch(x.Text, @"^\d\d:\d\d$"))); Resim("olcersiz");
        Kucult(); Bak("küçükken görünür", !c.Genis && olcer.IsVisible && Altlar<Halka>(olcer).Count(x => x.IsVisible) == 3); Resim("kucuk");
        serit.AyarAc(AyarBolumu.Gorunum); Bekle(200); Cevir("Büyüyünce göstergeleri gizle"); Bak("istenirse büyükken de görünür", olcer.IsVisible && !Ayarlar.Oku(klasor).OlcerleriGizle); Cevir("Büyüyünce göstergeleri gizle"); c.PanelKapat();

        // Aralık ve adlar
        var ana = Win.Ekranlar().Find(e => e.Ana); ayar.Ekran = ana.Ad; Kucult(); c.Yapistir("Ust"); c.Genislet(); Bekle(150);
        Button Dg(string ad) => Altlar<Button>(c).First(b => System.Windows.Automation.AutomationProperties.GetName(b) == ad);
        serit.AyarAc(AyarBolumu.Gorunum); Bekle(200); Tikla(Dg("Kartların arası: Geniş")); Bekle(200);
        var alt = Altlar<Border>(c).First(b => b.Name == "Icerik"); var (altlar, pencereler) = (new List<int>(), new List<int>()); var enler = new List<int>();
        foreach (var ad in new[] { "Geniş", "Orta", "Dar", "Bitişik" }) { Tikla(Dg("Kartların arası: " + ad)); Bekle(200); enler.Add((int)Altlar<StackPanel>(c).First(s => s.Name == "Sira").ActualWidth); altlar.Add((int)alt.ActualWidth); pencereler.Add(Yer().En); Resim("birlikte-" + enler.Count); }
        Bak($"aralık kısıldıkça daralır ({string.Join(" > ", enler)})", enler.Zip(enler.Skip(1)).All(z => z.First > z.Second));
        Bak($"alttaki sayfa da çubukla birlikte daralır ({string.Join(" > ", altlar)}; pencere {string.Join(" > ", pencereler)})", enler.Zip(altlar).All(z => z.Second - z.First is >= 23 and <= 26) && pencereler.Zip(pencereler.Skip(1)).All(z => z.First > z.Second));
        Tikla(Dg("Kartların arası: Geniş")); Bekle(200); Bak("yeniden genişler", Math.Abs((int)alt.ActualWidth - altlar[0]) < 3); Tikla(Dg("Kartların arası: Bitişik")); Bekle(200);
        Bak("adlar kesilmez", serit.Buyukler.All(b => { var t = Altlar<TextBlock>(b).First(); t.Measure(new Size(9999, 99)); return t.ActualWidth >= t.DesiredSize.Width - 1; }));
        Bak("aralık saklanır", Ayarlar.Oku(klasor) is { Aralik: 0, Kenar: "Ust" });
        var an = Altlar<CheckBox>(c).First(); an.IsChecked = false; an.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent)); Bekle(200); var adsiz = (int)Altlar<StackPanel>(c).First(s => s.Name == "Sira").ActualWidth;
        Resim("adsiz-sayfa"); Console.WriteLine($"  adsız: çubuk {adsiz}, sayfa {(int)alt.ActualWidth}"); Bak($"adlar gizlenince daha da daralır ({adsiz})", adsiz < enler[^1]); c.PanelKapat(); Bekle(100); Resim("adsiz");
        ayar.Adlar = true;
        foreach (var i in new[] { 0, 1, 2, 3 }) { ayar.Aralik = i; c.CubuguKur(); Bekle(150); Resim($"aralik-{i}"); Console.WriteLine($"  aralık {i}: {Yer().En} piksel"); }
        ayar.Aralik = 1;

        // Kenar boyunca kaydırma ve kenardan ayırma
        const uint B = Win.BoyDegistirme | Win.SiraDegistirme | Win.Etkinlestirme;
        c.Yapistir("Sag"); Kucult(); var o = Yer(); f = (o.Sol + 20, o.Ust + 20);
        c.Tasi(() => { Win.SetWindowPos(p, 0, o.Sol - 5, o.Ust - 200, 0, 0, B); f.Y -= 200; }); Bekle(100); var s1 = Yer();
        Bak($"kenar boyunca kayınca yapışık kalır ({Y(s1)})", ayar.Kenar == "Sag" && s1.Sag == ana.Calisma.Sag && Math.Abs(s1.Ust - (o.Ust - 200)) < 4);
        f = (1000, 700); c.Tasi(() => Win.SetWindowPos(p, 0, 980, 680, 0, 0, B)); Bekle(100); var s2 = Yer();
        Bak($"uzağa bırakınca serbest ve yatay, farenin altında ({Y(s2)})", ayar.Kenar is null && s2.En > s2.Boy && f.X > s2.Sol && f.X < s2.Sag && f.Y > s2.Ust && f.Y < s2.Alt);
        // Çok sayıda kategori
        for (var i = 0; i < 14; i++) ayar.Kategoriler.Add(new Kategori { Ad = "Uzun adlı kategori " + i, Simge = "kare", Renk = "#3A86F0" });
        serit.Yenile();
        foreach (var k in new[] { "Ust", "Sol" }) { c.Yapistir(k); c.Genislet(); Bekle(250); Bak($"22 kategori {k} taşmaz ({Y(Yer())})", Icinde(Yer(), ana.Calisma, 1)); Resim("cok-" + k); }
        c.Close();
    }

    /// <summary>Sahte fareyle: kenarda titreme, kısa çıkış, üstünden geçme, taşıma. İki ekranda, dokuz ayrı yerde.</summary>
    static void TitremeDene(Cubuk c, Ayarlar ayar)
    {
        var f = (X: -9999, Y: -9999); c.FareYeri = () => f; c.Topmost = false;
        c.PreviewMouseLeftButtonDown += (_, e) => e.Handled = true;
        c.Show(); Bekle(1300);
        var p = new WindowInteropHelper(c).Handle;
        Win.Dikdortgen Yer() { Win.GetWindowRect(p, out var d); return d; }
        void Gir() => c.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = Mouse.MouseEnterEvent });
        void YereAl(Win.EkranBilgisi e, double x, double y)
        {
            (ayar.Ekran, ayar.OranX, ayar.OranY) = (e.Ad, x, y);
            c.Tasi(() => { var (k, r) = (Yer(), e.Calisma); Win.SetWindowPos(p, 0, r.Sol + (int)((r.En - k.En) * x), r.Ust + (int)((r.Boy - k.Boy) * y), 0, 0, Win.BoyDegistirme | Win.SiraDegistirme | Win.Etkinlestirme); });
            Bekle(150);
        }
        var degisim = 0; var son = false;
        c.LayoutUpdated += (_, _) => { if (c.Genis != son) { son = c.Genis; degisim++; } };
        var sapan = new List<string>();
        foreach (var e in Win.Ekranlar())
            foreach (var x in new[] { 0, .626, 1 })
                foreach (var y in new[] { 0, .5, 1 })
                {
                    f = (-9999, -9999); YereAl(e, x, y); var k = Yer();
                    c.Genislet(); Bekle(60); var g = Yer();
                    if (g.Sol > k.Sol || g.Sag < k.Sag || g.Ust > k.Ust || g.Alt < k.Alt) sapan.Add($"{e.Ad} {x},{y}: {k.Sol},{k.Ust},{k.Sag},{k.Alt} / {g.Sol},{g.Ust},{g.Sag},{g.Alt}");
                    Bekle(850); if (c.Genis) sapan.Add($"{x},{y} küçülmedi");
                }
        Bak("açılınca farenin altından kaçmaz " + string.Join(" | ", sapan), sapan.Count == 0);

        var ana = Win.Ekranlar().Find(e => e.Ana); f = (-9999, -9999); YereAl(ana, .626, .4); var kk = Yer();
        foreach (var (ad, x, y) in new[] { ("sağ", kk.Sag - 1, kk.Ust + 40), ("üst", kk.Sol + 260, kk.Ust), ("alt", kk.Sol + 260, kk.Alt - 1) })
        {
            f = (x, y); degisim = 0; Gir(); Bekle(1500); Bak($"{ad} ucunda durunca bir kez açılır ({degisim})", degisim == 1 && c.Genis);
            f = (-9999, -9999); Bekle(950); Bak($"{ad} ucundan çıkınca bir kez kapanır ({degisim})", degisim == 2 && !c.Genis);
        }
        f = (kk.Sol + 260, kk.Ust + 40); Gir(); Bekle(400); var gg = Yer(); degisim = 0;
        for (var i = 0; i < 10; i++) { f = (kk.Sol + 260, gg.Alt + (i % 2 == 0 ? 60 : -6)); Bekle(300); }
        Bak($"kenarda girip çıkınca açık kalır ({degisim})", degisim == 0 && c.Genis);
        for (var i = 0; i < 4; i++) // ne zaman çıkılırsa çıkılsın bekleme aynı olmalı
        {
            f = (kk.Sol + 260, kk.Ust + 40); Gir(); Bekle(500 + i * 170); f = (-9999, -9999);
            var s = System.Diagnostics.Stopwatch.StartNew(); while (c.Genis && s.ElapsedMilliseconds < 3000) Bekle(10);
            Bak($"çıkınca bekleme {s.ElapsedMilliseconds} ms", s.ElapsedMilliseconds is >= 590 and < 1000); Bekle(100);
        }
        degisim = 0; f = (kk.Sol + 260, kk.Ust + 40); Gir(); Bekle(90); f = (-9999, -9999); Bekle(500);
        Bak("üstünden geçip gidince açılmaz", degisim == 0);

        f = (kk.Sol + 40, kk.Ust + 40); degisim = 0; Gir(); Bekle(1500); Bak("dört karenin üstünde durunca büyümez", degisim == 0 && !c.Genis);
        f = (kk.Sol + 260, kk.Ust + 40); Bekle(500); Bak("karelerden göstergelere geçince büyür", c.Genis); f = (-9999, -9999); Bekle(950);
        c.MenuAc(); Bekle(200); f = (kk.Sol + 260, kk.Ust + 40); Gir(); Bekle(600); Bak("menü açıkken büyümez", c.KareMenu.Acik && !c.Genis); f = (-9999, -9999); c.Cekil(); Bekle(1700);

        // Açık çubuğu sol ucundan tutup 40 piksel çekmek
        f = (kk.Sol + 260, kk.Ust + 40); Gir(); Bekle(400); gg = Yer(); f = (gg.Sol + 60, gg.Ust + 40);
        c.Tasi(() => { var t = Yer(); Bak("taşırken küçük ve farenin altında", !c.Genis && f.X >= t.Sol && f.X < t.Sag && f.Y >= t.Ust && f.Y < t.Alt); f.X += 40; Win.SetWindowPos(p, 0, t.Sol + 40, t.Ust, 0, 0, Win.BoyDegistirme | Win.SiraDegistirme | Win.Etkinlestirme); });
        var so = Yer(); Bak($"bırakınca farenin altında kalır ({so.Sol}..{so.Sag}, fare {f.X})", f.X >= so.Sol && f.X < so.Sag);
        Bekle(500); Bak("karelerin üstünde bırakılınca küçük kalır", !c.Genis); f.X = so.Sol + 260; Bekle(500); Bak("oradan göstergelere geçince yeniden açılır", c.Genis);
        c.Close();
    }

    static bool KullaniciUzakta()
    {
        var s = new SonGirdi { Boyut = 8 };
        for (var i = 0; i < 80; i++, Thread.Sleep(500))
            if (GetLastInputInfo(ref s) && unchecked((uint)Environment.TickCount - s.Zaman) >= 15000) return true;
        Console.WriteLine("ATLANDI: kullanıcı bilgisayarı kullanıyor");
        return false;
    }

    /// <summary>Gerçek fare çubuğun uçlarında durur ve kenarda titrer; çubuk bir kez açılmalı, açılıp kapanmamalı.</summary>
    static void KenarDene(Cubuk c, Ayarlar ayar)
    {
        if (!KullaniciUzakta()) return;
        (ayar.OranX, ayar.OranY, ayar.HepUstte) = (.626, .5, true); c.Topmost = true;
        GetCursorPos(out var ilk);
        c.Show(); Bekle(1300);
        var p = new WindowInteropHelper(c).Handle;
        Win.GetWindowRect(p, out var k);
        var degisim = 0; var once = false;
        c.LayoutUpdated += (_, _) => { if (c.Genis != once) { once = c.Genis; degisim++; } };
        var son = (X: 0, Y: 0);
        bool Git(int x, int y) { SetCursorPos(x, y); mouse_event(1, 0, 0, 0, 0); son = (x, y); return true; }
        bool Dokundu() { GetCursorPos(out var s); return Math.Abs(s.Sol - son.X) > 2 || Math.Abs(s.Ust - son.Y) > 2; }
        try
        {
            foreach (var (ad, x, y) in new[] { ("sol uç", k.Sol + 2, k.Ust + k.Boy / 2), ("sağ uç", k.Sag - 3, k.Ust + k.Boy / 2), ("üst kenar", k.Sol + k.En / 2, k.Ust + 1), ("alt kenar", k.Sol + k.En / 2, k.Alt - 2), ("sol alt köşe", k.Sol + 9, k.Alt - 10), ("sağ üst köşe", k.Sag - 10, k.Ust + 9) })
            {
                degisim = 0; Git(x, y); Bekle(2400);
                if (Dokundu()) { Console.WriteLine("BIRAKILDI: kullanıcı fareye dokundu"); return; }
                Bak($"{ad}: durunca bir kez açılır ({degisim})", degisim == 1 && c.Genis);
                Git(k.Sol + 5, k.Alt + 260); Bekle(1500);
                if (Dokundu()) { Console.WriteLine("BIRAKILDI: kullanıcı fareye dokundu"); return; }
            }
            // Açık çubuğun alt kenarında içeri dışarı titreme
            Git(k.Sol + 80, k.Ust + 40); Bekle(700); Win.GetWindowRect(p, out var g); degisim = 0;
            for (var i = 0; i < 12; i++) { Git(k.Sol + 80, g.Alt + (i % 2 == 0 ? 6 : -6)); Bekle(230); }
            if (Dokundu()) { Console.WriteLine("BIRAKILDI: kullanıcı fareye dokundu"); return; }
            Bak($"alt kenarda titreyince açık kalır ({degisim})", degisim == 0 && c.Genis);
            for (var i = 0; i < 3; i++) // çıkınca hep aynı süre beklemeli
            {
                Git(k.Sol + 80, k.Ust + 40); Bekle(900 + i * 230); Git(k.Sol + 80, k.Alt + 260);
                var s = System.Diagnostics.Stopwatch.StartNew(); while (c.Genis && s.ElapsedMilliseconds < 3000) Bekle(15);
                if (Dokundu()) { Console.WriteLine("BIRAKILDI: kullanıcı fareye dokundu"); return; }
                Bak($"çıkınca bekleme {s.ElapsedMilliseconds} ms", s.ElapsedMilliseconds is > 600 and < 1100); Bekle(200);
            }
        }
        finally { if (!Dokundu()) SetCursorPos(ilk.Sol, ilk.Ust); c.Close(); }
    }

    /// <summary>Gerçek fareyle: üstüne gelme, tıklama, sürükleme. Kullanıcı bilgisayar başındaysa çalışmaz.</summary>
    static void FareDene(Cubuk c, Ayarlar ayar, string klasor)
    {
        var s = new SonGirdi { Boyut = 8 };
        var bas = Environment.TickCount64;
        while (GetLastInputInfo(ref s) && unchecked((uint)Environment.TickCount - s.Zaman) < 15000)
        {
            if (Environment.TickCount64 - bas > 40000) { Console.WriteLine("ATLANDI: kullanıcı bilgisayarı kullanıyor"); return; }
            Thread.Sleep(500);
        }
        (ayar.OranX, ayar.OranY, ayar.HepUstte) = (.5, 0, true); c.Topmost = true;
        ayar.Kategoriler[0].Ogeler.Add(new Oge { Ad = "Windows", Yol = @"C:\Windows" });
        var onceki = Win.GetForegroundWindow(); GetCursorPos(out var ilkYer);
        c.Show(); Bekle(1500);
        Point N(FrameworkElement e) => e.PointToScreen(new Point(e.ActualWidth / 2, e.ActualHeight / 2));
        void Git(Point p) { SetCursorPos((int)p.X, (int)p.Y); mouse_event(1, 1, 0, 0, 0); Bekle(60); }
        Button Kat(int i) => Altlar<Button>(c).First(b => b.ToolTip as string == ayar.Kategoriler[i].Ad);
        try
        {
            Git(N(Altlar<Halka>(c).First())); Bekle(500);
            Bak("üstüne gelince genişler", c.Genis);
            Bak("genişlerken öne geçmez", Win.GetForegroundWindow() == onceki);
            Git(N(Kat(0))); mouse_event(2, 0, 0, 0, 0); mouse_event(4, 0, 0, 0, 0); Bekle(700);
            Bak("tıklayınca açılır", c.AcikSahip == ayar.Kategoriler[0]);
            Bak("yazı yazılabilir", c.IsActive && Keyboard.FocusedElement is TextBox);
            var karo = Altlar<Button>(c).First(b => b.ToolTip as string == @"C:\Windows");
            var (a, b) = (N(karo), N(Kat(3)));
            Git(a);
            // Sürükleme kendi döngüsünde çalışır; fareyi ayrı iş parçacığı yürütür.
            var t = new Thread(() => { mouse_event(2, 0, 0, 0, 0); for (var i = 1; i <= 20; i++) { Thread.Sleep(20); SetCursorPos((int)(a.X + (b.X - a.X) * i / 20), (int)(a.Y + (b.Y - a.Y) * i / 20)); mouse_event(1, 0, 0, 0, 0); } Thread.Sleep(200); mouse_event(4, 0, 0, 0, 0); });
            t.Start(); Bekle(1300); t.Join();
            Bak("fareyle sürükleyip taşıma", ayar.Kategoriler[3].Ogeler.Count == 1 && ayar.Kategoriler[0].Ogeler.Count == 0);
            var w = new Window { Width = 120, Height = 60, Left = 0, Top = 300, ShowInTaskbar = false, WindowStyle = WindowStyle.ToolWindow }; w.Show(); w.Activate(); Bekle(400);
            Bak("başka pencereye geçince kapanır", c.AcikSahip is null);
            w.Close();
            SetCursorPos(ilkYer.Sol, ilkYer.Ust); mouse_event(1, 1, 0, 0, 0); Bekle(1700);
            if (ilkYer.Ust > 200) Bak("fare gidince küçülür", !c.Genis);
        }
        finally { mouse_event(4, 0, 0, 0, 0); SetCursorPos(ilkYer.Sol, ilkYer.Ust); c.Close(); SetForegroundWindow(onceki); }
    }

    [StructLayout(LayoutKind.Sequential)] struct Sayac { public int Boyut, Hata; public nint EnCokCalisma, Calisma, A, B, C, D, Sayfa, EnCokSayfa, Ozel, OzelCalisma, Paylasilan; }
    [DllImport("psapi.dll")] static extern bool GetProcessMemoryInfo(nint surec, ref Sayac s, int boyut);

    /// <summary>Her sayfayı açıp kapatır, her adımda belleği yazar.</summary>
    static void BellekDene(Cubuk c, Ayarlar ayar)
    {
        RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
        (ayar.OranX, ayar.OranY) = (1, 1);
        foreach (var o in Kabuk.Masaustundekiler()) Kategoriler.Koy(ayar.Kategoriler, o, ayar.Kategoriler[2]);
        c.PreviewMouseLeftButtonDown += (_, e) => e.Handled = true;
        using var tut = c.Tut();
        c.Show(); Bekle(1500);
        var s = Altlar<MasaustuPaneli.Moduller.Kategoriler.KategoriSeridi>(c).First();
        var son = Altlar<MasaustuPaneli.Moduller.SonDosyalar.SonDosyalarSeridi>(c).First();
        void Yaz(string ad)
        {
            var b = new Sayac { Boyut = Marshal.SizeOf<Sayac>() };
            GetProcessMemoryInfo(-1, ref b, b.Boyut);
            Console.WriteLine($"  {ad,-18} görev yöneticisi {b.OzelCalisma >> 20,4} MB, ayrılan {b.Ozel >> 20,4} MB, .NET {GC.GetTotalMemory(false) >> 20,3} MB");
        }
        Yaz("açılış");
        if (int.TryParse(Environment.GetEnvironmentVariable("TEKRAR"), out var kez)) // yalnız yineleme: bellek büyüyor mu
        {
            var izlenen = new List<WeakReference>();
            for (var n = 1; n <= kez; n++) { son.Ac(DosyaYeri.EkranResimleri); Bekle(1500); foreach (var x in Altlar<Image>(c)) if (x.Source is BitmapSource) izlenen.Add(new(x.Source));
                foreach (var x in Altlar<Border>(c)) if (x.Background is ImageBrush { ImageSource: { } k }) izlenen.Add(new(k));
                s.KategoriAc(ayar.Kategoriler[2]); Bekle(500); s.AyarAc(); Bekle(300); c.PanelKapat(); Bekle(4600); Yaz($"tekrar {n}");
                Console.WriteLine($"    duran resim {izlenen.Count(w => w.Target is BitmapSource)} / {izlenen.Count}, önde {Win.GetForegroundWindow() == new WindowInteropHelper(c).Handle}"); }
            Bak("kapanan sayfaların resimleri birikmez", izlenen.Count(w => w.IsAlive) <= 2 * kez + 2); c.Close(); return;
        }
        s.KategoriAc(ayar.Kategoriler[2]); Bekle(1200); Yaz("kategori açık"); c.PanelKapat(); Bekle(5500); Yaz("kategori kapandı");
        s.AyarAc(); Bekle(600); c.PanelKapat(); Bekle(5500); Yaz("renkler kapandı");
        for (var n = 1; n <= 4; n++) { s.KartDuzenle(ayar.Kategoriler[n]); Bekle(500); c.PanelKapat(); Bekle(5200); Yaz($"simge sayfası {n}"); }
        son.Ac(DosyaYeri.EkranResimleri); Bekle(3000); Yaz("48 resim açık");
        for (var i = 0; i < 2; i++) { Tikla(Altlar<Button>(c).First(b => (b.Content as string)?.StartsWith("Daha eskileri") == true)); Bekle(1800); }
        Yaz("144 resim açık"); c.PanelKapat(); Bekle(5500); Yaz("resimler kapandı");
        s.KategoriAc(ayar.Kategoriler[5]); Bekle(300);
        Tikla(Altlar<Button>(c).First(b => b.Content as string == "+ Ekle")); Bekle(4000); Yaz("ekle açık"); c.PanelKapat(); Bekle(5500); Yaz("ekle kapandı");
        for (var n = 1; n <= 3; n++) // aynı şeyler yinelenince bellek artmamalı
        {
            son.Ac(DosyaYeri.EkranResimleri); Bekle(1800); s.KategoriAc(ayar.Kategoriler[2]); Bekle(500); s.AyarAc(); Bekle(300); c.PanelKapat(); Bekle(5000); Yaz($"tekrar {n}");
        }
        for (var n = 1; n <= 2; n++)
        {
            c.EmojiAc(); Bekle(900); var gezilen = 0;
            for (var i = 1; i <= 9 && c.EmojiKarti is { } k; i++) { k.Goster(i); Bekle(900); gezilen++; }
            Yaz($"emoji açık ({gezilen}/9)"); c.EmojiKarti?.Close(); Bekle(5500); Yaz("emoji kapandı");
        }
        c.Close();
    }

    /// <summary>Her karta ve programa tuş, tuşla panelde arama, seçili yazı. Gerçek pano, klavye ve tarayıcı kullanılmaz.</summary>
    static void TuslarDene(Cubuk c, Ayarlar ayar, string klasor, string cikti)
    {
        ayar.Kategoriler[1].Ogeler.AddRange([new Oge { Ad = "Hesap makinesi", Yol = @"C:\Windows\System32\calc.exe" }, new Oge { Ad = "Hesap klasörü", Yol = @"C:\Windows" }]);
        ayar.Kategoriler[2].Ogeler.Add(new Oge { Ad = "Not Defteri", Yol = @"C:\Windows\System32\notepad.exe" });
        c.FareYeri = () => (-9999, -9999); c.PreviewMouseLeftButtonDown += (_, e) => e.Handled = true;
        c.Show(); Bekle(1300);
        var p = new WindowInteropHelper(c).Handle; c.Yapistir("Ust"); c.OndeKalsin(false);
        var ortu = new Window { WindowStyle = WindowStyle.None, ShowActivated = false, ShowInTaskbar = false, Width = 60, Height = 60, Left = -5000 };
        ortu.Show(); var o = new WindowInteropHelper(ortu).Handle;
        bool Onde() { for (var h = GetWindow(p, 2); h != 0; h = GetWindow(h, 2)) if (h == o) return true; return false; }
        var sr = Altlar<KategoriSeridi>(c).First();
        var acilan = new List<string>(); var baslayan = new List<System.Diagnostics.ProcessStartInfo>(); Kabuk.Baslat = b => { baslayan.Add(b); acilan.Add(b.FileName + b.Arguments); };
        var sec = Tarayicilar.Kurulu()[^1]; Button tusKutusu = null!;
        Button Adli(string ad) => Altlar<Button>(c).First(b => b.IsVisible && System.Windows.Automation.AutomationProperties.GetName(b) == ad);
        void TusBas(Key k) { tusKutusu.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(c)!, 0, k) { RoutedEvent = Keyboard.PreviewKeyDownEvent }); Bekle(80); }

        // Her karta ve programa tuş; panelde arama; seçili yazı
        bool Say(string n) { Console.WriteLine("  " + n); return false; }
        void Sec(string ad, Key k) { tusKutusu = Adli("Kısayol tuşu: " + ad); if (!c.TusDinleniyor) Tikla(tusKutusu); Bekle(60); TusBas(k); }
        void KisayolBas(object sahip) { var n = 0; foreach (var x in c.Kisayollar().Where(x => x.Oku() is not null)) { n++; if (Equals(x.Sahip, sahip)) { SendMessageW(p, 0x0312, n, 0); Bekle(250); return; } } throw new InvalidOperationException("tuş yok"); }
        void Cek(string ad) { c.UpdateLayout(); Bekle(200); var s = new RenderTargetBitmap((int)(c.ActualWidth * 1.5), (int)(c.ActualHeight * 1.5), 144, 144, PixelFormats.Pbgra32); s.Render((Visual)c.Content); var en = new PngBitmapEncoder(); en.Frames.Add(BitmapFrame.Create(s)); using var w = File.Create(Path.Combine(cikti, ad + ".png")); en.Save(w); }
        var tuslar = Enumerable.Range((int)Key.F13, 12).Select(x => (Key)x).Where(x => { var t = new KisayolTusu(0, KeyInterop.VirtualKeyFromKey(x)); var bos = t.Kur(o, 8); if (bos) KisayolTusu.Kaldir(o, 8); return bos; }).ToList();
        Console.WriteLine($"  boş tuş: {tuslar.Count}"); var tx = new KisayolTusu(0, KeyInterop.VirtualKeyFromKey(tuslar[0]));
        var (kart, program) = (ayar.Kategoriler[1], ayar.Kategoriler[1].Ogeler[0]);
        sr.AyarAc(AyarBolumu.Kisayollar); Bekle(400);
        Sec(kart.Ad, tuslar[0]); Bak("karta tuş saklanır", Ayarlar.Oku(klasor).Kategoriler[1].Kisayol == tx && !c.TusDinleniyor && !tx.Kur(o, 7));
        Sec("Panelde ara", tuslar[0]); Bak("aynı tuş iki işe verilmez, sebebi yazar", ayar.AramaTusu is null && Altlar<TextBlock>(c).Any(x => x.IsVisible && x.Text.Contains($"zaten \"{kart.Ad}\""))); TusBas(Key.Escape);
        new KisayolTusu(0, KeyInterop.VirtualKeyFromKey(tuslar[1])).Kur(o, 9);
        Sec("Panelde ara", tuslar[1]); Bak("başka programın tuşu alınmaz", ayar.AramaTusu is null && c.TusDinleniyor && Altlar<TextBlock>(c).Any(x => x.IsVisible && x.Text.Contains("başka bir programda"))); KisayolTusu.Kaldir(o, 9);
        TusBas(tuslar[1]); Bak("boşalınca alınır", ayar.AramaTusu is not null && !c.TusDinleniyor);
        Sec("Seçili yazıyı ara", tuslar[2]);
        var kutu = Altlar<TextBox>(c).First(x => x.IsVisible); kutu.Text = program.Ad; Bekle(150); Tikla(Adli("Tuş ver: " + program.Ad)); Bekle(400);
        Bak("program seçilince hemen tuş bekler", c.TusDinleniyor); tusKutusu = Adli("Kısayol tuşu: " + program.Ad); TusBas(tuslar[3]);
        Bak("programa tuş saklanır", Ayarlar.Oku(klasor).Kategoriler[1].Ogeler[0].Kisayol is not null); Cek("kisayollar");
        c.Cekil(); Bekle(200);
        KisayolBas(kart); Bak("kart tuşu çubuk küçükken de açar", c.Genis && c.AcikSahip == kart && Onde()); Bekle(2600); Bak("fare uzaktayken açık kalır", c.AcikSahip == kart);
        KisayolBas(kart); Bak("aynı tuş kapatır", c.AcikSahip is null && !c.Genis);
        KisayolBas(Kisayol.Ara); Bekle(200); Bak("arama kutusu hazır", sr.AramaAcik && Keyboard.FocusedElement is TextBox || Say("yazı kutusu odakta değil"));
        { var ara = Altlar<TextBox>(c).First(x => x.IsVisible); ara.Text = program.Ad[..2]; Bekle(300); Cek("arama"); ara.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(c)!, 0, Key.Down) { RoutedEvent = Keyboard.PreviewKeyDownEvent }); Bekle(50); Bak("aşağı ok sonuçlara geçer", Keyboard.FocusedElement is Button || Say("odak " + Keyboard.FocusedElement)); }
        KisayolBas(Kisayol.Ara); Bak("arama aynı tuşla kapanır", c.AcikSahip is null && !c.Genis);
        acilan.Clear(); KisayolBas(program); Bak("program tuşu açar", acilan.Count == 1 && !c.Genis || Say(string.Join(";", acilan)));
        var secili = "köy  evi\r\n nedir"; SeciliYazi.Oku = () => Task.FromResult<string?>(secili); baslayan.Clear(); ayar.Tarayici = sec.Yol;
        KisayolBas(Kisayol.Secili); Bak("seçili yazı aranır", baslayan is [{ } s0] && s0.FileName == sec.Yol && s0.ArgumentList.SequenceEqual(Tarayicilar.AramaSozu(sec.Yol, "köy evi nedir")));
        secili = "https://example.com/a"; KisayolBas(Kisayol.Secili); Bak("seçili adres açılır", baslayan[^1].ArgumentList is ["https://example.com/a"]);
        secili = null; KisayolBas(Kisayol.Secili); Bak("seçili yoksa boş arama", baslayan[^1].ArgumentList[^1].Contains("newtab"));
        // Açık program: işaret, öne getirme, yeni pencere. Sahte pencerelerle.
        Bekle(1600); var ikinci = kart.Ogeler.First(x => x != program);
        AcikProgramlar.Pencereler = () => [new Pencere(111, AcikProgramlar.Hedef(program)!.Exe!, null), new Pencere(222, AcikProgramlar.Hedef(program)!.Exe!, null)];
        var gelen = new List<nint>(); AcikProgramlar.OneGetir = gelen.Add; acilan.Clear();
        sr.KategoriAc(kart); Bekle(700);
        Button Karo(Oge x) => Altlar<Button>(c).First(b => b.IsVisible && System.Windows.Automation.AutomationProperties.GetName(b) == x.Ad);
        Border Isaret(Oge x) => Altlar<Border>(Karo(x)).First(b => b.Height == 3);
        Bak("açık programın altında işaret var, öbüründe yok", Isaret(program).IsVisible && !Isaret(ikinci).IsVisible); Cek("acik");
        Tikla(Karo(program)); Bekle(150); Bak("açık program öne gelir, ikinci kez açılmaz", gelen is [111] && acilan.Count == 0 && !c.Genis);
        KisayolBas(program); Bak("kısayolu da öne getirir", gelen.Count == 2 && acilan.Count == 0);
        Bekle(1600); sr.KategoriAc(kart); Bekle(500);
        ((MenuItem)MenuKur(Karo(program)).Items.OfType<MenuItem>().First(m => (string)m.Header == "Yeni pencere aç")).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); Bekle(150); Bak("istenirse yeni pencere", gelen.Count == 2 && acilan.Count == 1);
        ayar.AcigiOneGetir = false; KisayolBas(program); Bak("ayar kapalıysa yeniden açar", gelen.Count == 2 && acilan.Count == 2); ayar.AcigiOneGetir = true;

        // Simge değiştirme
        Bekle(1600); sr.KategoriAc(kart); Bekle(300);
        MenuKur(Karo(program)).Items.OfType<MenuItem>().First(m => (string)m.Header == "Simgesini değiştir…").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); Bekle(700);
        Bak("açmak simgeyi değiştirmez", program.Gorunus is null && program.Resim is null); Tikla(Altlar<Button>(c).First(b => b.IsVisible && b.ToolTip as string == "kalp" || b.ToolTip as string == "müzik")); Bekle(200); Cek("oge-simge");
        Bak("hazır simge saklanır", Ayarlar.Oku(klasor).Kategoriler[1].Ogeler.First(x => x.Ad == program.Ad).Gorunus is { Simge.Length: > 0 });
        var buyuk = Path.Combine(cikti, "acik.png"); Bak("kendi resmi alınır", OgeSimgesi.ResimKoy(program, buyuk, klasor) && program.Gorunus is null && File.Exists(program.Resim) && new FileInfo(program.Resim).Length < 60000 && OgeSimgesi.Ciz(program, 42) is Image);
        var ilkResim = program.Resim!; Bak("programdan simge alınır, eskisi silinir", OgeSimgesi.ResimKoy(program, @"C:\Windows\System32\notepad.exe", klasor) && !File.Exists(ilkResim) && File.Exists(program.Resim));
        File.WriteAllText(Path.Combine(klasor, "bozuk.png"), "x"); var onceki = program.Resim; Bak("bozuk resim alınmaz, eskisi durur", !OgeSimgesi.ResimKoy(program, Path.Combine(klasor, "bozuk.png"), klasor) && program.Resim == onceki && File.Exists(onceki)); File.Delete(Path.Combine(klasor, "hata.log"));
        c.Kaydet(); sr.KategoriAc(kart); Bekle(500); Bak("karoda seçilen resim", Altlar<Image>(Karo(program)).Any(i => i.Source is BitmapImage)); Cek("resimli");
        sr.AyarAc(); sr.AyarSayfasi!.OgeDuzenle(program, kart, () => { }); Bekle(300); Tikla(Altlar<Button>(c).First(b => b.IsVisible && b.Content as string == "Kendi simgesi")); Bekle(200); Bak("kendi simgesine döner", program is { Gorunus: null, Resim: null } && !File.Exists(onceki));
        sr.AyarAc(AyarBolumu.Davranis); Bekle(300); Cek("davranis"); c.Cekil();
        kart.Ogeler.Remove(program); c.Kaydet(); Bak("panelden çıkan programın tuşu boşa çıkar", new KisayolTusu(0, KeyInterop.VirtualKeyFromKey(tuslar[3])).Kur(o, 9)); KisayolTusu.Kaldir(o, 9);
        ortu.Close(); c.Close(); Bak("kapanınca bütün tuşlar bırakılır", tx.Kur(0, 9)); KisayolTusu.Kaldir(0, 9);
    }

    static void Dene(string klasor, string cikti, bool fare, bool kenar)
    {
        Acilis.Kok = @"Software\MasaustuPaneliTestYok"; AcikProgramlar.Pencereler = () => []; // kullanıcının açık programları sonucu değiştirmesin
        var u = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        u.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/MasaustuPaneli;component/Ekran/Stiller.xaml", UriKind.Relative) });
        TamEkran.Bakilsin = false;
        var ayar = Ayarlar.Oku(klasor); ayar.EmojiTusu = null; // açık duran asıl panelin tuşuyla çakışmasın
        (ayar.OranX, ayar.OranY, ayar.HepUstte) = (0, 1, false);
        if (Environment.GetEnvironmentVariable("IKINCI_EKRAN") == "1" && Win.Ekranlar().Find(e => !e.Ana) is { Boyut: > 0 } ie) ayar.Ekran = ie.Ad;
        Renkler.Uygula(ayar.Renkler);
        var c = new Cubuk(ayar, new ModulListesi(ModulListesi.Hepsi()));
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext()); // uygulamadaki gibi: pencere kurulurken yok, sonra var
        if (cikti == "") { BellekDene(c, ayar); return; }
        if (TusDenemesi) { TuslarDene(c, ayar, klasor, cikti); return; }
        if (kenar && fare && cikti != klasor) { ArkadaDene(c, ayar, klasor, cikti); return; }
        if (kenar && cikti != klasor) { KenarlarDene(c, ayar, klasor, cikti); return; }
        if (kenar && !fare) { TitremeDene(c, ayar); return; }
        if (kenar) { KenarDene(c, ayar); return; }
        if (fare) { FareDene(c, ayar, klasor); return; }
        c.FareYeri = () => (-9999, -9999); // gerçek fare üstünden geçerse sonuç değişmesin
        c.PreviewMouseLeftButtonDown += (_, e) => e.Handled = true; // deneme sürerken kullanıcının faresi karışmasın
        var tut = c.Tut(); // başka pencere öne geçince panel kapanmasın, testler yan yana çalışabilsin
        c.Show(); Bekle(2600);
        var pencere = new WindowInteropHelper(c).Handle;
        void Resim(string ad)
        {
            c.UpdateLayout(); Bekle(250);
            var r = new RenderTargetBitmap((int)(c.ActualWidth * 1.5), (int)(c.ActualHeight * 1.5), 144, 144, PixelFormats.Pbgra32);
            r.Render((Visual)c.Content);
            var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r));
            using var f = File.Create(Path.Combine(cikti, ad + ".png")); e.Save(f);
        }
        Win.Dikdortgen Yer() { Win.GetWindowRect(pencere, out var d); return d; }

        var kucuk = Yer(); Resim("1-kucuk");
        c.Genislet(); Bekle(200); Resim("2-genis");
        var genis = Yer();
        Bak("düğmeler tek sıraya sığar", genis.Boy - kucuk.Boy < 50);
        Bak("genişleyince küçüğün yerini kapsar", genis.Sol <= kucuk.Sol && genis.Sag >= kucuk.Sag && genis.Alt == kucuk.Alt);

        // Dışarıdan bırakma: klasör, kısayol, dosya
        var dis = Path.Combine(klasor, "Dış klasör ğüş"); Directory.CreateDirectory(dis);
        var dosya = Path.Combine(dis, "belge.txt"); File.WriteAllText(dosya, "x");
        var kis = Path.Combine(dis, "Site.url"); File.WriteAllText(kis, "[InternetShortcut]\nURL=https://example.com/");
        var hedef = Altlar<Button>(c).First(b => b.ToolTip as string == ayar.Kategoriler[1].Ad);
        var hb = GetPropW(pencere, "OleDropTargetInterface");
        long Nokta(FrameworkElement e) { var p = e.PointToScreen(new Point(e.ActualWidth / 2, e.ActualHeight / 2)); return (uint)(int)p.X | (long)(int)p.Y << 32; }
        var yandi = false; // sürüklenen şey üstündeyken raf ışıdı mı
        int Birak(DataObject v, FrameworkElement e, int izin)
        {
            var n = Nokta(e); var etki = izin;
            var pv = Marshal.GetComInterfaceForObject<DataObject, ComVeri>(v);
            Cagri<GirdiCagri>(hb, 3)(hb, pv, 1, n, ref etki); etki = izin; Cagri<UstundeCagri>(hb, 4)(hb, 1, n, ref etki); var ust = etki; yandi = Altlar<RafSeridi>(c).First().Yaniyor; etki = izin; Cagri<GirdiCagri>(hb, 6)(hb, pv, 1, n, ref etki);
            Marshal.Release(pv);
            Bak("bırakırken ve üstündeyken aynı yanıt", ust == etki); Bekle(500); return etki;
        }
        var sonuc = Birak(new DataObject(DataFormats.FileDrop, new[] { dis, kis, dosya }), hedef, 7);
        Bak($"bırakınca 'bağla' denir ({sonuc})", sonuc == (int)DragDropEffects.Link);
        Bak("üç öğe eklendi", ayar.Kategoriler[1].Ogeler.Count == 3 && ayar.Kategoriler[1].Ogeler[1].Kopya is not null);
        Bak("asıl dosyalar yerinde", File.Exists(dosya) && File.Exists(kis));
        Bak("bıraktığın kategori açıldı", c.AcikSahip == ayar.Kategoriler[1]);
        var acik = Yer();
        Bak("altta yer yokken yukarı açılır, çubuk oynamaz", acik.Alt == genis.Alt && acik.Ust < genis.Ust);
        var saat = Altlar<TextBlock>(c).First(x => x.IsVisible && System.Text.RegularExpressions.Regex.IsMatch(x.Text, @"^\d\d:\d\d$"));
        Bak("yalnız taşımaya izin veren reddedilir", Birak(new DataObject(DataFormats.FileDrop, new[] { @"C:\Windows" }), hedef, 2) == 0 && ayar.Kategoriler[1].Ogeler.Count == 3);
        // Raf: kategori dışına bırakılan orada bekler
        c.PanelKapat(); Bekle(200); var raf = Altlar<RafSeridi>(c).First(); Button RafD() => Altlar<Button>(raf).First();
        var rresim = Path.GetFullPath(Path.Combine(cikti, "raf-ornek.png")); { var bm = new RenderTargetBitmap(320, 200, 96, 96, PixelFormats.Pbgra32); var dv = new DrawingVisual(); using (var dc = dv.RenderOpen()) dc.DrawRectangle(new LinearGradientBrush(Colors.Orange, Colors.Purple, 45), null, new Rect(0, 0, 320, 200)); bm.Render(dv); var en = new PngBitmapEncoder(); en.Frames.Add(BitmapFrame.Create(bm)); using var w = File.Create(rresim); en.Save(w); }
        Bak("saatin ve araçların üstüne bırakılan alınmaz, raf ışımaz", new FrameworkElement[] { saat, c.AracDugmeleri.Kutu }.All(x => Birak(new DataObject(DataFormats.FileDrop, new[] { dosya }), x, 7) == 0 && !yandi) && ayar.Raf.Count == 0);
        Bak("klasör simgesinin üstüne bırakılan rafa konur, 'bağla' denir", Birak(new DataObject(DataFormats.FileDrop, new[] { dosya, @"C:\Windows" }), RafD(), 7) == (int)DragDropEffects.Link && ayar.Raf.Count == 2 && Yazar(RafD(), "2"));
        Bak("dosya klasörün üstündeyken raf ışır, bırakınca söner", yandi && !raf.Yaniyor);
        Birak(new DataObject(DataFormats.FileDrop, new[] { dosya }), hedef, 2); Bak("alınmayacak şeyde raf ışımaz", !yandi);
        var (rafEn, rafBoy) = (c.ActualWidth, c.ActualHeight); raf.Isik(true); Bekle(100); Bak("ışıyınca çubuğun boyu değişmez", (c.ActualWidth, c.ActualHeight) == (rafEn, rafBoy)); Resim("raf-isik");
        raf.Isik(false); raf.Isik(true); Bekle(100); Bak("üstünde gezerken sönüp yanmaz", raf.Yaniyor); raf.Isik(false); Bekle(100); Bak("gidince söner", !raf.Yaniyor);
        Bak("raf öbür kartlardan büyük, adı yazmaz", RafD().ActualHeight >= 45 && !Yazar(RafD(), "Raf"));
        Bak("arama, ekran resmi, mikrofon, emoji ve not aynı kutuda", Altlar<Button>(c.AracDugmeleri.Kutu).Count() == 5);
        Bak("rafın üstüne de bırakılır, aynısı ikinci kez girmez", Birak(new DataObject(DataFormats.FileDrop, new[] { dosya, rresim }), RafD(), 7) != 0 && ayar.Raf.Count == 3);
        Bak("raf: yalnız taşımaya izin veren reddedilir", Birak(new DataObject(DataFormats.FileDrop, new[] { @"C:\Users" }), RafD(), 2) == 0 && ayar.Raf.Count == 3);
        Bak("raf: kategorideki öğe sürüklenince alınmaz", Birak(new DataObject("MasaustuPaneli.Oge", ayar.Kategoriler[1].Ogeler[0]), RafD(), 2) == 0 && ayar.Raf.Count == 3);
        Bak("raf saklanır, asıl dosya yerinde", Ayarlar.Oku(klasor).Raf.Count == 3 && File.Exists(dosya));
        ayar.Raf.Add(new Oge { Ad = "silinmiş.txt", Yol = @"C:\yok\silinmiş.txt" }); ayar.Raf.Add(new Oge { Ad = "Örnek site", Yol = "https://example.com" });
        raf.Ac(); Bekle(900); Bak("raf açılır, resmin küçüğü görünür", raf.Acik && Altlar<Border>(c).Any(b => b.IsVisible && b.Background is ImageBrush)); Resim("raf");
        var rveri = RafSeridi.Veri(ayar.Raf);
        Bak("hepsi birden: yalnız yerinde olan dosyalar gider", ((string[])rveri.GetData(DataFormats.FileDrop)).SequenceEqual([dosya, @"C:\Windows", rresim]));
        Bak("çubuktan sürüklenince giden kadarı raftan çıkar", raf.Gidecek().Select(o => o.Yol).SequenceEqual([dosya, @"C:\Windows", rresim]));
        Bak("raftaki yeniden rafa konmaz", Birak(rveri, RafD(), 5) == 0 && ayar.Raf.Count == 5);
        raf.Bitti([ayar.Raf[0]], DragDropEffects.None); Bak("vazgeçilen sürükleme rafta bırakır", ayar.Raf.Count == 5);
        raf.Bitti([ayar.Raf[0]], DragDropEffects.Copy); Bekle(200); Bak("bırakılan raftan çıkar, dosya durur", ayar.Raf.Count == 4 && File.Exists(dosya));
        Tikla(Altlar<Button>(c).First(b => b.IsVisible && b.Content as string == "Geri koy")); Bekle(200); Bak("geri konur", ayar.Raf.Count == 5 && ayar.Raf.Exists(o => o.Yol == dosya));
        Tikla(Altlar<Button>(c).First(b => b.IsVisible && b.ToolTip as string == "Raftan çıkar: silinmiş.txt")); Bekle(200); Bak("çarpı yalnız onu çıkarır", ayar.Raf.Count == 4);
        Tikla(Altlar<Button>(c).First(b => b.IsVisible && b.Content as string == "Rafı boşalt")); Bekle(300); Bak("raf boşalır, dosyalar silinmez", ayar.Raf.Count == 0 && File.Exists(dosya) && File.Exists(rresim) && raf.Acik); Resim("raf-bos");
        ayar.Raf.Add(new Oge { Ad = "a", Yol = dosya }); raf.Bitti([.. ayar.Raf], DragDropEffects.Link); Bekle(100); Bak("son dosya gidince panel çekilir", c.AcikSahip is null && !c.Genis);
        c.Genislet(); Bekle(1700);


        // Dört karenin menüsü: çubuk büyümeden açılır
        var karoD = c.Kareler; Button MenuSatir(string ad) => Altlar<Button>(c.KareMenu.Gorunus).First(b => System.Windows.Automation.AutomationProperties.GetName(b) == ad);
        c.Cekil(); Bekle(200); var kucukHal = Yer(); Tikla(karoD); Bekle(900);
        Bak("karelere tıklayınca menü açılır, çubuk büyümez", c.KareMenu.Acik && !c.Genis && Yer().En == kucukHal.En && Yer().Boy == kucukHal.Boy);
        Bak("menüde bilgisayar, oturum klasörü, ayarlar, hesap makinesi", ayar.Menu.Ogeler.Count == 4 && Altlar<Button>(c.KareMenu.Gorunus).Count() == 7 && ayar.Menu.Ogeler.All(o => Kabuk.AcilacakYol(o) is not null));
        { var g = c.KareMenu.Gorunus; g.UpdateLayout(); var kr = new RenderTargetBitmap((int)((g.ActualWidth + 12) * 1.5), (int)((g.ActualHeight + 12) * 1.5), 144, 144, PixelFormats.Pbgra32); kr.Render(g); var en = new PngBitmapEncoder(); en.Frames.Add(BitmapFrame.Create(kr)); using var w = File.Create(Path.Combine(cikti, "kare-menu.png")); en.Save(w); }
        Bak("menü açıkken kurdun gözleri yanar", c.Ates.Yaniyor);
        for (var n = 0; n < 4; n++) { Resim($"ates-{n}"); Bekle(130); }
        Tikla(karoD); Bekle(100); Bak("ikinci tık kapatır", !c.KareMenu.Acik); Bekle(700); Bak("sonra söner, saat durur", !c.Ates.Yaniyor);
        var acilanlar = new List<System.Diagnostics.ProcessStartInfo>(); var eskiBaslat = Kabuk.Baslat; Kabuk.Baslat = acilanlar.Add;
        Tikla(karoD); Bekle(200); Tikla(MenuSatir("Bu bilgisayar")); Bekle(200);
        Bak("satır açılır, menü kapanır", acilanlar is [{ FileName: Kabuk.Bilgisayar }] && !c.KareMenu.Acik && !c.Genis); Kabuk.Baslat = eskiBaslat;
        Birak(new DataObject(DataFormats.FileDrop, new[] { dosya }), karoD, 7); Bekle(300);
        Bak("karelere bırakılan menüye eklenir, rafa girmez", ayar.Menu.Ogeler.Count == 5 && ayar.Raf.Count == 0 && c.KareMenu.Acik && Ayarlar.Oku(klasor).Menu.Ogeler.Count == 5);
        var ortak = ayar.Kategoriler[1].Ogeler.First(o => o.Kopya is not null); var kategoriSayisi = ayar.Kategoriler[1].Ogeler.Count;
        serit2().Koy([ortak], ayar.Menu); Bekle(200); var ikiz = ayar.Menu.Ogeler[^1];
        Bak("kategorideki menüye de konur, kategoride kalır", ayar.Kategoriler[1].Ogeler.Count == kategoriSayisi && ayar.Menu.Ogeler.Count == 6 && ikiz != ortak && ikiz.Kopya is not null && ikiz.Kopya != ortak.Kopya);
        ((MenuItem)MenuSatir(ikiz.Ad).ContextMenu.Items[2]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); Bekle(100);
        Bak("menüden çıkarılınca kategorideki durur", ayar.Menu.Ogeler.Count == 5 && File.Exists(ortak.Kopya) && ayar.Kategoriler[1].Ogeler.Contains(ortak));
        Tikla(MenuSatir("Ekle")); Bekle(2500); Bak("Ekle, seçme sayfasını açar", ReferenceEquals(c.AcikSahip, ayar.Menu) && !c.KareMenu.Acik && Yazar(c, "Menü için seç") && Yazar(c, "Windows'un kendi yerleri")); Resim("menu-ekle");
        serit2().KategoriAc(ayar.Menu); Bekle(900); Resim("menu-duzenle"); Bak("Düzenle sayfası öğeleri gösterir", Yazar(c, "Hesap makinesi") && Yazar(c, "5 öğe"));
        KategoriSeridi serit2() => Altlar<KategoriSeridi>(c).First();

        // Menüdeki masaüstü: gerçek masaüstü yerine geçici klasör
        var masa = Path.Combine(klasor, "masa"); Directory.CreateDirectory(Path.Combine(masa, "Yeni klasör")); File.WriteAllText(Path.Combine(masa, "yeni not.txt"), "x");
        var eskiYerler = Kabuk.MasaustuYerleri; Kabuk.MasaustuYerleri = () => [masa];
        string? Rozet() => c.YeniSayi.IsVisible ? ((TextBlock)c.YeniSayi.Child).Text : null;
        c.Masaustu.Izle(); Bekle(500); Bak($"kurdun üstünde yeni sayısı ({Rozet()})", Rozet() == "2");
        c.Cekil(); Bekle(200); Tikla(karoD); Bekle(600);
        { var g = c.KareMenu.Gorunus; g.UpdateLayout(); var kr = new RenderTargetBitmap((int)((g.ActualWidth + 12) * 1.5), (int)((g.ActualHeight + 12) * 1.5), 144, 144, PixelFormats.Pbgra32); kr.Render(g); var en = new PngBitmapEncoder(); en.Frames.Add(BitmapFrame.Create(kr)); using var w = File.Create(Path.Combine(cikti, "kare-menu.png")); en.Save(w); }
        Bak("Masaüstü, Düzenle'nin hemen altında", Altlar<Button>(c.KareMenu.Gorunus).Select(System.Windows.Automation.AutomationProperties.GetName).ToList() is [.., "Düzenle", "Masaüstü"] && Yazar(c.KareMenu.Gorunus, "2 yeni"));
        Tikla(MenuSatir("Masaüstü")); Bekle(900); Resim("masaustu"); Bak("sayfa açılır, menü kapanır", !c.KareMenu.Acik && ReferenceEquals(c.AcikSahip, c.Masaustu) && Yazar(c, "yeni not.txt") && Yazar(c, "Yeni klasör"));
        File.WriteAllText(Path.Combine(masa, "sonradan gelen.txt"), "x"); Bekle(1200); Bak("sonradan düşen kendiliğinden görünür", Rozet() == "3" && Yazar(c, "sonradan gelen.txt"));
        serit2().Koy([Kabuk.Yap(Path.Combine(masa, "yeni not.txt"))], ayar.Kategoriler[1]); Bekle(300);
        Bak("kategoriye konan yenilerden çıkar, sayfa açık kalır, dosya yerinde", Rozet() == "2" && ReferenceEquals(c.AcikSahip, c.Masaustu) && !Yazar(c, "yeni not.txt") && File.Exists(Path.Combine(masa, "yeni not.txt")));
        Tikla(Altlar<Button>(c).First(b => System.Windows.Automation.AutomationProperties.GetName(b) == "Yerleşmiş olanları göster")); Bekle(500); Resim("masaustu-hepsi"); Bak("yerleşenler kategorisiyle görünür", Yazar(c, "yeni not.txt"));
        serit2().Koy([Kabuk.Yap(Path.Combine(masa, "Yeni klasör")), Kabuk.Yap(Path.Combine(masa, "sonradan gelen.txt"))], ayar.Kategoriler[1]); Bekle(300); Bak("hepsi yerleşince sayı kaybolur", Rozet() is null);
        ayar.Kategoriler[1].Ogeler.RemoveAll(o => o.Yol.StartsWith(masa)); c.Kaydet(); Bekle(200); Bak("panelden çıkarılan yeniden yeni sayılır", Rozet() == "3");
        Kabuk.MasaustuYerleri = eskiYerler; c.Masaustu.Izle(); Bekle(300);

        // Kutu tasarımı: köşe, çerçeve, ara çizgi hemen uygulanır ve saklanır
        serit2().AyarAc(AyarBolumu.Kutu); Bekle(500); Resim("kutu-sade");
        { Button Kd(string ad) => Altlar<Button>(c).First(b => System.Windows.Automation.AutomationProperties.GetName(b) == ad);
          Tikla(Kd("Köşeler: Kare")); Tikla(Kd("Çerçeve kalınlığı: Kalın")); Tikla(Kd("Çerçeve rengi: #3FD8E8")); Bekle(200);
          var ck = (Border)c.FindName("Cerceve"); var gv = (Border)c.FindName("Govde");
          var ay = Altlar<System.Windows.Shapes.Rectangle>(c).First(x => x.Height == 32 && x.IsVisible);
          Bak("köşe kare, çerçeve kalın ve renkli", gv.CornerRadius == new CornerRadius(0) && ck.BorderThickness == new Thickness(3) && ck.BorderBrush.ToString() == "#FF3FD8E8");
          Bak("ara çizgi renk seçilmeyince çerçeveye uyar", ay.Fill.ToString() == "#FF3FD8E8");
          Tikla(Kd("Çizgi rengi: #FF7A32")); Tikla(Kd("Çizgi kalınlığı: Orta")); Bekle(200);
          Bak("ara çizginin rengi ve kalınlığı ayrıca değişir", ay.Fill.ToString() == "#FFFF7A32" && ay.Width == 2 && ck.BorderBrush.ToString() == "#FF3FD8E8"); Altlar<ScrollViewer>(c).First(x => x.ScrollableHeight > 0 && x.IsVisible).ScrollToEnd(); Bekle(150); Resim("kutu-kare");
          Bak("kutu tasarımı saklanır", Ayarlar.Oku(klasor) is { Kose: 0, CerceveKalinligi: 3, CizgiKalinligi: 2, Renkler: { Cerceve: "#3FD8E8", Cizgi: "#FF7A32" } });
          c.Cekil(); Bekle(200); Resim("kutu-kare-kucuk");
          foreach (var h in new[] { "Kare", "Neon kurt", "Turkuaz", "Altın", "Çizgisiz" }) { serit2().AyarAc(AyarBolumu.Kutu); Bekle(200); Tikla(Kd("Hazır tasarım: " + h)); Bekle(200); if (h == "Neon kurt") Resim("kutu-neon"); if (h == "Turkuaz") Resim("kutu-tam"); c.Cekil(); Bekle(200); Resim("kutu-h-" + h[..2]); }
          serit2().AyarAc(AyarBolumu.Kutu); Bekle(200); Tikla(Kd("Hazır tasarım: Sade")); Bekle(200);
          Bak("Sade ilk hâline döndürür", Ayarlar.Oku(klasor) is { Kose: 18, CerceveKalinligi: 1, CizgiKalinligi: 1, Renkler: { Cerceve: null, Cizgi: null } }); c.Cekil(); Bekle(200); }

        // Eski indirilenler: yalnız seçilen, yalnız onaydan sonra
        var indir = Path.Combine(klasor, "eski-deneme"); Directory.CreateDirectory(Path.Combine(indir, "eski klasör")); var simdi_ = DateTime.Now;
        void Eski(string ad, int gun) { var y = Path.Combine(indir, ad); File.WriteAllText(y, new string('x', 3000)); File.SetCreationTime(y, simdi_.AddDays(-gun)); File.SetLastWriteTime(y, simdi_.AddDays(-gun)); }
        Eski("yeni.pdf", 2); Eski("kırk günlük.zip", 40); Eski("yüz günlük.exe", 100); Eski("yarım.iso.crdownload", 200); Eski(@"eski klasör\içi yeni.txt", 3); Directory.SetCreationTime(Path.Combine(indir, "eski klasör"), simdi_.AddDays(-300)); Directory.SetLastWriteTime(Path.Combine(indir, "eski klasör"), simdi_.AddDays(-300));
        var oncekiYer = MasaustuPaneli.Cekirdek.SonDosyalar.DenemeYeri.GetValueOrDefault(DosyaYeri.Indirilenler); MasaustuPaneli.Cekirdek.SonDosyalar.DenemeYeri[DosyaYeri.Indirilenler] = indir;
        string[] atilan = []; var (soru_, cevap) = ("", false);
        MasaustuPaneli.Moduller.SonDosyalar.EskiSayfasi.CopeAt = (y, _) => { atilan = y; foreach (var x in y) File.Delete(x); }; MasaustuPaneli.Moduller.SonDosyalar.EskiSayfasi.Onay = y => { soru_ = y; return cevap; };
        Button IcerikD(string bas) => Altlar<Button>(c).First(b => b.IsVisible && (b.Content as string)?.StartsWith(bas) == true || System.Windows.Automation.AutomationProperties.GetName(b) == bas);
        Altlar<MasaustuPaneli.Moduller.SonDosyalar.SonDosyalarSeridi>(c).First().Ac(DosyaYeri.Indirilenler); Bekle(500); Tikla(IcerikD("Eskileri temizle")); Bekle(900);
        Bak("eskiler listelenir; yeni dosya ve içi yeni klasör çıkmaz", Yazar(c, "kırk günlük.zip") && Yazar(c, "yüz günlük.exe") && Yazar(c, "Yarım kalmış") && !Yazar(c, "yeni.pdf") && !Yazar(c, "eski klasör"));
        Bak("hiçbiri seçili gelmez", !IcerikD("Çöpe gönder").IsEnabled); Tikla(IcerikD("Seç: kırk günlük.zip")); Bekle(100); Resim("eskiler");
        Tikla(IcerikD("1 öğeyi çöpe gönder")); Bekle(200); Bak("önce sorar, Hayır deyince bir şey gitmez", soru_.Contains("kırk günlük.zip") && atilan.Length == 0);
        cevap = true; Tikla(IcerikD("1 öğeyi çöpe gönder")); Bekle(600); Bak("yalnız seçilen gider", atilan.Length == 1 && atilan[0].EndsWith("kırk günlük.zip") && !Yazar(c, "kırk günlük.zip") && Yazar(c, "yüz günlük.exe"));
        Tikla(IcerikD("3 aydan eski")); Bekle(100); Tikla(IcerikD("Hepsini seç")); Bekle(100); Bak("süre değişir, hepsi seçilir", IcerikD("2 öğeyi çöpe gönder").IsEnabled); Tikla(IcerikD("6 aydan eski")); Bekle(100); Bak("süre değişince seçim silinir", !IcerikD("Çöpe gönder").IsEnabled && !Yazar(c, "yüz günlük.exe"));
        if (oncekiYer is null) MasaustuPaneli.Cekirdek.SonDosyalar.DenemeYeri.Remove(DosyaYeri.Indirilenler); else MasaustuPaneli.Cekirdek.SonDosyalar.DenemeYeri[DosyaYeri.Indirilenler] = oncekiYer;
        c.PanelKapat(); Bekle(200); c.Genislet();

        // Gerçek programlar ve arama
        foreach (var o in Kabuk.Masaustundekiler().Take(14)) Kategoriler.Koy(ayar.Kategoriler, o, ayar.Kategoriler[2]);
        ayar.Kategoriler[2].Ogeler.Add(new Oge { Ad = "Silinmiş şey", Yol = @"C:\yok\yok.lnk" });
        ayar.Kategoriler[2].Ogeler.Add(new Oge { Ad = "Örnek site", Yol = "https://example.com" });
        Tikla(Altlar<Button>(c).First(b => b.ToolTip as string == ayar.Kategoriler[2].Ad)); Bekle(1800); Resim("3-kategori");
        var ara = Altlar<TextBox>(c).First();
        ara.Text = "dıs KLA"; Bekle(300);
        Bak("arama bütün kategorilerde bulur", Yazar(c, "Bulunanlar") && Yazar(c, "Dış klasör ğüş") && Yazar(c, "1 öğe")); Resim("4-arama");
        ara.Text = "zzzz"; Bekle(200); Bak("bulunamayınca söyler", Yazar(c, "Bu adla bir şey yok."));

        // Silinmiş öğeye basınca söyler, panel açık kalır
        ara.Text = "silinmiş"; Bekle(400);
        Tikla(Altlar<Button>(c).First(b => Yazar(b, "Silinmiş şey"))); Bekle(200);
        Bak("silinmiş öğe uyarısı", c.AcikSahip is not null && Altlar<TextBlock>(c).Any(x => x.Text.Contains("yerinde yok")));

        // Kategoriden kategoriye sürükleme
        var tasinan = ayar.Kategoriler[1].Ogeler[0];
        hedef = Altlar<Button>(c).First(b => b.ToolTip as string == ayar.Kategoriler[3].Ad);
        Birak(new DataObject("MasaustuPaneli.Oge", tasinan), hedef, 2);
        Bak("sürükleyip taşıma", ayar.Kategoriler[3].Ogeler.Contains(tasinan) && ayar.Kategoriler[1].Ogeler.Count == 2);

        // Ekleme sayfası
        Tikla(Altlar<Button>(c).First(b => b.ToolTip as string == ayar.Kategoriler[5].Ad)); Bekle(200);
        Tikla(Altlar<Button>(c).First(b => b.Content as string == "+ Ekle")); Bekle(3500);
        Bak("ekleme listesi", Yazar(c, "Kurulu programlar")); Resim("5-ekle");
        var ilk = Altlar<Button>(Altlar<ScrollViewer>(c).First(s => Altlar<WrapPanel>(s).Any())).First(b => b.ToolTip is string);
        Tikla(ilk); Bak("tıklayınca eklenir", ayar.Kategoriler[5].Ogeler.Count == 1);

        // İndirilenler: boş, inerken, bitince
        var (ind, er) = (Path.Combine(klasor, "ind"), Path.Combine(klasor, "er"));
        Directory.CreateDirectory(ind); Directory.CreateDirectory(er);
        (SonDosyalar.DenemeYeri[DosyaYeri.Indirilenler], SonDosyalar.DenemeYeri[DosyaYeri.EkranResimleri]) = (ind, er);
        void Bas(string ad) => Tikla(Altlar<Button>(c).First(b => b.ToolTip as string == ad));
        bool Gorunur(string parca) => Altlar<TextBlock>(c).Any(t => t.IsVisible && t.Text.Contains(parca));
        Bas("İndirilenler"); Bekle(700);
        Bak("boş hâlini söyler", Gorunur("Şu an indirilmiş bir şey yok"));
        var inen = Path.Combine(ind, "kurulum ğüş.zip.crdownload"); File.WriteAllBytes(inen, new byte[5000]); Bekle(1300);
        Bak("inerken görünür", Yazar(c, "kurulum ğüş.zip") && Yazar(c, "İniyor…"));
        File.Move(inen, Path.Combine(ind, "kurulum ğüş.zip")); Directory.CreateDirectory(Path.Combine(ind, "Bir klasör")); File.WriteAllBytes(Path.Combine(ind, "rapor.pdf"), new byte[1_300_000]); Bekle(1500);
        if (Yazar(c, "İniyor…") || !Yazar(c, "rapor.pdf")) Console.WriteLine("  görünen: " + string.Join(" | ", Altlar<TextBlock>(c).Where(x => x.IsVisible).Select(x => x.Text)) + " // diskte: " + string.Join(", ", Directory.GetFileSystemEntries(ind).Select(Path.GetFileName)) + " // sahip " + c.AcikSahip);
        Bak("inince kendiliğinden yenilenir", !Yazar(c, "İniyor…") && Yazar(c, "rapor.pdf") && Yazar(c, "Az önce")); Resim("8-indirilenler");
        File.Delete(Path.Combine(ind, "rapor.pdf")); Bekle(1200); Bak("silinince gider", !Yazar(c, "rapor.pdf"));

        // Listeden kategoriye bırakma: dosya yerinde kalır
        var indirilen = Path.Combine(ind, "kurulum ğüş.zip");
        var v = new DataObject("MasaustuPaneli.Oge", new Oge { Yol = indirilen, Ad = "kurulum" }); v.SetData(DataFormats.FileDrop, new[] { indirilen });
        var le = Birak(v, Altlar<Button>(c).First(b => b.ToolTip as string == ayar.Kategoriler[7].Ad), 5);
        Console.WriteLine($"  liste etkisi {le}, öğe {ayar.Kategoriler[7].Ogeler.Count}, dosya {File.Exists(indirilen)}");
        Bak("listeden kategoriye", le is 1 or 4 && ayar.Kategoriler[7].Ogeler.Count == 1 && File.Exists(indirilen));

        // Ekran resimleri: boş, çok sayıda, bozuk, yeni gelen
        Bas("Ekran resmi"); Bekle(600); Bak("resim yokken söyler", Gorunur("Henüz ekran resmi yok"));
        c.PanelKapat();
        void Ciz(string yol, int i)
        {
            var g = new DrawingVisual(); using (var x = g.RenderOpen()) { x.DrawRectangle(Renkler.Gecis(Kategori.IlkRenk("", i)), null, new Rect(0, 0, 1280, 800)); x.DrawEllipse(Brushes.White, null, new Point(200 + i * 8 % 900, 200), 90, 90); }
            var b = new RenderTargetBitmap(1280, 800, 96, 96, PixelFormats.Pbgra32); b.Render(g); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); using var f = File.Create(yol); e.Save(f);
        }
        for (var i = 0; i < 120; i++) { var ry = Path.Combine(er, $"r{i}.png"); if (i < 8) Ciz(ry, i); else File.Copy(Path.Combine(er, $"r{i % 8}.png"), ry); File.SetCreationTime(ry, DateTime.Now.AddHours(-i * 7 - 1)); File.SetLastWriteTime(ry, DateTime.Now.AddHours(-i * 7 - 1)); }
        File.WriteAllText(Path.Combine(er, "bozuk.png"), "resim değil");
        var sure = System.Diagnostics.Stopwatch.StartNew();
        Bas("Ekran resmi"); while (sure.ElapsedMilliseconds < 5000 && !Yazar(c, "121 resim")) Bekle(20);
        Console.WriteLine($"  121 resimlik sayfa {sure.ElapsedMilliseconds} ms'de geldi"); Bekle(2500); Resim("9-ekran-resimleri");
        Bak("ilk 48 resim", Altlar<Button>(c).Count(b => b.Content as string == "Kopyala") == 48);
        Bak("küçük resimler geldi", Altlar<Border>(c).Count(b => b.Background is ImageBrush) >= 47);
        Tikla(Altlar<Button>(c).First(b => (b.Content as string)?.StartsWith("Daha eskileri") == true)); Bekle(300);
        Bak("daha eskiler", Altlar<Button>(c).Count(b => b.Content as string == "Kopyala") == 96);
        Ciz(Path.Combine(er, "yeni.png"), 3); Bekle(1500); Bak("yeni resim kendiliğinden gelir", Yazar(c, "122 resim") && Yazar(c, "Az önce"));
        var pano = MasaustuPaneli.Moduller.SonDosyalar.SonDosyalarSeridi.PanoVerisi(Path.Combine(er, "r1.png"));
        Bak("kopya hem resim hem dosya", pano.GetImage() is { PixelWidth: 1280 } && pano.GetFileDropList().Count == 1);
        try { MasaustuPaneli.Moduller.SonDosyalar.SonDosyalarSeridi.PanoVerisi(Path.Combine(er, "bozuk.png")); Bak("bozuk resim yakalanır", false); }
        catch (Exception h) when (MasaustuPaneli.Moduller.SonDosyalar.SonDosyalarSeridi.Beklenen(h)) { Bak("bozuk resim yakalanır", true); }
        c.PanelKapat(); Bekle(200); File.Delete(Path.Combine(er, "yeni.png")); // kapalıyken izleme sürmez, hata vermez

        // Hızlı araçlar
        var tuslar = new List<string>(); Araclar.TusGonder = k => tuslar.Add(string.Join("+", k.Select(x => x.ToString("X2"))));
        Button Arac(string ad) => Altlar<Button>(c).First(b => b.IsVisible && System.Windows.Automation.AutomationProperties.GetName(b).StartsWith(ad));
        Tikla(Arac("Ekran resmi al")); Bekle(500);
        Bak("ekran resmi tuşları, çubuk küçülür", tuslar is ["5B+10+53"] && !c.Genis);
        c.Genislet(); Bekle(100); Tikla(Arac("Sesli yaz")); Bekle(400);
        Bak("sesli yazma tuşları", tuslar is [_, "5B+48"]);
        Bas("Projeler"); Bekle(300); Resim("10-araclar"); Tikla(Arac("Pano geçmişi")); Bekle(500);
        Bak("pano tuşları, panel kapanır", tuslar is [_, _, "5B+56"] && c.AcikSahip is null);

        // Not
        c.Genislet(); Bekle(200); Tikla(Arac("Hızlı not")); Bekle(300); Bak("not karta girmeden açılır", Altlar<TextBox>(c).Any(x => x.AcceptsReturn));
        TextBox Not() => Altlar<TextBox>(c).First(x => x.AcceptsReturn);
        Not().Text = "Ekmek al\nığüşöçİ ✓"; Bekle(900);
        Bak("not kendiliğinden kaydedilir", HizliNot.Oku(klasor) == "Ekmek al\nığüşöçİ ✓" && Yazar(c, "Kaydedildi")); Resim("11-not");
        Not().Text += "\nson satır"; c.PanelKapat();
        Bak("hemen kapatınca da kaybolmaz", HizliNot.Oku(klasor)!.EndsWith("son satır"));
        c.Genislet(); Bas("Projeler"); Bekle(200); Tikla(Arac("Hızlı not")); Bekle(200);
        Bak("not geri gelir", Not().Text.Contains("son satır")); c.PanelKapat();
        using (new FileStream(HizliNot.Dosya(klasor), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            c.Genislet(); Bas("Projeler"); Bekle(200); Tikla(Arac("Hızlı not")); Bekle(200);
            Bak("okunamayan notun üstüne yazılmaz", Not().IsReadOnly && Gorunur("yazmaya kapalı")); c.PanelKapat();
        }
        Bak("eski not duruyor", HizliNot.Oku(klasor)!.Contains("Ekmek"));
        var beklenenLog = Path.Combine(klasor, "hata.log");
        if (File.Exists(beklenenLog) && File.ReadAllText(beklenenLog).Split('\n').Count(x => x.StartsWith("20")) == 1) File.Delete(beklenenLog); // yalnız kilitli not

        // Çöp: sahte çöp kutusuyla; gerçeğine dokunulmaz
        var (soru, yanit, bosaltma, adet) = ("", false, 0, 3L);
        c.AracDugmeleri.CopOku = () => (adet, adet * 1_000_000);
        c.AracDugmeleri.CopBosaltan = () => { bosaltma++; adet = 0; return true; };
        c.AracDugmeleri.Onay = y => { soru = y; return yanit; };
        c.Genislet(); Bas("Projeler"); Bekle(500);
        Tikla(Arac("Çöpü boşalt")); Bekle(500);
        Bak("çöp önce sorar, vazgeçince silmez", soru.Contains("3 öğe") && soru.Contains("geri alınamaz") && bosaltma == 0);
        yanit = true; Tikla(Arac("Çöpü boşalt")); Bekle(600);
        Bak("onaylayınca bir kez boşaltır", bosaltma == 1 && Gorunur("Çöp kutusu boşaltıldı") && !Arac("Çöpü boşalt").IsEnabled && Yazar(c, "Çöp kutusu boş"));
        c.PanelKapat();

        c.Genislet(); // Renkler
        Altlar<MasaustuPaneli.Moduller.Kategoriler.KategoriSeridi>(c).First().AyarAc(AyarBolumu.Renkler); Bekle(400); Resim("6-renkler");
        TextBox Kod(string deger) => Altlar<TextBox>(c).First(x => x.Text == deger);
        var z = Kod("#131828");
        z.Text = "#zz"; Bak("yanlış kod rengi değiştirmez", ayar.Renkler.Zemin == "#131828");
        z.Text = "f4f1ea"; Bekle(300);
        Bak("açık zeminde yazı koyu", ayar.Renkler.Zemin == "#F4F1EA" && ((SolidColorBrush)c.Foreground).Color.R < 60); Resim("7-acik-zemin");
        Altlar<MasaustuPaneli.Moduller.Kategoriler.KategoriSeridi>(c).First().AyarSayfasi!.Duzenle(ayar.Kategoriler[2]); Bekle(200);
        TextBox Renk(string ad) => Altlar<TextBox>(c).First(x => System.Windows.Automation.AutomationProperties.GetName(x) == ad);
        Renk("İçi").Text = "#FFFFFF"; Renk("Çerçevesi").Text = "ffc65c"; Renk("İşareti").Text = "#E0559F"; Bekle(200);
        Bak("kategori rengi değişir ve saklanır", Ayarlar.Oku(klasor) is { Renkler.Zemin: "#F4F1EA" } s && s.Kategoriler[2] is { Renk: "#FFFFFF", Cerceve: "#FFC65C", Isaret: "#E0559F" });
        var uyg = Altlar<Button>(c).First(b => b.ToolTip as string == "Uygulamalar");
        Bak("çerçeve ve işaret çubukta görünür", Altlar<System.Windows.Shapes.Rectangle>(uyg).Any(x => (x.Stroke as SolidColorBrush)?.Color.ToString() == "#FFFFC65C") && Altlar<System.Windows.Shapes.Path>(uyg).Any(x => (x.Stroke as SolidColorBrush)?.Color.ToString() == "#FFE0559F"));
        Renk("Çerçevesi").Text = "#zz"; Bak("yanlış çerçeve kodu bir şey değiştirmez", ayar.Kategoriler[2].Cerceve == "#FFC65C");
        Renk("Çerçevesi").Text = ""; Bekle(100); Bak("çerçeve kaldırılır", ayar.Kategoriler[2].Cerceve is null && Ayarlar.Oku(klasor).Kategoriler[2].Cerceve is null);
        var simgeAra = Altlar<TextBox>(c).First(x => (x.Tag as string)?.StartsWith("Simge ara") == true); var simgeSayisi = SimgeListesi.Hepsi.Sum(x => x.Simgeler.Length);
        simgeAra.Text = "muzik"; Bekle(200); var bulunan = Altlar<Button>(c).Where(b => b.IsVisible && b.ToolTip is string i && i.Contains("müzik")).ToList();
        Bak($"simge aranır ({bulunan.Count} / {simgeSayisi})", bulunan.Count is > 1 and < 10); Tikla(bulunan[^1]); Bekle(200); simgeAra.Text = "";
        Bak("simge değişir ve saklanır", Ayarlar.Oku(klasor).Kategoriler[2].Simge == ayar.Kategoriler[2].Simge && ayar.Kategoriler[2].Simge != "kare");
        Altlar<MasaustuPaneli.Moduller.Kategoriler.KategoriSeridi>(c).First().AyarSayfasi!.Duzenle(ayar.Renkler.IndirilenlerKarti); Bekle(200);
        Renk("Çerçevesi").Text = "#22A873"; Bekle(200); Bak("İndirilenler kartının çerçevesi", Ayarlar.Oku(klasor).Renkler.IndirilenlerKarti.Cerceve == "#22A873");
        Altlar<MasaustuPaneli.Moduller.Kategoriler.KategoriSeridi>(c).First().AyarSayfasi!.Duzenle(ayar.Renkler.RafKarti); Bekle(200);
        Renk("İçi").Text = "#2FA7E0"; Renk("Çerçevesi").Text = "#FFC65C"; Bekle(300); Bak("rafın rengi değişir, simge seçimi çıkmaz", Ayarlar.Oku(klasor).Renkler.RafKarti is { Renk: "#2FA7E0", Cerceve: "#FFC65C" } && !Altlar<TextBox>(c).Any(x => x.IsVisible && (x.Tag as string)?.StartsWith("Simge ara") == true)); Resim("raf-duzenle");
        Altlar<MasaustuPaneli.Moduller.Kategoriler.KategoriSeridi>(c).First().AyarSayfasi!.Goster(AyarBolumu.Renkler); Bekle(200);
        Tikla(Altlar<Button>(c).First(b => b.Content as string == "İlk renklere dön")); Bekle(100);
        Bak("sıfırlama önce sorar", ayar.Renkler.Zemin == "#F4F1EA"); Tikla(Altlar<Button>(c).First(b => (b.Content as string)?.EndsWith("Evet") == true)); Bekle(300);
        Bak("ilk renklere döner, öğeler kalır", ayar.Renkler.IndirilenlerKarti is { Cerceve: null, Simge: "indir" } && ayar.Kategoriler[2].Isaret is null && ayar.Renkler.Zemin == "#131828" && ayar.Kategoriler[2] is { Renk: "#22A873", Ogeler.Count: > 5 });

        // Esc ve küçülme
        tut.Dispose();
        c.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(c)!, 0, Key.Escape) { RoutedEvent = Keyboard.PreviewKeyDownEvent });
        Bak("Esc kapatır", c.AcikSahip is null); Bekle(1700);
        Bak($"kendiliğinden küçülür, aynı yere döner", !c.Genis && Yer() is var y && y.Sol == kucuk.Sol && y.Alt == kucuk.Alt && y.En == kucuk.En);
        var ys = Yer(); Console.WriteLine($"  genis {c.Genis}, fare ustunde {c.IsMouseOver}, once {kucuk.Sol},{kucuk.Ust},{kucuk.En}x{kucuk.Boy} sonra {ys.Sol},{ys.Ust},{ys.En}x{ys.Boy}");
        c.Close();
    }
}
