# WindX²

**A smart dock and living notch for Windows 11.** Made by **Bharath**.

WindX² puts a slim glass dock at the bottom of your screen and a living notch at the top:
your apps, live widgets, music, timers and system stats, all one glance away — and it stays out
of the way of your work.

## Highlights

- **Smoked glass** — the dock and its cards are see-through: your *real* apps show softly behind
  them, with perfectly curved, anti-aliased edges and soft shadows. Six looks: Liquid Glass,
  iOS Glass, Glass, Midnight, Black and White.
- **Smart dock** — pinned and running apps with live indicators, right-click menus (pin, new window,
  open file location, close), middle-click for a new window, drop files on an app to open them.
- **Live widgets** — Claude Code usage, Screen Time, Pomodoro, Timer, Stopwatch, Now Playing,
  System stats, Quick toggles (Wi-Fi, Bluetooth, mic, sound), Battery, Clock & Date, Clock, Weather,
  Storage, Todos and Audio. Click a tile for its card.
- **Living notch** — time and what's playing at a glance; hover to peek, click to open media,
  weather, system rings and quick launch. Live activities for track changes, finished timers,
  charging and more.
- **Your taskbar, your call** — keep the Windows taskbar (default), auto-hide it, or hide it and
  let WindX² be your taskbar. It is always given back when WindX² quits — even after a crash.
- **Light on your PC** — native .NET, a single process, below-normal priority, never steals focus,
  no polling of things you don't show, and it trims its memory after start-up.
- **Private** — no account, no telemetry. Weather comes from Open-Meteo (no key); everything else
  stays on your PC.

## Install

1. Download `WindX2-2.0.0-win-x64.zip` from the Releases page and extract it.
2. Double-click `WindX2.exe`.
3. If Windows shows "Windows protected your PC", click **More info → Run anyway**
   (WindX² is not code-signed yet).

The **lite** download is much smaller but needs the free
[.NET 11 Desktop Runtime](https://dotnet.microsoft.com/download) (x64).

## Using it

- **Hover** the notch to peek, **click** it to open. **Right-click** the dock for settings and looks.
- **Click** a tile for its card. **Scroll** on Audio to change the volume.
- Tray icon → **WindX² settings** for looks, taskbar mode, dock position/size, widgets, city,
  24-hour clock and Start with Windows.
- **Quit**: tray icon → *Quit WindX²* (the Windows taskbar is restored).

## Build from source

Requires the .NET 11 SDK on Windows 10/11.

```powershell
dotnet build -c Release
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o dist/full
```

## Project layout

| Path | What it is |
| --- | --- |
| `App.cs` | Start-up, tray, wiring, taskbar safety |
| `Core/Hub.cs` | System stats, open windows, fullscreen detection |
| `Core/Services.cs` | Media, audio, Wi-Fi/Bluetooth, taskbar, timers, screen time, Claude usage, weather |
| `Core/Store.cs` | Settings and data (`%AppData%\WindX2`) |
| `UI/DockWindow.cs` | The dock, apps and pop-up cards |
| `UI/Tiles.cs` | All widgets and their cards |
| `UI/NotchWindow.cs` | The notch and live activities |
| `UI/Glass.cs` | Smoked-glass surfaces |
| `UI/SettingsWindow.cs` | Settings |

Settings live in `%AppData%\WindX2`. To uninstall, quit WindX² and delete its folder and that one.

---

© 2026 Bharath. WindX² is an independent project.
