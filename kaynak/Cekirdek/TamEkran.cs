namespace MasaustuPaneli.Cekirdek;

/// <summary>Öndeki pencere, çubuğun durduğu ekranı tamamen kaplıyor mu? (oyun, tam ekran video)</summary>
internal static class TamEkran
{
    // Masaüstü, Başlat ve görev görünümü de ekranı kaplar ama tam ekran uygulama değildir.
    static readonly HashSet<string> WindowsunKendisi =
        ["Progman", "WorkerW", "Shell_TrayWnd", "Windows.UI.Core.CoreWindow", "XamlExplorerHostIslandWindow", "ForegroundStaging", "MultitaskingViewFrame"];

    /// <summary>Yalnız testler kapatır: o sırada açık bir oyun deneme penceresini gizlemesin.</summary>
    public static bool Bakilsin { get; set; } = true;

    public static bool Var(nint cubuk)
    {
        if (!Bakilsin) return false;
        var on = Win.GetForegroundWindow();
        if (on == 0 || on == cubuk || !Win.IsWindowVisible(on)) return false;
        var ekran = Win.MonitorFromWindow(cubuk, 2);
        if (Win.MonitorFromWindow(on, 2) != ekran || Win.Ekran(ekran) is not { } b) return false;
        if (!Win.GetWindowRect(on, out var p)) return false;
        return Kapliyor(p, b.Tamami, (long)Win.GetWindowLongPtr(on, -16)) && !WindowsunKendisi.Contains(Win.SinifAdi(on));
    }

    /// <summary>Başlık çubuğu olan büyütülmüş pencere tam ekran sayılmaz.</summary>
    public static bool Kapliyor(Win.Dikdortgen p, Win.Dikdortgen e, long bicim)
    {
        const long Baslik = 0x00C00000, Buyutulmus = 0x01000000;
        if ((bicim & Buyutulmus) != 0 && (bicim & Baslik) == Baslik) return false;
        return p.Sol <= e.Sol && p.Ust <= e.Ust && p.Sag >= e.Sag && p.Alt >= e.Alt;
    }
}
