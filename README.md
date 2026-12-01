<p align="center">
  <img src="assets/app.ico" width="96" alt="FolderEx icon">
</p>

<h1 align="center">FolderEx</h1>

<p align="center">
  Theme the real Windows File Explorer — presets, darkness, accent, wallpaper,<br>
  and a transparency layer (blur / acrylic / mica) inside actual folder windows.
</p>

<p align="center">
  <b>Per-user only · no admin · no HKLM · one click to put everything back</b>
</p>

<p align="center">
  <img src="assets/app.png" width="100%" alt="FolderEx">
</p>

## What it does

FolderEx writes to the same registry values Windows itself uses for Explorer's
look, then hands the result straight back to the shell. Nothing is emulated —
the preview on the right shows the values that actually get written.

- **Presets** — Light, Dark, Midnight, or Custom. Pick one, tweak it, it flips to Custom on its own.
- **Darkness** — one slider from 0 to 100% over `AppsUseLightTheme` / `SystemUsesLightTheme`.
- **Accent** — ten stock colours or any hex value; flows into the shell accent palette.
- **Wallpaper** — pick any image, dial in blur and dim, FolderEx bakes it and sets it as the desktop.
- **Transparency** — real blur / acrylic / mica inside real File Explorer windows, with options for the address bar, toolbar, split line, border and ribbon.

<p align="center">
  <img src="assets/explorer-blur.png" width="100%" alt="Acrylic transparency in a real File Explorer window">
</p>

*The transparency layer, live — a real folder window on Windows 11 with acrylic
enabled, wallpaper bleeding through the file pane.*

## Usage

1. Run `FolderEx.exe`.
2. Pick a preset, move the sliders, choose an image if you want one.
3. Tick **Blur the real File Explorer** to enable the transparency layer, then pick an effect.
4. Press **Apply to Windows**. New folder windows pick the theme up immediately;
   the transparency engine loads on the next Explorer restart (there's a
   **Restart Explorer** button for that).
5. Press **Reset to Default** at any point — every registry value goes back to
   the snapshot taken on first Apply, the wallpaper is restored, and the
   transparency engine is uninstalled. Windows ends up looking exactly like
   FolderEx was never installed.

Settings (including your first-Apply snapshot) persist in
`%LOCALAPPDATA%\FolderEx\settings.json`.

## Requirements

- Windows 10 or 11
- No administrator rights, ever. Everything lives under `HKCU`.
- Mica effect needs Windows 11 (build 22000+); Blur and Acrylic work on Windows 10.

## Building from source

Needs the .NET 8 SDK.

```powershell
git clone https://github.com/onlyyoussef2/FolderEx.git
cd FolderEx
dotnet build FolderEx.sln -c Release
```

Or publish a ready-to-ship folder in one shot:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

That drops a self-contained `dist\FolderEx.exe` (no .NET install needed on the
target machine) next to `ExplorerBlurMica.dll`. Zip that folder and ship it.

The app icon is generated, not committed by hand:

```powershell
powershell -ExecutionPolicy Bypass -File tools\New-Icon.ps1
```

## Project layout

```
FolderEx/
├─ assets/                  icon + screenshots
├─ src/FolderEx/            the app (WPF, .NET 8)
│  ├─ Theming/              presets, accent, registry read/write, snapshot+reset
│  ├─ Desktop/              wallpaper bake + set
│  ├─ Effects/              transparency engine registration and config
│  └─ native/               ExplorerBlurMica.dll + third-party notice
├─ ExplorerBlurMica/        upstream source (LGPL), kept for the transparency engine
├─ tools/New-Icon.ps1       builds assets/app.ico
├─ build.ps1                publish -> dist/
└─ FolderEx.sln
```

## Notes on the transparency engine

The blur layer is [ExplorerBlurMica](https://github.com/Maplespe/ExplorerBlurMica)
by Maplespe, LGPL v3, built unmodified from tag `1.0.7` (the last tag published
with complete source). FolderEx registers it per-user through
`HKCU\Software\Classes` and writes `config.ini` next to the DLL — no HKLM
writes, no elevation prompt. The full source sits in `ExplorerBlurMica/`, and
`src/FolderEx/native/THIRD_PARTY.md` has the details.

## License

MIT for FolderEx itself. ExplorerBlurMica stays LGPL v3 under its own terms.

---

Coded by **onlyyoussef**
