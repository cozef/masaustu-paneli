// Dış paket kullanmayan küçük testler. Çalıştır: dotnet run --project testler
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using MasaustuPaneli.Cekirdek;
using MasaustuPaneli.Ekran;
using MasaustuPaneli.Moduller;
using MasaustuPaneli.Moduller.Gosterge;
using MasaustuPaneli.Moduller.Kategoriler;

Console.OutputEncoding = Encoding.UTF8;
var klasor = Path.Combine(Path.GetTempPath(), "panel-test-" + Guid.NewGuid().ToString("N"));
Environment.SetEnvironmentVariable("MASAUSTUPANELI_VERI", klasor);
if (args is ["ekran", var cikti]) return EkranDenemesi.Calistir(klasor, cikti);
if (args is ["tanitim", var tk]) return EkranDenemesi.Tanitim(klasor, tk);
if (args is ["emoji", var ec]) return EkranDenemesi.Emoji(klasor, ec);
if (args is ["bellek"]) return EkranDenemesi.Calistir(klasor, "", false);
if (args is ["kenarlar", var kc]) return EkranDenemesi.Calistir(klasor, kc, false, true);
if (args is ["arkada", var ac]) return EkranDenemesi.Calistir(klasor, ac, true, true);
if (args is ["tuslar", var tc]) { EkranDenemesi.TusDenemesi = true; return EkranDenemesi.Calistir(klasor, tc); }
if (args is ["programlar", var ay]) return EkranDenemesi.Programlar(ay);
if (args is ["cop"]) // gerçek çöp kutusu: kendi küçük dosyamızı atar, kutuda bulur, yalnız onu geri çıkarıp siler
{
    var ad = Path.Combine(Path.GetTempPath(), $"panel-cop-denemesi-{Guid.NewGuid():N} ğüş.txt"); File.WriteAllText(ad, "deneme");
    var oldu = false;
    var ct = new Thread(() => Araclar.CopeAt([ad], 0)); ct.SetApartmentState(ApartmentState.STA); ct.Start(); ct.Join();
    var kutu = Path.Combine(Path.GetPathRoot(ad)!, "$Recycle.Bin", System.Security.Principal.WindowsIdentity.GetCurrent().User!.Value);
    foreach (var bilgi in Directory.GetFiles(kutu, "$I*.txt"))
    {
        if (!Encoding.Unicode.GetString(File.ReadAllBytes(bilgi)).Contains(Path.GetFileName(ad))) continue;
        var asil = Path.Combine(kutu, "$R" + Path.GetFileName(bilgi)[2..]);
        oldu = !File.Exists(ad) && File.ReadAllText(asil) == "deneme";
        File.Delete(asil); File.Delete(bilgi);
    }
    Console.WriteLine(oldu ? "çöp kutusu: 1 geçti" : "KALDI: çöp kutusuna gitmedi"); return oldu ? 0 : 1;
}
if (args is ["emojiler", var emojiYolu]) // bütün emojiler tek resimde
{
    using var o = new StreamReader(typeof(MasaustuPaneli.Ekran.EmojiCizer).Assembly.GetManifestResourceStream("emojiler.txt")!);
    var liste = o.ReadToEnd().Split('\n').Where(x => x.Length > 0 && !x.StartsWith("# ")).Select(x => x.Split(' ')[0]).ToList();
    var sw = System.Diagnostics.Stopwatch.StartNew();
    using var cizer = new MasaustuPaneli.Ekran.EmojiCizer(); var r = cizer.Izgara(liste, 36, 46, 32); Console.WriteLine($"{liste.Count} emoji, {sw.ElapsedMilliseconds} ms");
    var e = new System.Windows.Media.Imaging.PngBitmapEncoder(); e.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(r)); using var d = File.Create(emojiYolu); e.Save(d); return 0;
}
if (args is ["ates", var atesYolu]) // kurdun alevi: ardışık kareler tek resimde
{
    var ct = new Thread(() =>
    {
        var kurt = new System.Windows.Media.Imaging.BitmapImage(new Uri(Path.GetFullPath("kaynak/Resimler/kurt.png")));
        var v = new System.Windows.Media.DrawingVisual();
        using (var c = v.RenderOpen())
            for (var i = 0; i < 10; i++)
                foreach (var (boy, x, y) in new[] { (290d, i % 5 * 300d, i / 5 * 300d), (80d, i * 100d, 610d) })
                {
                    c.PushTransform(new System.Windows.Media.TranslateTransform(x, y));
                    c.DrawImage(kurt, new(0, 0, boy, boy));
                    MasaustuPaneli.Ekran.GozAtesi.Ciz(c, boy, 1 + i * .066, i == 9 ? .5 : 1);
                    c.Pop();
                }
        var r = new System.Windows.Media.Imaging.RenderTargetBitmap(1500, 700, 96, 96, System.Windows.Media.PixelFormats.Pbgra32); r.Render(v);
        var e = new System.Windows.Media.Imaging.PngBitmapEncoder(); e.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(r));
        using var d = File.Create(atesYolu); e.Save(d);
    });
    ct.SetApartmentState(ApartmentState.STA); ct.Start(); ct.Join(); return 0;
}
if (args is ["onegetir"]) return EkranDenemesi.GercekOneGetir();
if (args is ["titreme"]) return EkranDenemesi.Calistir(klasor, klasor, false, true);
if (args is ["kenar"]) return EkranDenemesi.Calistir(klasor, klasor, true, true);
if (args is ["tarayici", var pr]) return EkranDenemesi.GercekTarayici(klasor, pr);
if (args is ["fare"]) return EkranDenemesi.Calistir(klasor, klasor, true);
int gecen = 0, kalan = 0;
void Bak(string ad, bool dogru) { if (dogru) gecen++; else { kalan++; Console.WriteLine("KALDI: " + ad); } }
static Win.Dikdortgen D(int a, int b, int c, int d) => new() { Sol = a, Ust = b, Sag = c, Alt = d };

var t = new Thread(() =>
{
    // Yer
    var ekran = D(0, 0, 2560, 1552);
    Bak("ortada", Yerlesim.Yer(ekran, 560, 90, .5, 0) == (1000, 0));
    Bak("soldaki ekran", Yerlesim.Yer(D(-1280, 0, 0, 720), 280, 50, 1, 1) == (-280, 670));
    Bak("dar ekran", Yerlesim.Yer(D(0, 0, 200, 40), 280, 50, .7, .7) == (0, 0));
    Bak("bozuk oran", Yerlesim.Yer(ekran, 560, 90, double.NaN, 9) == (0, 1462));
    var o = Yerlesim.Oran(ekran, D(300, 200, 860, 290));
    Bak("gidip gelme", Yerlesim.Yer(ekran, 560, 90, o.X, o.Y) == (300, 200));

    // Tam ekran
    var tam = D(0, 0, 2560, 1600);
    Bak("oyun", TamEkran.Kapliyor(tam, tam, 0x90000000));
    Bak("büyütülmüş pencere", !TamEkran.Kapliyor(D(-8, -8, 2568, 1608), tam, 0x15CF0000));
    Bak("yarım pencere", !TamEkran.Kapliyor(D(0, 0, 1280, 1600), tam, 0x90000000));

    // Ekran kartı toplamı
    Bak("kart yok", EkranKarti.EnYogun([]) == 0);
    Bak("aynı bölüm toplanır", EkranKarti.EnYogun([("pid_1_luid_0xA_phys_0_eng_0_engtype_3D", 20), ("pid_2_luid_0xA_phys_0_eng_0_engtype_3D", 15), ("pid_2_luid_0xB_phys_0_eng_0_engtype_3D", 30)]) == 35);
    Bak("100'ü geçmez", EkranKarti.EnYogun([("luid_1", 80), ("luid_1", 70)]) == 100);

    // Renk
    Bak("renk sınırları", Renkler.Yuk(64) == Renkler.Vurgu && Renkler.Yuk(65) == Renkler.Uyari && Renkler.Yuk(85) == Renkler.CokYuksek);

    // Ayarlar
    Bak("ilk açılış", Ayarlar.Oku(klasor).OranX == .5);
    new Ayarlar { OranX = .1 }.Yaz(klasor); new Ayarlar { OranX = .2 }.Yaz(klasor);
    Bak("saklanır", Ayarlar.Oku(klasor).OranX == .2);
    File.WriteAllText(Path.Combine(klasor, "ayarlar.json"), "{ bozuk");
    Bak("bozulursa öncekine döner", Ayarlar.Oku(klasor).OranX == .1);
    File.WriteAllText(Path.Combine(klasor, "ayarlar.json.onceki"), "");
    Bak("ikisi de bozuksa ilk ayar", Ayarlar.Oku(klasor).OranX == .5);

    // Panelin yeri
    var alan = D(0, 0, 2560, 1552);
    Bak("panel aşağı açılır, çubuk oynamaz", Yerlesim.PanelleYer(alan, 1600, 110 + 600, 600, false, .5, .1).Y == Yerlesim.Yer(alan, 1600, 110, .5, .1).Y);
    Bak("panel yukarı açılır, çubuk oynamaz", Yerlesim.PanelleYer(alan, 1600, 110 + 600, 600, true, .5, 1).Y + 600 == Yerlesim.Yer(alan, 1600, 110, .5, 1).Y);
    Bak("panel taşmaz", Yerlesim.PanelleYer(alan, 1600, 710, 600, false, .5, .9).Y == 1552 - 710);
    Bak("yön seçimi", Yerlesim.YukariAc(alan, D(0, 1440, 900, 1550), 600) && !Yerlesim.YukariAc(alan, D(0, 0, 900, 110), 600));

    // Renk kodu
    Bak("renk kodu yazımı", RenkKodu.Duzelt(" 3a86f0 ") == "#3A86F0" && RenkKodu.Duzelt("#fff") == "#FFFFFF");
    Bak("yanlış renk kodu", new[] { "", "#12", "#GG0000", "mavi", "#1234567", null }.All(x => RenkKodu.Duzelt(x) is null));
    foreach (var z in new[] { "#000000", "#131828", "#777777", "#808080", "#FFFFFF", "#FFFF00", "#3A86F0", "#FF0000" })
        Bak("yazı okunur " + z, RenkKodu.Karsitlik(z, RenkKodu.YaziRengi(z)) >= 4.2);

    // Kategoriler
    var (a1, a2) = (new Kategori { Ad = "A" }, new Kategori { Ad = "B" });
    List<Kategori> kl = [a1, a2];
    Kategoriler.Koy(kl, new Oge { Yol = @"C:\x\Köy.lnk", Ad = "Köy", Kopya = "k" }, a1);
    Kategoriler.Koy(kl, new Oge { Yol = @"C:\x\İlham", Ad = "İlham-1" }, a1);
    Kategoriler.Koy(kl, new Oge { Yol = @"c:\X\köy.lnk", Ad = "yeni ad" }, a2);
    Bak("aynı şey iki kez olmaz, taşınır", a1.Ogeler.Count == 1 && a2.Ogeler is [{ Ad: "Köy", Kopya: "k" }]);
    Kategoriler.Koy(kl, a2.Ogeler[0], a1, a1.Ogeler[0]);
    Bak("öne koyma", a1.Ogeler[0].Ad == "Köy" && a1.Ogeler.Count == 2 && a2.Ogeler.Count == 0);
    Kategoriler.Koy(kl, a1.Ogeler[0], a1, a1.Ogeler[0]);
    Bak("kendi üstüne bırakma", a1.Ogeler.Count == 2);
    Bak("Türkçe arama", new[] { "köy", "KOY", "ilham", "İLHAM", "ılham" }.All(x => Kategoriler.Ara(kl, x).Count == 1) && Kategoriler.Ara(kl, "yok").Count == 0);
    Bak("dıştan gelende taşıma yok", KategoriSeridi.Etki(DragDropEffects.All, false) == DragDropEffects.Copy && KategoriSeridi.Etki(DragDropEffects.Move | DragDropEffects.Link, false) == DragDropEffects.Link && KategoriSeridi.Etki(DragDropEffects.Move, false) == DragDropEffects.None);

    // Eski sürümden geçiş ve bozuk dosya
    var g = Path.Combine(klasor, "gecis"); Directory.CreateDirectory(g);
    var gy = Path.Combine(g, "ayarlar.json");
    File.WriteAllText(gy, """{"Surum":1,"Ekran":"E","OranX":0.3,"OranY":0.4,"HepUstte":false}""");
    Bak("seçili yazı tek satıra iner", SeciliYazi.Duzelt("  a\r\n\t b  ") == "a b" && SeciliYazi.Duzelt(null) == "" && SeciliYazi.Duzelt(new string('x', 900)).Length == 400);
    Bak("aranan söz komut sayılmaz", Tarayicilar.AramaSozu(@"C:\firefox.exe", "--profile x") is ["-search", "profile x"] && Tarayicilar.AramaSozu(@"C:\brave.exe", "--x y") is ["? --x y"]);
    Bak("bozuk tuş yok sayılır", KisayolTusu.Duzelt(new(99, 65)) is null && KisayolTusu.Duzelt(new(1, 0)) is null && KisayolTusu.Duzelt(new(1, 65)) is not null);
    Pencere P(string exe, string? k = null) => new(1, exe, k);
    ProgramHedefi H(string? exe, string ek = "", string? k = null) => new(exe, ek, k);
    Bak("aynı exe açık sayılır", AcikProgramlar.Uyar(H(@"C:\a\Vlc.exe"), P(@"c:\A\vlc.exe")) && !AcikProgramlar.Uyar(H(@"C:\a\vlc.exe"), P(@"C:\b\vlc.exe")));
    Bak("mağaza kimliği", AcikProgramlar.Uyar(H(null, "", "X!App"), P(@"C:\x.exe", "x!app")) && !AcikProgramlar.Uyar(H(null, "", "X!App"), P(@"C:\x.exe")));
    Bak("tarayıcı içi uygulama tarayıcı sayılmaz", !AcikProgramlar.Uyar(H(@"C:\b\brave.exe"), P(@"C:\b\brave.exe", "Brave._crx_abc")) && AcikProgramlar.Uyar(H(@"C:\b\brave.exe"), P(@"C:\b\brave.exe", "Brave")));
    Bak("--app kısayolu tarayıcı penceresine takılmaz", !AcikProgramlar.Uyar(H(@"C:\b\brave.exe", "--app=\"file:///x\""), P(@"C:\b\brave.exe", "Brave")));
    Bak("betik çalıştıran kısayol", !AcikProgramlar.Uyar(H(@"C:\Windows\System32\cmd.exe", "/c x.bat"), P(@"C:\Windows\System32\cmd.exe")));
    Bak("alt klasördeki pencere", AcikProgramlar.Uyar(H(@"C:\Steam\Steam.exe"), P(@"C:\Steam\bin\cef\steamwebhelper.exe")) && !AcikProgramlar.Uyar(H(@"C:\Steam\Steam.exe"), P(@"C:\Steam\steamapps\common\steamoyun.exe")) && AcikProgramlar.Uyar(H(@"C:\C\Apps\CapCut.exe", "--src1"), P(@"C:\C\Apps\7.1\CapCut.exe")));
    Bak("Update.exe ile açılan", AcikProgramlar.Uyar(H(@"C:\D\Update.exe", "--processStart Discord.exe"), P(@"C:\D\app-1\Discord.exe")) && !AcikProgramlar.Uyar(H(@"C:\D\Update.exe", "--processStart Discord.exe"), P(@"C:\E\Discord.exe")));
    Bak("klasör program sayılmaz", AcikProgramlar.Hedef(new Oge { Yol = @"C:\Windows" }) is null && AcikProgramlar.Hedef(new Oge { Yol = "https://example.com" }) is null && AcikProgramlar.Hedef(new Oge { Yol = @"C:\Windows\System32\notepad.exe" })?.Exe is not null);
    Acilis.Kok = @"Software\MasaustuPaneliTest-" + Guid.NewGuid().ToString("N");
    try
    {
        using var kok = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Acilis.Kok + @"\Explorer\StartupApproved\Run"); using var run = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Acilis.Kok + @"\Run"); run.SetValue("Baska", "x");
        Bak("açılış kapalı başlar", !Acilis.Acik); Acilis.Tazele(); Bak("tazelemek kendiliğinden açmaz", !Acilis.Acik);
        Bak("açılış açılır", Acilis.Ayarla(true) && Acilis.Acik && (string)run.GetValue("MasaustuPaneli")! == $"\"{Environment.ProcessPath}\"");
        kok.SetValue("MasaustuPaneli", new byte[] { 3, 0, 0, 0 }); Bak("Görev Yöneticisi'nden kapatılmışsa kapalı görünür", !Acilis.Acik); Bak("yeniden açılır", Acilis.Ayarla(true) && Acilis.Acik);
        run.SetValue("MasaustuPaneli", "\"C:\\eski\\p.exe\""); Acilis.Tazele(); Bak("taşınınca yol yenilenir", ((string)run.GetValue("MasaustuPaneli")!).Contains(Environment.ProcessPath!));
        Bak("açılış kapanır, başkası durur", Acilis.Ayarla(false) && !Acilis.Acik && (string)run.GetValue("Baska")! == "x");
    }
    finally { Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(Acilis.Kok, false); }
    Bak("tarayıcı yolu tırnaklı", Tarayicilar.YolAl("\"C:\\a b\\x.exe\" -- \"%1\"") == @"C:\a b\x.exe");
    Bak("tarayıcı yolu tırnaksız", Tarayicilar.YolAl(@"C:\a b\x.exe %1") == @"C:\a b\x.exe" && Tarayicilar.YolAl("") is null && Tarayicilar.YolAl(null) is null);
    Bak("kurulu tarayıcılar", Tarayicilar.Kurulu() is { Count: > 0 } kt && kt.All(x => File.Exists(x.Yol) && !x.Yol.Contains("iexplore")) && kt.Select(x => x.Yol.ToLower()).Distinct().Count() == kt.Count && Tarayicilar.Varsayilan(kt) is not null && Tarayicilar.Secili(@"C:\yok.exe") == Tarayicilar.Varsayilan(kt));
    const int A = KisayolTusu.Alt, C = KisayolTusu.Ctrl, W = KisayolTusu.Win, Sh = KisayolTusu.Shift;
    foreach (var (yan, tus, olur) in new[] { (0, 'B', false), (Sh, 'B', false), (C, 'C', false), (A, 'B', true), (W, 'B', true), (W, 'L', false), (0, 0x78, true), (A, 0x73, false), (A, 0x09, false), (A, 0x20, true), (C, 0x20, true), (C | Sh, 'B', true) })
        Bak($"kısayol {new KisayolTusu(yan, tus)}", new KisayolTusu(yan, tus).Sorun() is null == olur);
    Console.WriteLine("  AltGr+Q: " + new KisayolTusu(C | A, 'Q').Sorun() + " / AltGr+B: " + (new KisayolTusu(C | A, 'B').Sorun() ?? "olur") + " / ad: " + new KisayolTusu(C | A, 0xBA) + ", " + new KisayolTusu(A, 0x24));
    var ek = Path.Combine(g, "eski-renk"); Directory.CreateDirectory(ek);
    File.WriteAllText(Path.Combine(ek, "ayarlar.json"), """{"Surum":2,"Kategoriler":[{"Ad":"A","Renk":"#112233","Simge":"kod","Ogeler":[]}],"Renkler":{"Zemin":"#010203","Indirilenler":"#AABBCC","EkranResimleri":"bozuk"}}""");
    var eskiR = Ayarlar.Oku(ek);
    Bak("eski sürümün kart renkleri korunur", eskiR.Renkler is { Zemin: "#010203", Cerceve: null, IndirilenlerKarti: { Renk: "#AABBCC", Simge: "indir", Cerceve: null }, EkranKarti.Renk: "#B85CD6" } && eskiR.Kategoriler[0] is { Renk: "#112233", Simge: "kod", Cerceve: null });
    eskiR.Renkler.IndirilenlerKarti.Cerceve = "#FFFFFF"; eskiR.Yaz(ek); var yeniR = Ayarlar.Oku(ek);
    Bak("eski ayarda çerçeve görünüşü korunur", eskiR is { CerceveKalinligi: 1, Kose: 18, CizgiKalinligi: 1, KenardaYuvarlak: false } && eskiR.Renkler.Cizgi is null);
    Bak("emoji ve mesaj ilk hâli", eskiR is { EmojiTusu: { Ek: 1, Tus: 0x45 }, Mesajlar.Count: 2, SonEmojiler.Count: 0 });
    eskiR.EmojiTusu = null; eskiR.SonEmojiler.Add("❤️‍🔥"); eskiR.Mesajlar.Add(new() { Metin = "a\nb 🐺", Kisayol = new(1, 0x31) }); eskiR.Mesajlar.Add(new() { Metin = " " }); eskiR.Yaz(ek);
    Bak("emoji ve mesaj saklanır, boş mesaj atılır, kaldırılan tuş geri gelmez", Ayarlar.Oku(ek) is { EmojiTusu: null, SonEmojiler: ["❤️‍🔥"], Mesajlar: [_, _, { Metin: "a\nb 🐺", Kisayol.Tus: 0x31 }] });
    { var hepsi = MasaustuPaneli.Moduller.Emoji.Emojiler.Gruplar.SelectMany(g => g.Liste).ToList(); string Ilki(string s) => MasaustuPaneli.Moduller.Emoji.Emojiler.Ara(s).FirstOrDefault() ?? "";
      Bak("emoji listesi: 9 grup, tekrar yok, hepsinin adı var", MasaustuPaneli.Moduller.Emoji.Emojiler.Gruplar.Count == 9 && hepsi.Count == hepsi.Distinct().Count() && hepsi.All(x => MasaustuPaneli.Moduller.Emoji.Emojiler.Ad(x).Length > 1));
      Bak("emoji araması", (Ilki("ateş"), Ilki("ates"), Ilki("kurt"), Ilki("kırmızı kalp"), Ilki("çay"), Ilki("GÜL"), Ilki("alkis")) == ("🔥", "🔥", "🐺", "❤️", "🍵", "🌹", "👏") && Ilki("zzzq") == "" && Ilki("  ") == ""); }
    Bak("yeni biçim saklanır", yeniR.Renkler.IndirilenlerKarti is { Renk: "#AABBCC", Cerceve: "#FFFFFF" } && !File.ReadAllText(Path.Combine(ek, "ayarlar.json")).Contains("\"Indirilenler\""));
    var simgeler = MasaustuPaneli.Ekran.SimgeListesi.Hepsi.SelectMany(x => x.Simgeler).ToList();
    Bak($"bütün simgeler var ({simgeler.Count})", simgeler.All(x => MasaustuPaneli.Ekran.Simgeler.Var(x.Kod)) && simgeler.Select(x => x.Kod).Distinct().Count() == simgeler.Count);
    var y1 = Ayarlar.Oku(g);
    Bak("0.1 ayarı korunur", y1 is { OranX: .3, HepUstte: false, Surum: 2 } && y1.Kategoriler.Count == 8);
    y1.Kategoriler[0].Ogeler.Add(new Oge { Ad = "Çığ ş", Yol = @"E:\boşluklu klasör\ığüşöç" }); y1.Kategoriler.RemoveAt(7); y1.Yaz(g);
    var y2 = Ayarlar.Oku(g);
    Bak("kategoriler saklanır", y2.Kategoriler.Count == 7 && y2.Kategoriler[0].Ogeler[0].Yol == @"E:\boşluklu klasör\ığüşöç");
    y2.Kategoriler.Clear(); y2.Yaz(g);
    Bak("hepsi silinirse geri gelmez", Ayarlar.Oku(g).Kategoriler.Count == 0);
    File.WriteAllText(gy, """{"Kategoriler":[null,{"Ad":null,"Renk":"mor","Ogeler":[null,{"Yol":""},{"Yol":"C:\\Windows"}]}],"Renkler":{"Zemin":"x"}}""");
    var y3 = Ayarlar.Oku(g);
    Bak("anlamsız yerler düzelir", y3.Kategoriler is [{ Ogeler: [{ Ad: "Windows" }] }] && y3.Renkler.Zemin == "#131828" && RenkKodu.Duzelt(y3.Kategoriler[0].Renk) is not null);
    File.WriteAllText(gy, "{ bozuk"); Ayarlar.Oku(g);
    Bak("bozuk dosyanın kopyası kalır", Directory.GetFiles(g, "okunamayan-*").Length == 1);
    var bs = Path.Combine(klasor, "bas"); Directory.CreateDirectory(bs);
    File.WriteAllText(Path.Combine(bs, "baslangic.json"), """[{"Ad":"Tek","Renk":"#123456","Simge":"kutu","Ogeler":[]}]""");
    Bak("hazır liste bir kez alınır ve saklanır", Ayarlar.Oku(bs).Kategoriler is [{ Ad: "Tek" }] && File.Exists(Path.Combine(bs, "ayarlar.json")));

    // Windows işleri
    var dis = Path.Combine(klasor, "boşluklu klasör ığüşöç"); Directory.CreateDirectory(dis);
    var kis = Path.Combine(dis, "Not Defterim.url"); File.WriteAllText(kis, "[InternetShortcut]\nURL=https://example.com/");
    var ok = Kabuk.Yap(kis);
    Kabuk.KopyaAl(ok, klasor);
    Bak("kısayol adı", ok.Ad == "Not Defterim" && Kabuk.AdBul(dis) == "boşluklu klasör ığüşöç" && Kabuk.AdBul(@"C:\") == @"C:\");
    Bak("kendisi varken o açılır", Kabuk.AcilacakYol(ok) == kis);
    File.Delete(kis);
    Bak("silinince kopyası açılır", Kabuk.AcilacakYol(ok) == ok.Kopya && ok.Kopya is not null);
    string? cope = null; Kabuk.KopyaCope = y => { cope = y; File.Delete(y); };
    Kabuk.KopyaSil(ok, klasor);
    Bak("aslı olmayan son kopya çöpe kendi adıyla gider", Path.GetFileName(cope) == "Not Defterim.url" && ok.Kopya is null);
    File.WriteAllText(kis, "[InternetShortcut]\nURL=https://example.com/"); var ok2 = Kabuk.Yap(kis); cope = null;
    Bak("kopya alınınca evet döner", Kabuk.KopyaAl(ok2, klasor) && File.Exists(ok2.Kopya)); var k2 = ok2.Kopya!; Kabuk.KopyaSil(ok2, klasor);
    Bak("aslı duruyorsa çöp kirlenmez, aslına dokunulmaz", cope is null && !File.Exists(k2) && File.Exists(kis)); File.Delete(kis);
    using (new FileStream(Path.Combine(klasor, "kilit.txt"), FileMode.Create, FileAccess.Write, FileShare.None)) Bak("kilitli dosyaya yazılamayınca hayır döner", !GuvenliDosya.Yaz(Path.Combine(klasor, "kilit.txt"), [1]));
    Bak("yazınca bir önceki kalır", GuvenliDosya.Yaz(Path.Combine(klasor, "kilit.txt"), [1]) && GuvenliDosya.Yaz(Path.Combine(klasor, "kilit.txt"), [2]) && File.ReadAllBytes(Path.Combine(klasor, "kilit.txt.onceki")) is [1]);
    var saydam = System.Windows.Media.Imaging.BitmapSource.Create(1, 1, 96, 96, System.Windows.Media.PixelFormats.Bgra32, null, new byte[] { 9, 8, 7, 0 }, 4);
    Bak("saydamlığı boş resim görünür olur", Resimlerim.Gorunur(saydam).Format == System.Windows.Media.PixelFormats.Bgr32);
    Bak("raftan panoya yalnız herkesin okuyacağı konur", !MasaustuPaneli.Moduller.Raf.RafSeridi.Veri([Kabuk.Yap(@"C:\Windows\notepad.exe")], true).GetFormats().Any(x => x.StartsWith("MasaustuPaneli")));
    Bak("ikisi de yoksa söyler", Kabuk.AcilacakYol(ok) is null && Kabuk.Ac(ok)!.Contains("yerinde yok"));
    var baska = Path.Combine(dis, "dokunma.txt"); File.WriteAllText(baska, "x");
    Kabuk.KopyaSil(new Oge { Kopya = baska }, klasor);
    Bak("başka dosya silinmez", File.Exists(baska));
    var prog = Kabuk.KuruluProgramlar();
    Console.WriteLine($"  kurulu program: {prog.Count}, masaüstü: {Kabuk.Masaustundekiler().Count}");
    Bak("programlar bulunur", prog.Count > 10 && prog.All(x => Kabuk.Uygulama(x.Yol)) && Kabuk.AcilacakYol(prog[0]) is not null);
    Bak("program simgesi", prog.Take(12).Count(x => Kabuk.Simge(x.Yol, 96) is { En: > 0 }) >= 10);
    Bak("olmayan program", Kabuk.AcilacakYol(new Oge { Yol = Kabuk.UygulamaOnEki + "yok.boyle!App" }) is null);
    Bak("dosya verisi", Kabuk.VeridenOku(new DataObject(DataFormats.FileDrop, new[] { dis, baska })).Count == 2);
    Bak("adres verisi", Kabuk.VeridenOku(new DataObject(DataFormats.UnicodeText, "https://www.example.com/a")) is [{ Ad: "example.com" }]);
    Bak("düz yazı alınmaz", Kabuk.VeridenOku(new DataObject(DataFormats.UnicodeText, "selam")).Count == 0);

    // Son dosyalar
    var ind = Path.Combine(klasor, "ind"); SonDosyalar.DenemeYeri[DosyaYeri.Indirilenler] = ind;
    Bak("klasör yoksa boş liste", SonDosyalar.Listele(DosyaYeri.Indirilenler).Count == 0);
    Directory.CreateDirectory(ind);
    Bak("boş klasör", SonDosyalar.Listele(DosyaYeri.Indirilenler).Count == 0);
    void Dosya(string ad, int once, int boy = 10) { var y = Path.Combine(ind, ad); File.WriteAllBytes(y, new byte[boy]); File.SetCreationTime(y, DateTime.Now.AddMinutes(-once)); File.SetLastWriteTime(y, DateTime.Now.AddMinutes(-once)); }
    Dosya("eski.pdf", 90); Dosya("yeni ğüş.zip", 5); Dosya("film.mp4.crdownload", 1); Dosya("gizli.ini", 0); File.SetAttributes(Path.Combine(ind, "gizli.ini"), FileAttributes.Hidden);
    Dosya("arsivden.txt", 3); File.SetLastWriteTime(Path.Combine(ind, "arsivden.txt"), new DateTime(2001, 1, 1));
    Directory.CreateDirectory(Path.Combine(ind, "klasör"));
    var sl = SonDosyalar.Listele(DosyaYeri.Indirilenler);
    Bak("en yeni başta, gizli yok", sl.Select(x => x.Ad).SequenceEqual(["klasör", "film.mp4", "arsivden.txt", "yeni ğüş.zip", "eski.pdf"]));
    Bak("inen dosya bilinir", sl[1].Iniyor && !sl[2].Iniyor && sl[0].Klasor);
    var er = Path.Combine(klasor, "er"); Directory.CreateDirectory(er); SonDosyalar.DenemeYeri[DosyaYeri.EkranResimleri] = er;
    File.WriteAllText(Path.Combine(er, "a.png"), "x"); File.WriteAllText(Path.Combine(er, "b.txt"), "x");
    Bak("yalnız resimler", SonDosyalar.Listele(DosyaYeri.EkranResimleri) is [{ Ad: "a.png" }]);
    var sm = new DateTime(2026, 12, 25, 14, 30, 0);
    Bak("zaman yazısı", SonDosyalar.ZamanYazisi(sm.AddSeconds(-20), sm) == "Az önce" && SonDosyalar.ZamanYazisi(sm.AddMinutes(-8), sm) == "8 dk önce" && SonDosyalar.ZamanYazisi(sm.AddHours(-3), sm) == "Bugün 11.30"
        && SonDosyalar.ZamanYazisi(sm.AddDays(-1), sm) == "Dün 14.30" && SonDosyalar.ZamanYazisi(new(2026, 11, 3, 9, 5, 0), sm) == "3 Kasım 09.05" && SonDosyalar.ZamanYazisi(new(2025, 5, 1), sm) == "1 Mayıs 2025" && SonDosyalar.ZamanYazisi(sm.AddMinutes(5), sm) == "Az önce");
    Bak("boyut yazısı", SonDosyalar.BoyutYazisi(500) == "500 bayt" && SonDosyalar.BoyutYazisi(1258291) == "1,2 MB" && SonDosyalar.BoyutYazisi(3L << 30) == "3 GB");
    SonDosyalar.DenemeYeri.Clear();
    Bak("gerçek klasörler Windows'tan", Directory.Exists(SonDosyalar.Klasor(DosyaYeri.Indirilenler)) && Directory.Exists(SonDosyalar.Klasor(DosyaYeri.EkranResimleri)));
    Console.WriteLine($"  ekran resmi: {SonDosyalar.Listele(DosyaYeri.EkranResimleri).Count}");

    // Kenarda bekleme
    var (e1, e2) = (D(0, 0, 2560, 1600), D(2560, 0, 4480, 1080));
    bool Kn(string k, Win.Dikdortgen e, Win.Dikdortgen c, int x, int y) => Yerlesim.KenardaMi(k, e, c, x, y, 4, 18, 200, [e1, e2]);
    var cu = D(1200, 1, 1850, 112);
    Bak("üst kenarda", Kn("Ust", e1, cu, 1500, 0) && !Kn("Ust", e1, cu, 1500, 30));
    Bak("hizası dışında çıkmaz", !Kn("Ust", e1, cu, 2500, 0) && !Kn("Ust", e1, cu, 100, 0));
    Bak("görev çubuğunun altındaki kenar", Kn("Alt", e1, D(1200, 1420, 1850, 1528), 1500, 1599));
    Bak("öbür ekranla bitişik kenar geniş tutulur", Kn("Sag", e1, D(2460, 400, 2560, 900), 2545, 600) && !Kn("Sag", e2, D(4380, 300, 4480, 800), 4465, 500) && Kn("Sag", e2, D(4380, 300, 4480, 800), 4479, 500));
    Bak("öbür ekrandayken çıkmaz", !Kn("Ust", e1, cu, 2600, 0));
    Bak("en yakın kenar", Yerlesim.EnYakinKenar(e1, cu) == "Ust" && Yerlesim.EnYakinKenar(e1, D(0, 400, 100, 900)) == "Sol");

    // Araçlar
    var sg = Araclar.SimgelerGorunuyor;
    Console.WriteLine($"  masaüstü simgeleri görünüyor: {sg}");
    if (sg is not null)
    {
        Araclar.SimgeleriDegistir(); Thread.Sleep(400); var sg2 = Araclar.SimgelerGorunuyor;
        Araclar.SimgeleriDegistir(); Thread.Sleep(400);
        Bak("masaüstü simgeleri gizlenir ve geri gelir", sg2 == !sg && Araclar.SimgelerGorunuyor == sg);
    }
    Bak("not yokken boş", HizliNot.Oku(klasor) == "");

    // Gerçek okuma
    foreach (YuzdeModulu m in new YuzdeModulu[] { new Islemci(), new Bellek(), new EkranKarti() })
    {
        m.Oku(); Thread.Sleep(1100);
        var (y, a) = m.Oku();
        Console.WriteLine("  " + a);
        Bak(m.Ad + " okunur", y is >= 0 and <= 100);
        m.Dispose();
    }

    // Bozulan modül yalnız kendini kapatır
    SynchronizationContext.SetSynchronizationContext(null);
    var bozuk = new Sahte(true); var saglam = new Sahte(false);
    using var liste = new ModulListesi([bozuk, saglam]);
    for (var i = 0; i < 5; i++) liste.Yenile().GetAwaiter().GetResult();
    Bak("bozuk modül 3 hatada durur", bozuk.Sayi == 3);
    Bak("sağlam modül sürer", saglam.Sayi == 5);
});
t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join();
Directory.Delete(klasor, true);
Console.WriteLine($"{gecen} geçti, {kalan} kaldı");
return kalan;

sealed class Sahte(bool bozuk) : IModul
{
    public int Sayi;
    public string Ad => "sahte";
    public FrameworkElement CubukGorunusu { get; } = null!;
    public void Olc() { Sayi++; if (bozuk) throw new InvalidOperationException("deneme"); }
    public void Goster() { }
    public void Dispose() { }
}
