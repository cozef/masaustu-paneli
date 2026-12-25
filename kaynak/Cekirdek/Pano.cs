using System.IO;
using System.Runtime.InteropServices;
using System.Windows;

namespace MasaustuPaneli.Cekirdek;

/// <summary>Panoyu kısa süre kullanıp eski hâline getirmek için.</summary>
internal static class Pano
{
    static readonly string[] Turler = [DataFormats.UnicodeText, DataFormats.Html, DataFormats.Rtf, DataFormats.FileDrop, "Preferred DropEffect", "PNG", DataFormats.Dib];

    [DllImport("user32.dll", EntryPoint = "GetClipboardSequenceNumber")] public static extern uint Sira();

    /// <summary>Panodakinin kopyası; pano boşsa boş.</summary>
    public static Task<DataObject?> Sakla() => Dene(() =>
    {
        if (Clipboard.GetDataObject() is not { } simdi) return null;
        var d = Gizli();
        var var_ = false;
        foreach (var t in Turler) if (simdi.GetDataPresent(t, false) && simdi.GetData(t, false) is { } v) { d.SetData(t, v); var_ = true; }
        return var_ ? d : null;
    });

    public static Task Koy(DataObject d) => Dene(() => { Clipboard.SetDataObject(d, true); return d; });

    /// <summary>Win+V geçmişine girmeyen boş paket.</summary>
    public static DataObject Gizli()
    {
        var d = new DataObject();
        d.SetData("ExcludeClipboardContentFromMonitorProcessing", new MemoryStream([1, 0, 0, 0]));
        return d;
    }

    /// <summary>Panoyu o an başka program tutuyorsa birkaç kez dener.</summary>
    public static async Task<T?> Dene<T>(Func<T?> is_) where T : class
    {
        for (var n = 0; ; n++)
        {
            try { return is_(); }
            catch (Exception h) when (h is ExternalException or OutOfMemoryException) { if (n >= 6) { Kayit.Yaz("pano kullanılamadı", h); return null; } }
            await Task.Delay(30);
        }
    }
}
