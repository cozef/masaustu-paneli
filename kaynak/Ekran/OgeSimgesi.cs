using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MasaustuPaneli.Cekirdek;

namespace MasaustuPaneli.Ekran;

/// <summary>Kullanıcının bir programa seçtiği simge: hazır çizim veya kendi resmi. Resmin küçük kopyası panelin klasöründe durur.</summary>
internal static class OgeSimgesi
{
    const int EnCok = 96;

    /// <summary>Seçilmemişse veya resim silinmişse boş; o zaman programın kendi simgesi gösterilir.</summary>
    public static FrameworkElement? Ciz(Oge o, double boy)
    {
        if (o.Gorunus is { } k) return Simgeler.Kart(k, boy);
        if (o.Resim is not { } yol || !File.Exists(yol)) return null;
        try
        {
            var r = new BitmapImage();
            r.BeginInit();
            (r.CacheOption, r.UriSource) = (BitmapCacheOption.OnLoad, new Uri(yol)); // dosya kilitli kalmasın
            r.EndInit();
            r.Freeze();
            return new Image { Source = r, Width = boy, Height = boy };
        }
        catch (Exception h) when (Okunamadi(h)) { Kayit.Yaz("seçilen simge okunamadı", h); return null; }
    }

    /// <summary>Resim dosyasından, .ico'dan veya bir programdan simge alır. Alınamazsa hayır döner.</summary>
    public static bool ResimKoy(Oge o, string yol, string klasor)
    {
        try
        {
            if ((ResimdenAl(yol) ?? ProgramdanAl(yol)) is not { } resim) return false;
            var hedef = Path.Combine(klasor, "simgeler", Guid.NewGuid().ToString("N") + ".png");
            Directory.CreateDirectory(Path.GetDirectoryName(hedef)!);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(resim));
            using (var d = File.Create(hedef)) png.Save(d);
            Kabuk.ResimSil(o, klasor);
            (o.Resim, o.Gorunus) = (hedef, null);
            return true;
        }
        catch (Exception h) when (Okunamadi(h)) { Kayit.Yaz("simge alınamadı", h); return false; }
    }

    static BitmapSource? ResimdenAl(string yol)
    {
        if (Path.GetExtension(yol).ToLowerInvariant() is not (".png" or ".jpg" or ".jpeg" or ".bmp" or ".gif" or ".ico" or ".webp" or ".tif" or ".tiff")) return null;
        using var d = File.OpenRead(yol);
        var r = BitmapDecoder.Create(d, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames.MaxBy(f => f.PixelWidth)!;
        var oran = (double)EnCok / Math.Max(r.PixelWidth, r.PixelHeight);
        return oran >= 1 ? r : new TransformedBitmap(r, new ScaleTransform(oran, oran));
    }

    static BitmapSource? ProgramdanAl(string yol) =>
        Kabuk.Simge(yol, EnCok) is var (en, boy, bit) ? BitmapSource.Create(en, boy, 96, 96, PixelFormats.Pbgra32, null, bit, en * 4) : null;

    static bool Okunamadi(Exception h) => h is IOException or UnauthorizedAccessException or NotSupportedException or FormatException or ArgumentException or OverflowException or InvalidOperationException or System.Runtime.InteropServices.COMException;
}
