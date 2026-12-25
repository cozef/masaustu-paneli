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

    static double Bol(double a, double b) => b <= 0 ? 0 : Sinirla(a / b);
    static double Sinirla(double d) => double.IsFinite(d) ? Math.Clamp(d, 0, 1) : 0;
}
