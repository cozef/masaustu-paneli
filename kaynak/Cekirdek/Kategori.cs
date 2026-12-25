using System.Globalization;
using System.Text.Json.Serialization;

namespace MasaustuPaneli.Cekirdek;

/// <summary>Kategorideki bir şey: klasör, dosya, kısayol, mağaza uygulaması veya internet adresi.</summary>
internal sealed class Oge
{
    public string Ad { get; set; } = "";
    public string Yol { get; set; } = "";
    /// <summary>Kısayolun panelde saklanan kopyası. Masaüstündeki silinirse bu açılır.</summary>
    public string? Kopya { get; set; }
    /// <summary>Kullanıcının seçtiği simge: hazır çizim. Boşsa Resim, o da boşsa kendi simgesi.</summary>
    public Kart? Gorunus { get; set; }
    /// <summary>Kullanıcının seçtiği resmin panelde saklanan küçük kopyası.</summary>
    public string? Resim { get; set; }
    public KisayolTusu? Kisayol { get; set; }
}

/// <summary>Çubuktaki bir kartın görünüşü.</summary>
internal class Kart
{
    /// <summary>Kutunun içi.</summary>
    public string Renk { get; set; } = "#75839B";
    /// <summary>Kutunun çevresi; boşsa çerçeve yok.</summary>
    public string? Cerceve { get; set; }
    /// <summary>İçindeki işaret; boşsa içe göre beyaz veya koyu seçilir.</summary>
    public string? Isaret { get; set; }
    public string Simge { get; set; } = "kare";
    public KisayolTusu? Kisayol { get; set; }

    public void Duzelt(string ilkRenk, string ilkSimge)
    {
        (Renk, Cerceve, Isaret) = (RenkKodu.Duzelt(Renk) ?? ilkRenk, RenkKodu.Duzelt(Cerceve), RenkKodu.Duzelt(Isaret));
        if (string.IsNullOrWhiteSpace(Simge)) Simge = ilkSimge;
        Kisayol = KisayolTusu.Duzelt(Kisayol);
    }
    public void IlkRengeDon(string renk) => (Renk, Cerceve, Isaret) = (renk, null, null);
}

internal sealed class Kategori : Kart
{
    public string Ad { get; set; } = "";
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

    /// <summary>Dört kareye tıklayınca açılan menünün ilk hâli.</summary>
    public static Kategori IlkMenu()
    {
        var oturum = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return new()
        {
            Ad = "Menü", Renk = "#3A86F0", Simge = "kare", Ogeler =
            [
                new() { Ad = "Bu bilgisayar", Yol = Kabuk.Bilgisayar, Gorunus = new() { Renk = "#3A86F0", Simge = "E7F8" } },
                new() { Ad = Kabuk.AdBul(oturum), Yol = oturum, Gorunus = new() { Renk = "#22A873", Simge = "E77B" } },
                new() { Ad = "Ayarlar", Yol = Kabuk.AyarlarUygulamasi, Gorunus = new() { Renk = "#75839B", Simge = "E713" } },
                new() { Ad = "Hesap makinesi", Yol = Kabuk.HesapMakinesi, Gorunus = new() { Renk = "#EE7A2E", Simge = "E8EF" } },
            ],
        };
    }

    /// <summary>Hazır kategorinin ilk rengi; sonradan eklenenler için sıradaki renk.</summary>
    public static string IlkRenk(string ad, int sira)
    {
        var ilk = Ilk();
        return ilk.Find(k => k.Ad == ad)?.Renk ?? ilk[sira % ilk.Count].Renk;
    }
}

internal sealed class PanelRenkleri
{
    public const string IndirilenlerIlk = "#5468E8", EkranIlk = "#B85CD6", RafIlk = "#E05252";
    public string Zemin { get; set; } = "#131828";
    /// <summary>Panelin çevresi; boşsa zemine göre soluk bir çizgi.</summary>
    public string? Cerceve { get; set; }
    /// <summary>Çubuğun içindeki ara çizgiler; boşsa çerçevenin rengi, o da boşsa soluk.</summary>
    public string? Cizgi { get; set; }
    public string Vurgu { get; set; } = "#5B9DFF";
    public string Uyari { get; set; } = "#FFC65C";
    public string CokYuksek { get; set; } = "#FF6B5C";
    public Kart IndirilenlerKarti { get; set; } = null!; // Ayarlar.Tamamla() doldurur
    public Kart EkranKarti { get; set; } = null!;
    public Kart RafKarti { get; set; } = null!;
    // 0.4 öncesinin yalnız renk tutan alanları: okunur, karta çevrilir, bir daha yazılmaz
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Indirilenler { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? EkranResimleri { get; set; }
}

/// <summary>Kategorilerin üstünde yapılan işler. Diskteki dosyalara dokunmaz.</summary>
internal static class Kategoriler
{
    static readonly CompareInfo Turkce = CultureInfo.GetCultureInfo("tr-TR").CompareInfo;

    public static bool Iceriyor(string metin, string aranan) =>
        Turkce.IndexOf(metin, aranan.Trim(), CompareOptions.IgnoreCase) >= 0
        || Turkce.IndexOf(Sade(metin), Sade(aranan.Trim()), CompareOptions.IgnoreCase) >= 0;

    // "koy" yazınca "Köy", "ilham" yazınca "İlham" da bulunsun
    internal static string Sade(string s) => s.Replace('ı', 'i').Replace('İ', 'i').Replace('I', 'i').ToLowerInvariant()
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
