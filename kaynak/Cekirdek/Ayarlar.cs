using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MasaustuPaneli.Cekirdek;

internal sealed class Ayarlar
{
    public int Surum { get; set; } = 1;
    public string? Ekran { get; set; }
    public double OranX { get; set; } = 0.5;
    public double OranY { get; set; } = 0.008;
    public bool HepUstte { get; set; } = true;

    /// <summary>Kişisel veriler repoda değil, burada durur. Denemelerde başka klasör verilebilir.</summary>
    public static string Klasor { get; } =
        Environment.GetEnvironmentVariable("MASAUSTUPANELI_VERI") is { Length: > 0 } k ? k
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MasaustuPaneli");

    static string Dosya(string klasor) => Path.Combine(klasor, "ayarlar.json");

    public static Ayarlar Oku(string klasor)
    {
        // Asıl dosya bozuksa bir önceki hâline, o da yoksa ilk ayarlara dönülür.
        foreach (var yol in new[] { Dosya(klasor), Dosya(klasor) + ".onceki" })
        {
            try
            {
                if (File.Exists(yol) && JsonSerializer.Deserialize(File.ReadAllBytes(yol), AyarJson.Default.Ayarlar) is { } a) return a;
            }
            catch (Exception h) when (h is JsonException or IOException or UnauthorizedAccessException) { Kayit.Yaz("ayarlar okunamadı", h); }
        }
        return new Ayarlar();
    }

    public void Yaz(string klasor)
    {
        try
        {
            Directory.CreateDirectory(klasor);
            var yol = Dosya(klasor);
            File.WriteAllBytes(yol + ".gecici", JsonSerializer.SerializeToUtf8Bytes(this, AyarJson.Default.Ayarlar));
            if (File.Exists(yol)) File.Replace(yol + ".gecici", yol, yol + ".onceki");
            else File.Move(yol + ".gecici", yol);
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { Kayit.Yaz("ayarlar yazılamadı", h); }
    }
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(Ayarlar))]
internal sealed partial class AyarJson : JsonSerializerContext;
