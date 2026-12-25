using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace MasaustuPaneli.Cekirdek;

internal sealed record Tarayici(string Ad, string Yol);

/// <summary>Kurulu tarayıcılar ve arama çubuğu hazır yeni sekme. Windows'un kendi ayarına dokunmaz.</summary>
internal static class Tarayicilar
{
    const string Yer = @"SOFTWARE\Clients\StartMenuInternet";

    public static List<Tarayici> Kurulu()
    {
        var liste = new List<Tarayici>();
        foreach (var kok in new[] { Registry.CurrentUser, Registry.LocalMachine })
        {
            using var hepsi = kok.OpenSubKey(Yer);
            foreach (var ad in hepsi?.GetSubKeyNames() ?? [])
            {
                using var k = hepsi!.OpenSubKey(ad);
                using var komut = k?.OpenSubKey(@"shell\open\command");
                if (YolAl(komut?.GetValue(null) as string) is not { } yol || !File.Exists(yol)) continue;
                if (Path.GetFileName(yol).Equals("iexplore.exe", StringComparison.OrdinalIgnoreCase)) continue; // artık çalışmıyor
                if (liste.Exists(t => Kategoriler.AyniYer(t.Yol, yol))) continue;
                liste.Add(new(k!.GetValue(null) as string is { Length: > 0 } g ? g : Path.GetFileNameWithoutExtension(yol), yol));
            }
        }
        return [.. liste.OrderBy(t => t.Ad, StringComparer.CurrentCultureIgnoreCase)];
    }

    /// <summary>"C:\...\brave.exe" --bir-sey %1 → yalnız dosyanın yolu.</summary>
    public static string? YolAl(string? komut)
    {
        komut = komut?.Trim() ?? "";
        if (komut.StartsWith('"')) return komut.IndexOf('"', 1) is var son and > 1 ? komut[1..son] : null;
        var exe = komut.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
        return exe > 0 ? komut[..(exe + 4)] : null;
    }

    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)] static extern int AssocQueryStringW(int bayrak, int ne, string tur, string? eylem, StringBuilder yazi, ref int boy);

    /// <summary>Windows'ta varsayılan olan tarayıcı. Kaydın yeri sürümden sürüme değiştiği için Windows'a sorulur.</summary>
    public static Tarayici? Varsayilan(List<Tarayici> kurulu)
    {
        var (yazi, boy) = (new StringBuilder(1024), 1024);
        return AssocQueryStringW(0, 2, "https", "open", yazi, ref boy) == 0 ? kurulu.Find(t => Kategoriler.AyniYer(t.Yol, yazi.ToString())) : null;
    }

    /// <summary>Panelde seçilen; seçilmemişse veya kaldırılmışsa Windows'un varsayılanı.</summary>
    public static Tarayici? Secili(string? yol)
    {
        var kurulu = Kurulu();
        return (yol is null ? null : kurulu.Find(t => Kategoriler.AyniYer(t.Yol, yol))) ?? Varsayilan(kurulu) ?? kurulu.FirstOrDefault();
    }

    /// <summary>Yeni sekme açar; tarayıcı imleci kendisi arama çubuğuna koyar. Aranan verilirse tarayıcının kendi arama motorunda arar. Olmazsa söylenecek yazıyı döndürür.</summary>
    public static string? AramayaGit(string? secilen, string aranan = "")
    {
        if (Secili(secilen) is not { } t) return "Kurulu bir tarayıcı bulunamadı.";
        try
        {
            var b = new ProcessStartInfo(t.Yol) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(t.Yol) ?? "" };
            foreach (var a in aranan.Length > 0 ? AramaSozu(t.Yol, aranan) : YeniSekme(t.Yol)) b.ArgumentList.Add(a);
            Kabuk.Baslat(b);
            return null;
        }
        catch (Exception h) when (h is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
        {
            Kayit.Yaz("tarayıcı açılamadı", h);
            return $"{t.Ad} açılamadı: {h.Message}";
        }
    }

    public static bool FirefoxMu(string yol) => Path.GetFileName(yol) is var a && (a.Equals("firefox.exe", StringComparison.OrdinalIgnoreCase) || a.Equals("librewolf.exe", StringComparison.OrdinalIgnoreCase) || a.Equals("waterfox.exe", StringComparison.OrdinalIgnoreCase));

    /// <summary>Aranan "-" ile başlarsa tarayıcı onu komut sanmasın.</summary>
    public static string[] AramaSozu(string yol, string aranan) => FirefoxMu(yol) ? ["-search", aranan.TrimStart('-', '/', ' ')] : ["? " + aranan];

    static string[] YeniSekme(string yol) => FirefoxMu(yol) ? ["-new-tab", "about:newtab"] : ["chrome://newtab/"];
}
