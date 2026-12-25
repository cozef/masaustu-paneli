<div align="center">

<img src="kaynak/Resimler/kurt.png" width="110" alt="">

# Masaüstü Paneli (Desktop Panel)

A lightweight Windows 11 bar that keeps your folders, programs and sites in categories, one hover away.

**[Download](https://github.com/cozef/masaustu-paneli/releases/latest)** · [Türkçe](README.md)

![The bar expands, categories are browsed, a search is made](belgeler/resimler/gosterim.gif)

</div>

> The interface is in **Turkish only** for now.

- **At rest** it is a small gauge: CPU, memory, GPU and clock.
- **On hover** your categories appear.
- **On click** a category opens. Once you launch something, the panel folds itself away.

It never moves, deletes or renames your files; it only remembers where they are. It makes no network connections and sends no data.

## Install

1. Download `MasaustuPaneli-…-Kurulum.exe` (the installer) from the [latest release](https://github.com/cozef/masaustu-paneli/releases/latest).
2. Run it and follow the steps. No administrator rights needed.

Nothing else to install; .NET is included. Prefer a portable copy? Extract the `…-win-x64.zip` from the same page to a permanent folder and run `MasaustuPaneli.exe`. For Windows 11 (64-bit); not tested on Windows 10.

> **If Windows says it "protected your PC":** the program is not code-signed. If you downloaded it from this page, choose *More info* > *Run anyway*. You can also scan it first or build it yourself.

## Features

- Categories for folders, files, programs, Store apps and web addresses; drag and drop to add
- One search across all categories
- A shelf: drop files on the red folder, drag them out later, one by one or all at once
- Emoji, image/GIF and saved message card above the text you are typing (**Alt + E**)
- Quick note, recent downloads, recent screenshots, clipboard history, voice typing, lock
- Global shortcuts for any card, program or folder
- Multiple monitors, any screen edge, or hidden behind windows until you rest the mouse at the edge
- Adjustable corners, frame, colours, spacing and icons

![A category](belgeler/resimler/kategori.png)
![Appearance settings](belgeler/resimler/ayar-kutu.png)

Right-click the bar for settings (*Ayarlar*) and exit (*Kapat*). Settings are stored in `%APPDATA%\MasaustuPaneli`.

**Uninstall:** Windows Settings > Apps > Installed apps > Masaüstü Paneli. For the portable copy, turn off *Ayarlar > Davranış > Bilgisayarla birlikte başlasın* if you enabled it, close the panel and delete its folder. Your settings stay until you delete the settings folder.

## Build

C# and WPF, no third-party packages. Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
dotnet publish kaynak -c Release -o yayin
```

## License

Code is under the [MIT License](LICENSE). The wolf image was generated with Gemini.
