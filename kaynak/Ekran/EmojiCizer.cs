using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MasaustuPaneli.Ekran;

/// <summary>
/// WPF emojileri siyah beyaz çizer. Renkli çizimi Windows'un Direct2D'sine yaptırıp resmini alır.
/// Sayılar, Windows'un arayüz tablolarındaki işlev sıralarıdır (d2d1.h, dwrite.h, wincodec.h).
/// Bir çizici tek iş parçacığında kullanılır ve işi bitince bırakılır; tuttuğu bellek onunla gider.
/// </summary>
internal sealed unsafe class EmojiCizer : IDisposable
{
    nint wic, d2d, dw;

    public EmojiCizer()
    {
        try
        {
            Tamam(CoCreateInstance(WicSinifi, 0, 1, Wic, out wic));
            Tamam(D2D1CreateFactory(0, D2d, 0, out d2d));
            Tamam(DWriteCreateFactory(0, DWrite, out dw));
        }
        catch { Dispose(); throw; }
    }

    public void Dispose() { foreach (var n in new[] { dw, d2d, wic }) if (n != 0) Marshal.Release(n); wic = d2d = dw = 0; }

    [DllImport("ole32.dll")] static extern int CoCreateInstance(in Guid sinif, nint dis, uint baglam, in Guid arayuz, out nint nesne);
    [DllImport("d2d1.dll")] static extern int D2D1CreateFactory(int tur, in Guid arayuz, nint secenek, out nint fabrika);
    [DllImport("dwrite.dll")] static extern int DWriteCreateFactory(int tur, in Guid arayuz, out nint fabrika);

    [StructLayout(LayoutKind.Sequential)] struct HedefOzelligi { public int Tur, Bicim, Saydamlik; public float DpiX, DpiY; public int Kullanim, Duzey; }
    [StructLayout(LayoutKind.Sequential)] readonly record struct Alan(float Sol, float Ust, float Sag, float Alt);
    [StructLayout(LayoutKind.Sequential)] readonly record struct Renk(float R, float G, float B, float A);

    static readonly Guid WicSinifi = new("cacaf262-9370-4615-a13b-9f5539da4c0a"), Wic = new("ec5ec8a9-c395-4314-9c77-54d7a935ff70"),
        D2d = new("06152247-6f50-465a-9245-118bfd3b6007"), DWrite = new("b859ee5a-d838-4b5b-a2e8-1adc7d93db48"), Pbgra = new("6fddc324-4e03-4bfe-b185-3d77768dc910");

    /// <summary>Emojileri eşit karelere dizer. kare ve punto: piksel.</summary>
    public BitmapSource Izgara(IReadOnlyList<string> emojiler, int sutun, int kare, float punto)
    {
        var satir = Math.Max(1, (emojiler.Count + sutun - 1) / sutun);
        return Ciz(sutun * kare, satir * kare, punto, true, Colors.White, emojiler.Select((e, i) => (e, new Alan(i % sutun * kare, i / sutun * kare, (i % sutun + 1) * kare, (i / sutun + 1) * kare))));
    }

    /// <summary>İçinde emoji olabilen yazı; sığmayan satırlar kesilir.</summary>
    public static BitmapSource Yazi(string metin, int en, int boy, float punto, Color renk)
    {
        using var c = new EmojiCizer();
        return c.Ciz(en, boy, punto, false, renk, [(metin, new(0, 0, en, boy))]);
    }

    BitmapSource Ciz(int en, int boy, float punto, bool ortala, Color renk, IEnumerable<(string Yazi, Alan Yer)> parcalar)
    {
        nint resim = 0, hedef = 0, bicim = 0, firca = 0;
        try
        {
            fixed (Guid* g = &Pbgra) Tamam(((delegate* unmanaged<nint, uint, uint, Guid*, int, nint*, int>)Islev(wic, 17))(wic, (uint)en, (uint)boy, g, 2, &resim)); // CreateBitmap
            var o = new HedefOzelligi { Tur = 1, Bicim = 87, Saydamlik = 1, DpiX = 96, DpiY = 96 };
            Tamam(((delegate* unmanaged<nint, nint, HedefOzelligi*, nint*, int>)Islev(d2d, 13))(d2d, resim, &o, &hedef)); // CreateWicBitmapRenderTarget
            fixed (char* aile = ortala ? "Segoe UI Emoji" : "Segoe UI", dil = "tr-TR")
                Tamam(((delegate* unmanaged<nint, char*, nint, int, int, int, float, char*, nint*, int>)Islev(dw, 15))(dw, aile, 0, 400, 0, 5, punto, dil, &bicim)); // CreateTextFormat
            if (ortala) ((delegate* unmanaged<nint, int, int>)Islev(bicim, 3))(bicim, 2);
            ((delegate* unmanaged<nint, int, int>)Islev(bicim, 4))(bicim, 2);
            var r = new Renk(renk.R / 255f, renk.G / 255f, renk.B / 255f, 1);
            Tamam(((delegate* unmanaged<nint, Renk*, nint, nint*, int>)Islev(hedef, 8))(hedef, &r, 0, &firca)); // CreateSolidColorBrush
            ((delegate* unmanaged<nint, int, void>)Islev(hedef, 34))(hedef, 2); // gri yumuşatma, saydam zeminde renkli kenar olmasın
            ((delegate* unmanaged<nint, void>)Islev(hedef, 48))(hedef); // BeginDraw
            foreach (var (yazi, yer) in parcalar)
                fixed (char* y = yazi)
                {
                    var a = yer;
                    ((delegate* unmanaged<nint, char*, uint, nint, Alan*, nint, int, int, void>)Islev(hedef, 27))(hedef, y, (uint)yazi.Length, bicim, &a, firca, 4 | 2, 0); // DrawText: renkli, taşanı kes
                }
            Tamam(((delegate* unmanaged<nint, nint, nint, int>)Islev(hedef, 49))(hedef, 0, 0)); // EndDraw
            var bit = new byte[en * boy * 4];
            fixed (byte* b = bit) Tamam(((delegate* unmanaged<nint, nint, uint, uint, byte*, int>)Islev(resim, 7))(resim, 0, (uint)en * 4, (uint)bit.Length, b)); // CopyPixels
            var s = BitmapSource.Create(en, boy, 96, 96, PixelFormats.Pbgra32, null, bit, en * 4);
            s.Freeze();
            return s;
        }
        finally { foreach (var n in new[] { firca, bicim, hedef, resim }) if (n != 0) Marshal.Release(n); }
    }

    static nint Islev(nint nesne, int sira) => (*(nint**)nesne)[sira];
    static void Tamam(int sonuc) => Marshal.ThrowExceptionForHR(sonuc);
}
