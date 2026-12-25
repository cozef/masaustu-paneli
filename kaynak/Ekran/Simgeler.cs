using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using MasaustuPaneli.Cekirdek;

namespace MasaustuPaneli.Ekran;

/// <summary>Panelin kendi çizdiği simgeler (24 x 24 çizgi).</summary>
internal static class Simgeler
{
    static readonly Dictionary<string, string> Cizgiler = new()
    {
        ["yildiz"] = "M12 5l2.1 4.4 4.8.6-3.5 3.3.9 4.7-4.3-2.3L7.700 18l.9-4.7L5.100 10l4.800-.6z",
        ["beyin"] = "M12 6v12M12 7.500a2.600 2.600 0 0 0-5 .5 2.800 2.800 0 0 0-1 5 2.800 2.800 0 0 0 3 4.300 2 2 0 0 0 3-.8M12 7.500a2.600 2.600 0 0 1 5 .5 2.800 2.800 0 0 1 1 5 2.800 2.800 0 0 1-3 4.300 2 2 0 0 1-3-.8",
        ["kare"] = "M7 7h3.500v3.500H7zM13.500 7H17v3.500h-3.500zM7 13.500h3.500V17H7zM13.500 13.500H17V17h-3.500z",
        ["oynat"] = "M9.500 7.500l7 4.500-7 4.500z",
        ["dunya"] = "M6,12A6,6 0 1 0 18,12A6,6 0 1 0 6,12Z M6 12h12M12 6c4 4 4 8 0 12M12 6c-4 4-4 8 0 12",
        ["arac"] = "M16.500 8.500a3.500 3.500 0 0 1-4.600 4.300L8.500 16.500 7 15l3.800-3.400A3.500 3.500 0 0 1 15 7l-1.800 2 1.500 1.500z",
        ["kutu"] = "M6.500 7h11v3h-11zM7.500 10v7h9v-7M10.500 12.500h3",
        ["indir"] = "M12 6.500v7.500M8.700 11l3.300 3.300 3.300-3.300M7 17.500h10",
        ["resim"] = "M6.500 7.500h11v9h-11zM7 15l3-3 2.300 2.300L14.500 12l2.700 2.700 M14,9.8A0.7,0.7 0 1 0 15.4,9.8A0.7,0.7 0 1 0 14,9.8Z",
        ["yol"] = "M7,8A1.5,1.5 0 1 0 10,8A1.5,1.5 0 1 0 7,8Z M14,16A1.5,1.5 0 1 0 17,16A1.5,1.5 0 1 0 14,16Z M8.500 9.500V13a3 3 0 0 0 3 3H14",
        ["bayrak"] = "M8.500 18V6.500h7.500l-1.800 2.700L16 12H8.500",
        ["cubuk"] = "M8 17v-4M12 17V7M16 17v-6",
        ["imi"] = "M8.500 6.500h7V17.500L12 15l-3.500 2.500z",
        ["dag"] = "M5.500 16.500l4.500-8 3 5 1.500-2 4 5z",
        ["nota"] = "M10 16V7.500l6-1V15 M7,16A1.5,1.5 0 1 0 10,16A1.5,1.5 0 1 0 7,16Z M13,15A1.5,1.5 0 1 0 16,15A1.5,1.5 0 1 0 13,15Z",
        ["balon"] = "M6.500 7.500h11v7.500h-6L8.500 17.500V15h-2z",
        ["bulut"] = "M8.500 16.500a2.800 2.800 0 0 1 0-5.500 3.800 3.800 0 0 1 7.300.5 2.500 2.500 0 0 1 0 5z",
        ["kod"] = "M9.500 8.500L6 12l3.500 3.500M14.500 8.500L18 12l-3.500 3.500",
        ["anahtar"] = "M7,12A2.5,2.5 0 1 0 12,12A2.5,2.5 0 1 0 7,12Z M12 12h6M16 12v2.500",
        ["harf"] = "M8 17l4-10 4 10M9.500 13.500h5",
        ["belge"] = "M8 6.500h5.500L16 9v8.500H8zM10 12h4M10 14.500h4",
        ["ara"] = "M5,10.5A5.5,5.5 0 1 0 16,10.5A5.5,5.5 0 1 0 5,10.5Z M14.6,14.6L19,19",
        ["gulen"] = "M3.5,12A8.5,8.5 0 1 0 20.5,12A8.5,8.5 0 1 0 3.5,12ZM8,14C9.5,17.3 14.5,17.3 16,14M9,9V10M15,9V10",
        ["kamera"] = "M4,9V6A2,2 0 0 1 6,4H9M15,4H18A2,2 0 0 1 20,6V9M20,15V18A2,2 0 0 1 18,20H15M9,20H6A2,2 0 0 1 4,18V15M9,12A3,3 0 1 0 15,12A3,3 0 1 0 9,12Z",
        ["mikrofon"] = "M9,6A3,3 0 0 1 15,6V11A3,3 0 0 1 9,11ZM5.5,11.5A6.5,6.5 0 0 0 18.5,11.5M12,18V21",
        ["pano"] = "M9,5H6.5A1.5,1.5 0 0 0 5,6.5V19.5A1.5,1.5 0 0 0 6.5,21H17.5A1.5,1.5 0 0 0 19,19.5V6.5A1.5,1.5 0 0 0 17.5,5H15M9,3H15V7H9ZM9,12H15M9,16H13",
        ["kalem"] = "M5,19L6,15L16.5,4.5L19.5,7.5L9,18Z",
        ["cerceve"] = "M7.5,6L16.5,6A4,4 0 0 1 20.5,10L20.5,14A4,4 0 0 1 16.5,18L7.5,18A4,4 0 0 1 3.5,14L3.5,10A4,4 0 0 1 7.5,6ZM13,9.5L13,14.5",
        ["goz"] = "M3,12C3,12 6.5,6 12,6C17.5,6 21,12 21,12C21,12 17.5,18 12,18C6.5,18 3,12 3,12ZM9.5,12A2.5,2.5 0 1 0 14.5,12A2.5,2.5 0 1 0 9.5,12Z",
        ["kilit"] = "M7,11H17A2,2 0 0 1 19,13V18A2,2 0 0 1 17,20H7A2,2 0 0 1 5,18V13A2,2 0 0 1 7,11ZM8,11V8A4,4 0 0 1 16,8V11",
        ["cop"] = "M5,7H19M10,7V4.5H14V7M7,7L8,19.5H16L17,7M10.5,10.5V16M13.5,10.5V16",
        ["konum"] = "M12,21C12,21 5.5,14.5 5.5,9.5A6.5,6.5 0 0 1 18.5,9.5C18.5,14.5 12,21 12,21ZM9.7,9.5A2.3,2.3 0 1 0 14.3,9.5A2.3,2.3 0 1 0 9.7,9.5Z",
        ["pencere"] = "M5.5,5H18.5A1.5,1.5 0 0 1 20,6.5V17.5A1.5,1.5 0 0 1 18.5,19H5.5A1.5,1.5 0 0 1 4,17.5V6.5A1.5,1.5 0 0 1 5.5,5ZM4,9H20",
        ["ekran"] = "M5.5,5H18.5A1.5,1.5 0 0 1 20,6.5V14.5A1.5,1.5 0 0 1 18.5,16H5.5A1.5,1.5 0 0 1 4,14.5V6.5A1.5,1.5 0 0 1 5.5,5ZM12,16V19.5M8.5,19.5H15.5",
        ["palet"] = "M12,4C12,4 6,10.5 6,14.5A6,6 0 0 0 18,14.5C18,10.5 12,4 12,4ZM9,14.5A3,3 0 0 0 12,17.5",
        ["arti"] = "M12,6V18M6,12H18",
        ["sol"] = "M14,7L9,12L14,17",
        ["sag"] = "M10,7L15,12L10,17",
        ["carpi"] = "M7.5,7.5L16.5,16.5M16.5,7.5L7.5,16.5",
    };
    static readonly Dictionary<string, Geometry> hazir = [];

    // Windows'un kendi simge yazı tipi; Windows 10'da eski adıyla bulunur
    static readonly Lazy<GlyphTypeface?> yaziTipi = new(() =>
    {
        foreach (var ad in new[] { "SegoeIcons.ttf", "segmdl2.ttf" })
        {
            var yol = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), ad);
            try { if (System.IO.File.Exists(yol)) return new GlyphTypeface(new Uri(yol)); }
            catch (Exception h) when (h is System.IO.IOException or System.IO.FileFormatException or NotSupportedException or UnauthorizedAccessException) { Kayit.Yaz("simge yazı tipi açılamadı", h); }
        }
        return null;
    });

    static bool Yazidan(string ad, out ushort sira)
    {
        sira = 0;
        return !Cizgiler.ContainsKey(ad) && int.TryParse(ad, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out var kod)
            && yaziTipi.Value?.CharacterToGlyphMap.TryGetValue(kod, out sira) == true;
    }

    public static bool Var(string ad) => Cizgiler.ContainsKey(ad) || Yazidan(ad, out _);

    /// <summary>Simgenin 24 x 24 içindeki çizimi: kendi simgelerimiz çizgi, Windows'unkiler dolu şekildir.</summary>
    static Path Ciz(string ad, double kalinlik, double buyukluk)
    {
        if (!Yazidan(ad, out var sira)) return new Path { Data = Cizgi(ad), StrokeThickness = kalinlik, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round };
        var anahtar = $"{ad}-{buyukluk}";
        if (!hazir.TryGetValue(anahtar, out var g))
        {
            // Yazıya çevirip okumak çizimi sıkışık biçime (StreamGeometry) getirir; yüzlerce simge bellekte yer tutmaz
            var t = Geometry.Parse(PathGeometry.CreateFromGeometry(yaziTipi.Value!.GetGlyphOutline(sira, buyukluk, buyukluk)).ToString(System.Globalization.CultureInfo.InvariantCulture)).Clone();
            var s = t.Bounds; // tam ortaya
            t.Transform = new TranslateTransform(12 - s.X - s.Width / 2, 12 - s.Y - s.Height / 2);
            t.Freeze();
            hazir[anahtar] = g = t;
        }
        return new Path { Data = g, StrokeThickness = .35, StrokeLineJoin = PenLineJoin.Round, Tag = "dolu" };
    }

    static Geometry Cizgi(string ad)
    {
        if (!Cizgiler.ContainsKey(ad)) ad = "kare";
        if (hazir.TryGetValue(ad, out var g)) return g;
        g = Geometry.Parse(Cizgiler[ad]);
        g.Freeze();
        return hazir[ad] = g;
    }

    /// <summary>Yalnız çizgi; rengi yazı rengini izler.</summary>
    public static FrameworkElement Duz(string ad, double boy)
    {
        var p = Ciz(ad, 1.7, 20);
        p.SetResourceReference(Shape.StrokeProperty, "Yazi");
        if (p.Tag is not null) p.SetResourceReference(Shape.FillProperty, "Yazi");
        return Kutula(boy, p);
    }

    /// <summary>Renkli kutu, isteğe bağlı çerçeve, ortada işaret.</summary>
    public static FrameworkElement Kart(Kart k, double boy)
    {
        var p = Ciz(k.Simge, 1.6, 14.5);
        p.Stroke = Renkler.Firca(k.Isaret ?? RenkKodu.SimgeCizgisi(k.Renk));
        if (p.Tag is not null) p.Fill = p.Stroke;
        var kutu = new Rectangle { Width = 24, Height = 24, RadiusX = 7, RadiusY = 7, Fill = Renkler.Gecis(k.Renk) };
        if (k.Cerceve is { } c) (kutu.Stroke, kutu.StrokeThickness) = (Renkler.Firca(c), 2);
        return Kutula(boy, kutu, p);
    }

    public static FrameworkElement Renkli(string ad, string renk, double boy) => Kart(new Kart { Simge = ad, Renk = renk }, boy);

    /// <summary>Kategori renginde klasör.</summary>
    public static FrameworkElement Klasor(string renk, double boy) => Kutula(boy,
        new Path { Data = Geometry.Parse("M2.5,6A2,2 0 0 1 4.500,4H9.500L12,6.500H19.500A2,2 0 0 1 21.500,8.500V12H2.500Z"), Fill = Renkler.Firca(RenkKodu.Karistir(renk, "#000000", .18)) },
        new Path { Data = Geometry.Parse("M2.5,10A1.500,1.500 0 0 1 4,8.500H20A1.500,1.500 0 0 1 21.500,10V18A2,2 0 0 1 19.500,20H4.500A2,2 0 0 1 2.500,18Z"), Fill = Renkler.Gecis(renk) });

    static readonly string[] kagitlar = ["#378ADD", "#1D9E75", "#BA7517"];

    /// <summary>Rafın büyük simgesi: ağzı açık klasör. Bekleyen dosyalar içinden başını çıkarır, gelen dosya ortada durur.</summary>
    public static FrameworkElement Raf(Kart k, double boy, int dosya = 0, bool gelen = false)
    {
        var c = new Canvas { Width = 56, Height = 52 };
        if (dosya == 0 && !gelen) c.RenderTransform = new TranslateTransform(0, -5); // boşken ortada dursun
        void Kagit(double x, double y, string renk, double egim)
        {
            var g = new Canvas { RenderTransform = new RotateTransform(egim, x + 7.5, 40) };
            var kagit = new Rectangle { Width = 15, Height = 30, RadiusX = 2.5, RadiusY = 2.5, Fill = Renkler.Firca(renk) };
            Canvas.SetLeft(kagit, x); Canvas.SetTop(kagit, y);
            g.Children.Add(kagit);
            g.Children.Add(new Path { Data = Geometry.Parse(FormattableString.Invariant($"M{x + 3.5},{y + 6}h8M{x + 3.5},{y + 10}h5")), Stroke = Brushes.White, StrokeThickness = 1.6, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
            c.Children.Add(g);
        }
        var cizgi = k.Cerceve is { } r ? Renkler.Firca(r) : null;
        c.Children.Add(new Path { Data = Geometry.Parse("M5,17a4,4 0 0 1 4,-4h12l5,5h21a4,4 0 0 1 4,4v23a4,4 0 0 1 -4,4H9a4,4 0 0 1 -4,-4z"), Fill = Renkler.Firca(RenkKodu.Karistir(k.Renk, "#000000", .38)), Stroke = cizgi, StrokeThickness = 2 });
        if (dosya > 1) Kagit(11, 9, kagitlar[0], -9);
        if (dosya > 2) Kagit(30, 9, kagitlar[2], 9);
        if (dosya > 0 || gelen) Kagit(20.5, gelen ? 1 : 5, kagitlar[dosya > 1 ? 1 : 0], 0);
        c.Children.Add(new Path { Data = Geometry.Parse("M9.5,26H46.5a4.5,4.5 0 0 1 4.5,4.5V45.500a4.5,4.5 0 0 1 -4.5,4.5H9.500a4.5,4.5 0 0 1 -4.5,-4.5V30.500a4.5,4.5 0 0 1 4.5,-4.5z"), Fill = Renkler.Gecis(k.Renk), Stroke = cizgi, StrokeThickness = 2 });
        c.Children.Add(new Path { Data = Geometry.Parse("M20,43h16"), Stroke = Renkler.Firca(k.Isaret ?? RenkKodu.Karistir(k.Renk, "#FFFFFF", .45)), StrokeThickness = 2.5, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
        return new Viewbox { Width = boy, Height = boy * 52 / 56, Child = c };
    }

    static Viewbox Kutula(double boy, params UIElement[] parcalar)
    {
        var c = new Canvas { Width = 24, Height = 24 };
        foreach (var p in parcalar) c.Children.Add(p);
        return new Viewbox { Width = boy, Height = boy, Child = c, SnapsToDevicePixels = true };
    }
}
