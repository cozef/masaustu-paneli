using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MasaustuPaneli.Cekirdek;

internal sealed class Ayarlar
{
    public int Surum { get; set; } = 2;
    public string? Ekran { get; set; }
    public double OranX { get; set; } = 0.5;
    public double OranY { get; set; } = 0.008;
    /// <summary>Hayır ise çubuk pencerelerin arkasında durur, fare ekranın kenarında bekleyince öne çıkar.</summary>
    public bool HepUstte { get; set; } = true;
    /// <summary>Öne çıkmak için kenarda bekleme, milisaniye.</summary>
    public int KenarBekleme { get; set; } = 800;
    /// <summary>Ust, Alt, Sol, Sag: o kenara yapışık. Boş: serbest, bırakıldığı yerde.</summary>
    public string? Kenar { get; set; }
    /// <summary>Yer kilidi. Boş: kullanıcı seçmedi, kenara yapışıkken kilitli sayılır.</summary>
    public bool? Kilit { get; set; }
    [JsonIgnore] public bool YeriKilitli => Kilit ?? Kenar is not null;
    /// <summary>Çubuk büyüyünce CPU, RAM, GPU gizlensin.</summary>
    public bool OlcerleriGizle { get; set; } = true;
    /// <summary>Program zaten açıksa ikinci kez açılmaz, penceresi öne gelir.</summary>
    public bool AcigiOneGetir { get; set; } = true;
    /// <summary>Rafta bekleyen dosyaların yerleri; dosyaların kendisi taşınmaz.</summary>
    public List<Oge> Raf { get; set; } = [];
    /// <summary>Raftan sürüklenip bir yere bırakılan, raftan çıksın.</summary>
    public bool RaftanCiksin { get; set; } = true;
    /// <summary>Kartların arası: 0 bitişik, 1 dar, 2 orta, 3 geniş.</summary>
    public int Aralik { get; set; } = 1;
    public bool Adlar { get; set; } = true;
    /// <summary>Kutunun köşe yuvarlaklığı: 0 kare, 30 tam yuvarlak.</summary>
    public int Kose { get; set; } = 18;
    /// <summary>Ekranın kenarına değen köşeler de yuvarlansın.</summary>
    public bool KenardaYuvarlak { get; set; }
    /// <summary>Kutunun çevresindeki çizgi, 0 ise yok. Boş: eski ayar; renk seçilmişse 2, seçilmemişse 1 olur.</summary>
    public int? CerceveKalinligi { get; set; }
    /// <summary>Kutunun içindeki ara çizgiler, 0 ise yok.</summary>
    public int CizgiKalinligi { get; set; } = 1;
    /// <summary>Paneldeki internet adresleri ve kısayol için tarayıcının yolu. Boş: Windows'un varsayılanı.</summary>
    public string? Tarayici { get; set; }
    /// <summary>Tarayıcıyı arama çubuğu hazır açan tuşlar. Boş: kısayol yok.</summary>
    public KisayolTusu? TarayiciTusu { get; set; }
    /// <summary>Paneli arama kutusu hazır açan tuşlar.</summary>
    public KisayolTusu? AramaTusu { get; set; }
    /// <summary>Seçili yazıyı internette arayan tuşlar.</summary>
    public KisayolTusu? SeciliTusu { get; set; }
    /// <summary>Emoji ve mesaj kartını açan tuşlar. İlk hâli Alt + E.</summary>
    public KisayolTusu? EmojiTusu { get; set; } = new(KisayolTusu.Alt, 0x45);
    public List<Mesaj> Mesajlar { get; set; } = Mesaj.Ilk();
    public const int EnCokSon = 27;
    /// <summary>Son kullanılan emojiler, en yenisi başta.</summary>
    public List<string> SonEmojiler { get; set; } = [];
    public PanelRenkleri Renkler { get; set; } = new();
    public List<Kategori> Kategoriler { get; set; } = null!; // Tamamla() doldurur

    /// <summary>Dört kareye tıklayınca açılan menü. Kategorilerden ayrıdır: aynı program ikisinde de durabilir.</summary>
    public Kategori Menu { get; set; } = null!;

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
                if (File.Exists(yol) && JsonSerializer.Deserialize(File.ReadAllBytes(yol), AyarJson.Default.Ayarlar) is { } a) return a.Tamamla(klasor);
            }
            catch (Exception h) when (h is JsonException or IOException or UnauthorizedAccessException)
            {
                Kayit.Yaz("ayarlar okunamadı", h);
                // Okunamayan dosya ezilip kaybolmasın, elle kurtarılabilsin.
                try { File.Copy(yol, Path.Combine(klasor, $"okunamayan-{DateTime.Now:yyyyMMdd-HHmmss}-{Path.GetFileName(yol)}"), true); }
                catch (Exception k) when (k is IOException or UnauthorizedAccessException) { }
            }
        }
        return new Ayarlar().Tamamla(klasor);
    }

    /// <summary>Eski sürümün ayarını yeniye çevirir, eksik veya anlamsız yerleri doldurur.</summary>
    Ayarlar Tamamla(string klasor)
    {
        Surum = 2;
        if (string.IsNullOrWhiteSpace(Tarayici)) Tarayici = null;
        (TarayiciTusu, AramaTusu, SeciliTusu, EmojiTusu) = (KisayolTusu.Duzelt(TarayiciTusu), KisayolTusu.Duzelt(AramaTusu), KisayolTusu.Duzelt(SeciliTusu), KisayolTusu.Duzelt(EmojiTusu));
        Mesajlar ??= [];
        Mesajlar.RemoveAll(m => string.IsNullOrWhiteSpace(m?.Metin));
        foreach (var m in Mesajlar) m.Kisayol = KisayolTusu.Duzelt(m.Kisayol);
        SonEmojiler ??= [];
        SonEmojiler.RemoveAll(string.IsNullOrWhiteSpace);
        Aralik = Math.Clamp(Aralik, 0, 3);
        (Kose, CizgiKalinligi) = (Math.Clamp(Kose, 0, 30), Math.Clamp(CizgiKalinligi, 0, 4));
        KenarBekleme = Math.Clamp(KenarBekleme, 100, 5000);
        if (Kenar is not ("Ust" or "Alt" or "Sol" or "Sag")) Kenar = null;
        var hazir = Kategoriler is null ? Baslangic(klasor) : null;
        Kategoriler ??= hazir ?? Kategori.Ilk();
        Kategoriler.RemoveAll(k => k is null);
        Menu ??= Kategori.IlkMenu();
        Menu.Ad = "Menü";
        for (var i = 0; i <= Kategoriler.Count; i++)
        {
            var k = i < Kategoriler.Count ? Kategoriler[i] : Menu;
            k.Ad ??= "Adsız";
            k.Duzelt(Kategori.IlkRenk(k.Ad, i), "kare");
            k.Ogeler ??= [];
            k.Ogeler.RemoveAll(o => string.IsNullOrWhiteSpace(o?.Yol));
            foreach (var o in k.Ogeler) { if (string.IsNullOrWhiteSpace(o.Ad)) o.Ad = Kabuk.AdBul(o.Yol); o.Kisayol = KisayolTusu.Duzelt(o.Kisayol); o.Gorunus?.Duzelt(k.Renk, "kare"); }
        }
        var (r, ilk) = (Renkler ??= new(), new PanelRenkleri());
        r.Zemin = RenkKodu.Duzelt(r.Zemin) ?? ilk.Zemin;
        r.Vurgu = RenkKodu.Duzelt(r.Vurgu) ?? ilk.Vurgu;
        r.Uyari = RenkKodu.Duzelt(r.Uyari) ?? ilk.Uyari;
        r.CokYuksek = RenkKodu.Duzelt(r.CokYuksek) ?? ilk.CokYuksek;
        (r.Cerceve, r.Cizgi) = (RenkKodu.Duzelt(r.Cerceve), RenkKodu.Duzelt(r.Cizgi));
        CerceveKalinligi = Math.Clamp(CerceveKalinligi ?? (r.Cerceve is null ? 1 : 2), 0, 6);
        (r.IndirilenlerKarti ??= new() { Renk = r.Indirilenler!, Simge = "indir" }).Duzelt(PanelRenkleri.IndirilenlerIlk, "indir");
        (r.EkranKarti ??= new() { Renk = r.EkranResimleri!, Simge = "resim" }).Duzelt(PanelRenkleri.EkranIlk, "resim");
        (r.RafKarti ??= new() { Renk = PanelRenkleri.RafIlk, Simge = "E81E" }).Duzelt(PanelRenkleri.RafIlk, "E81E");
        Raf ??= [];
        Raf.RemoveAll(o => string.IsNullOrWhiteSpace(o?.Yol));
        foreach (var o in Raf) if (string.IsNullOrWhiteSpace(o.Ad)) o.Ad = Kabuk.AdBul(o.Yol);
        r.Indirilenler = r.EkranResimleri = null;
        if (hazir is not null) // bir kez alınır, kısayolların kopyası da saklanır
        {
            foreach (var o in Kategoriler.SelectMany(k => k.Ogeler)) if (o.Kopya is null) Kabuk.KopyaAl(o, klasor);
            Yaz(klasor);
        }
        return this;
    }

    /// <summary>Hiç kategori yokken, varsa hazırlanmış listeyi (baslangic.json) alır.</summary>
    static List<Kategori>? Baslangic(string klasor)
    {
        try
        {
            var yol = Path.Combine(klasor, "baslangic.json");
            return File.Exists(yol) ? JsonSerializer.Deserialize(File.ReadAllBytes(yol), AyarJson.Default.ListKategori) : null;
        }
        catch (Exception h) when (h is JsonException or IOException or UnauthorizedAccessException) { Kayit.Yaz("başlangıç listesi okunamadı", h); return null; }
    }

    /// <summary>Kaydedilemezse hayır döner; kullanıcıya söylenmelidir.</summary>
    public bool Yaz(string klasor)
    {
        try
        {
            Directory.CreateDirectory(klasor);
            var yol = Dosya(klasor);
            File.WriteAllBytes(yol + ".gecici", JsonSerializer.SerializeToUtf8Bytes(this, AyarJson.Default.Ayarlar));
            if (File.Exists(yol)) File.Replace(yol + ".gecici", yol, yol + ".onceki");
            else File.Move(yol + ".gecici", yol);
            return true;
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { Kayit.Yaz("ayarlar yazılamadı", h); return false; }
    }
}

[JsonSourceGenerationOptions(WriteIndented = true, PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(Ayarlar))]
[JsonSerializable(typeof(List<Kategori>))]
internal sealed partial class AyarJson : JsonSerializerContext;
