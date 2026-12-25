using System.Windows;

namespace MasaustuPaneli.Moduller;

/// <summary>Panelin her özelliği bir modüldür. Yeni özellik için bunu uygula ve ModulListesi'ne ekle.</summary>
internal interface IModul : IDisposable
{
    string Ad { get; }

    /// <summary>Çubukta duracak görünüş. Bir kez istenir.</summary>
    FrameworkElement CubukGorunusu { get; }

    /// <summary>Çubuk büyüyünce yer açmak için gizlenebilir mi? (CPU, RAM, GPU)</summary>
    bool BuyuyunceGizle => false;

    /// <summary>Bilgiyi toplar. Arka planda çalışır, ekrana dokunmaz.</summary>
    void Olc();

    /// <summary>Toplanan bilgiyi ekrana yazar.</summary>
    void Goster();
}
