using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using ComVeri = System.Runtime.InteropServices.ComTypes.IDataObject;

namespace MasaustuPaneli.Cekirdek;

/// <summary>Windows Gezgini'yle ilgili işler: öğe tanıma, açma, simge alma, kurulu programlar.</summary>
internal static class Kabuk
{
    public const string UygulamaOnEki = @"shell:AppsFolder\";
    const string UygulamaKlasoru = "{4234d49b-0245-4df3-b780-3893943456e1}";

    [ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItem
    {
        void BindToHandler(nint b, ref Guid is_, ref Guid tur, [MarshalAs(UnmanagedType.IUnknown)] out object sonuc);
        void GetParent(out IShellItem ust);
        void GetDisplayName(uint bicim, out nint ad);
    }

    [ComImport, Guid("7e9fb0d3-919f-4307-ab2e-9b1860310c93"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItem2
    {
        void B1(); void B2(); void B3(); void B4(); void B5(); void B6(); void B7(); void B8(); void B9(); void B10(); void B11(); void B12(); void B13(); void B14(); // kullanılmayanlar, sıra bozulmasın
        [PreserveSig] int GetString(ref OzellikAnahtari a, out nint yazi);
    }
    [StructLayout(LayoutKind.Sequential)] struct OzellikAnahtari { public Guid Tur; public int No; }

    /// <summary>Kısayolun veya kurulu programın açtığı dosya, yanına yazdığı ekler ve görev çubuğu kimliği.</summary>
    public static ProgramHedefi KisayolHedefi(string yol)
    {
        if (Bul(yol) is not { } o) return new(null, "", null);
        try
        {
            string? Al(string tur, int no)
            {
                var a = new OzellikAnahtari { Tur = new(tur), No = no };
                if (((IShellItem2)o).GetString(ref a, out var p) != 0 || p == 0) return null;
                var s = Marshal.PtrToStringUni(p);
                Marshal.FreeCoTaskMem(p);
                return s;
            }
            return new(Al("B9B4B3FC-2B51-4A42-B5D8-324146AFCF25", 2), Al("436F2667-14E2-4FEB-B30A-146C53B5B674", 100) ?? "", Al("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3", 5));
        }
        finally { Marshal.ReleaseComObject(o); }
    }

    [ComImport, Guid("70629033-e363-4a28-a567-0db78006e6d7"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IEnumShellItems { [PreserveSig] int Next(uint adet, out IShellItem oge, out uint gelen); }

    [ComImport, Guid("b63ea76d-1f85-456f-a19c-48159efa858b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemArray
    {
        void BindToHandler(nint b, ref Guid is_, ref Guid tur, out nint sonuc);
        void GetPropertyStore(int f, ref Guid tur, out nint sonuc);
        void GetPropertyDescriptionList(nint a, ref Guid tur, out nint sonuc);
        void GetAttributes(int f, uint m, out uint sonuc);
        void GetCount(out uint adet);
        void GetItemAt(uint i, out IShellItem oge);
    }

    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemImageFactory { [PreserveSig] int GetImage(Boy boy, int bayrak, out nint resim); }

    [StructLayout(LayoutKind.Sequential)] struct Boy { public int En, Yukseklik; }
    [StructLayout(LayoutKind.Sequential)] struct ResimBasligi { public uint Uzunluk; public int En, Yukseklik; public ushort Kat, Bit; public uint Sikistirma, Boyut; public int X, Y; public uint A, B; }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHCreateItemFromParsingName(string yol, nint b, ref Guid tur, [MarshalAs(UnmanagedType.Interface)] out IShellItem? oge);
    [DllImport("shell32.dll")] static extern int SHCreateShellItemArrayFromDataObject(ComVeri veri, ref Guid tur, [MarshalAs(UnmanagedType.Interface)] out IShellItemArray? dizi);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(nint n);
    [DllImport("gdi32.dll")] static extern int GetDIBits(nint hdc, nint resim, uint ilk, uint satir, byte[]? bit, ref ResimBasligi b, uint kullanim);
    [DllImport("user32.dll")] static extern nint GetDC(nint p);
    [DllImport("user32.dll")] static extern int ReleaseDC(nint p, nint hdc);

    static IShellItem? Bul(string yol)
    {
        var tur = typeof(IShellItem).GUID;
        return SHCreateItemFromParsingName(yol, 0, ref tur, out var o) == 0 ? o : null;
    }

    static string? Ad(IShellItem o, uint bicim)
    {
        try { o.GetDisplayName(bicim, out var p); var s = Marshal.PtrToStringUni(p); Marshal.FreeCoTaskMem(p); return s; }
        catch (Exception h) when (h is COMException or ArgumentException or NotImplementedException) { return null; }
    }

    public static bool Internet(string yol) => Uri.TryCreate(yol, UriKind.Absolute, out var u) && (u.Scheme is "http" or "https");
    /// <summary>Dosyası olmayan yerler: Bu bilgisayar, Denetim Masası, Geri Dönüşüm Kutusu. Kurulu uygulamalar da böyle yazılır.</summary>
    public static bool Ozel(string yol) => yol.StartsWith("shell:", StringComparison.OrdinalIgnoreCase);
    const string OzelOnEki = "shell:";
    public const string Bilgisayar = "shell:::{20D04FE0-3AEA-1069-A2D8-08002B30309D}", AyarlarUygulamasi = UygulamaOnEki + "windows.immersivecontrolpanel_cw5n1h2txyewy!microsoft.windows.immersivecontrolpanel", HesapMakinesi = UygulamaOnEki + "Microsoft.WindowsCalculator_8wekyb3d8bbwe!App";

    /// <summary>Windows'un kendi yerleri; adları Windows'un dilinde gelir.</summary>
    public static List<Oge> WindowsYerleri()
    {
        var yollar = new List<string> { Bilgisayar, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), AyarlarUygulamasi, HesapMakinesi, "shell:::{26EE0668-A00A-44D7-9371-BEB064C98683}", "shell:::{645FF040-5081-101B-9F08-00AA002F954E}", "shell:::{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}" };
        foreach (var k in new[] { Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.MyPictures, Environment.SpecialFolder.MyMusic, Environment.SpecialFolder.MyVideos }) yollar.Add(Environment.GetFolderPath(k));
        var liste = new List<Oge>();
        foreach (var y in yollar)
        {
            if (y.Length == 0 || Bul(y) is not { } o) continue; // bu bilgisayarda yok
            liste.Add(new Oge { Yol = y, Ad = Ad(o, 0) is { Length: > 0 } ad ? ad : AdBul(y) });
            Marshal.ReleaseComObject(o);
        }
        return liste;
    }

    public static bool Uygulama(string yol) => yol.StartsWith(UygulamaOnEki, StringComparison.OrdinalIgnoreCase);

    public static string AdBul(string yol)
    {
        if (Internet(yol)) return new Uri(yol).Host.Replace("www.", "");
        if (Uygulama(yol)) return yol[UygulamaOnEki.Length..];
        var ad = Path.GetFileName(yol.TrimEnd('\\'));
        if (ad.Length == 0) return yol; // sürücü kökü
        return Path.GetExtension(ad).ToLowerInvariant() is ".lnk" or ".exe" or ".url" && !Directory.Exists(yol) ? Path.GetFileNameWithoutExtension(ad) : ad;
    }

    public static Oge Yap(string yol) => new() { Yol = yol, Ad = AdBul(yol) };

    /// <summary>Bırakılan şeyin içinden klasör, dosya, uygulama veya adresleri çıkarır.</summary>
    public static List<Oge> VeridenOku(System.Windows.IDataObject veri)
    {
        if (veri.GetDataPresent(System.Windows.DataFormats.FileDrop) && veri.GetData(System.Windows.DataFormats.FileDrop) is string[] yollar && yollar.Length > 0)
            return [.. yollar.Select(Yap)];
        var liste = new List<Oge>();
        if (veri.GetDataPresent("Shell IDList Array") && veri is ComVeri c)
        {
            var tur = typeof(IShellItemArray).GUID;
            if (SHCreateShellItemArrayFromDataObject(c, ref tur, out var dizi) == 0 && dizi is not null)
            {
                dizi.GetCount(out var adet);
                for (uint i = 0; i < adet; i++) { dizi.GetItemAt(i, out var o); if (Tani(o) is { } y) liste.Add(y); }
            }
            if (liste.Count > 0) return liste;
        }
        if (veri.GetDataPresent(System.Windows.DataFormats.UnicodeText) && veri.GetData(System.Windows.DataFormats.UnicodeText) is string s && Internet(s.Trim()))
            liste.Add(Yap(s.Trim()));
        return liste;
    }

    static Oge? Tani(IShellItem o)
    {
        if (Ad(o, 0x80058000) is { Length: > 0 } dosya) return Yap(dosya);
        var tam = Ad(o, 0x80028000) ?? "";
        if (tam.Contains(UygulamaKlasoru, StringComparison.OrdinalIgnoreCase) && Ad(o, 0x80018001) is { Length: > 0 } kimlik)
            return new Oge { Yol = UygulamaOnEki + kimlik, Ad = Ad(o, 0) ?? kimlik };
        if (tam.StartsWith("::{", StringComparison.Ordinal)) return new Oge { Yol = OzelOnEki + tam, Ad = Ad(o, 0) ?? tam }; // masaüstündeki "Bu bilgisayar" gibi
        return null;
    }

    /// <summary>Başlat menüsündeki bütün programlar (mağaza uygulamaları dâhil).</summary>
    public static List<Oge> KuruluProgramlar()
    {
        var liste = new List<Oge>();
        if (Bul("shell:AppsFolder") is not { } klasor) return liste;
        var (is_, tur) = (new Guid("94f60519-2850-4924-aa5a-d15e84868039"), typeof(IEnumShellItems).GUID);
        klasor.BindToHandler(0, ref is_, ref tur, out var s);
        var sira = (IEnumShellItems)s;
        while (sira.Next(1, out var o, out var n) == 0 && n == 1)
        {
            if (Ad(o, 0x80018001) is { Length: > 0 } kimlik && !Internet(kimlik)) liste.Add(new Oge { Yol = UygulamaOnEki + kimlik, Ad = Ad(o, 0) ?? kimlik });
            Marshal.ReleaseComObject(o);
        }
        return [.. liste.OrderBy(o => o.Ad, StringComparer.Create(new("tr-TR"), true))];
    }

    /// <summary>Kullanıcının ve ortak masaüstünün klasörü. Testler değiştirebilir.</summary>
    public static Func<IEnumerable<string>> MasaustuYerleri { get; set; } = () => new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.CommonDesktopDirectory }.Select(Environment.GetFolderPath).Where(Directory.Exists);

    /// <summary>Kullanıcının ve ortak masaüstünün içindekiler. Gizli dosyalar atlanır.</summary>
    public static List<Oge> Masaustundekiler()
    {
        var liste = new List<Oge>();
        foreach (var yol in MasaustuYerleri())
        {
            try
            {
                foreach (var y in Directory.EnumerateFileSystemEntries(yol))
                    if ((File.GetAttributes(y) & (FileAttributes.Hidden | FileAttributes.System)) == 0) liste.Add(Yap(y));
            }
            catch (Exception h) when (h is IOException or UnauthorizedAccessException) { Kayit.Yaz("masaüstü okunamadı", h); }
        }
        return [.. liste.OrderBy(o => o.Ad, StringComparer.Create(new("tr-TR"), true))];
    }

    /// <summary>Şu an açılabilecek yol: kendisi, o silindiyse saklanan kısayol kopyası. İkisi de yoksa boş.</summary>
    public static string? AcilacakYol(Oge o)
    {
        if (Internet(o.Yol)) return o.Yol;
        if (Ozel(o.Yol))
        {
            if (Bul(o.Yol) is not { } u) return null;
            Marshal.ReleaseComObject(u);
            return o.Yol;
        }
        if (Path.Exists(o.Yol)) return o.Yol;
        return o.Kopya is { Length: > 0 } k && File.Exists(k) ? k : null;
    }

    /// <summary>Testler gerçekten program açmasın diye değiştirilebilir.</summary>
    public static Action<ProcessStartInfo> Baslat { get; set; } = b => { using var _ = Process.Start(b); };

    /// <summary>Açar. Olmazsa kullanıcıya söylenecek yazıyı döndürür. İnternet adresi verilen tarayıcıda, yoksa Windows'un varsayılanında açılır.</summary>
    public static string? Ac(Oge o, string? tarayici = null)
    {
        if (AcilacakYol(o) is not { } yol) return $"\"{o.Ad}\" yerinde yok. Taşınmış veya silinmiş olabilir.";
        try
        {
            if (Internet(yol) && File.Exists(tarayici))
            {
                var b = new ProcessStartInfo(tarayici) { UseShellExecute = true };
                b.ArgumentList.Add(new Uri(yol).AbsoluteUri);
                Baslat(b);
                return null;
            }
            var klasor = File.Exists(yol) ? Path.GetDirectoryName(yol) ?? "" : "";
            Baslat(new ProcessStartInfo(yol) { UseShellExecute = true, WorkingDirectory = klasor });
            return null;
        }
        catch (System.ComponentModel.Win32Exception h) when (h.NativeErrorCode == 1223) { return null; } // kullanıcı izin penceresinde vazgeçti
        catch (Exception h) when (h is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
        {
            Kayit.Yaz("açılamadı", h);
            return $"\"{o.Ad}\" açılamadı: {h.Message}";
        }
    }

    public static void KlasordeGoster(Oge o)
    {
        if (AcilacakYol(o) is { } yol) Baslat(new ProcessStartInfo("explorer.exe", $"/select,\"{yol}\""));
    }

    /// <summary>Kısayolun küçük bir kopyasını panelin kendi klasörüne koyar; asıl dosyaya dokunmaz. Kısayol olup da kopyalanamadıysa hayır döner.</summary>
    public static bool KopyaAl(Oge o, string klasor)
    {
        if (Path.GetExtension(o.Yol).ToLowerInvariant() is not (".lnk" or ".url") || !File.Exists(o.Yol)) return true;
        try
        {
            var k = Path.Combine(klasor, "kisayollar", Guid.NewGuid().ToString("N") + Path.GetExtension(o.Yol));
            Directory.CreateDirectory(Path.GetDirectoryName(k)!);
            File.Copy(o.Yol, k);
            o.Kopya = k;
            return true;
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { Kayit.Yaz("kısayol kopyalanamadı", h); return false; }
    }

    /// <summary>Aynı şey hem kategoride hem menüde durabilsin diye ayrı bir öğe; kısayol kopyası da ayrıdır.</summary>
    public static (Oge Ikiz, bool Kopyalandi) Ikizi(Oge o, string klasor)
    {
        var yeni = new Oge { Ad = o.Ad, Yol = o.Yol };
        if (o.Kopya is { Length: > 0 } k && File.Exists(k)) 
        {
            var gecici = new Oge { Yol = k };
            var oldu = KopyaAl(gecici, klasor);
            yeni.Kopya = gecici.Kopya;
            return (yeni, oldu);
        }
        return (yeni, KopyaAl(yeni, klasor));
    }

    /// <summary>Testler gerçek çöp kutusuna dokunmasın diye değiştirilebilir.</summary>
    public static Action<string> KopyaCope { get; set; } = y => Araclar.CopeAt([y], 0);

    /// <summary>
    /// Yalnız panelin kendi kopyasını siler. Kendi klasörü dışındaki hiçbir şeye dokunmaz.
    /// Aslı artık yoksa bu kopya sonuncudur: silinmez, kendi adıyla Geri Dönüşüm Kutusu'na gider.
    /// </summary>
    public static void KopyaSil(Oge o, string klasor)
    {
        if (o.Kopya is { Length: > 0 } k && !File.Exists(o.Yol) && File.Exists(k) && AyniKlasor(k, Path.Combine(klasor, "kisayollar")))
            try
            {
                var adli = Path.Combine(klasor, "kisayollar", string.Concat(o.Ad.Split(Path.GetInvalidFileNameChars())) + Path.GetExtension(k));
                File.Move(k, adli, true);
                KopyaCope(adli);
                o.Kopya = null;
            }
            catch (Exception h) when (h is IOException or UnauthorizedAccessException) { Kayit.Yaz("kısayol çöpe gönderilemedi", h); }
        else if (Sil(o.Kopya, Path.Combine(klasor, "kisayollar"))) o.Kopya = null;
        ResimSil(o, klasor);
    }

    /// <summary>Seçilmiş simge resminin paneldeki kopyasını siler.</summary>
    public static void ResimSil(Oge o, string klasor) { if (Sil(o.Resim, Path.Combine(klasor, "simgeler"))) o.Resim = null; }

    static bool AyniKlasor(string yol, string klasor) => string.Equals(Path.GetDirectoryName(yol), klasor, StringComparison.OrdinalIgnoreCase);

    static bool Sil(string? k, string yer)
    {
        if (k is not { Length: > 0 } || !AyniKlasor(k, yer)) return false;
        try { File.Delete(k); } catch (Exception h) when (h is IOException or UnauthorizedAccessException) { Kayit.Yaz("panelin kopyası silinemedi", h); }
        return true;
    }

    /// <summary>Windows'un gösterdiği simge: 32 bit, üstten alta, saydamlığı çarpılmış.</summary>
    /// <param name="kucukResim">Resim dosyasında simge yerine Windows'un hazır küçük resmi alınır.</param>
    public static (int En, int Boy, byte[] Bit)? Simge(string yol, int enCok, int boyCok = 0, bool kucukResim = false)
    {
        if (Bul(yol) is not { } oge) return null;
        nint resim;
        // Windows nesnesi beklemeden bırakılır; yüzlerce resimde bellek birikmesin.
        try { if (((IShellItemImageFactory)oge).GetImage(new Boy { En = enCok, Yukseklik = boyCok == 0 ? enCok : boyCok }, kucukResim ? 0 : 4, out resim) != 0) return null; }
        finally { Marshal.ReleaseComObject(oge); }
        var hdc = GetDC(0);
        try
        {
            var b = new ResimBasligi { Uzunluk = 40 };
            if (GetDIBits(hdc, resim, 0, 0, null, ref b, 0) == 0 || b.En <= 0) return null;
            var (en, y) = (b.En, Math.Abs(b.Yukseklik));
            b = new ResimBasligi { Uzunluk = 40, En = en, Yukseklik = -y, Kat = 1, Bit = 32 };
            var bit = new byte[en * y * 4];
            if (GetDIBits(hdc, resim, 0, (uint)y, bit, ref b, 0) == 0) return null;
            var saydamVar = false;
            for (var i = 3; i < bit.Length && !saydamVar; i += 4) saydamVar = bit[i] != 0;
            if (!saydamVar) for (var i = 3; i < bit.Length; i += 4) bit[i] = 255; // saydamlığı olmayan eski simge
            return (en, y, bit);
        }
        finally { ReleaseDC(0, hdc); DeleteObject(resim); }
    }
}
