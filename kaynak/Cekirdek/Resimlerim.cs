using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;

namespace MasaustuPaneli.Cekirdek;

/// <summary>Kullanıcının emoji kartına yüklediği resim ve GIF'ler. Kopyası panelin klasöründe durur, aslı silinse de kalır.</summary>
internal static class Resimlerim
{
    public static readonly string[] Turler = [".png", ".jpg", ".jpeg", ".gif", ".webp", ".bmp"];
    const long EnBuyuk = 30L << 20;

    static string Yer(string klasor) => Path.Combine(klasor, "resimler");

    /// <summary>En son eklenen başta.</summary>
    public static List<string> Liste(string klasor) => !Directory.Exists(Yer(klasor)) ? [] :
        [.. new DirectoryInfo(Yer(klasor)).EnumerateFiles().Where(d => Turler.Contains(d.Extension.ToLowerInvariant())).OrderByDescending(d => d.CreationTimeUtc).Select(d => d.FullName)];

    /// <summary>Olmazsa kullanıcıya söylenecek sebep.</summary>
    public static string? Ekle(string klasor, IEnumerable<string> dosyalar)
    {
        string? sorun = null;
        foreach (var d in dosyalar)
            try
            {
                var b = new FileInfo(d);
                if (!Turler.Contains(b.Extension.ToLowerInvariant())) sorun = $"{b.Name} eklenmedi: yalnız resim ve GIF olur.";
                else if (b.Length > EnBuyuk) sorun = $"{b.Name} eklenmedi: 30 MB'tan büyük.";
                else File.Copy(d, YeniYol(klasor, Path.GetFileNameWithoutExtension(d), b.Extension.ToLowerInvariant()));
            }
            catch (Exception h) when (h is IOException or UnauthorizedAccessException) { Kayit.Yaz("resim eklenemedi", h); sorun = $"{Path.GetFileName(d)} eklenemedi."; }
        return sorun;
    }

    /// <summary>Kopyalanmış dosyayı veya resmi ekler.</summary>
    public static async Task<string?> PanodanEkle(string klasor)
    {
        const string Bos = "Panoda resim yok. Önce bir resme sağ tıklayıp kopyala.";
        if (await Pano.Dene(() => Clipboard.ContainsFileDropList() ? Clipboard.GetFileDropList().Cast<string>().ToArray() : null) is { Length: > 0 } dosyalar) return Ekle(klasor, dosyalar);
        if (await Pano.Dene(() => Clipboard.ContainsImage() ? Clipboard.GetImage() : null) is not { } resim) return Bos;
        try
        {
            var e = new PngBitmapEncoder { Frames = { BitmapFrame.Create(resim) } };
            using var d = File.Create(YeniYol(klasor, "kopyalanan", ".png"));
            e.Save(d);
            return null;
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException or NotSupportedException) { Kayit.Yaz("resim eklenemedi", h); return "Resim eklenemedi."; }
    }

    static string YeniYol(string klasor, string ad, string uzanti)
    {
        Directory.CreateDirectory(Yer(klasor));
        for (var n = 1; ; n++)
            if (Path.Combine(Yer(klasor), (n == 1 ? ad : $"{ad} {n}") + uzanti) is var y && !File.Exists(y)) return y;
    }
}
