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
        using var tek = new Mutex(true, @"Local\MasaustuPaneli-" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Ayarlar.Klasor.ToLowerInvariant()))), out var ilk);
        if (!ilk) return; // zaten açık

        // Küçük bir çubuk için ekran kartı kullanılmaz: daha az bellek, uyuyan kart uyanmaz.
        RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
        var u = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        u.DispatcherUnhandledException += (_, e) => { Kayit.Yaz("beklenmeyen", e.Exception); e.Handled = true; };
        u.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/MasaustuPaneli;component/Ekran/Stiller.xaml", UriKind.Relative) });
        var ayarlar = Ayarlar.Oku(Ayarlar.Klasor);
        Renkler.Uygula(ayarlar.Renkler);
        using var moduller = new ModulListesi(ModulListesi.Hepsi());
        u.MainWindow = new Cubuk(ayarlar, moduller);
        u.MainWindow.Show();
        u.Run();
    }
}
