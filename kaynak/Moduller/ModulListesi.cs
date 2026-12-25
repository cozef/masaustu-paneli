using System.Windows;
using MasaustuPaneli.Cekirdek;

namespace MasaustuPaneli.Moduller;

/// <summary>Modülleri çalıştırır. Üst üste üç kez hata veren modül kapanır, öbürleri sürer.</summary>
internal sealed class ModulListesi(IEnumerable<IModul> moduller) : IDisposable
{
    public static IModul[] Hepsi() => [new Gosterge.Islemci(), new Gosterge.Bellek(), new Gosterge.EkranKarti(), new Saat.Saat()];

    sealed class Kayitli(IModul m) { public readonly IModul Modul = m; public int Hata; public bool Kapali, Olculdu; }

    readonly List<Kayitli> liste = [.. moduller.Select(m => new Kayitli(m))];
    bool suruyor;

    public IEnumerable<FrameworkElement> Gorunusler(bool gizlenen) => liste.Where(k => k.Modul.BuyuyunceGizle == gizlenen).Select(k => k.Modul.CubukGorunusu);

    public async Task Yenile()
    {
        if (suruyor) return;
        suruyor = true;
        try
        {
            await Task.Run(() => { foreach (var k in liste) Dene(k, k.Modul.Olc); });
            foreach (var k in liste)
            {
                if (k.Olculdu && Dene(k, k.Modul.Goster)) k.Hata = 0;
                if (k.Kapali && k.Modul.CubukGorunusu is { } g) g.Visibility = Visibility.Collapsed;
            }
        }
        finally { suruyor = false; }
    }

    static bool Dene(Kayitli k, Action is_)
    {
        k.Olculdu = false;
        if (k.Kapali) return false;
        try { is_(); return k.Olculdu = true; }
        catch (Exception h)
        {
            Kayit.Yaz(k.Modul.Ad, h);
            k.Kapali = ++k.Hata >= 3;
            return false;
        }
    }

    public void Dispose() { foreach (var k in liste) k.Modul.Dispose(); }
}
