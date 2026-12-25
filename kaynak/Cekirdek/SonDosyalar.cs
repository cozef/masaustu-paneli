using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;

namespace MasaustuPaneli.Cekirdek;

internal enum DosyaYeri { Indirilenler, EkranResimleri }

internal sealed record SonDosya(string Yol, string Ad, DateTime Zaman, long Boyut, bool Klasor, bool Iniyor);

/// <summary>İndirilenler ve ekran resimleri klasörlerini okur. Dosyaların yerini değiştirmez.</summary>
internal static class SonDosyalar
{
    static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");
    static readonly HashSet<string> Resimler = [".png", ".jpg", ".jpeg", ".webp", ".gif", ".bmp"];
    /// <summary>Tarayıcıların inmekte olan dosyaya koyduğu uzantılar.</summary>
    static readonly HashSet<string> Yarim = [".crdownload", ".part", ".partial", ".download", ".opdownload"];

    [DllImport("shell32.dll")] static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid kimlik, uint bayrak, nint kullanici, out nint yol);

    /// <summary>Testler gerçek klasörler yerine kendi klasörünü verir.</summary>
    public static readonly Dictionary<DosyaYeri, string> DenemeYeri = [];

    /// <summary>Yeri Windows'a sorulur; kullanıcı klasörü taşısa da doğru yer gelir.</summary>
    public static string Klasor(DosyaYeri y)
    {
        if (DenemeYeri.TryGetValue(y, out var d)) return d;
        var kimlik = new Guid(y == DosyaYeri.Indirilenler ? "374DE290-123F-4565-9164-39C4925E467B" : "b7bede81-df94-4682-a7d8-57a52620b86f");
        var sonuc = SHGetKnownFolderPath(kimlik, 0x4000, 0, out var p); // klasör henüz yoksa da yolunu ver
        try
        {
            if (sonuc == 0 && Marshal.PtrToStringUni(p) is { Length: > 0 } yol) return yol;
        }
        finally { Marshal.FreeCoTaskMem(p); }
        return y == DosyaYeri.Indirilenler
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads")
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Screenshots");
    }

    /// <summary>En yenisi başta. Gizli dosyalar atlanır.</summary>
    public static List<SonDosya> Listele(DosyaYeri y)
    {
        var liste = new List<SonDosya>();
        var klasor = new DirectoryInfo(Klasor(y));
        if (!klasor.Exists) return liste;
        foreach (var f in klasor.EnumerateFileSystemInfos("*", new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = FileAttributes.Hidden | FileAttributes.System }))
        {
            var uzanti = f.Extension.ToLowerInvariant();
            if (y == DosyaYeri.EkranResimleri && (f is not FileInfo || !Resimler.Contains(uzanti))) continue;
            try
            {
                // İnen dosyanın "değişme" zamanı yıllar öncesi olabilir; buraya geldiği zaman da sayılır.
                var zaman = f.CreationTime > f.LastWriteTime || f is DirectoryInfo ? f.CreationTime : f.LastWriteTime;
                var iniyor = Yarim.Contains(uzanti);
                liste.Add(new(f.FullName, iniyor ? Path.GetFileNameWithoutExtension(f.Name) : f.Name, zaman, (f as FileInfo)?.Length ?? 0, f is DirectoryInfo, iniyor));
            }
            catch (Exception h) when (h is IOException or UnauthorizedAccessException) { } // o anda silindi
        }
        liste.Sort((a, b) => b.Zaman.CompareTo(a.Zaman));
        return liste;
    }

    /// <summary>İndirilenler; klasörlerin boyu ve içindeki en son değişiklik de sayılır. Çok büyük klasörün hepsi gezilmez, o "yeni" sayılır.</summary>
    public static List<SonDosya> OlculuListe()
    {
        var liste = Listele(DosyaYeri.Indirilenler);
        for (var i = 0; i < liste.Count; i++)
        {
            if (!liste[i].Klasor) continue;
            var (boyut, zaman, adet) = (0L, liste[i].Zaman, 0);
            try
            {
                foreach (var f in new DirectoryInfo(liste[i].Yol).EnumerateFileSystemInfos("*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint }))
                {
                    if (++adet > 200_000) { zaman = DateTime.Now; break; }
                    if (f is FileInfo d) boyut += d.Length;
                    if (f.LastWriteTime > zaman) zaman = f.LastWriteTime;
                    if (f.CreationTime > zaman) zaman = f.CreationTime;
                }
            }
            catch (Exception h) when (h is IOException or UnauthorizedAccessException) { zaman = DateTime.Now; } // içine bakılamayan silinmeye önerilmez
            liste[i] = liste[i] with { Boyut = boyut, Zaman = zaman };
        }
        return liste;
    }

    /// <summary>En eskisi başta.</summary>
    public static List<SonDosya> Eskiler(IEnumerable<SonDosya> liste, int gun, DateTime simdi) => [.. liste.Where(d => (simdi - d.Zaman).TotalDays > gun).OrderBy(d => d.Zaman)];

    public static string ZamanYazisi(DateTime z, DateTime simdi)
    {
        var fark = simdi - z;
        if (fark < TimeSpan.FromMinutes(1)) return "Az önce";
        if (fark < TimeSpan.FromHours(1)) return $"{(int)fark.TotalMinutes} dk önce";
        if (z.Date == simdi.Date) return "Bugün " + z.ToString("HH.mm", Turkce);
        if (z.Date == simdi.Date.AddDays(-1)) return "Dün " + z.ToString("HH.mm", Turkce);
        return z.ToString(z.Year == simdi.Year ? "d MMMM HH.mm" : "d MMMM yyyy", Turkce);
    }

    public static string BoyutYazisi(long b) => b switch
    {
        < 1024 => $"{b} bayt",
        < 1L << 20 => (b / 1024.0).ToString("0", Turkce) + " KB",
        < 1L << 30 => (b / (double)(1L << 20)).ToString("0.#", Turkce) + " MB",
        _ => (b / (double)(1L << 30)).ToString("0.##", Turkce) + " GB",
    };
}
