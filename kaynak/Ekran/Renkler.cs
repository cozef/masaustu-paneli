using System.Windows;
using System.Windows.Media;
using MasaustuPaneli.Cekirdek;

namespace MasaustuPaneli.Ekran;

/// <summary>
/// Bütün renkler buradan çıkar. Ekrandaki parçalar fırçayı adıyla ister ({DynamicResource Yazi} gibi),
/// böylece ayar değişince hepsi birden yenilenir. Yazı ve çizgi rengi zemine göre kendiliğinden seçilir.
/// </summary>
internal static class Renkler
{
    public static Brush Iz { get; private set; } = null!;
    public static Brush Yazi { get; private set; } = null!;
    public static Brush SonukYazi { get; private set; } = null!;
    public static Brush Vurgu { get; private set; } = null!;
    public static Brush Uyari { get; private set; } = null!;
    public static Brush CokYuksek { get; private set; } = null!;
    public static event Action? Degisti;

    static Renkler() => Uygula(new PanelRenkleri());

    public static void Uygula(PanelRenkleri r)
    {
        var yazi = RenkKodu.YaziRengi(r.Zemin);
        Yazi = Firca(yazi);
        SonukYazi = Firca(RenkKodu.Karistir(yazi, r.Zemin, .24));
        Iz = Firca(yazi, .15);
        (Vurgu, Uyari, CokYuksek) = (Firca(r.Vurgu), Firca(r.Uyari), Firca(r.CokYuksek));
        if (Application.Current?.Resources is { } k)
        {
            (k["Yazi"], k["SonukYazi"], k["Iz"], k["Vurgu"]) = (Yazi, SonukYazi, Iz, Vurgu);
            k["Zemin"] = Firca(r.Zemin, .98);
            k["Kenar"] = Firca(yazi, .22);
            k["PanelKenari"] = r.Cerceve is { } c ? Firca(c) : k["Kenar"];
            k["Ayrac"] = Firca(yazi, .13);
            k["CubukCizgisi"] = (r.Cizgi ?? r.Cerceve) is { } z ? Firca(z) : k["Ayrac"];
            k["Kutu"] = Firca(yazi, .05);
            k["Ustunde"] = Firca(yazi, .11);
            k["Secili"] = Firca(r.Vurgu, .28);
            k["Uyari"] = Uyari;
            k["Vurgulu"] = Firca(r.Vurgu, .5);
            k["Bos"] = Brushes.Transparent;
        }
        Degisti?.Invoke();
    }

    public static Brush Yuk(double yuzde) => yuzde >= 85 ? CokYuksek : yuzde >= 65 ? Uyari : Vurgu;

    public static SolidColorBrush Firca(string kod, double saydamlik = 1)
    {
        var (r, g, b) = RenkKodu.Coz(kod);
        var f = new SolidColorBrush(Color.FromArgb((byte)Math.Round(255 * saydamlik), r, g, b));
        f.Freeze();
        return f;
    }

    public static Brush Gecis(string kod)
    {
        var f = new LinearGradientBrush(Firca(RenkKodu.Karistir(kod, "#FFFFFF", .2)).Color, Firca(kod).Color, 60);
        f.Freeze();
        return f;
    }
}
