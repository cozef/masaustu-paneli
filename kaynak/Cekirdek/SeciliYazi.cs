using System.IO;
using System.Runtime.InteropServices;
using System.Windows;

namespace MasaustuPaneli.Cekirdek;

/// <summary>Öndeki programda seçili yazıyı okur. Kopyalama ile alır, sonra panoda ne varsa geri koyar.</summary>
internal static class SeciliYazi
{
    const ushort BosTus = 0xE8, Ctrl = 0x11, Insert = 0x2D;
    static readonly string[] Turler = [DataFormats.UnicodeText, DataFormats.Html, DataFormats.Rtf, DataFormats.FileDrop, "Preferred DropEffect", "PNG", DataFormats.Dib];

    [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();

    /// <summary>Testler gerçek panoya ve tuşlara dokunmasın diye değiştirilebilir.</summary>
    public static Func<Task<string?>> Oku { get; set; } = Kopyala;

    /// <summary>
    /// Ctrl+C yerine Ctrl+Insert basılır: ikisi de kopyalar, ama Ctrl+C komut penceresinde çalışan programı durdurur.
    /// Seçili yazı yoksa boş döner.
    /// </summary>
    static async Task<string?> Kopyala()
    {
        Araclar.TusGonder([BosTus]); // Alt bırakılınca programın menüsü açılmasın
        for (var n = 0; EkTusBasili(); n++) { if (n > 100) return null; await Task.Delay(15); }
        var eski = await Dene(Sakla);
        var sira = GetClipboardSequenceNumber();
        Araclar.TusGonder([Ctrl, Insert]);
        for (var n = 0; GetClipboardSequenceNumber() == sira; n++) { if (n > 40) return null; await Task.Delay(15); }
        await Task.Delay(40); // program bütün biçimleri yazsın
        var yazi = await Dene(() => Clipboard.ContainsText() ? Clipboard.GetText() : null);
        if (eski is not null) await Dene(() => { Clipboard.SetDataObject(eski, true); return eski; });
        return yazi;
    }

    static bool EkTusBasili() => new[] { 0x10, 0x11, 0x12, 0x5B, 0x5C }.Any(t => Win.GetAsyncKeyState(t) < 0);

    static DataObject? Sakla()
    {
        if (Clipboard.GetDataObject() is not { } simdi) return null;
        var d = new DataObject();
        var var_ = false;
        foreach (var t in Turler) if (simdi.GetDataPresent(t, false) && simdi.GetData(t, false) is { } v) { d.SetData(t, v); var_ = true; }
        if (!var_) return null;
        d.SetData("ExcludeClipboardContentFromMonitorProcessing", new MemoryStream([1, 0, 0, 0])); // Win+V geçmişine ikinci kez girmesin
        return d;
    }

    /// <summary>Panoyu o an başka program tutuyorsa birkaç kez dener.</summary>
    static async Task<T?> Dene<T>(Func<T?> is_) where T : class
    {
        for (var n = 0; ; n++)
        {
            try { return is_(); }
            catch (Exception h) when (h is ExternalException or OutOfMemoryException) { if (n >= 6) { Kayit.Yaz("pano okunamadı", h); return null; } }
            await Task.Delay(30);
        }
    }

    /// <summary>Tek satıra indirir, aşırı uzunu keser.</summary>
    public static string Duzelt(string? s)
    {
        s = string.Join(' ', (s ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return s.Length > 400 ? s[..400] : s;
    }
}
