using System.IO;
using MasaustuPaneli.Cekirdek;

namespace MasaustuPaneli.Moduller.Emoji;

/// <summary>emojiler.txt: "# Grup|simgesi" başlıkları, altında "emoji Türkçe adı ve aranacak kelimeler".</summary>
internal static class Emojiler
{
    internal sealed record Grup(string Ad, string Simge, List<string> Liste);

    static readonly Dictionary<string, string> adlar = [];
    public static List<Grup> Gruplar { get; } = Oku();

    static List<Grup> Oku()
    {
        var gruplar = new List<Grup>();
        using var o = new StreamReader(typeof(Emojiler).Assembly.GetManifestResourceStream("emojiler.txt")!);
        while (o.ReadLine() is { } satir)
        {
            if (satir.Length == 0) continue;
            if (satir.StartsWith("# ")) { var p = satir[2..].Split('|'); gruplar.Add(new(p[0], p[1], [])); continue; }
            var bosluk = satir.IndexOf(' ');
            gruplar[^1].Liste.Add(satir[..bosluk]);
            adlar[satir[..bosluk]] = satir[(bosluk + 1)..];
        }
        return gruplar;
    }

    public static string Ad(string emoji) => adlar.GetValueOrDefault(emoji, "");

    /// <summary>Aranan her sözcük geçmeli. Önce tam sözcük, sonra sözcük başı, en son içinde geçenler; adın başındaki sözcük öndedir.</summary>
    public static List<string> Ara(string aranan)
    {
        var sozler = Cekirdek.Kategoriler.Sade(aranan).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (sozler.Length == 0) return [];
        const int Yok = 9999;
        int Puan(string ad)
        {
            var parcalar = Cekirdek.Kategoriler.Sade(ad).Split(' ');
            var toplam = 0;
            foreach (var s in sozler)
            {
                var en = parcalar.Select((p, sira) => p == s ? sira : p.StartsWith(s, StringComparison.Ordinal) ? 100 + sira : p.Contains(s, StringComparison.Ordinal) ? 200 + sira : Yok).Min();
                if (en == Yok) return Yok;
                toplam += en;
            }
            return toplam;
        }
        return [.. adlar.Select(a => (a.Key, Puan: Puan(a.Value))).Where(x => x.Puan < Yok).OrderBy(x => x.Puan).Select(x => x.Key).Take(90)];
    }
}
