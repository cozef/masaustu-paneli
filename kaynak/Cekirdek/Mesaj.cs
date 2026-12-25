namespace MasaustuPaneli.Cekirdek;

/// <summary>Sık yazılan hazır mesaj. Tuş verilirse kart açılmadan yazılır.</summary>
internal sealed class Mesaj
{
    public string Metin { get; set; } = "";
    public KisayolTusu? Kisayol { get; set; }

    public static List<Mesaj> Ilk() => [new() { Metin = "Eline sağlık, çok güzel olmuş 👏" }, new() { Metin = "Teşekkür ederim, sağ ol 🙏" }];
}
