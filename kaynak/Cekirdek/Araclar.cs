using System.IO;
using System.Runtime.InteropServices;

namespace MasaustuPaneli.Cekirdek;

/// <summary>Windows'un kendi araçlarını çağırır; panel ekranı, sesi veya panoyu kendisi kaydetmez.</summary>
internal static class Araclar
{
    [StructLayout(LayoutKind.Explicit, Size = 40)]
    struct Girdi { [FieldOffset(0)] public int Tur; [FieldOffset(8)] public ushort Tus; [FieldOffset(10)] public ushort Harf; [FieldOffset(12)] public uint Bayrak; }
    [StructLayout(LayoutKind.Sequential)] struct CopBilgisi { public int Boyut; public long Bayt, Adet; }

    [DllImport("user32.dll")] static extern uint SendInput(uint adet, Girdi[] g, int boyut);
    [DllImport("user32.dll", SetLastError = true)] static extern bool LockWorkStation();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern nint FindWindowExW(nint ust, nint sonra, string? sinif, string? ad);
    [DllImport("user32.dll")] static extern nint SendMessageTimeoutW(nint p, uint mesaj, nint w, nint l, uint bayrak, uint sure, out nint sonuc);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHQueryRecycleBinW(string? kok, ref CopBilgisi b);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHEmptyRecycleBinW(nint p, string? kok, uint bayrak);

    public const ushort Win = 0x5B, Shift = 0x10, S = 0x53, H = 0x48, V = 0x56;

    /// <summary>Testler gerçek tuş göndermesin diye değiştirilebilir.</summary>
    public static Action<ushort[]> TusGonder { get; set; } = Bas;

    public static Action<string> MetinGonder { get; set; } = Yaz;

    /// <summary>Yazıyı harf harf gönderir, panoya dokunmaz. Satır başı Shift+Enter olur: sohbet programlarında mesajı göndermez.</summary>
    static void Yaz(string metin)
    {
        var satirlar = metin.ReplaceLineEndings("\n").Split('\n');
        for (var i = 0; i < satirlar.Length; i++)
        {
            if (i > 0) TusGonder([Shift, 0x0D]);
            var g = satirlar[i].SelectMany(h => new[] { new Girdi { Tur = 1, Harf = h, Bayrak = 4 }, new Girdi { Tur = 1, Harf = h, Bayrak = 4 | 2 } }).ToArray();
            if (g.Length > 0 && SendInput((uint)g.Length, g, Marshal.SizeOf<Girdi>()) != g.Length) throw new InvalidOperationException("yazı gönderilemedi");
        }
    }

    /// <summary>Tuşlara sırayla basar, ters sırayla bırakır.</summary>
    static void Bas(ushort[] tuslar)
    {
        var g = tuslar.Select(t => new Girdi { Tur = 1, Tus = t, Bayrak = Uzak(t) }).Concat(tuslar.Reverse().Select(t => new Girdi { Tur = 1, Tus = t, Bayrak = 2 | Uzak(t) })).ToArray();
        if (SendInput((uint)g.Length, g, Marshal.SizeOf<Girdi>()) != g.Length) throw new InvalidOperationException("tuş gönderilemedi");
    }

    /// <summary>Insert, sayı tuşlarındaki ikizinden bununla ayrılır.</summary>
    static uint Uzak(ushort t) => t == 0x2D ? 1u : 0;

    public static bool Kilitle() => LockWorkStation();

    // ---- Masaüstü simgeleri ----

    static (nint Gorunum, nint Liste) Masaustu()
    {
        // Duvar kâğıdı durumuna göre simgeler iki ayrı pencereden birinin içindedir.
        foreach (var sinif in new[] { "Progman", "WorkerW" })
            for (var p = FindWindowExW(0, 0, sinif, null); p != 0; p = FindWindowExW(0, p, sinif, null))
                if (FindWindowExW(p, 0, "SHELLDLL_DefView", null) is var g and not 0) return (g, FindWindowExW(g, 0, "SysListView32", null));
        return default;
    }

    /// <summary>Bilinmiyorsa boş.</summary>
    public static bool? SimgelerGorunuyor => Masaustu().Liste is var l and not 0 ? Cekirdek.Win.IsWindowVisible(l) : null;

    /// <summary>Masaüstüne sağ tıklayıp "Masaüstü simgelerini göster" demekle aynıdır; dosyalara dokunmaz.</summary>
    public static bool SimgeleriDegistir() => Masaustu().Gorunum is var g and not 0 && SendMessageTimeoutW(g, 0x0111, 0x7402, 0, 2, 2000, out _) != 0;

    // ---- Çöp kutusu ----

    public static (long Adet, long Bayt)? Cop()
    {
        var b = new CopBilgisi { Boyut = Marshal.SizeOf<CopBilgisi>() };
        return SHQueryRecycleBinW(null, ref b) == 0 ? (b.Adet, b.Bayt) : null;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct DosyaIsi { public nint Pencere; public uint Is; public string Kaynak; public string? Hedef; public ushort Bayrak; public int Vazgecildi; public nint Adlar; public string? Baslik; }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHFileOperationW(ref DosyaIsi i);

    /// <summary>
    /// Geri Dönüşüm Kutusu'na gönderir. Kutuya sığmayan veya kutusu olmayan diskteki dosya kalıcı silinecekse Windows önce kendisi sorar (0x4000).
    /// </summary>
    public static void CopeAt(string[] yollar, nint pencere)
    {
        if (yollar.Length == 0 || Array.Exists(yollar, y => !Path.IsPathFullyQualified(y) || y.IndexOfAny(['*', '?', '\0']) >= 0)) throw new ArgumentException("tam yol gerekli");
        var i = new DosyaIsi { Pencere = pencere, Is = 3, Kaynak = string.Join('\0', yollar) + "\0", Bayrak = 0x40 | 0x10 | 0x4000 };
        var sonuc = SHFileOperationW(ref i);
        if (sonuc != 0) Kayit.Yaz("çöpe gönderme", new InvalidOperationException($"Windows yanıtı {sonuc}"));
    }

    /// <summary>Geri alınamaz. Yalnız kullanıcı onayından sonra çağrılır.</summary>
    public static bool CopuBosalt() => SHEmptyRecycleBinW(0, null, 1) == 0;
}

internal static class GuvenliDosya
{
    /// <summary>Önce yanına yazar, diske indiğinden emin olur, sonra yer değiştirir: yarıda elektrik gitse de eskisi durur. Bir önceki hâli .onceki olarak kalır.</summary>
    public static bool Yaz(string yol, byte[] veri)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(yol)!);
            using (var d = File.Create(yol + ".gecici")) { d.Write(veri); d.Flush(true); }
            if (File.Exists(yol)) File.Replace(yol + ".gecici", yol, yol + ".onceki"); else File.Move(yol + ".gecici", yol);
            return true;
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { Kayit.Yaz($"{Path.GetFileName(yol)} yazılamadı", h); return false; }
    }
}

/// <summary>Hızlı not: tek bir düz yazı dosyası, kişisel klasörde durur.</summary>
internal static class HizliNot
{
    public static string Dosya(string klasor) => Path.Combine(klasor, "not.txt");

    /// <summary>Okunamıyorsa boş (null) döner; o zaman üstüne yazılmamalıdır.</summary>
    public static string? Oku(string klasor)
    {
        try { return File.Exists(Dosya(klasor)) ? File.ReadAllText(Dosya(klasor)) : ""; }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { Kayit.Yaz("not okunamadı", h); return null; }
    }

    public static bool Yaz(string klasor, string metin) => GuvenliDosya.Yaz(Dosya(klasor), System.Text.Encoding.UTF8.GetBytes(metin));
}
