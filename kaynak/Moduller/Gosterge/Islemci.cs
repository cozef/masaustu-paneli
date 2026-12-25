using MasaustuPaneli.Cekirdek;

namespace MasaustuPaneli.Moduller.Gosterge;

internal sealed class Islemci() : YuzdeModulu("İşlemci", "CPU")
{
    long bos, toplam;

    public override (double?, string) Oku()
    {
        if (!Win.GetSystemTimes(out var b, out var c, out var k)) throw new InvalidOperationException("işlemci süresi okunamadı");
        var t = c + k; // çekirdek süresi boş süreyi de içerir
        var (fb, ft) = (b - bos, t - toplam);
        var ilk = toplam == 0;
        (bos, toplam) = (b, t);
        if (ilk || ft <= 0) return (null, "İşlemci ölçülüyor");
        var y = Math.Clamp(100.0 * (ft - fb) / ft, 0, 100);
        return (y, $"İşlemci %{y:0}");
    }
}
