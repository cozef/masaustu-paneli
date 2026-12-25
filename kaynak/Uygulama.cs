using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using MasaustuPaneli.Cekirdek;
using MasaustuPaneli.Ekran;
using MasaustuPaneli.Moduller;

namespace MasaustuPaneli;

internal static class Uygulama
{
    [STAThread]
    static void Main()
    {
        using var tek = new Mutex(true, @"Local\MasaustuPaneli", out var ilk);
        if (!ilk) return; // zaten açık

        // Küçük bir çubuk için ekran kartı kullanılmaz: daha az bellek, uyuyan kart uyanmaz.
        RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
        var u = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        u.DispatcherUnhandledException += (_, e) => { Kayit.Yaz("beklenmeyen", e.Exception); e.Handled = true; };
        using var moduller = new ModulListesi(ModulListesi.Hepsi());
        new Cubuk(Ayarlar.Oku(Ayarlar.Klasor), moduller).Show();
        u.Run();
    }
}
