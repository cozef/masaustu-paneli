using System.Runtime.InteropServices;
using MasaustuPaneli.Cekirdek;

namespace MasaustuPaneli.Moduller.Gosterge;

internal sealed class Bellek() : YuzdeModulu("Bellek", "RAM")
{
    public override (double?, string) Oku()
    {
        var d = new Win.BellekDurumu { Uzunluk = (uint)Marshal.SizeOf<Win.BellekDurumu>() };
        if (!Win.GlobalMemoryStatusEx(ref d)) throw new InvalidOperationException("bellek okunamadı");
        const double GB = 1L << 30;
        return (d.Yuzde, $"Bellek {(d.Toplam - d.Bos) / GB:0.0} / {d.Toplam / GB:0.0} GB");
    }
}
