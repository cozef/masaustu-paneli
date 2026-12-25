using System.IO;
using System.Runtime.InteropServices;
using System.Windows;

namespace MasaustuPaneli.Cekirdek;

/// <summary>Panoyu kısa süre kullanıp eski hâline getirmek için.</summary>
internal static class Pano
{
    static readonly string[] Turler = [DataFormats.UnicodeText, DataFormats.Html, DataFormats.Rtf, "XML Spreadsheet", DataFormats.FileDrop, "Preferred DropEffect", "PNG", DataFormats.Dib];

    [DllImport("user32.dll", EntryPoint = "GetClipboardSequenceNumber")] public static extern uint Sira();

    internal sealed record Sakli(DataObject? Veri);

    /// <summary>Panodakinin kopyası; pano boşsa Veri boştur. Kopyalanamıyorsa hiç dönmez: o zaman panoya dokunulmamalıdır.</summary>
    public static Task<Sakli?> Sakla() => Dene(() =>
    {
        if (Clipboard.GetDataObject() is not { } simdi || simdi.GetFormats(false).Length == 0) return new Sakli(null);
        var d = Gizli();
        var var_ = false;
        foreach (var t in Turler) if (simdi.GetDataPresent(t, false) && simdi.GetData(t, false) is { } v) { d.SetData(t, v); var_ = true; }
        return var_ ? new Sakli(d) : null;
    });

    public static async Task<bool> Koy(DataObject d) => await Dene(() => { Clipboard.SetDataObject(d, true); return d; }) is not null;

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
