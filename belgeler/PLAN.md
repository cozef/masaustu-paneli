# Plan

Her sürüm tek başına kullanılabilir. Biri denenip beğenilmeden sonrakine geçilmez.

## 0.1 Küçük çubuk
Üstte duran gösterge: işlemci, bellek, ekran kartı, saat.
- Amaç: bu yolun gerçekten hafif olduğunu görmek.
- Dene: boşta bellek ve işlemci; iki ekran; farklı ekran ölçeği; uyku sonrası; tam ekran oyunda gizlenme.
- Ölçü: Görev Yöneticisi'nin gösterdiği bellek (yalnız programın kendisinin). Başlangıç noktası, 2026-12-25: boş WPF penceresi .NET 10 ile 59 MB, .NET Framework 4.8 ile 67 MB; Nexus 16 MB. Bu yüzden .NET 10 seçildi.
- Sonuç, 2026-12-25: 24 MB (en çok 28), işlemci %0,04. Hedef tuttu. Çizim ekran kartı yerine işlemciyle yapılıyor, bellek bu yüzden de az.
- Denendi: iki ekran, %175 ve %150 ölçek, takılı olmayan ekran, sürükleme, tam ekran pencere, bozuk ayar dosyası.
- Denenmedi: uyku sonrası, gerçek oyun, ekranı çalışırken takıp çıkarma.
- Karar: hedef boşta 100 MB altı bellek ve %1 altı işlemci. Tutmazsa devam etmeden yol yeniden konuşulur.

## 0.2 Kategoriler
Kategori ekleme, silme, adlandırma; öğeyi sürükleyip ekleme ve taşıma; tıklayınca açma; arama.
- Mağaza uygulamaları (`shell:AppsFolder`) da açılır.
- **Renk ayarı:** her kategorinin ve panelin rengi kutucuktan veya renk koduyla (`#3A86F0`) değişir, panel anında yenilenir, "İlk renklere dön" vardır. Kategori eklenince kutucuğu da gelir.
- Dene: yanlış renk kodu, çok açık ve çok koyu zeminde yazının okunması, renklerin yeniden açılışta durması.
- Denendi, 2026-12-25: aşağıdakilerin hepsi otomatik testle; bırakma Windows'un kendi arayüzünden. Bilgisayarı gerçekten yeniden başlatma denenmedi, ayar dosyasından geri okuma denendi. Gerçek fare: denenemedi (kullanıcı bilgisayar başındaydı).
- Dene: Türkçe harfli ve boşluklu yollar; silinmiş klasör; bozuk ayar dosyası; bilgisayar yeniden başlayınca kategorilerin durması.

## 0.3 İndirilenler ve ekran resimleri
Son dosyalar, küçük resimler, aç, kopyala, klasörde göster.
- Dene: boş klasör, çok sayıda resim, o anda inen dosya.
- Denendi, 2026-12-25: üçü de otomatik testle; ayrıca bozuk resim ve silinen dosya. Gerçek fare ve panodan başka programa yapıştırma denenmedi.

## 0.4 Hızlı araçlar
Ekran resmi alma, sesli yazma, pano geçmişi, hızlı not, masaüstü simgelerini gizle ve göster, kilitle, çöpü boşalt (sorarak).
- Dene: Türkçe sesli yazma; sesli yazarken yazının doğru pencereye gitmesi.
- Denendi, 2026-12-25: gönderilen tuşlar, not, simgeleri gizleme ve gösterme, çöp sorusu (sahte çöp kutusuyla). Kullanıcı deneyecek: Türkçe sesli yazma, yazının doğru pencereye gitmesi, ekran resmi alma, kilitleme, gerçek çöp boşaltma.

## 0.5 Nexus'un yerine geçme
Bitti, 1.0 ile çıkar: her karta ve programa kısayol tuşu, tuşla panelde arama, seçili yazıyı arama, açık programın altında işaret, açık olanı öne getirme, simge değiştirme, bilgisayarla birlikte açılma, dosya rafı, kurdun menüsü ve masaüstü, emoji ve mesaj kartı, eski indirilenleri sorarak çöp kutusuna gönderme.
- Dene: birkaç gün Nexus ile yan yana kullanım. Eksik yoksa ve kullanıcı isterse Nexus kaldırılır.

## 1.0 Günlük kullanım
İlk sürüm: ayar ekranı, simge, .NET istemeyen indirme paketi.

## 2.0 için bekleyenler
- Kartların arası adın uzunluğuna göre değil, eşit olsun.
- Dosyayı bir programın simgesine bırakıp onunla açma.
- Yedek alma ve geri yükleme, kurulum dosyası.
