using System.Windows;
using MasaustuPaneli.Cekirdek;

namespace MasaustuPaneli.Ekran;

/// <summary>Modüllerin çubuktan isteyebildikleri.</summary>
internal interface IPanelEvi
{
    Ayarlar Ayarlar { get; }
    /// <summary>Şu an açık olan panelin sahibi (örneğin kategori). Kapalıysa boş.</summary>
    object? AcikSahip { get; }
    /// <summary>Panel açılınca, kapanınca veya başka sayfaya geçince.</summary>
    event Action? SahipDegisti;
    /// <summary>aracSirasi: alttaki pano, not, kilit sırası görünsün mü?</summary>
    void PanelAc(object sahip, FrameworkElement icerik, bool aracSirasi = true);
    void PanelKapat();
    /// <summary>Bir şey açıldı: panel kapanır, çubuk beklemeden küçülür ve fare kenardan ayrılmadan yeniden çıkmaz.</summary>
    void Cekil();
    /// <summary>Paneli kapatır, kullanıcının önceki penceresini öne alır, sonra işi yapar (ses ve pano oraya yazsın diye).</summary>
    void OncekineGec(Action sonra);
    /// <summary>Windows'un pano geçmişini verilen düğmenin yanında açar; seçilen, yazılan pencereye gider.</summary>
    void PanoGecmisi(FrameworkElement yani);
    /// <summary>Diske yazılamazsa hayır döner ve kullanıcıya söyler.</summary>
    bool Kaydet();
    event Action? Kaydedildi;
    /// <summary>Emoji ve mesaj kartını, yazı yazılan yerin üstünde açar; açıksa kapatır.</summary>
    void EmojiAc();
    /// <summary>Düğmeler, aralık veya kenar değişince çubuğu yeniden ölçer.</summary>
    void CubuguKur();
    /// <summary>Ekran verilmezse çubuk durduğu ekranda kalır.</summary>
    void Yapistir(string kenar, string? ekran = null);
    void OndeKalsin(bool evet);
    /// <summary>Yeni kısayol tuşu beklenirken evet yapılır.</summary>
    bool TusDinleniyor { get; set; }
    /// <summary>Tuş verilebilen bütün işler: genel, kartlar, programlar. Tuşlar Kaydet() ile Windows'a bildirilir.</summary>
    IEnumerable<Kisayol> Kisayollar();
    /// <summary>Başka bir programın kullandığı, bu yüzden bizde çalışmayan tuşlar.</summary>
    HashSet<KisayolTusu> Alinamayan { get; }
    void Bildir(string yazi);
    /// <summary>Pencere veya menü açıkken panel kapanmasın: using (ev.Tut()) { ... }</summary>
    IDisposable Tut();
}
