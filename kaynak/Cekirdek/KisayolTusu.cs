using System.Runtime.InteropServices;
using System.Text;

namespace MasaustuPaneli.Cekirdek;

/// <summary>Her yerden çalışan tuş birleşimi. Ek: Alt 1, Ctrl 2, Shift 4, Win 8. Tus: Windows tuş kodu.</summary>
internal sealed record KisayolTusu(int Ek, int Tus)
{
    public const int Alt = 1, Ctrl = 2, Shift = 4, Win = 8;

    [DllImport("user32.dll", SetLastError = true)] static extern bool RegisterHotKey(nint p, int kimlik, uint ek, uint tus);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(nint p, int kimlik);
    [DllImport("user32.dll")] static extern uint MapVirtualKeyW(uint kod, uint tur);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetKeyNameTextW(int l, StringBuilder ad, int boy);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int ToUnicodeEx(uint tus, uint tarama, byte[] durum, StringBuilder yazi, int boy, uint bayrak, nint duzen);
    [DllImport("user32.dll")] static extern nint GetKeyboardLayout(uint is_);

    /// <summary>Başka bir program aynı tuşu almışsa hayır döner.</summary>
    public bool Kur(nint pencere, int kimlik) => RegisterHotKey(pencere, kimlik, (uint)Ek | 0x4000, (uint)Tus); // 0x4000: basılı tutunca tekrarlamaz
    public static void Kaldir(nint pencere, int kimlik) => UnregisterHotKey(pencere, kimlik);

    /// <summary>F1-F24, ses ve internet tuşları, Pause, Scroll Lock: yazı yazmaz, tek başına kısayol olabilir.</summary>
    static bool TekBasina(int t) => t is >= 0x70 and <= 0x87 or >= 0xA6 and <= 0xB7 or 0x13 or 0x91;

    /// <summary>Dosyada elle bozulmuş tuş yok sayılır.</summary>
    public static KisayolTusu? Duzelt(KisayolTusu? t) => t is { Tus: > 0 and <= 254, Ek: >= 0 and <= 15 } ? t : null;

    /// <summary>Uygun değilse kullanıcıya söylenecek sebep.</summary>
    public string? Sorun()
    {
        if (Ek == 0 && !TekBasina(Tus)) return "Bu tuş tek başına olmaz, yazı yazarken de çalışırdı. Yanına Alt veya Win ekle. F9 gibi tuşlar tek başına olur.";
        if (Ek == Shift && !TekBasina(Tus)) return "Shift yetmez, büyük harf yazarken de çalışırdı. Alt veya Win ekle.";
        if (Ek == Ctrl && Tus is >= 0x30 and <= 0x5A) return "Ctrl ile tek harf olmaz, kopyala yapıştır gibi kısayollar bozulurdu. Alt veya Win ekle.";
        if ((Ek & Alt) != 0 && Tus is 0x09 or 0x73 or 0x1B && Ek is Alt or Alt + Shift or Alt + Ctrl) return "Bu tuşlar Windows'un kendisine ait. Başka bir şey dene.";
        if (Ek == Win && Tus is 0x4C or 0x44 or 0x45 or 0x52 or 0x56 or 0x53 or 0x48 or 0x49 or 0x09) return "Bu tuşlar Windows'un kendisine ait. Başka bir şey dene.";
        if ((Ek & (Ctrl | Alt)) == (Ctrl | Alt) && AltGrYazisi() is { } y) return $"Bu tuşlar klavyende {y} yazıyor, onu yazamaz olurdun. Başka bir şey dene.";
        return null;
    }

    /// <summary>Türkçe klavyede Ctrl+Alt, AltGr demektir: AltGr+Q ile @ yazılır.</summary>
    string? AltGrYazisi()
    {
        var durum = new byte[256];
        foreach (var t in new[] { 0x11, 0x12, 0xA2, 0xA5 }) durum[t] = 0x80;
        if ((Ek & Shift) != 0) durum[0x10] = durum[0xA0] = 0x80;
        var s = new StringBuilder(8);
        var n = ToUnicodeEx((uint)Tus, MapVirtualKeyW((uint)Tus, 0), durum, s, s.Capacity, 4, GetKeyboardLayout(0)); // 4: klavyenin durumunu bozmaz
        return n < 0 ? "bir işaret" : n > 0 && s.Length > 0 && !char.IsControl(s[0]) && !char.IsWhiteSpace(s[0]) ? $"\"{s.ToString(0, Math.Min(n, s.Length))}\"" : null;
    }

    public override string ToString()
    {
        var s = "";
        if ((Ek & Ctrl) != 0) s += "Ctrl + ";
        if ((Ek & Alt) != 0) s += "Alt + ";
        if ((Ek & Shift) != 0) s += "Shift + ";
        if ((Ek & Win) != 0) s += "Win + ";
        return s + TusAdi(Tus);
    }

    static string TusAdi(int t)
    {
        if (t is >= 0x70 and <= 0x87) return $"F{t - 0x6F}";
        if (t == 0x20) return "Boşluk";
        if (t is >= 0x30 and <= 0x39 or >= 0x41 and <= 0x5A) return ((char)t).ToString();
        if (t == 0xAC) return "Ana sayfa tuşu";
        var uzak = t is >= 0x21 and <= 0x28 or 0x2D or 0x2E or 0x6F or 0x90 ? 1 << 24 : 0;
        var ad = new StringBuilder(64);
        return GetKeyNameTextW((int)(MapVirtualKeyW((uint)t, 0) << 16) | uzak, ad, ad.Capacity) > 0 ? ad.ToString() : $"Tuş {t}";
    }
}
