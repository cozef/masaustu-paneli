using System.Collections.Concurrent;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace MasaustuPaneli.Cekirdek;

/// <summary>Ekrandaki bir program penceresi. Kimlik: Windows'un görev çubuğunda pencereleri ayırmak için kullandığı ad.</summary>
internal sealed record Pencere(nint No, string Exe, string? Kimlik);

/// <summary>Paneldeki bir programın gerçekte neyi açtığı.</summary>
internal sealed record ProgramHedefi(string? Exe, string Ek, string? Kimlik);

/// <summary>Paneldeki programın penceresi açık mı, açıksa hangisi? Pencerelerin içine bakılmaz.</summary>
internal static class AcikProgramlar
{
    delegate bool Gezici(nint p, nint veri);
    [StructLayout(LayoutKind.Sequential)] struct Anahtar { public Guid Tur; public int No; }
    [StructLayout(LayoutKind.Explicit, Size = 24)] struct Deger { [FieldOffset(0)] public ushort Tur; [FieldOffset(8)] public nint Isaretci; }

    [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPropertyStore { void GetCount(out uint n); void GetAt(uint i, out Anahtar a); [PreserveSig] int GetValue(ref Anahtar a, out Deger d); }

    [DllImport("user32.dll")] static extern bool EnumWindows(Gezici g, nint veri);
    [DllImport("user32.dll")] static extern nint GetWindow(nint p, uint yon);
    [DllImport("user32.dll")] static extern int GetWindowTextLengthW(nint p);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint p, out int surec);
    [DllImport("user32.dll")] static extern bool IsIconic(nint p);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(nint p, int nasil);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(nint p, int ne, out int deger, int boy);
    [DllImport("shell32.dll")] static extern int SHGetPropertyStoreForWindow(nint p, ref Guid tur, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore? s);
    [DllImport("ole32.dll")] static extern int PropVariantClear(ref Deger d);
    [DllImport("kernel32.dll")] static extern nint OpenProcess(uint yetki, bool aktar, int surec);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(nint n);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageNameW(nint surec, int bicim, StringBuilder yol, ref int boy);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetApplicationUserModelId(nint surec, ref int boy, StringBuilder ad);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHGetKnownFolderPath(ref Guid k, uint b, nint kim, out nint yol);

    static readonly ConcurrentDictionary<string, ProgramHedefi?> hedefler = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Testler değiştirebilir. Öndeki pencere en başta gelir.</summary>
    public static Func<List<Pencere>> Pencereler { get; set; } = Tara;
    public static Action<nint> OneGetir { get; set; } = p => { if (IsIconic(p)) ShowWindowAsync(p, 9); Win.SetForegroundWindow(p); };

    /// <summary>Görev çubuğunda görünen pencereler.</summary>
    static List<Pencere> Tara()
    {
        var liste = new List<Pencere>();
        EnumWindows((p, _) =>
        {
            var ek = (long)Win.GetWindowLongPtr(p, -20);
            if (!Win.IsWindowVisible(p) || (ek & 0x80) != 0 || GetWindow(p, 4) != 0 && (ek & 0x40000) == 0 || GetWindowTextLengthW(p) == 0) return true;
            if (DwmGetWindowAttribute(p, 14, out var gizli, 4) == 0 && gizli != 0) return true; // uyuyan mağaza uygulaması veya başka masaüstü
            GetWindowThreadProcessId(p, out var surec);
            if (surec == Environment.ProcessId) return true;
            var (exe, kimlik) = Surec(surec);
            liste.Add(new(p, exe, Kimlik(p) ?? kimlik));
            return true;
        }, 0);
        return liste;
    }

    static (string Exe, string? Kimlik) Surec(int no)
    {
        var s = OpenProcess(0x1000, false, no); // yalnız adını sorma yetkisi
        if (s == 0) return ("", null);
        var (yol, boy) = (new StringBuilder(1024), 1024);
        var oldu = QueryFullProcessImageNameW(s, 0, yol, ref boy);
        var (kimlik, n) = (new StringBuilder(256), 256);
        var magaza = GetApplicationUserModelId(s, ref n, kimlik) == 0; // yalnız mağaza uygulamalarında var
        CloseHandle(s);
        return (oldu ? yol.ToString() : "", magaza ? kimlik.ToString() : null);
    }

    static string? Kimlik(nint p)
    {
        var tur = typeof(IPropertyStore).GUID;
        if (SHGetPropertyStoreForWindow(p, ref tur, out var s) != 0 || s is null) return null;
        try
        {
            var a = new Anahtar { Tur = new("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), No = 5 };
            if (s.GetValue(ref a, out var d) != 0) return null;
            var ad = d.Tur == 31 ? Marshal.PtrToStringUni(d.Isaretci) : null;
            PropVariantClear(ref d);
            return ad;
        }
        finally { Marshal.ReleaseComObject(s); }
    }

    /// <summary>Klasör, belge ve internet adresinde boş döner.</summary>
    public static ProgramHedefi? Hedef(Oge o)
    {
        if (hedefler.TryGetValue(o.Yol, out var h)) return h;
        if (Kabuk.AcilacakYol(o) is not { } yol) return null; // sonra yerine gelebilir, akılda tutulmaz
        return hedefler[o.Yol] = Kabuk.Internet(yol) || Directory.Exists(yol) ? null : HedefBul(yol);
    }

    static ProgramHedefi? HedefBul(string yol)
    {
        if (yol.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return new(GercekYol(yol), "", null);
        if (!Kabuk.Uygulama(yol) && !yol.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) return null;
        var h = Kabuk.KisayolHedefi(yol);
        var exe = KlasorKodunuCoz(h.Exe);
        // Mağaza uygulamasının kısayolunda dosya yerine uygulamanın kimliği yazar.
        var kimlik = h.Kimlik ?? (Kabuk.Uygulama(yol) ? yol[Kabuk.UygulamaOnEki.Length..] : exe is not null && !exe.Contains('\\') && !exe.Contains(':') ? exe : null);
        exe = exe?.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) == true && exe.Contains('\\') ? GercekYol(exe) : null;
        if (exe is null && kimlik is not null && !kimlik.Contains('!') && !Kabuk.Uygulama(yol)) exe = HedefBul(Kabuk.UygulamaOnEki + kimlik)?.Exe; // mağazadan olmayan, kimliğiyle açılan program
        return exe is null && kimlik is null ? null : new(exe, h.Ek, kimlik);
    }

    /// <summary>"{6D80…}\7-Zip\7zFM.exe" → "C:\Program Files\7-Zip\7zFM.exe"</summary>
    static string? KlasorKodunuCoz(string? yol)
    {
        if (yol is not ['{', ..] || yol.IndexOf('}') is not (> 0 and var son) || !Guid.TryParse(yol[..(son + 1)], out var k) || SHGetKnownFolderPath(ref k, 0, 0, out var p) != 0) return yol;
        var kok = Marshal.PtrToStringUni(p);
        Marshal.FreeCoTaskMem(p);
        return kok + yol[(son + 1)..];
    }

    static string GercekYol(string yol)
    {
        try
        {
            if (File.ResolveLinkTarget(yol, true) is { } g) return g.FullName;
            // Firefox masaüstüne kısayol yerine küçük bir başlatıcı program koyar.
            if (File.Exists(yol) && System.Diagnostics.FileVersionInfo.GetVersionInfo(yol).OriginalFilename == "desktop-launcher.exe")
            {
                var f = Tarayicilar.Kurulu().FindAll(t => Tarayicilar.FirefoxMu(t.Yol));
                return (f.Find(t => Path.GetFileName(Path.GetDirectoryName(t.Yol)) == Path.GetFileNameWithoutExtension(yol)) ?? f.FirstOrDefault())?.Yol ?? yol;
            }
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { }
        return yol;
    }

    // Bunlar başka şeyleri çalıştırır; yalnız exe'ye bakılırsa ilgisiz pencere bizim programımız sanılır.
    static readonly string[] tasiyici = ["cmd", "powershell", "pwsh", "wscript", "cscript", "mshta", "explorer", "python", "pythonw", "node", "java", "javaw", "rundll32", "wt", "msiexec"];

    public static bool Uyar(ProgramHedefi h, Pencere w)
    {
        if (h.Kimlik is not null && string.Equals(h.Kimlik, w.Kimlik, StringComparison.OrdinalIgnoreCase)) return true;
        if (h.Exe is null || w.Exe.Length == 0 || w.Kimlik?.Contains("_crx_", StringComparison.OrdinalIgnoreCase) == true) return false; // _crx_: tarayıcının içindeki ayrı uygulama
        var klasor = Path.GetDirectoryName(h.Exe) + "\\";
        var (ad, wad) = (Path.GetFileNameWithoutExtension(h.Exe), Path.GetFileNameWithoutExtension(w.Exe));
        if (h.Ek.Length > 0)
        {
            var parca = h.Ek.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var i = Array.FindIndex(parca, p => p.Equals("--processStart", StringComparison.OrdinalIgnoreCase)); // Update.exe ile açılan programlar
            if (i >= 0 && i + 1 < parca.Length) return w.Exe.StartsWith(klasor, StringComparison.OrdinalIgnoreCase) && Path.GetFileName(w.Exe).Equals(parca[i + 1].Trim('"'), StringComparison.OrdinalIgnoreCase);
            if (tasiyici.Contains(ad, StringComparer.OrdinalIgnoreCase) || h.Ek.Contains("--app", StringComparison.OrdinalIgnoreCase) || h.Ek.Contains("--profile", StringComparison.OrdinalIgnoreCase)) return false;
        }
        if (string.Equals(h.Exe, w.Exe, StringComparison.OrdinalIgnoreCase)) return true;
        // Penceresini alt klasördeki kardeşi açanlar: Steam → steamwebhelper, sürüm klasörlü programlar
        return ad.Length >= 4 && w.Exe.StartsWith(klasor, StringComparison.OrdinalIgnoreCase) && wad.StartsWith(ad, StringComparison.OrdinalIgnoreCase) && !w.Exe.Contains("\\steamapps\\", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Programın pencereleri; en son kullanılan başta.</summary>
    public static List<Pencere> Bul(Oge o, List<Pencere>? hepsi = null) => Hedef(o) is { } h ? (hepsi ?? Pencereler()).FindAll(w => Uyar(h, w)) : [];

    /// <summary>Açıksa öne getirir. Zaten öndeyse sıradaki penceresine geçer. Açık değilse hayır döner.</summary>
    public static bool OneAl(Oge o)
    {
        var liste = Bul(o);
        if (liste.Count == 0) return false;
        OneGetir(liste[0].No == Win.GetForegroundWindow() ? liste[^1].No : liste[0].No);
        return true;
    }
}
