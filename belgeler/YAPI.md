# Yapı

Dil: C#. Ekran: WPF. Hedef: Windows 11. Dış paket yok.

```
kaynak/
  Cekirdek/    ayarlar, kategoriler, öğeleri açma (ekrandan bağımsız)
  Moduller/    her özellik kendi klasöründe
  Ekran/       çubuk, panel, renkler, simgeler
testler/       Cekirdek için otomatik testler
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

Kalıp `kaynak/Moduller/IModul.cs`, liste `ModulListesi.cs` içindedir. Panel görünüşü 0.2'de eklenecek.

Yeni özellik `Moduller/` içine bir klasör eklemek ve listeye bir satır yazmaktır. Bir modül üst üste üç kez hata verirse yalnız o kapanır, panel çalışmayı sürdürür. Hatalar `%APPDATA%\MasaustuPaneli\hata.log` dosyasına yazılır.

## Renkler
Bütün renkler tek yerde, `kaynak/Ekran/Renkler.cs` içinde tutulur; kodun başka yerine renk yazılmaz.

| Grup | Renkler |
|---|---|
| Kategoriler | İlk 8 renk hazır gelir, her kategorinin rengi ayrı seçilir |
| Panel | Zemin, vurgu, uyarı (yük artıyor), çok yüksek |

Yazı ve simge çizgisi, altındaki renge göre kendiliğinden beyaz veya koyu olur. CPU, RAM ve GPU aynı vurgu rengini kullanır; renk yalnız yük artınca değişir. Programların kendi simgeleri boyanmaz. Seçilen renkler kişisel ayar dosyasında durur.

## Kişisel veriler
`%APPDATA%\MasaustuPaneli\ayarlar.json`. Sürüm numarası taşır; yeni sürüm eski ayarı dönüştürür. Yazarken önce geçici dosya yazılır, eskisi yedek kalır.
