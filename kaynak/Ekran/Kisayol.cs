using MasaustuPaneli.Cekirdek;

namespace MasaustuPaneli.Ekran;

/// <summary>Tuş verilebilen bir iş. Sahip: kart, öğe veya genel işin adı.</summary>
internal sealed record Kisayol(string Ad, object Sahip, Func<KisayolTusu?> Oku, Action<KisayolTusu?> Yaz, Action Calistir)
{
    public const string Tarayici = "tarayici", Ara = "ara", Secili = "secili", Emoji = "emoji";
}
