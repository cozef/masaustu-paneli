<div align="center">

<img src="kaynak/Resimler/kurt.png" width="110" alt="">

# Masaüstü Paneli

Masaüstündeki klasörleri, programları ve siteleri tek bir ince çubukta toplayan, Windows 11 için hafif bir panel.

**[İndir](https://github.com/cozef/masaustu-paneli/releases/latest)** · [English](README.en.md) · [Değişiklikler](DEGISIKLIKLER.md)

![Çubuk açılıyor, kategoriler geziliyor, arama yapılıyor](belgeler/resimler/gosterim.gif)

</div>

- **Dururken** küçük bir göstergedir: işlemci, bellek, ekran kartı, saat.
- **Üstüne gelince** kategorilerin çıkar.
- **Tıklayınca** kategorinin içi açılır. Bir şey açtığında panel kendiliğinden toplanır.

Dosyalarını taşımaz, silmez, adını değiştirmez; yalnız yerlerini bilir ve açar. İnternete bağlanmaz, bilgi göndermez.

## Kurma

1. [Son sürüm sayfasından](https://github.com/cozef/masaustu-paneli/releases/latest) `MasaustuPaneli-…-Kurulum.exe` dosyasını indir.
2. Çift tıkla, adımları izle. Yönetici izni istemez.

Başka bir şey kurman gerekmez, .NET içindedir. Kurmadan kullanmak istersen aynı sayfadaki `…-win-x64.zip` dosyasını kalıcı bir klasöre çıkarıp `MasaustuPaneli.exe` dosyasını aç. Windows 11 (64 bit) içindir; Windows 10'da denenmedi. Arayüz Türkçedir.

> **"Windows bilgisayarınızı korudu" yazısı çıkarsa:** Program ücretli bir imza taşımadığı için çıkar. Dosyayı bu sayfadan indirdiysen *Ek bilgi* > *Yine de çalıştır* de. İstersen önce antivirüsünle tara veya kaynak koddan kendin derle.

## İlk adımlar

1. Çubuğun üstüne gel, kategoriler çıksın.
2. Masaüstünden bir klasörü veya programı tutup bir kategorinin üstüne bırak. İnternet adresi de olur.
3. Kategorilerin adını, rengini, simgesini **Ayarlar > Kartlar**'dan değiştir. Ayarlar için çubuğa sağ tıkla.
4. Çubuğu tutup sürükle veya **Ayarlar > Konum**'dan bir ekranın kenarına yapıştır.

## Neler yapar?

### Kategoriler ve arama
Klasör, dosya, program, mağaza uygulaması ve siteler kategorilerde durur. Arama hepsine birden bakar, Türkçe harfleri yazmasan da bulur. Açık programa basınca ikincisi açılmaz, penceresi öne gelir.

![Projeler kategorisi açık](belgeler/resimler/kategori.png)

### Raf
Bir dosyayı kırmızı klasörün üstüne bırak, orada beklesin; sonra istediğin pencereye sürükle. Birkaç dosyayı toplayıp hepsini birden de götürebilirsin. Asılları yerinde kalır.

![Rafta bekleyen iki dosya](belgeler/resimler/raf.png)

### Emoji ve hazır mesaj
Yazı yazarken **Alt + E**'ye bas, kart yazdığın yerin üstünde açılsın. Emojiler Türkçe aranır. Kendi resim ve GIF'lerini, sık yazdığın mesajları da ekleyebilirsin.

<img src="belgeler/resimler/emoji.png" width="420" alt="Emoji kartı">

### Hızlı not
Tek tıkla açılır, yazdıkça kaydeder.

![Hızlı not sayfası](belgeler/resimler/not.png)

### Ve ayrıca
- Son indirilenler ve ekran resimleri; eski indirilenleri sorarak çöp kutusuna gönderme
- Ekran resmi alma, sesli yazma, pano geçmişi, kilitleme, masaüstü simgelerini gizleme
- Seçili yazıyı tarayıcıda arama
- Kurdun menüsünde masaüstüne yeni düşenler
- Birden çok ekran; üst, alt, sol veya sağ kenar; pencerelerin arkasında bekleyip fare kenara gelince çıkma

### Görünüşü senin
Köşeler, çerçeve, renkler, aralıklar ve her kartın simgesi değişir.

![Kutu ayarları, Neon kurt tasarımı](belgeler/resimler/ayar-kutu.png)

## Kısayollar

Başta yalnız **Alt + E** atanmıştır. Ötekileri **Ayarlar > Kısayollar**'dan sen seçersin: panelde arama, seçili yazıyı arama, tarayıcıyı açma, istediğin kart, program veya klasör.

![Kısayol ayarları](belgeler/resimler/ayar-kisayollar.png)

## Sık sorulanlar

**Ayarlarım nerede duruyor?** Yalnız senin bilgisayarında, `%APPDATA%\MasaustuPaneli` klasöründe.

**Bilgisayarla birlikte açılır mı?** İstersen: Ayarlar > Davranış > *Bilgisayarla birlikte başlasın*. Kapalı gelir.

**Kısayolu masaüstünden silebilir miyim?** Panele eklediğin kısayolun kopyası saklanır, silebilirsin. Klasörlerin, dosyaların ve programların kendisi kopyalanmaz; onları silme.

**Alt + E çalışmıyor.** Başka bir program o tuşu kullanıyor olabilir. Ayarlar > Emoji ve mesaj'dan başka tuş seç.

**Nasıl kaldırırım?** Windows Ayarları > Uygulamalar > Yüklü uygulamalar > Masaüstü Paneli > *Kaldır*. Zip'ten kullanıyorsan bilgisayarla başlamayı kapat, çubuğa sağ tıklayıp *Kapat* de, klasörü sil. İkisinde de ayarların kalır; onlar da gitsin istersen `%APPDATA%\MasaustuPaneli` klasörünü sil.

**Yeni sürüme nasıl geçerim?** Yeni kurulum dosyasını çalıştır, eskisinin üstüne kurar. Zip'ten kullanıyorsan paneli kapat, yenisini eskisinin yerine çıkar. Ayarların kalır.

## Kaynak koddan derleme

C# ve WPF ile yazıldı, dış paket kullanmaz. [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) gerekir.

```powershell
dotnet publish kaynak -c Release -o yayin
yayin\MasaustuPaneli.exe
```

Testler, kodun yapısı ve yeni özellik ekleme: [Geliştirme](belgeler/GELISTIRME.md). Sırada bekleyenler: [Plan](belgeler/PLAN.md), [Fikirler](belgeler/FIKIRLER.md).

Hata veya önerin varsa [Issues](https://github.com/cozef/masaustu-paneli/issues) sayfasına yaz. Hata için Windows sürümünü ve ne yaptığını yazman yeter. `%APPDATA%\MasaustuPaneli\hata.log` işe yarar ama içinde klasör adların geçebilir, paylaşmadan önce bak.

## Lisans

Kod [MIT](LICENSE) lisanslıdır: kullanabilir, değiştirebilir, dağıtabilirsin. Kurt resmi Gemini ile üretildi. İndirme paketindeki .NET'in lisansları paketin `lisanslar` klasöründedir.
