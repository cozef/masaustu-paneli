using System.Windows;

namespace MasaustuPaneli.Cekirdek;

/// <summary>Öndeki programda seçili yazıyı okur. Kopyalama ile alır, sonra panoda ne varsa geri koyar.</summary>
internal static class SeciliYazi
{
    const ushort Ctrl = 0x11, Insert = 0x2D;

    /// <summary>Testler gerçek panoya ve tuşlara dokunmasın diye değiştirilebilir.</summary>
    public static Func<Task<string?>> Oku { get; set; } = Kopyala;

    /// <summary>
    /// Ctrl+C yerine Ctrl+Insert basılır: ikisi de kopyalar, ama Ctrl+C komut penceresinde çalışan programı durdurur.
    /// Seçili yazı yoksa boş döner.
    /// </summary>
    static async Task<string?> Kopyala()
    {
        if (!await Yazici.TuslarBiraksin()) return null;
        if (await Pano.Sakla() is not { Veri: var eski }) return null; // geri koyamayacağımız şeyin üstüne yazılmaz
        var sira = Pano.Sira();
        Araclar.TusGonder([Ctrl, Insert]);
        for (var n = 0; Pano.Sira() == sira; n++) { if (n > 40) { GecGelirse(eski, sira); return null; } await Task.Delay(15); }
        await Task.Delay(40); // program bütün biçimleri yazsın
        var yazi = await Pano.Dene(() => Clipboard.ContainsText() ? Clipboard.GetText() : null);
        if (eski is not null) await Pano.Koy(eski);
        return yazi;
    }

    /// <summary>Yavaş program kopyayı geç koyarsa panodaki eski şey yine geri gelsin. Kullanıcı bu arada kendisi kopyalıyorsa karışılmaz.</summary>
    static async void GecGelirse(DataObject? eski, uint sira)
    {
        // Sol tık, sağ tık, Ctrl: basılı mı veya son bakıştan beri basıldı mı
        static bool Dokundu() => new[] { 1, 2, 0x11 }.Count(t => (Win.GetAsyncKeyState(t) & 0x8001) != 0) > 0 /* hepsine bakılsın ki eskileri silinsin */;
        Dokundu();
        var onde = Win.GetForegroundWindow();
        for (var n = 0; n < 40 && eski is not null; n++)
        {
            await Task.Delay(50);
            if (Dokundu() || Win.GetForegroundWindow() != onde) return;
            if (Pano.Sira() != sira) { await Task.Delay(40); await Pano.Koy(eski); return; }
        }
    }

    /// <summary>Tek satıra indirir, aşırı uzunu keser.</summary>
    public static string Duzelt(string? s)
    {
        s = string.Join(' ', (s ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return s.Length > 400 ? s[..400] : s;
    }
}
