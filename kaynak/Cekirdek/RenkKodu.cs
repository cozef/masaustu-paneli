using System.Globalization;

namespace MasaustuPaneli.Cekirdek;

/// <summary>Renk kodu hesapları. Kod hep #RRGGBB biçiminde tutulur.</summary>
internal static class RenkKodu
{
    /// <summary>Yazılanı düzeltir: "3a86f0", "#fff" kabul edilir. Anlaşılmazsa boş döner.</summary>
    public static string? Duzelt(string? yazi)
    {
        var y = (yazi ?? "").Trim().TrimStart('#');
        if (y.Length == 3) y = string.Concat(y.Select(c => $"{c}{c}"));
        return y.Length == 6 && y.All(char.IsAsciiHexDigit) ? "#" + y.ToUpperInvariant() : null;
    }

    public static (byte R, byte G, byte B) Coz(string kod)
    {
        var s = int.Parse(kod.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return ((byte)(s >> 16), (byte)(s >> 8), (byte)s);
    }

    public static string Karistir(string a, string b, double oran)
    {
        var (x, y) = (Coz(a), Coz(b));
        byte K(byte p, byte q) => (byte)Math.Round(p + (q - p) * oran);
        return $"#{K(x.R, y.R):X2}{K(x.G, y.G):X2}{K(x.B, y.B):X2}";
    }

    public static double Parlaklik(string kod)
    {
        static double D(byte b) { var c = b / 255.0; return c <= .04045 ? c / 12.92 : Math.Pow((c + .055) / 1.055, 2.4); }
        var (r, g, b) = Coz(kod);
        return .2126 * D(r) + .7152 * D(g) + .0722 * D(b);
    }

    /// <summary>1 = aynı, 21 = siyah ile beyaz.</summary>
    public static double Karsitlik(string a, string b)
    {
        var (x, y) = (Parlaklik(a), Parlaklik(b));
        return (Math.Max(x, y) + .05) / (Math.Min(x, y) + .05);
    }

    public const string Koyu = "#10141F", Acik = "#FFFFFF";
    /// <summary>Zeminin üstünde en rahat okunan yazı rengi.</summary>
    public static string YaziRengi(string zemin) => Karsitlik(zemin, Acik) >= Karsitlik(zemin, Koyu) ? Acik : Koyu;
    public static string SimgeCizgisi(string zemin) => Parlaklik(zemin) > .36 ? Koyu : Acik;
}
