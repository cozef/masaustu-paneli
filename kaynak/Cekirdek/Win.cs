using System.Runtime.InteropServices;
using System.Text;

namespace MasaustuPaneli.Cekirdek;

/// <summary>Windows'un kendi işlevleri. Hepsi burada toplanır.</summary>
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
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(nint pencere);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassNameW(nint pencere, StringBuilder ad, int uzunluk);
    [DllImport("user32.dll")] public static extern nint SetWinEventHook(uint ilk, uint son, nint modul, OlayIsleyici i, uint surec, uint is_, uint bayrak);
    [DllImport("user32.dll")] public static extern bool UnhookWinEvent(nint kanca);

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

    public static List<EkranBilgisi> Ekranlar()
    {
        var liste = new List<EkranBilgisi>();
        EnumDisplayMonitors(0, 0, (e, _, _, _) => { if (Ekran(e) is { } b) liste.Add(b); return true; }, 0);
        return liste;
    }
}
