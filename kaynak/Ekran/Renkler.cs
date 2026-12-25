using System.Windows.Media;

namespace MasaustuPaneli.Ekran;

/// <summary>Bütün renkler burada. Başka dosyaya renk yazılmaz.</summary>
internal static class Renkler
{
    public static readonly Brush Zemin = Firca("#FA131828"), Kenar = Firca("#40A0B4FF"), Ayrac = Firca("#22FFFFFF"), Iz = Firca("#26FFFFFF"),
        Yazi = Firca("#FFFFFF"), SonukYazi = Firca("#B9C3DC"), Vurgu = Firca("#5B9DFF"), Uyari = Firca("#FFC65C"), CokYuksek = Firca("#FF6B5C"),
        LogoMor = Firca("#B18CFF"), LogoMavi = Firca("#6DA2FF"), LogoTurkuaz = Firca("#7FE3FF");

    public static Brush Yuk(double yuzde) => yuzde >= 85 ? CokYuksek : yuzde >= 65 ? Uyari : Vurgu;

    static SolidColorBrush Firca(string kod)
    {
        var f = new SolidColorBrush((Color)ColorConverter.ConvertFromString(kod));
        f.Freeze();
        return f;
    }
}
