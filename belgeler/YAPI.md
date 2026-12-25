# Yapı

Dil: C#. Ekran: WPF. Hedef: Windows 11. Dış paket yok.

```
kaynak/
  Cekirdek/    ayarlar, kategoriler, öğeleri açma (ekrandan bağımsız)
  Moduller/    her özellik kendi klasöründe
  Ekran/       çubuk, panel, renkler, simgeler
testler/       otomatik testler: kurallar, ekran, kenarlar, tuşlar, emoji kartı, bellek
belgeler/
```

## Yeni özellik nasıl eklenir?
Her özellik bir **modüldür** ve aynı küçük kalıba uyar:

| Kalıp | Ne söyler |
|---|---|
| `Ad` | Hata defterinde ve ayarlarda görünen ad |
| `CubukGorunusu` | Çubukta duran gösterge veya düğme |
| `Olc` | Bilgiyi arka planda toplar, ekrana dokunmaz (2 saniyede bir, çubuk gizliyken çalışmaz) |
| `Goster` | Toplanan bilgiyi ekrana yazar |

Kalıp `kaynak/Moduller/IModul.cs`, liste `ModulListesi.cs` içindedir. Panel açmak isteyen modül `kaynak/Ekran/IPanelEvi.cs` içindeki `PanelAc`, `Kaydet`, `Bildir` işlevlerini kullanır; örneği `Moduller/Kategoriler/`.

Yeni özellik `Moduller/` içine bir klasör eklemek ve listeye bir satır yazmaktır. Bir modül üst üste üç kez hata verirse yalnız o kapanır, panel çalışmayı sürdürür. Hatalar `%APPDATA%\MasaustuPaneli\hata.log` dosyasına yazılır.

## Renkler
Bütün renkler tek yerde, `kaynak/Ekran/Renkler.cs` içinde tutulur; kodun başka yerine renk yazılmaz.

| Grup | Renkler |
|---|---|
| Kategoriler | İlk 8 renk hazır gelir, her kategorinin rengi ayrı seçilir |
| Panel | Zemin, vurgu, uyarı (yük artıyor), çok yüksek |

Yazı ve simge çizgisi, altındaki renge göre kendiliğinden beyaz veya koyu olur. CPU, RAM ve GPU aynı vurgu rengini kullanır; renk yalnız yük artınca değişir. Programların kendi simgeleri boyanmaz. Seçilen renkler kişisel ayar dosyasında durur.

## Bırakma kuralı
Dışarıdan sürüklenen şeye yalnız "bağla" veya "kopyala" denir, hiç "taşı" denmez: "taşı" denirse Windows Gezgini asıl dosyayı silebilir. Kural `KategoriSeridi.Etki` içindedir, testi vardır.

## Kişisel veriler
`%APPDATA%\MasaustuPaneli\ayarlar.json`. Sürüm numarası taşır; yeni sürüm eski ayarı dönüştürür. Yazarken önce geçici dosya yazılır, eskisi yedek kalır. Okunamayan ayar dosyası `okunamayan-…` adıyla saklanır. Kısayol kopyaları `kisayollar\` içindedir. Hiç kategori yokken yanında `baslangic.json` varsa ilk liste oradan alınır.
