using System.Globalization;

namespace MasaustuPaneli.Cekirdek;

/// <summary>Kategorideki bir şey: klasör, dosya, kısayol, mağaza uygulaması veya internet adresi.</summary>
internal sealed class Oge
{
    public string Ad { get; set; } = "";
    public string Yol { get; set; } = "";
    /// <summary>Kısayolun panelde saklanan kopyası. Masaüstündeki silinirse bu açılır.</summary>
    public string? Kopya { get; set; }
}

internal sealed class Kategori
{
    public string Ad { get; set; } = "";
    public string Renk { get; set; } = "#75839B";
    public string Simge { get; set; } = "kare";
    public List<Oge> Ogeler { get; set; } = [];

    public static List<Kategori> Ilk() =>
    [
        new() { Ad = "Beyinler", Renk = "#8B63F5", Simge = "beyin" },
        new() { Ad = "Yapay zekâ", Renk = "#1FA9BD", Simge = "yildiz" },
        new() { Ad = "Uygulamalar", Renk = "#22A873", Simge = "kare" },
        new() { Ad = "Medya", Renk = "#E0559F", Simge = "oynat" },
        new() { Ad = "İnternet", Renk = "#3A86F0", Simge = "dunya" },
        new() { Ad = "Araçlar", Renk = "#EE7A2E", Simge = "arac" },
        new() { Ad = "Notlar", Renk = "#E9B22B", Simge = "belge" },
        new() { Ad = "Depo", Renk = "#75839B", Simge = "kutu" },
    ];

    /// <summary>Hazır kategorinin ilk rengi; sonradan eklenenler için sıradaki renk.</summary>
    public static string IlkRenk(string ad, int sira)
    {
        var ilk = Ilk();
        return ilk.Find(k => k.Ad == ad)?.Renk ?? ilk[sira % ilk.Count].Renk;
    }
}

internal sealed class PanelRenkleri
{
    public string Zemin { get; set; } = "#131828";
    public string Vurgu { get; set; } = "#5B9DFF";
    public string Uyari { get; set; } = "#FFC65C";
    public string CokYuksek { get; set; } = "#FF6B5C";
    public string Indirilenler { get; set; } = "#5468E8";
    public string EkranResimleri { get; set; } = "#B85CD6";
}

/// <summary>Kategorilerin üstünde yapılan işler. Diskteki dosyalara dokunmaz.</summary>
internal static class Kategoriler
{
    static readonly CompareInfo Turkce = CultureInfo.GetCultureInfo("tr-TR").CompareInfo;

    public static bool Iceriyor(string metin, string aranan) =>
        Turkce.IndexOf(metin, aranan.Trim(), CompareOptions.IgnoreCase) >= 0
        || Turkce.IndexOf(Sade(metin), Sade(aranan.Trim()), CompareOptions.IgnoreCase) >= 0;

    // "koy" yazınca "Köy", "ilham" yazınca "İlham" da bulunsun
    static string Sade(string s) => s.Replace('ı', 'i').Replace('İ', 'i').Replace('I', 'i').ToLowerInvariant()
        .Replace('ö', 'o').Replace('ü', 'u').Replace('ş', 's').Replace('ç', 'c').Replace('ğ', 'g').Replace('â', 'a');

    public static List<(Kategori K, Oge O)> Ara(IEnumerable<Kategori> liste, string aranan) =>
        [.. from k in liste from o in k.Ogeler where Iceriyor(o.Ad, aranan) || Iceriyor(k.Ad, aranan)
            orderby Iceriyor(o.Ad, aranan) descending select (k, o)];

    public static bool AyniYer(string a, string b) => string.Equals(a.TrimEnd('\\'), b.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);

    public static Kategori? Bul(IEnumerable<Kategori> liste, string yol) => liste.FirstOrDefault(k => k.Ogeler.Exists(o => AyniYer(o.Yol, yol)));

    /// <summary>Yeni öğe ekler. Zaten bir kategorideyse oradan buraya taşır; adı ve kopyası kaybolmaz.</summary>
    public static void Koy(List<Kategori> liste, Oge yeni, Kategori hedef, Oge? onune = null)
    {
        if (onune is not null && AyniYer(onune.Yol, yeni.Yol)) return;
        var eski = Bul(liste, yeni.Yol);
        if (eski is not null)
        {
            var o = eski.Ogeler.Find(o => AyniYer(o.Yol, yeni.Yol))!;
            eski.Ogeler.Remove(o);
            yeni = o;
        }
        var i = onune is null ? -1 : hedef.Ogeler.IndexOf(onune);
        hedef.Ogeler.Insert(i < 0 ? hedef.Ogeler.Count : i, yeni);
    }
}
