using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using MasaustuPaneli.Cekirdek;

namespace MasaustuPaneli.Ekran;

/// <summary>Program simgelerini arka planda okur; yavaş diskte veya ağ klasöründe panel donmaz.</summary>
internal sealed class SimgeYukleyici
{
    readonly Dictionary<string, ImageSource> bellek = new(StringComparer.OrdinalIgnoreCase);
    readonly Dispatcher ekran = Dispatcher.CurrentDispatcher;
    CancellationTokenSource sonuncu = new();
    bool kapali;

    /// <summary>Önceki istek bırakılır. Her öğe için: yerinde mi, klasör mü, simgesi.</summary>
    public void Yukle(IEnumerable<(Oge Oge, Action<bool, bool, ImageSource?> Bitti)> istekler, bool sakla, bool kucukResim = false, int boyut = 96)
    {
        Birak();
        var iptal = sonuncu.Token;
        var liste = new List<(Oge Oge, Action<bool, bool, ImageSource?> Bitti, ImageSource? Hazir)>();
        foreach (var (o, b) in istekler) liste.Add((o, b, bellek.GetValueOrDefault(o.Yol)));
        if (liste.Count == 0) return;
        // Windows'un simge parçaları STA iş parçacığı ister.
        var t = new Thread(() =>
        {
            foreach (var (o, bitti, hazir) in liste)
            {
                if (iptal.IsCancellationRequested) return;
                var (var_, klasor, resim) = (false, false, hazir);
                try
                {
                    var yol = Kabuk.AcilacakYol(o);
                    var_ = yol is not null;
                    klasor = yol is not null && System.IO.Directory.Exists(yol);
                    if (resim is null && yol is not null && !klasor && !Kabuk.Internet(yol) && (kucukResim ? Kabuk.Simge(yol, 320, 200, true) : Kabuk.Simge(yol, boyut)) is var (en, boy, bit))
                    {
                        resim = BitmapSource.Create(en, boy, 96, 96, PixelFormats.Pbgra32, null, bit, en * 4);
                        resim.Freeze();
                    }
                }
                catch (Exception h) { Kayit.Yaz("simge okunamadı", h); }
                ekran.BeginInvoke(DispatcherPriority.Background, () =>
                {
                    if (sakla && !kapali && resim is not null) bellek[o.Yol] = resim;
                    if (!iptal.IsCancellationRequested) bitti(var_, klasor, resim);
                });
            }
        }) { IsBackground = true, Name = "simgeler" };
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
    }

    /// <summary>Dosya değişti; simgesi yeniden okunsun.</summary>
    public void Unut(string yol) => bellek.Remove(yol);

    /// <summary>
    /// Sayfa kapandı: okunan resimler de bırakılır. Windows, içine imleç konmuş arama kutusunu elinde tutar;
    /// kutu sayfaya, sayfa buraya bağlı olduğundan resimler her açılışta birikirdi.
    /// </summary>
    public void Kapat() { kapali = true; Birak(); bellek.Clear(); }

    public void Birak() { sonuncu.Cancel(); sonuncu = new(); }
}
