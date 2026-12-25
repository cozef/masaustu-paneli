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
| Ad ve simge | Çubukta nasıl görünür |
| Çubuk görünüşü | Gösterge veya düğme (isteğe bağlı) |
| Panel görünüşü | Tıklayınca açılan yer (isteğe bağlı) |
| Başlat ve durdur | Yalnız gerektiğinde çalışır, boşta yormaz |

Yeni özellik `Moduller/` içine bir klasör eklemek ve listeye bir satır yazmaktır. Bir modül hata verirse yalnız o kapanır, panel çalışmayı sürdürür. Modüller ayarlardan açılıp kapatılabilir.

## Kişisel veriler
`%APPDATA%\MasaustuPaneli\ayarlar.json`. Sürüm numarası taşır; yeni sürüm eski ayarı dönüştürür. Yazarken önce geçici dosya yazılır, eskisi yedek kalır.
