using System.Collections.Specialized;
using System.IO;
using System.Runtime.InteropServices;
using Accessibility;

namespace MasaustuPaneli.Cekirdek;

/// <summary>Başka programdaki yazı yerini bulur, oraya yazı yazar veya resim yapıştırır.</summary>
internal static class Yazici
{
    [StructLayout(LayoutKind.Sequential)] struct IsBilgisi { public int Boyut, Bayrak; public nint Etkin, Odak, Fare, Menu, Tasinan, Imlec; public Win.Dikdortgen Yer; }
    [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint is_, ref IsBilgisi b);
    [DllImport("user32.dll")] static extern bool ClientToScreen(nint p, ref Win.Nokta n);
    [DllImport("user32.dll")] static extern bool IsHungAppWindow(nint p);
    [DllImport("oleacc.dll")] static extern int AccessibleObjectFromWindow(nint p, uint nesne, in Guid arayuz, [MarshalAs(UnmanagedType.Interface)] out IAccessible? a);

    const ushort BosTus = 0xE8, Ctrl = 0x11;

    /// <summary>Yanıp sönen imlecin ekrandaki yeri. Program söylemiyorsa boş.</summary>
    public static Win.Dikdortgen? ImlecYeri(nint pencere)
    {
        if (pencere == 0 || IsHungAppWindow(pencere)) return null;
        var b = new IsBilgisi { Boyut = Marshal.SizeOf<IsBilgisi>() };
        if (!GetGUIThreadInfo(Win.GetWindowThreadProcessId(pencere, out _), ref b)) return null;
        if (b.Imlec != 0 && b.Yer.Boy > 0)
        {
            var (n, y) = (new Win.Nokta { X = b.Yer.Sol, Y = b.Yer.Ust }, b.Yer);
            if (ClientToScreen(b.Imlec, ref n)) return new() { Sol = n.X, Ust = n.Y, Sag = n.X + y.En, Alt = n.Y + y.Boy };
        }
        // Tarayıcılar imleci yalnız bu yolla söyler (0xFFFFFFF8: imleç)
        try
        {
            if (AccessibleObjectFromWindow(b.Odak != 0 ? b.Odak : pencere, 0xFFFFFFF8, typeof(IAccessible).GUID, out var a) != 0 || a is null) return null;
            a.accLocation(out var x, out var y, out var en, out var boy, 0);
            Marshal.ReleaseComObject(a);
            return boy > 0 && (x, y) != (0, 0) ? new() { Sol = x, Ust = y, Sag = x + en, Alt = y + boy } : null;
        }
        catch (Exception h) when (h is COMException or InvalidCastException or NotImplementedException or ArgumentException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>Kısayolun Alt, Ctrl gibi tuşları hâlâ basılıysa bırakılmasını bekler.</summary>
    public static async Task<bool> TuslarBiraksin()
    {
        if (EkTusBasili()) Araclar.TusGonder([BosTus]); // Alt bırakılınca programın menüsü açılmasın
        for (var n = 0; EkTusBasili(); n++) { if (n > 130) return false; await Task.Delay(15); }
        return true;
    }

    static bool EkTusBasili() => new[] { 0x10, 0x11, 0x12, 0x5B, 0x5C }.Any(t => Win.GetAsyncKeyState(t) < 0);

    /// <summary>Hedef pencereyi öne alır. Geçilemezse hayır: yazı yanlış yere gitmesin.</summary>
    static async Task<bool> OneGec(nint hedef)
    {
        // Enter hâlâ basılıysa tekrarı mesajı yarım göndermesin
        for (var n = 0; Win.GetAsyncKeyState(0x0D) < 0; n++) { if (n > 130) return false; await Task.Delay(15); }
        if (Win.GetForegroundWindow() != hedef)
        {
            Win.SetForegroundWindow(hedef);
            for (var n = 0; Win.GetForegroundWindow() != hedef; n++) { if (n > 30) return false; await Task.Delay(15); }
            await Task.Delay(70); // program yazı kutusuna yeniden odaklansın
        }
        return await TuslarBiraksin() && Win.GetForegroundWindow() == hedef;
    }

    /// <summary>Testler gerçek programlara yazmasın diye değiştirilebilir.</summary>
    public static Func<nint, string, Task<bool>> Yaz { get; set; } = async (hedef, metin) =>
    {
        if (!await OneGec(hedef)) return false;
        Araclar.MetinGonder(metin);
        return true;
    };

    /// <summary>Panoda duranı yazılan pencereye yapıştırır.</summary>
    public static async Task<bool> PanodanYapistir(nint hedef)
    {
        if (!await OneGec(hedef)) return false;
        Araclar.TusGonder([Ctrl, Araclar.V]);
        return true;
    }

    /// <summary>Dosyayı, Gezgin'de kopyalayıp oraya yapıştırmışsın gibi koyar; panodaki eski şey geri gelir.</summary>
    public static Func<nint, string, Task<bool>> Yapistir { get; set; } = async (hedef, dosya) =>
    {
        if (!File.Exists(dosya)) return false;
        if (await Pano.Sakla() is not { Veri: var eski }) return false;
        var d = Pano.Gizli();
        d.SetFileDropList(new StringCollection { dosya });
        d.SetData("Preferred DropEffect", new MemoryStream([1, 0, 0, 0])); // kopyala
        if (!await Pano.Koy(d)) return false; // yoksa panodaki eski şey yapışırdı
        var sira = Pano.Sira();
        try
        {
            if (!await OneGec(hedef)) return false;
            Araclar.TusGonder([Ctrl, Araclar.V]);
            await Task.Delay(1500); // karşı program dosyayı alsın
            return true;
        }
        finally { if (eski is not null && Pano.Sira() == sira) await Pano.Koy(eski); } // bu arada yeni bir şey kopyalandıysa ona dokunma
    };
}
