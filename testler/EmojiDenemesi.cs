// Emoji kartını gerçek pencerede, gerçek tuşlarla ve boş profilli gerçek bir tarayıcıda dener. Klavye boşta kalınca başlar.
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MasaustuPaneli.Cekirdek;
using MasaustuPaneli.Ekran;
using MasaustuPaneli.Moduller;
using MasaustuPaneli.Moduller.Emoji;
using MasaustuPaneli.Moduller.Kategoriler;

static partial class EkranDenemesi
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowTextW(nint p, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern void keybd_event(byte tus, byte tara, uint bayrak, nint ek);
    static string Baslik(nint p) { var s = new StringBuilder(2000); GetWindowTextW(p, s, s.Capacity); return s.ToString(); }

    public static int Emoji(string klasor, string cikti)
    {
        Directory.CreateDirectory(cikti);
        var t = new Thread(() =>
        {
            var son = new SonGirdi { Boyut = 8 }; var bas = Environment.TickCount64;
            while (true) { GetLastInputInfo(ref son); if ((uint)Environment.TickCount - son.Zaman > 4000) break; if (Environment.TickCount64 - bas > 45000) { Console.WriteLine("kullanıcı çalışıyor, denenmedi"); kalan++; return; } Thread.Sleep(300); }
            SynchronizationContext.SetSynchronizationContext(new System.Windows.Threading.DispatcherSynchronizationContext()); // uygulamadaki gibi: beklemeden sonra aynı iş parçacığı
            var u = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            u.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/MasaustuPaneli;component/Ekran/Stiller.xaml", UriKind.Relative) });
            var ayar = Ayarlar.Oku(klasor); Renkler.Uygula(ayar.Renkler); ayar.EmojiTusu = new(0, 0x86); ayar.Mesajlar[1].Kisayol = new(0, 0x87); ayar.Mesajlar.Add(new() { Metin = "ilk satır\nikinci ğüşİ 🐺" });
            using var moduller = new ModulListesi(ModulListesi.Hepsi());
            var c = new Cubuk(ayar, moduller); c.Show(); Bekle(1000);
            try { EmojiDene(c, ayar, klasor, cikti); } catch (Exception h) { kalan++; Console.WriteLine(h); }
            c.Close();
        });
        t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join();
        if (Path.Combine(klasor, "hata.log") is var log && File.Exists(log)) { kalan++; Console.WriteLine(File.ReadAllText(log)); }
        Console.WriteLine($"emoji: {gecen} geçti, {kalan} kaldı");
        return kalan;
    }

    static void EmojiDene(Cubuk c, Ayarlar ayar, string klasor, string cikti)
    {
        EmojiKarti K() => c.EmojiKarti!;
        void Resim(string ad) { var g = (FrameworkElement)K().Content; var r = new RenderTargetBitmap((int)(K().ActualWidth * 1.5), (int)(K().ActualHeight * 1.5), 144, 144, PixelFormats.Pbgra32); r.Render(g); var e = new PngBitmapEncoder { Frames = { BitmapFrame.Create(r) } }; using var d = File.Create(Path.Combine(cikti, ad + ".png")); e.Save(d); }
        EmojiIzgarasi[] Iz() => [.. Altlar<EmojiIzgarasi>(K())];
        TextBox Ara() => Altlar<TextBox>(K()).First();
        void Bas(Key k) { Ara().RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(K())!, 0, k) { RoutedEvent = Keyboard.PreviewKeyDownEvent }); }
        Win.Dikdortgen Yer(Window w) { Win.GetWindowRect(new WindowInteropHelper(w).Handle, out var d); return d; }

        // Emniyet: yalnız denemenin kendi pencerelerine yazılır; kullanıcının önündeki pencereye asla
        var izinli = new HashSet<nint>(); var (yaz, yapistir) = (Yazici.Yaz, Yazici.Yapistir);
        bool Izin(nint h) { if (izinli.Contains(h)) return true; Console.WriteLine($"  hedef bizim pencere değil ({Win.SinifAdi(h)}), yazılmadı"); return false; }
        Yazici.Yaz = (h, m) => Izin(h) ? yaz(h, m) : Task.FromResult(false); Yazici.Yapistir = (h, d) => Izin(h) ? yapistir(h, d) : Task.FromResult(false);
        void One(Window w) { Araclar.TusGonder([0xE8]); w.Activate(); Win.SetForegroundWindow(new WindowInteropHelper(w).Handle); Bekle(300); if (Win.GetForegroundWindow() != new WindowInteropHelper(w).Handle) throw new InvalidOperationException("deneme penceresi öne geçemedi, durduruldu"); }

        // 1) Kendi yazı penceremiz
        var e0 = Win.Ekranlar().Find(e => e.Ana);
        var kutu = new TextBox { AcceptsReturn = true, FontSize = 18, Text = "merhaba " };
        var yazan = new Window { Title = "yazı", Width = 420, Height = 160, Left = 300, Top = 520, Content = kutu, ShowInTaskbar = false };
        yazan.Show(); izinli.Add(new WindowInteropHelper(yazan).Handle); One(yazan); kutu.Focus(); kutu.CaretIndex = 99; Bekle(500);
        var sw = Stopwatch.StartNew(); Araclar.TusGonder([0x86]); while (sw.ElapsedMilliseconds < 5000 && (c.EmojiKarti is null || c.EmojiKarti.Opacity < 1)) Bekle(10);
        Bak($"kısayolla açılır ({sw.ElapsedMilliseconds} ms)", c.EmojiKarti is { IsVisible: true });
        while (sw.ElapsedMilliseconds < 8000 && Iz().Any(i => !i.Hazir)) Bekle(10); Console.WriteLine($"  emojiler hazır: {sw.ElapsedMilliseconds} ms"); Bekle(100);
        Bak("arama kutusu hazır", Ara().IsKeyboardFocused); Resim("1-yuzler");
        Iz()[0].Sec(8); Bekle(700); Bak($"tıklanan yazılır, kart açık kalır ({kutu.Text})", kutu.Text == "merhaba 🙂" && c.EmojiKarti is not null);
        Iz()[0].Sec(0); Iz()[0].Sec(1); Bekle(600); Bak($"peş peşe sırayla ({kutu.Text})", kutu.Text == "merhaba 🙂😀😃");
        K().Activate(); Ara().Focus(); Ara().Text = "ates"; Bekle(700); Resim("2-arama"); Bak("Türkçe harfsiz arama", Iz()[0].Liste[0] == "🔥");
        Bas(Key.Enter); Bekle(800); Bak($"Enter koyar ve kapatır ({kutu.Text}; {string.Join(' ', kutu.Text.Skip(8).Select(h => ((int)h).ToString("X4")))}; kart {c.EmojiKarti is not null})", kutu.Text == "merhaba 🙂😀😃🔥" && c.EmojiKarti is null);
        Bak("son kullanılanlar saklanır", Ayarlar.Oku(klasor).SonEmojiler is ["🔥", "😃", "😀", "🙂"]);
        kutu.Clear(); Araclar.TusGonder([0x86]); Bekle(1500); Resim("3-son"); Bak("sonra son kullanılanlar üstte", Iz()[0].Liste[0] == "🔥");
        K().Goster(11); Bekle(300); Resim("4-mesajlar"); Tikla(Altlar<Button>(K()).First(b => System.Windows.Automation.AutomationProperties.GetName(b).Contains("ilk satır"))); Bekle(900);
        Bak($"mesaj satırlarıyla yazılır ({kutu.Text.ReplaceLineEndings("|")})", kutu.Text.ReplaceLineEndings("|") == "ilk satır|ikinci ğüşİ 🐺" && c.EmojiKarti is null);
        kutu.Clear(); Araclar.TusGonder([0x87]); Bekle(700); Bak($"mesajın kendi tuşu, kart açılmadan ({kutu.Text})", kutu.Text == ayar.Mesajlar[1].Metin && c.EmojiKarti is null);

        // Kapanma
        Araclar.TusGonder([0x86]); Bekle(900); Araclar.TusGonder([0x86]); Bekle(300); Bak("aynı tuş kapatır", c.EmojiKarti is null);
        One(yazan); kutu.Focus(); Araclar.TusGonder([0x86]); Bekle(900); Araclar.TusGonder([0x1B]); Bekle(400); Bak("Esc kapatır, yazıya döner", c.EmojiKarti is null && yazan.IsActive);
        Araclar.TusGonder([0x86]); Bekle(900); var baska = new Window { Width = 200, Height = 120, Left = 1200, Top = 600, ShowInTaskbar = false }; baska.Show(); baska.Activate(); Bekle(500); Bak("başka pencereye geçince kapanır", c.EmojiKarti is null); baska.Close();
        One(yazan); kutu.Focus(); Bekle(300); Araclar.TusGonder([0x86]); Bekle(900); Iz()[0].Sec(0); Bekle(1300);
        // Gerçek fare nerede durursa dursun sonuç değişmesin
        var (gercek, ustu) = (c.FareYeri, Yer(K())); Console.WriteLine($"  gerçek fare {gercek()}, kart {ustu.Sol},{ustu.Ust}-{ustu.Sag},{ustu.Alt}");
        c.FareYeri = () => (ustu.Sol + 20, ustu.Ust + 20); Bekle(200); Araclar.TusGonder([0x41]); Bekle(400); Bak("fare kartın üstündeyken yazmak kapatmaz", c.EmojiKarti is not null);
        c.FareYeri = () => (ustu.Sag + 50, ustu.Ust); Bekle(700); Araclar.TusGonder([0x41]); Bekle(400); Bak("yazmaya devam edince kapanır", c.EmojiKarti is null); c.FareYeri = gercek;

        // Yer: üstte yer yoksa altta, hep ekranın içinde
        foreach (var e in Win.Ekranlar())
            foreach (var (x, y, ad) in new[] { (e.Calisma.Sol + 20, e.Calisma.Ust + 20, "sol üst"), (e.Calisma.Sag - 640, e.Calisma.Alt - 260, "sağ alt"), (e.Calisma.Sol + 200, (e.Calisma.Ust + e.Calisma.Alt) / 2 - 60, "orta") })
            {
                Win.SetWindowPos(new WindowInteropHelper(yazan).Handle, 0, x, y, 0, 0, Win.BoyDegistirme | Win.SiraDegistirme); One(yazan); kutu.Focus(); Bekle(400);
                c.EmojiAc(); Bekle(1000); var k = Yer(K()); if (ad == "orta") { Resim($"yer-{e.Tamami.Sol}"); Console.WriteLine($"  {e.Calisma.Alt - e.Calisma.Ust} boyunda ekranın ortasında kart {k.Ust}-{k.Alt}"); } var im = kutu.PointToScreen(kutu.GetRectFromCharacterIndex(kutu.CaretIndex).TopLeft);
                Bak($"{Win.EkranAdi(Win.Ekranlar(), e)} {ad}: ekranda, yazıyla arasında boşluk var ({k.Sol},{k.Ust},{k.Sag},{k.Alt}; imleç {im})", k.Sol >= e.Calisma.Sol && k.Ust >= e.Calisma.Ust && k.Sag <= e.Calisma.Sag && k.Alt <= e.Calisma.Alt && (k.Alt <= im.Y - 25 || k.Ust >= im.Y + 40));
                K().Close(); Bekle(400);
            }
        // Fareyle çekerken dışarı taşmak kapatmaz, dışarı basmak kapatır
        One(yazan); kutu.Focus(); Bekle(300); c.EmojiAc(); Bekle(1100); var kart = K(); var ky = Yer(kart); var (gf, gb) = (c.FareYeri, c.FareBasili);
        var (sf, sb) = ((X: ky.Sol + 30, Y: ky.Ust + 200), false); (c.FareYeri, c.FareBasili) = (() => sf, () => sb);
        Bekle(300); sb = true; Bekle(300); sf = (ky.Sag + 80, ky.Alt + 60); Bekle(400); Bak("içeride basıp dışarı taşınca kapanmaz", c.EmojiKarti is not null);
        sb = false; Bekle(300); sb = true; Bekle(400); Bak("dışarı basınca kapanır", c.EmojiKarti is null); (c.FareYeri, c.FareBasili) = (gf, gb);

        // Kart açıkken hazır mesaj tuşu: arama kutusuna değil, yazılan yere
        One(yazan); kutu.Clear(); kutu.Focus(); Bekle(300); Araclar.TusGonder([0x86]); Bekle(1100); Araclar.TusGonder([0x87]); Bekle(900);
        Bak($"kart açıkken mesaj tuşu doğru yere yazar ({kutu.Text})", kutu.Text == ayar.Mesajlar[1].Metin && c.EmojiKarti is null);

        // Basılı tutulan Enter'ın tekrarları yeni emoji koymaz
        One(yazan); kutu.Clear(); kutu.Focus(); Bekle(300); Araclar.TusGonder([0x86]); Bekle(1100); Ara().Text = "ates"; Bekle(500);
        for (var n = 0; n < 12; n++) { keybd_event(0x0D, 0, 0, 0); Bekle(40); } keybd_event(0x0D, 0, 2, 0); Bekle(900); Bak($"basılı Enter bir kez koyar ({kutu.Text})", kutu.Text == "🔥" && c.EmojiKarti is null);

        // Panelin kendi not kutusu: sayfa kapanmaz, emoji oraya yazılır
        var ph = new WindowInteropHelper(c).Handle; izinli.Add(ph); File.WriteAllText(Path.Combine(klasor, "not.txt"), ""); c.OneGel(); Bekle(300);
        Tikla(Altlar<Button>(c).First(b => System.Windows.Automation.AutomationProperties.GetName(b) == "Hızlı not")); Bekle(700);
        var notu = Keyboard.FocusedElement as TextBox; Bak("not kutusu odakta", notu is not null && Win.GetForegroundWindow() == ph);
        if (notu is not null)
        {
            Araclar.TusGonder([0x86]); Bekle(1200); Bak("nota yazarken kart açılır, not kapanmaz", c.EmojiKarti is not null && c.AcikSahip is not null);
            Iz()[0].Sec(0); Bekle(900); Bak($"emoji nota yazılır ({notu.Text})", notu.Text.Length > 0);
            Araclar.TusGonder([0x86]); Bekle(600); Bak("kart kapanınca not açık kalır", c.EmojiKarti is null && c.AcikSahip is not null); c.PanelKapat(); Bekle(300);
        }
        izinli.Remove(ph); yazan.Close();

        // Resimler
        var gif = Path.Combine(klasor, "deneme hareketli.gif"); File.WriteAllBytes(gif, Convert.FromBase64String("R0lGODlhAQABAIAAAP///wAAACH5BAAAAAAALAAAAAABAAEAAAICRAEAOw=="));
        Bak("resim eklenir, yazı dosyası eklenmez", Resimlerim.Ekle(klasor, [gif, Path.GetFullPath("kaynak/Resimler/kurt.png")]) is null && Resimlerim.Ekle(klasor, [Path.GetFullPath("LICENSE"), Path.Combine(klasor, "ayarlar.json")]) is not null && Resimlerim.Liste(klasor).Count == 2);

        File.WriteAllText(Path.Combine(klasor, "resimler", "bozuk.png"), "resim değil"); yazan = new Window { Width = 300, Height = 120, Left = 300, Top = 520, ShowInTaskbar = false }; yazan.Show(); One(yazan);
        c.EmojiAc(); Bekle(1000); K().Goster(10); Bekle(1200); var kucukler = Altlar<Button>(K()).Where(b => System.Windows.Automation.AutomationProperties.GetName(b).StartsWith("Resim: ")).ToList();
        Bak($"bozuk resim öbürlerini gizlemez ({kucukler.Count})", kucukler.Count == 3 && kucukler.Count(b => Altlar<Image>(b).Any(x => x.Source is BitmapSource)) >= 2); K().Close(); yazan.Close(); File.Delete(Path.Combine(klasor, "resimler", "bozuk.png")); Bekle(400);

        // 2) Gerçek tarayıcı, boş profil
        if (Tarayicilar.Kurulu().FirstOrDefault(x => x.Yol.Contains("msedge", StringComparison.OrdinalIgnoreCase)) is not { } edge) { Console.WriteLine("Edge yok, tarayıcıda denenmedi"); return; }
        var sayfa = Path.Combine(klasor, "deneme.html");
        File.WriteAllText(sayfa, "<!doctype html><meta charset=utf-8><title>hazir</title><body style='margin:0'><div style='height:420px'></div><textarea id=t autofocus style='width:600px;height:120px;font-size:20px'></textarea><script>let d='',g='';const y=()=>document.title='['+t.value.replace(/\\n/g,'|')+']'+d+g+'#';t.oninput=y;t.onkeydown=e=>{if(e.key=='Enter'&&!e.shiftKey){g=' GITTI';y()}};t.onpaste=e=>{d=' '+[...e.clipboardData.files].map(f=>f.name+':'+f.type+':'+f.size).join(',');y()};t.focus()</script>");
        var profil = Path.Combine(klasor, "profil");
        var bilgi = new ProcessStartInfo(edge.Yol) { UseShellExecute = false };
        foreach (var a in new[] { "--user-data-dir=" + profil, "--no-first-run", "--no-default-browser-check", "--disable-sync", "--window-size=900,800", "--window-position=200,60", "--app=" + new Uri(sayfa).AbsoluteUri }) bilgi.ArgumentList.Add(a);
        using var is_ = Process.Start(bilgi)!;
        nint w = 0; for (var n = 0; n < 60 && w == 0; n++) { Bekle(250); if (Win.GetForegroundWindow() is var o && Baslik(o).StartsWith("hazir")) w = o; }
        if (w == 0) { is_.Refresh(); w = is_.MainWindowHandle; if (w != 0) SetForegroundWindow(w); }
        Bekle(1500); if (w != 0) izinli.Add(w); if (Win.GetForegroundWindow() != w) { SetForegroundWindow(w); Bekle(400); }
        try
        {
            Bak("tarayıcı açıldı", w != 0 && Win.GetForegroundWindow() == w); if (Win.GetForegroundWindow() != w) return;
            var imlec = Yazici.ImlecYeri(w); Win.GetWindowRect(w, out var tw); Console.WriteLine(imlec is { } q ? $"  tarayıcı imleci: {q.Sol},{q.Ust} boy {q.Boy}; pencere {tw.Sol},{tw.Ust},{tw.Sag},{tw.Alt}" : "  tarayıcı imlecin yerini söylemedi");
            Bak("tarayıcıda imleç bulunur", imlec is { } q2 && q2.Sol >= tw.Sol && q2.Sag <= tw.Sag && q2.Ust > tw.Ust + 300 && q2.Alt < tw.Alt);
            Araclar.TusGonder([0x86]); Bekle(1500); Bak("tarayıcının üstünde açılır", c.EmojiKarti is not null);
            var ty = Yer(K()); Bak($"tarayıcıda yazıyla arasında boşluk var ({ty.Ust}-{ty.Alt}; imleç {imlec?.Ust}-{imlec?.Alt})", imlec is { } ti && (ty.Alt <= ti.Ust - 25 || ty.Ust >= ti.Alt + 25));
            Iz()[0].Sec(0); Bekle(900); var family = "❤️‍🔥"; K().Activate(); Ara().Focus(); Ara().Text = "yanan kalp"; Bekle(500); Bas(Key.Enter); Bekle(1000);
            Bak($"tarayıcıya yazılır: {Baslik(w)}", Baslik(w).StartsWith($"[{ayar.SonEmojiler[1]}{family}]#"));
            Araclar.TusGonder([0x86]); Bekle(1000); K().Goster(11); Bekle(200); Tikla(Altlar<Button>(K()).First(b => System.Windows.Automation.AutomationProperties.GetName(b).Contains("ilk satır"))); Bekle(1200);
            Bak($"çok satırlı mesaj gönderilmeden yazılır: {Baslik(w)}", Baslik(w).Contains("ilk satır|ikinci ğüşİ 🐺") && !Baslik(w).Contains("GITTI"));
            var once = Clipboard.ContainsText() ? Clipboard.GetText() : null;
            Araclar.TusGonder([0x86]); Bekle(1000); K().Goster(10); Bekle(400); Resim("5-resimler"); Tikla(Altlar<Button>(K()).First(b => System.Windows.Automation.AutomationProperties.GetName(b).Contains("hareketli"))); Bekle(3200);
            Bak($"GIF tarayıcıya gider: {Baslik(w)}", Baslik(w).Contains("deneme hareketli.gif:image/gif"));
            Bak("pano eski hâline döner", (Clipboard.ContainsText() ? Clipboard.GetText() : null) == once && !Clipboard.ContainsFileDropList() || once is null);
        }
        finally { PostMessageW(w, 0x10, 0, 0); Bekle(1500); foreach (var p in Process.GetProcessesByName("msedge")) try { if (p.Id == is_.Id && !p.HasExited) p.Kill(true); } catch (InvalidOperationException) { } }
    }
    [DllImport("user32.dll")] static extern bool PostMessageW(nint p, uint m, nint w, nint l);
}
