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
        var ad = @"Local\MasaustuPaneli-" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Ayarlar.Klasor.ToLowerInvariant())));
        using var tek = new Mutex(true, ad, out var ilk);
        using var cagri = new EventWaitHandle(false, EventResetMode.AutoReset, ad + "-goster");
        if (!ilk) { cagri.Set(); return; } // zaten açık: açık olan öne gelsin

        // Küçük bir çubuk için ekran kartı kullanılmaz: daha az bellek, uyuyan kart uyanmaz.
        RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
        var u = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        u.DispatcherUnhandledException += (_, e) => { Kayit.Yaz("beklenmeyen", e.Exception); e.Handled = true; };
        u.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/MasaustuPaneli;component/Ekran/Stiller.xaml", UriKind.Relative) });
        var ayarlar = Ayarlar.Oku(Ayarlar.Klasor);
        Renkler.Uygula(ayarlar.Renkler);
        using var moduller = new ModulListesi(ModulListesi.Hepsi());
        var cubuk = new Cubuk(ayarlar, moduller);
        u.MainWindow = cubuk;
        cubuk.ContentRendered += (_, _) => cubuk.OneGel();
        cubuk.Show();
        Acilis.Tazele();
        var bekleyen = ThreadPool.RegisterWaitForSingleObject(cagri, (_, _) => u.Dispatcher.BeginInvoke(cubuk.OneGel), null, -1, false);
        u.Run();
        bekleyen.Unregister(null);
    }
}
