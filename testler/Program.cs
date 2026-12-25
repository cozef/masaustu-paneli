// Dış paket kullanmayan küçük testler. Çalıştır: dotnet run --project testler
using System.IO;
using System.Windows;
using System.Windows.Controls;
using MasaustuPaneli.Cekirdek;
using MasaustuPaneli.Ekran;
using MasaustuPaneli.Moduller;
using MasaustuPaneli.Moduller.Gosterge;

var klasor = Path.Combine(Path.GetTempPath(), "panel-test-" + Guid.NewGuid().ToString("N"));
Environment.SetEnvironmentVariable("MASAUSTUPANELI_VERI", klasor);
int gecen = 0, kalan = 0;
void Bak(string ad, bool dogru) { if (dogru) gecen++; else { kalan++; Console.WriteLine("KALDI: " + ad); } }
static Win.Dikdortgen D(int a, int b, int c, int d) => new() { Sol = a, Ust = b, Sag = c, Alt = d };

var t = new Thread(() =>
{
    // Yer
    var ekran = D(0, 0, 2560, 1552);
    Bak("ortada", Yerlesim.Yer(ekran, 560, 90, .5, 0) == (1000, 0));
    Bak("soldaki ekran", Yerlesim.Yer(D(-1280, 0, 0, 720), 280, 50, 1, 1) == (-280, 670));
    Bak("dar ekran", Yerlesim.Yer(D(0, 0, 200, 40), 280, 50, .7, .7) == (0, 0));
    Bak("bozuk oran", Yerlesim.Yer(ekran, 560, 90, double.NaN, 9) == (0, 1462));
    var o = Yerlesim.Oran(ekran, D(300, 200, 860, 290));
    Bak("gidip gelme", Yerlesim.Yer(ekran, 560, 90, o.X, o.Y) == (300, 200));

    // Tam ekran
    var tam = D(0, 0, 2560, 1600);
    Bak("oyun", TamEkran.Kapliyor(tam, tam, 0x90000000));
    Bak("büyütülmüş pencere", !TamEkran.Kapliyor(D(-8, -8, 2568, 1608), tam, 0x15CF0000));
    Bak("yarım pencere", !TamEkran.Kapliyor(D(0, 0, 1280, 1600), tam, 0x90000000));

    // Ekran kartı toplamı
    Bak("kart yok", EkranKarti.EnYogun([]) == 0);
    Bak("aynı bölüm toplanır", EkranKarti.EnYogun([("pid_1_luid_0xA_phys_0_eng_0_engtype_3D", 20), ("pid_2_luid_0xA_phys_0_eng_0_engtype_3D", 15), ("pid_2_luid_0xB_phys_0_eng_0_engtype_3D", 30)]) == 35);
    Bak("100'ü geçmez", EkranKarti.EnYogun([("luid_1", 80), ("luid_1", 70)]) == 100);

    // Renk
    Bak("renk sınırları", Renkler.Yuk(64) == Renkler.Vurgu && Renkler.Yuk(65) == Renkler.Uyari && Renkler.Yuk(85) == Renkler.CokYuksek);

    // Ayarlar
    Bak("ilk açılış", Ayarlar.Oku(klasor).OranX == .5);
    new Ayarlar { OranX = .1 }.Yaz(klasor); new Ayarlar { OranX = .2 }.Yaz(klasor);
    Bak("saklanır", Ayarlar.Oku(klasor).OranX == .2);
    File.WriteAllText(Path.Combine(klasor, "ayarlar.json"), "{ bozuk");
    Bak("bozulursa öncekine döner", Ayarlar.Oku(klasor).OranX == .1);
    File.WriteAllText(Path.Combine(klasor, "ayarlar.json.onceki"), "");
    Bak("ikisi de bozuksa ilk ayar", Ayarlar.Oku(klasor).OranX == .5);

    // Gerçek okuma
    foreach (YuzdeModulu m in new YuzdeModulu[] { new Islemci(), new Bellek(), new EkranKarti() })
    {
        m.Oku(); Thread.Sleep(1100);
        var (y, a) = m.Oku();
        Console.WriteLine("  " + a);
        Bak(m.Ad + " okunur", y is >= 0 and <= 100);
        m.Dispose();
    }

    // Bozulan modül yalnız kendini kapatır
    SynchronizationContext.SetSynchronizationContext(null);
    var bozuk = new Sahte(true); var saglam = new Sahte(false);
    using var liste = new ModulListesi([bozuk, saglam]);
    for (var i = 0; i < 5; i++) liste.Yenile().GetAwaiter().GetResult();
    Bak("bozuk modül 3 hatada durur", bozuk.Sayi == 3);
    Bak("sağlam modül sürer", saglam.Sayi == 5);
});
t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join();
Directory.Delete(klasor, true);
Console.WriteLine($"{gecen} geçti, {kalan} kaldı");
return kalan;

sealed class Sahte(bool bozuk) : IModul
{
    public int Sayi;
    public string Ad => "sahte";
    public FrameworkElement CubukGorunusu { get; } = null!;
    public void Olc() { Sayi++; if (bozuk) throw new InvalidOperationException("deneme"); }
    public void Goster() { }
    public void Dispose() { }
}
