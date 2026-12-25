namespace MasaustuPaneli.Ekran;

/// <summary>
/// Kartlar için seçilebilen simgeler. Kod, Windows'un kendi simge yazı tipindeki (Segoe Fluent Icons) yeridir;
/// adlar aramada kullanılır. Yeni simge eklemek için ilgili gruba "KOD ad" yazmak yeter.
/// </summary>
internal static class SimgeListesi
{
    public static readonly (string Grup, (string Kod, string Ad)[] Simgeler)[] Hepsi =
    [
        ("Panelin kendi simgeleri", Ayir("beyin beyin; yildiz yıldız; kare uygulamalar kareler; oynat oynat video; dunya dünya internet; arac araç tamir; kutu kutu depo; belge belge not; indir indir; resim resim; yol yol; bayrak bayrak; cubuk grafik çubuk; imi yer imi; dag dağ; nota nota müzik; balon konuşma mesaj; bulut bulut; kod kod; anahtar anahtar; harf harf yazı")),
        ("Genel", Ayir("E80F ev; E734 yıldız; EB51 kalp; E8A9 uygulamalar kareler; E74C uygulamalar şekiller; E713 ayarlar çark; E721 ara büyüteç; E718 raptiye sabitle; E7C1 bayrak; E8EC etiket; E71B bağlantı zincir; E723 ataç; E8D7 anahtar; E72E kilit; E785 açık kilit; E705 güvenlik kalkan kilit; EA18 kalkan koruma; E928 parmak izi; EA8F zil bildirim; E781 siren alarm; E7BA uyarı ünlem; E946 bilgi; E9CE soru yardım; E930 tamam onay; E8FB tik onay; E7E8 güç kapat; E945 şimşek hızlı; ECAD ateş; E82F ampul fikir; E719 hediye; E8E1 beğen; E76E gülen yüz; E728 favoriler; E81E katmanlar; F158 küp 3b; F272 hedef; E7B3 göz bak")),
        ("Yapay zekâ ve öğrenme", Ayir("E99A robot yapay zeka; E794 parıltı yapay zeka; F4A5 parıltı yıldız; EAB7 akıllı sohbet yapay zeka; EB78 akıllı metin yapay zeka; F277 sihir yapay zeka; E950 işlemci çip; EEA1 işlemci; F22C ağ bağlantı; F0B9 ağ düğüm; EBD2 küre ağ 3b; F196 deney şişe; E9F5 dişliler otomatik; EA86 yapboz eklenti; F5B5 satranç strateji; E7BE eğitim okul kep; E82D kitap; E736 açık kitap; E8F1 kitaplık")),
        ("Dosya ve depo", Ayir("E8B7 klasör; E838 açık klasör; E7C3 belge sayfa; F000 belge yazı; F571 belgeler; EA90 pdf; F012 zip sıkıştırılmış; E9F9 rapor grafik; E7B8 arşiv kutu; E74E kaydet disket; E896 indir; E898 yükle; E753 bulut; EBD3 buluttan indir; EDA2 disk; E88E usb bellek; E7F1 hafıza kartı; E958 cd disk; E74D çöp; E77F pano yapıştır; E8C8 kopyala; ED14 karekod; E749 yazıcı")),
        ("Medya ve tasarım", Ayir("E768 oynat; E786 video oynat; E714 kamera video; E722 fotoğraf makinesi; E91B resim; E8B9 resimler galeri; E8B2 film şerit; EC4F nota müzik; E8D6 müzik; E90B çalma listesi; E7F6 kulaklık; E720 mikrofon; E767 ses hoparlör; E7F5 hoparlör; E7F0 altyazı; E7C8 kayıt; EC57 yeniden oynat; E790 palet renk; E771 fırça boya; EF3C damlalık renk; E70F kalem; EDFB dolma kalem; E8C6 makas kes; E7A8 kırp; EB3C cetvel tasarım; E8AE şövale tablo; F4A9 gif; E789 megafon duyuru; E95D projeksiyon; EC24 el feneri")),
        ("İnternet ve iletişim", Ayir("E774 dünya internet; E909 yerküre; E701 kablosuz wifi; E704 yayın anten; EC05 verici anten; E95A podcast yayın; F117 akış rss; E715 posta mektup; E8C3 açık posta; E910 et işareti; E8BD mesaj; E8F2 sohbet; E717 telefon; E8EA cep telefonu; E724 gönder; E72D paylaş; F003 paylaşım; E77B kişi; E716 kişiler; E902 grup topluluk; E780 rehber; E8D4 kimlik kişi; E95B destek kulaklık; E702 bluetooth")),
        ("Bilgisayar ve araçlar", Ayir("E7F4 ekran masaüstü; E7F8 dizüstü bilgisayar; E977 bilgisayar; E703 cihazlar; E765 klavye; E962 fare; E90F anahtar tamir; EC7A aletler tornavida; EA99 süpürge temizlik; EBE8 böcek hata; E943 parantez kod; F54C kod; E756 komut terminal; E9E9 sürgü ayar; E71C süzgeç; E8EF hesap makinesi; F42F gösterge hız; EC4A ibre hız; F211 ekran kartı; EEA0 bellek ram; E83F pil; E80A ızgara tablo; E737 pencere; E8A1 haber gazete")),
        ("Not ve iş", Ayir("E70B yapışkan not; E932 not yaz düzenle; E762 yapılacaklar; EADF görev listesi; E8FD liste; E787 takvim; E823 saat; E916 kronometre süre; E81C geçmiş; E821 çanta iş; E731 bina şirket; E825 banka; E8C7 kart ödeme; E7BF sepet alışveriş; E9D2 grafik; EB05 pasta grafik; EAFC yükseliş kazanç; EB95 sertifika belge; E94C yüzde indirim")),
        ("Gezi ve yaşam", Ayir("ECAF konum; E800 harita; E816 yol tarif; E804 araba; E806 otobüs; E7C0 tren; E709 uçak; E7E3 gemi; E805 yürüyüş; EC32 kahve çay; ED56 pizza yemek; EC09 market torba; ED55 balon parti; E706 güneş; E708 ay gece; ED39 gün doğumu; E8BE yaprak doğa; EC0A yapraklar doğa; EB42 damla su; E95E sağlık nabız; EA79 kaplumbağa; EB25 gözlük; E7FC oyun kolu")),
        ("Sayılar", [.. Enumerable.Range(1, 10).Select(i => ($"{0xF145 + i:X4}", i.ToString()))]),
    ];

    static (string, string)[] Ayir(string s) => [.. s.Split("; ").Select(x => { var i = x.IndexOf(' '); return (x[..i], x[(i + 1)..]); })];
}
