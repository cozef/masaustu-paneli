using System.IO;
using System.Security;
using Microsoft.Win32;

namespace MasaustuPaneli.Cekirdek;

/// <summary>Bilgisayarla birlikte başlama. Yalnız bu kullanıcının açılış listesindeki kendi satırına dokunur.</summary>
internal static class Acilis
{
    const string Ad = "MasaustuPaneli";
    /// <summary>Testler başka yer verebilir.</summary>
    public static string Kok { get; set; } = @"Software\Microsoft\Windows\CurrentVersion";
    static string Liste => Kok + @"\Run";
    static string Onay => Kok + @"\Explorer\StartupApproved\Run";
    static string Komut => $"\"{Environment.ProcessPath}\"";

    /// <summary>Görev Yöneticisi'nden kapatılmışsa da hayır döner.</summary>
    public static bool Acik
    {
        get
        {
            using var k = Registry.CurrentUser.OpenSubKey(Liste);
            using var o = Registry.CurrentUser.OpenSubKey(Onay);
            return k?.GetValue(Ad) is string && !(o?.GetValue(Ad) is byte[] { Length: > 0 } b && (b[0] & 1) == 1);
        }
    }

    public static bool Ayarla(bool ac)
    {
        try
        {
            using var k = Registry.CurrentUser.CreateSubKey(Liste);
            using var o = Registry.CurrentUser.OpenSubKey(Onay, true);
            o?.DeleteValue(Ad, false);
            if (ac) k.SetValue(Ad, Komut); else k.DeleteValue(Ad, false);
            return true;
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException or SecurityException) { Kayit.Yaz("açılış ayarı yazılamadı", h); return false; }
    }

    /// <summary>Panelin klasörü taşındıysa açılış satırı yeni yeri göstersin.</summary>
    public static void Tazele()
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(Liste, true);
            if (k?.GetValue(Ad) is string eski && eski != Komut && !File.Exists(eski.Trim('"'))) k.SetValue(Ad, Komut);
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException or SecurityException) { Kayit.Yaz("açılış ayarı tazelenemedi", h); }
    }
}
