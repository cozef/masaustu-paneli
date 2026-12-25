# Masaüstü Paneli

Masaüstündeki klasörleri ve programları kategorilere ayıran, Windows 11 için hafif bir panel.

- **Dururken:** üstte küçük bir gösterge (işlemci, bellek, ekran kartı, saat).
- **Üstüne gelince:** kategoriler çıkar.
- **Tıklayınca:** kategorinin içi açılır.

Durum: 0.5 deneniyor. Neler olduğu [Değişiklikler](DEGISIKLIKLER.md) içindedir.

## Çalıştırma
.NET 10 SDK gerekir.

| İş | Komut |
|---|---|
| Derle | `dotnet publish kaynak -c Release -o yayin` |
| Aç | `yayin\MasaustuPaneli.exe` |
| Kural testleri | `dotnet run --project testler -c Release` |
| Ekran testi (resim kaydeder) | `dotnet run --project testler -c Release -- ekran <klasör>` |
| Açılıp kapanma testi (sahte fareyle) | `dotnet run --project testler -c Release -- titreme` |
| Kenarlara yapışma ve aralık testi | `dotnet run --project testler -c Release -- kenarlar <resim klasörü>` |
| Arkada durma, menü ve tarayıcı seçimi testi | `dotnet run --project testler -c Release -- arkada <resim klasörü>` |
| Kısayol tuşları testi (tek başına çalıştır) | `dotnet run --project testler -c Release -- tuslar <resim klasörü>` |
| Emoji kartı testi (bilgisayar boştayken, tek başına) | `dotnet run --project testler -c Release -- emoji <resim klasörü>` |
| Bellek testi (her sayfada ölçer) | `dotnet run --project testler -c Release -- bellek` |
| Bellek birikiyor mu (panel öndeyken 8 kez aç kapat) | `$env:TEKRAR=8; dotnet run --project testler -c Release -- bellek` |
| Fare testi (15 sn dokunulmamışsa çalışır) | `dotnet run --project testler -c Release -- fare` |
| Bellek ölçümü (panel açıkken) | `powershell -ExecutionPolicy Bypass -File araclar\olc.ps1` |

Çubuk sürüklenince yerini hatırlar. Sağ tık menüsünde yalnız "Ayarlar" ve "Kapat" vardır; görünüm, konum, davranış, tarayıcı, kartlar ve renkler Ayarlar'dadır.

| Belge | İçinde ne var |
|---|---|
| [Plan](belgeler/PLAN.md) | Sürümler, sırası, her sürümde ne denenecek |
| [Yapı](belgeler/YAPI.md) | Parçalar ve yeni özellik nasıl eklenir |
| [Fikirler](belgeler/FIKIRLER.md) | Sıra bekleyen fikirler |
| [Değişiklikler](DEGISIKLIKLER.md) | Hangi sürümde ne değişti |
| [AGENTS.md](AGENTS.md) | Projede çalışan yapay zekânın kuralları |
