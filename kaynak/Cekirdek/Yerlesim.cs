namespace MasaustuPaneli.Cekirdek;

/// <summary>
/// Çubuğun yerini piksel yerine oran olarak tutar (0 = sol/üst, 1 = sağ/alt).
/// Böylece ekran çözünürlüğü veya ölçeği değişince çubuk ekranın dışında kalmaz.
/// </summary>
internal static class Yerlesim
{
    public static (int X, int Y) Yer(Win.Dikdortgen alan, int en, int boy, double oranX, double oranY) =>
        (alan.Sol + (int)Math.Round(Math.Max(0, alan.En - en) * Sinirla(oranX)),
         alan.Ust + (int)Math.Round(Math.Max(0, alan.Boy - boy) * Sinirla(oranY)));

    public static (double X, double Y) Oran(Win.Dikdortgen alan, Win.Dikdortgen cubuk) =>
        (Bol(cubuk.Sol - alan.Sol, alan.En - cubuk.En), Bol(cubuk.Ust - alan.Ust, alan.Boy - cubuk.Boy));

    /// <summary>Panel açıkken: çubuk yerinden oynamaz, panel altına veya üstüne açılır, ekrandan taşmaz.</summary>
    public static (int X, int Y) PanelleYer(Win.Dikdortgen alan, int en, int boy, int panelBoyu, bool yukari, double oranX, double oranY)
    {
        var (x, y) = Yer(alan, en, boy - panelBoyu, oranX, oranY);
        if (yukari) y -= panelBoyu;
        return (x, Math.Clamp(y, alan.Ust, Math.Max(alan.Ust, alan.Alt - boy)));
    }

    /// <summary>Aşağıda yer yoksa ve yukarısı daha genişse panel yukarı açılır.</summary>
    public static bool YukariAc(Win.Dikdortgen alan, Win.Dikdortgen cubuk, int panelBoyu) =>
        cubuk.Alt + panelBoyu > alan.Alt && cubuk.Ust - alan.Ust > alan.Alt - cubuk.Alt;

    /// <summary>Sola veya sağa yapışık dikey çubuk için aynı hesap, eksenler yer değiştirerek yapılır.</summary>
    public static Win.Dikdortgen Cevir(Win.Dikdortgen d) => new() { Sol = d.Ust, Ust = d.Sol, Sag = d.Alt, Alt = d.Sag };

    static double Bol(double a, double b) => b <= 0 ? 0 : Sinirla(a / b);
    static double Sinirla(double d) => double.IsFinite(d) ? Math.Clamp(d, 0, 1) : 0;
}
