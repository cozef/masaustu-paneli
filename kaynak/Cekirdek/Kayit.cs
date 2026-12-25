using System.IO;

namespace MasaustuPaneli.Cekirdek;

/// <summary>Hata defteri. Yalnız bu bilgisayarda durur, 200 KB'ı geçince baştan başlar.</summary>
internal static class Kayit
{
    static readonly Lock kilit = new();

    public static void Yaz(string ne, Exception h)
    {
        lock (kilit)
        {
            try
            {
                Directory.CreateDirectory(Ayarlar.Klasor);
                var yol = Path.Combine(Ayarlar.Klasor, "hata.log");
                if (File.Exists(yol) && new FileInfo(yol).Length > 200_000) File.Delete(yol);
                File.AppendAllText(yol, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {ne}: {h}\n");
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
    }
}
