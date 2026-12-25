using System.Runtime.InteropServices;

namespace MasaustuPaneli.Moduller.Gosterge;

/// <summary>
/// Görev Yöneticisi'nin kullandığı Windows sayaçlarını okur. NVIDIA'nın kendi aracı kullanılmaz:
/// o, uyuyan ekran kartını uyandırıp pili yer. Birden çok kart varsa en yoğun olan gösterilir.
/// </summary>
internal sealed class EkranKarti() : YuzdeModulu("Ekran kartı", "GPU")
{
    // Geçici durumlar: o an okunacak veri yok (program kapandı, bilgisayar uykudan döndü). Hata sayılmaz.
    const uint GecersizVeri = 0xC0000BBA, VeriYok = 0x800007D5;
    const uint DahaCokVeri = 0x800007D2, OndalikliBicim = 0x200 | 0x8000;

    [StructLayout(LayoutKind.Explicit, Size = 24)]
    struct Oge { [FieldOffset(0)] public nint Ad; [FieldOffset(8)] public uint Durum; [FieldOffset(16)] public double Deger; }

    [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern uint PdhOpenQueryW(string? kaynak, nint veri, out nint sorgu);
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern uint PdhAddEnglishCounterW(nint sorgu, string yol, nint veri, out nint sayac);
    [DllImport("pdh.dll")] static extern uint PdhCollectQueryData(nint sorgu);
    [DllImport("pdh.dll")] static extern uint PdhGetFormattedCounterArrayW(nint sayac, uint bicim, ref uint boyut, out uint adet, nint tampon);
    [DllImport("pdh.dll")] static extern uint PdhCloseQuery(nint sorgu);

    nint sorgu, sayac, tampon;
    uint tamponBoyu;
    int deneme;
    bool ilk = true;
    readonly Lock kilit = new(); // kapanırken süren okuma bitmeden bellek bırakılmasın

    public override (double?, string) Oku()
    {
        using var _ = kilit.EnterScope();
        if (sorgu == 0)
        {
            Bak(PdhOpenQueryW(null, 0, out sorgu));
            var ekleme = PdhAddEnglishCounterW(sorgu, @"\GPU Engine(*)\Utilization Percentage", 0, out sayac);
            if (ekleme != 0)
            {
                PdhCloseQuery(sorgu);
                sorgu = 0;
                if (++deneme < 150) return (null, "Ekran kartı bekleniyor"); // bilgisayar yeni açıldı, sayaç birazdan gelir
                Bak(ekleme);
            }
        }
        var toplama = PdhCollectQueryData(sorgu);
        if (toplama == VeriYok) { ilk = true; return (null, "Ekran kartı bekleniyor"); }
        Bak(toplama);
        if (ilk) { ilk = false; return (null, "Ekran kartı ölçülüyor"); }

        uint adet = 0, sonuc = DahaCokVeri;
        for (var i = 0; i < 4 && sonuc == DahaCokVeri; i++)
        {
            var boy = tamponBoyu;
            sonuc = PdhGetFormattedCounterArrayW(sayac, OndalikliBicim, ref boy, out adet, tampon);
            if (sonuc != DahaCokVeri) break;
            Marshal.FreeHGlobal(tampon);
            tamponBoyu = boy + 4096;
            tampon = Marshal.AllocHGlobal((int)tamponBoyu);
        }
        if (sonuc is GecersizVeri or VeriYok) return (null, "Ekran kartı bekleniyor");
        Bak(sonuc);

        var ogeler = new List<(string, double)>((int)adet);
        for (var i = 0; i < adet; i++)
        {
            var o = Marshal.PtrToStructure<Oge>(tampon + i * 24);
            if (o.Durum <= 1 && o.Deger > 0) ogeler.Add((Marshal.PtrToStringUni(o.Ad) ?? "", o.Deger));
        }
        var y = EnYogun(ogeler);
        return (y, $"Ekran kartı %{y:0} (en yoğun olan)");
    }

    /// <summary>Aynı kartın aynı bölümünü kullanan programlar toplanır, en dolu bölüm alınır.</summary>
    public static double EnYogun(IEnumerable<(string Ad, double Deger)> ogeler) =>
        ogeler.GroupBy(o => { var n = o.Ad.IndexOf("luid_", StringComparison.Ordinal); return n < 0 ? o.Ad : o.Ad[n..]; })
              .Select(g => g.Sum(o => o.Deger)).DefaultIfEmpty(0).Max() is var m ? Math.Clamp(m, 0, 100) : 0;

    static void Bak(uint kod) { if (kod != 0) throw new InvalidOperationException($"ekran kartı sayacı okunamadı (0x{kod:X8})"); }

    public override void Dispose()
    {
        using var _ = kilit.EnterScope();
        if (sorgu != 0) PdhCloseQuery(sorgu);
        Marshal.FreeHGlobal(tampon);
        sorgu = tampon = 0;
    }
}
