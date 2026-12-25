# Geliştirme

.NET 10 SDK gerekir. Komutlar deponun ana klasöründe çalışır.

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
| Tanıtım resimlerini çek (örnek kartlarla) | `dotnet run --project testler -c Release -- tanitim <klasör>` |
| Kurulum dosyasını ve zip'i yap (Inno Setup 7 ile) | `powershell -ExecutionPolicy Bypass -File araclar\paketle.ps1 -Cikti <klasör>` |

Ekran testleri gerçek pencere açar. `arkada`, `tuslar` ve `emoji` tek başına, klavyeye dokunmadan çalıştırılmalıdır.

| Belge | İçinde ne var |
|---|---|
| [Yapı](YAPI.md) | Parçalar ve yeni özellik nasıl eklenir |
| [Plan](PLAN.md) | Sürümler ve denemeleri |
| [Fikirler](FIKIRLER.md) | Sıra bekleyen fikirler |
| [Değişiklikler](../DEGISIKLIKLER.md) | Hangi sürümde ne değişti |
| [AGENTS.md](../AGENTS.md) | Projenin çalışma kuralları |
