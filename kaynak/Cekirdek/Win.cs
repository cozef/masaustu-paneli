using System.Runtime.InteropServices;
using System.Text;

namespace MasaustuPaneli.Cekirdek;

/// <summary>Windows'un kendi işlevleri. Birden çok yerde kullanılanlar burada toplanır.</summary>
internal static class Win
{
    [StructLayout(LayoutKind.Sequential)]
    public struct Dikdortgen
    {
        public int Sol, Ust, Sag, Alt;
        public readonly int En => Sag - Sol;
        public readonly int Boy => Alt - Ust;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct EkranBilgisi
    {
        public int Boyut;
        public Dikdortgen Tamami, Calisma;
        public uint Bayrak;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Ad;
        public readonly bool Ana => (Bayrak & 1) != 0;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct BellekDurumu
    {
        public uint Uzunluk, Yuzde;
        public ulong Toplam, Bos, SayfaToplam, SayfaBos, SanalToplam, SanalBos, EkBos;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PencereYeri { public nint Pencere, Sonra; public int X, Y, En, Boy; public uint Bayrak; }

    [StructLayout(LayoutKind.Sequential)]
    struct RenkSecme { public int Boyut; public nint Sahip, Modul; public int Renk; public nint Ozel; public int Bayrak; public nint Veri, Kanca, Sablon; }
    [DllImport("comdlg32.dll", EntryPoint = "ChooseColorW")] static extern bool ChooseColor(ref RenkSecme r);
    static readonly int[] ozelRenkler = [.. Enumerable.Repeat(0xFFFFFF, 16)];

    /// <summary>Windows'un renk seçme penceresi. Vazgeçilirse boş döner.</summary>
    public static string? RenkSec(nint sahip, string kod)
    {
        var (r, g, b) = RenkKodu.Coz(kod);
        var ozel = GCHandle.Alloc(ozelRenkler, GCHandleType.Pinned);
        try
        {
            var s = new RenkSecme { Boyut = Marshal.SizeOf<RenkSecme>(), Sahip = sahip, Renk = r | g << 8 | b << 16, Ozel = ozel.AddrOfPinnedObject(), Bayrak = 3 };
            return ChooseColor(ref s) ? $"#{s.Renk & 255:X2}{s.Renk >> 8 & 255:X2}{s.Renk >> 16 & 255:X2}" : null;
        }
        finally { ozel.Free(); }
    }

    public delegate bool EkranGezici(nint ekran, nint hdc, nint alan, nint veri);
    public delegate void OlayIsleyici(nint kanca, uint olay, nint pencere, int nesne, int cocuk, uint is_, uint zaman);

    [DllImport("kernel32.dll")] public static extern bool GetSystemTimes(out long bos, out long cekirdek, out long kullanici);
    [DllImport("kernel32.dll")] public static extern bool GlobalMemoryStatusEx(ref BellekDurumu d);
    [DllImport("user32.dll")] public static extern bool EnumDisplayMonitors(nint hdc, nint alan, EkranGezici g, nint veri);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetMonitorInfoW")] public static extern bool GetMonitorInfo(nint ekran, ref EkranBilgisi b);
    [DllImport("user32.dll")] public static extern nint MonitorFromWindow(nint pencere, uint bayrak);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(nint pencere, out Dikdortgen d);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(nint pencere, nint sonra, int x, int y, int en, int boy, uint bayrak);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] public static extern nint GetWindowLongPtr(nint pencere, int sira);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] public static extern nint SetWindowLongPtr(nint pencere, int sira, nint deger);
    [DllImport("user32.dll")] public static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int tus);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out Nokta n);
    [StructLayout(LayoutKind.Sequential)] public struct Nokta { public int X, Y; }
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(nint pencere);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(nint pencere);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassNameW(nint pencere, StringBuilder ad, int uzunluk);
    [DllImport("user32.dll")] public static extern nint SetWinEventHook(uint ilk, uint son, nint modul, OlayIsleyici i, uint surec, uint is_, uint bayrak);
    [DllImport("user32.dll")] public static extern bool UnhookWinEvent(nint kanca);

    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(nint pencere, out int surec);
    [DllImport("shell32.dll")] static extern int SHGetKnownFolderPath(in Guid kimlik, uint bayrak, nint kullanici, out nint yol);

    /// <summary>Windows'un bildiği klasörün yeri; yoksa boş.</summary>
    public static string? BilinenKlasor(Guid kimlik, uint bayrak = 0)
    {
        var sonuc = SHGetKnownFolderPath(kimlik, bayrak, 0, out var p);
        try { return sonuc == 0 ? Marshal.PtrToStringUni(p) : null; }
        finally { Marshal.FreeCoTaskMem(p); }
    }

    public const uint YerDegistirme = 0x0002, BoyDegistirme = 0x0001, SiraDegistirme = 0x0004, Etkinlestirme = 0x0010;

    public static string SinifAdi(nint pencere)
    {
        var s = new StringBuilder(128);
        GetClassNameW(pencere, s, s.Capacity);
        return s.ToString();
    }

    public static EkranBilgisi? Ekran(nint ekran)
    {
        var b = new EkranBilgisi { Boyut = Marshal.SizeOf<EkranBilgisi>() };
        return GetMonitorInfo(ekran, ref b) ? b : null;
    }

    /// <summary>Kullanıcının tanıyacağı ad: "1. ekran, soldaki (ana)".</summary>
    public static string EkranAdi(List<EkranBilgisi> hepsi, EkranBilgisi e)
    {
        var sira = hepsi.OrderBy(x => x.Tamami.Sol).ThenBy(x => x.Tamami.Ust).ToList();
        var yer = sira.Count != 2 || sira[0].Tamami.Sag > sira[1].Tamami.Sol ? "" : sira[0].Ad == e.Ad ? ", soldaki" : ", sağdaki";
        return $"{sira.FindIndex(x => x.Ad == e.Ad) + 1}. ekran{yer}{(e.Ana ? " (ana)" : "")}";
    }

    public static List<EkranBilgisi> Ekranlar()
    {
        var liste = new List<EkranBilgisi>();
        EnumDisplayMonitors(0, 0, (e, _, _, _) => { if (Ekran(e) is { } b) liste.Add(b); return true; }, 0);
        return liste;
    }
}
