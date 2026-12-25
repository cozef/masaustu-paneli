# Değişiklikler

## 1.0.0 (ilk sürüm)
- Kurulum dosyası (44 MB, yönetici izni istemez) ve kurmadan çalışan zip (56 MB); .NET ikisinin de içinde. Bellek: açılışta 28 MB, sayfa gezince 36-48 MB; sekiz tekrarda birikmedi.
- Çubuğun başında kullanıcının seçtiği kurt var: kutusuz, her zemin renginde durur, üstüne gelince gözlerinden bakana doğru alev çıkar. Kategorilerden çizgiyle ayrılır.
- Emoji kartı yazı kutusunun üstünde, arada boşlukla açılır; yer darsa yazının üstüne binmez, kısalır.
- Dosya rafa yalnız klasör simgesinin üstüne bırakılınca girer; çubuğun başka yeri almaz. Hızlı not çubukta, karta girmeden açılır. Pano geçmişi panelin yanında açılır, seçilen yazdığın pencereye gider.
- Büyük bakım: ekran resimleri sayfası her açılışta 11 MB kadar biriktirmez (denemede 12 açılış: 167 MB yerine 40-48 MB); emoji kartı kapanınca belleği geri verir; kaydırırken kapanmaz, basılı Enter bir kez koyar, bozuk resim öbürlerini gizlemez. Hızlı nota da emoji konur. Hazır mesaj ve sesli yazı hep yazılan pencereye gider.
- Aslı silinmiş kısayolun son kopyası panelden çıkarılınca Geri Dönüşüm Kutusu'na gider. Kaydedilemeyen hızlı not kaybolmaz, yeniden denenir. Ayar ve not dosyası diske indiğinden emin olunarak yazılır.
- Kurdun menüsünde Masaüstü: masaüstüne yeni düşen her şey kendiliğinden görünür, sayısı kurdun üstünde yazar; tutup kategorisine bırakılır. Dosyalar yerinden oynamaz.
- Emoji ve mesaj kartı (Alt + E veya çubuktaki gülen yüz): yazı yazılan yerin üstünde açılır. 845 renkli emoji Türkçe aranır, son kullanılanlar üstte durur; kullanıcı kendi resim ve GIF'lerini yükler; hazır mesajlara ayrı kısayol verilebilir.
- Ayarlar > Kutu: çubuğun köşeleri (kareden tam yuvarlağa), çerçevesinin ve ara çizgilerinin kalınlığı ve rengi. Canlı örnek ve altı hazır tasarım var.
- Baştaki simgenin menüsü: tıklayınca küçük bir menü açılır (bilgisayar, oturum klasörü, ayarlar, hesap makinesi). Üstüne gelince çubuk büyümez. Ekle, Düzenle ve simgeye dosya bırakma ile doldurulur; kategorilerden ayrıdır.
- Eski indirilenler: İndirilenler > Eskileri temizle. 1, 3 veya 6 aydan eskiler listelenir; seçilenler sorulduktan sonra Geri Dönüşüm Kutusu'na gider.
- Çubuğun yeni düzeni: kategoriler, dosyalar ve tek kutuda toplanan araçlar (arama, ekran resmi, sesli yazı); fazla çizgiler kalktı. Raf büyük bir açık klasör oldu: dosya gelince ışır, bekleyenler içinden görünür, tutup sürükleyince hepsi birden gider.
- Raf kartı: klasör simgesine bırakılan dosya, klasör veya adres orada bekler, sonra istenen yere sürüklenir. Dosya taşınmaz, aslı yerinde kalır. Bırakılan raftan çıkar (Ayarlar > Davranış), "Geri koy" ile döner. Hepsi birden de sürüklenir; taşımak için sağ tık > Taşımak için kes.
- Açık programın simgesinin altında çizgi durur. Basınca ikinci kez açılmaz, penceresi öne gelir; yenisi için sağ tık > Yeni pencere aç (Ayarlar > Davranış'tan kapatılabilir).
- Programın veya klasörün simgesi değiştirilebilir (sağ tık > Simgesini değiştir): hazır simgeler, renkler veya kendi resmin. Dosyanın kendisi değişmez.
- Bilgisayarla birlikte başlama (Ayarlar > Davranış). Kapalı gelir.
- Ayarlar > Kısayollar: her karta, programa ve klasöre her yerden çalışan tuş verilir. Aynı tuş açık kartı kapatır. Bir tuş iki işe verilmez; başka programın kullandığı tuş alınmaz.
- Tuşla panelde arama: panel arama kutusu hazır açılır, Enter ilk sonucu açar, aşağı ok sonuçlara geçer.
- Seçili yazıyı arama: hangi programda olursan ol seçtiğin yazı tarayıcının kendi arama motorunda aranır. Yazı kopyalanarak okunur, panodaki eski yazı, resim veya dosya geri konur.
- Esc paneli kapatınca çalıştığın pencereye dönülür.

## 0.4.0
- Yer kilidi (Ayarlar > Konum): kenara yapışık çubuk kilitli gelir, yanlışlıkla sürüklenmez.
- Çubuk büyüyünce CPU, RAM, GPU gizlenir, saat kalır (Ayarlar > Görünüm'den kapatılabilir).
- Kartların arası değişince alttaki sayfa da çubukla aynı genişliğe gelir.
- Ayarlar > Tarayıcı: panelin kullanacağı tarayıcı seçilir. Atanan kısayol tuşu her yerden yeni sekme açar, imleç arama çubuğunda bekler. Paneldeki internet adresleri de o tarayıcıda açılır; Windows'un ayarı değişmez.
- Çubuğun sağ tık menüsünde yalnız Ayarlar ve Kapat var; konum ve önde kalma Ayarlar'dadır.
- Kartların içi, çerçevesi ve işareti ayrı ayrı renklenir; İndirilenler ve Ekran resmi kartları da dahil. Panelin çerçevesi de renk alır. Karta basınca kendi sayfası açılır.
- 200'den fazla simge: Windows'un kendi simge yazı tipinden, gruplu ve aranabilir. Dışarıdan bir şey indirilmez.
- "İlk renklere dön" artık önce sorar; simgelere dokunmaz.
- Ayarlar baştan tasarlandı: solda Görünüm, Konum, Davranış, Kategoriler, Renkler; sağda yalnız seçilen bölüm. Konum'da ekranların küçük resmi var, istenen kenara basılır. Alttaki araç sırası bu sayfada görünmez.
- Bir şey açılınca çubuk beklemeden küçülür (veya arkaya geçer); fare kenarda kalsa da ayrılmadan yeniden çıkmaz.
- Düzeltme: sağ tık menüsünden bir şey seçince çubuk açık takılıp kalıyordu.
- "Öbür pencerelerin önünde kalsın" kapalıyken çubuk pencerelerin arkasında durur; fare ekranın o kenarında, çubuğun hizasında bekleyince öne çıkar, çekilince arkaya döner. Bekleme Ayarlar'da: Kısa 0,4, Orta 0,8, Uzun 1,5 saniye. Bir şey sürüklenirken en az 1,5 saniye.
- Uygulamanın simgesi var. Kısayola basınca çubuk pencerelerin önüne gelir ve kısa süre açılır; panel zaten açıksa da böyledir.
- Çubuk üste, alta, sola veya sağa yapışır (Ayarlar > Konum). Solda ve sağda dikey durur, sayfalar yana açılır. Kenar boyunca kaydırınca yapışık kalır, uzağa bırakınca serbest olur.
- Ayarlar'da kartların arası: Bitişik, Dar, Orta, Geniş. İstenirse kartların adları gizlenir. Kart genişliği artık adı kadardır, uzun adlar kesilmez.
- Sığmayan çubuk sırayla aralığı kısar, küçülür, adları gizler.
- "Hep üstte dursun" seçeneğinin adı "Öbür pencerelerin önünde kalsın" oldu; üst kenar sanılıyordu.
- Düzeltme: fare kenarda gezinince çubuk açılıp kapanıyordu. Kapanma sayacı fare çıkınca baştan başlamıyordu; artık fare kesintisiz 0,7 saniye dışarıda kalmadan kapanmaz, kenarda 14 piksel pay var.
- Fare çubuğun üstünden geçip giderken açılmaz (açılma beklemesi 130 yerine 200 ms).
- Düzeltme: açık çubuğu tutup biraz çekmek küçük hâlini ekranın öbür ucuna atıyordu. Taşırken çubuk küçülür ve farenin altında kalır.
- Çubukta ekran resmi alma ve sesli yazma düğmeleri. Windows'un kendi araçlarını açar (Win+Shift+S, Win+H).
- Panelin altında araç sırası: pano geçmişi (Win+V), hızlı not, masaüstü simgelerini gizle ve göster, kilitle, çöpü boşalt.
- Araç açılırken önce kullanıcının yazdığı pencere öne alınır; yazı ve pano oraya gider.
- Hızlı not yazarken kendiliğinden kaydedilir (`%APPDATA%\MasaustuPaneli\not.txt`). Dosya okunamıyorsa üstüne yazılmaz.
- Çöp boşaltma öğe sayısını ve boyutunu söyleyip sorar; hazır yanıt "Hayır"dır.
- Dar ekranda bütün büyük düğmeler birlikte daralır, çubuk tek sırada kalır.
- Ölçüm: açılışta 24 MB, bütün sayfalar gezildikten sonra 79-83 MB, tekrarlayınca artmıyor.

## 0.3.0
- Çubukta "İndirilenler" ve "Ekran resmi" düğmeleri. Klasörlerin yeri Windows'a sorulur, dosyalar yerinde kalır.
- İndirilenler: en yenisi başta, zamanı ve boyutu, "Yerini göster"; inmekte olan dosya "İniyor…" diye görünür.
- Ekran resimleri: küçük resimler, tıklayınca açma, "Kopyala" (hem resim hem dosya olarak), 48'er 48'er eskiye gitme.
- Sayfa açıkken yeni gelen kendiliğinden görünür; kapalıyken klasör izlenmez.
- İki düğmenin rengi de renk sayfasında. Dar ekranda kategori düğmeleri biraz daralır.
- Panel kapanınca resimlerin belleği geri verilir. Kapanan sayfanın bellekte kalması düzeltildi.
- Ölçüm: açılışta 25 MB. Bütün sayfalar gezilip kapandıktan sonra 75-81 MB, tekrarlayınca artmıyor. 144 resim açıkken 113 MB'a çıkıyor.

## 0.2.0
- Üstüne gelince kategoriler çıkar, tıklayınca içi açılır. Altta yer yoksa yukarı açılır.
- Öğe ekleme: masaüstünden sürükleyerek veya "+ Ekle" ile (masaüstündekiler, kurulu programlar, klasör, dosya). İnternet adresi de bırakılabilir.
- Öğeyi kategoriler arasında sürükleme, sıralama, panelde adını değiştirme, panelden çıkarma. Asıl dosyalara dokunulmaz.
- Kısayolların kopyası saklanır; masaüstündeki silinse de panelden açılır.
- Bütün kategorilerde Türkçe harfe takılmayan arama.
- Renkler ve kategoriler sayfası: kutucuk veya renk kodu, simge, ad, sıra, ekleme ve silme, ilk renklere dönme.
- Ekran kartı sayacının geçici "veri yok" yanıtı artık hata sayılmıyor.
- Ölçüm: açılışta 25 MB (en çok 28), işlemcinin %0,05'i. Bütün sayfalar açılıp kapandıktan sonra 65 MB (en çok 81).

## 0.1.0
- Küçük çubuk: işlemci, bellek, ekran kartı, saat. Sürüklenir, yerini hatırlar, tam ekran uygulamada gizlenir.
- Çubuk %12 büyütüldü (kullanıcı isteği).
- Ölçüm: boşta 24 MB bellek (en çok 28), işlemcinin %0,04'ü.
- Plan ve proje düzeni yazıldı.
