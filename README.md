# Moon Sweep Guide

**By Dev.Goetia**

[**Download the Windows x64 app**](https://github.com/GoetiaWW/Moon-Sweep-Guide/releases/latest/download/MoonSweepGuide.exe) · [Releases](https://github.com/GoetiaWW/Moon-Sweep-Guide/releases) · [Source](https://github.com/GoetiaWW/Moon-Sweep-Guide/tree/main/src)

Line up the next pass in Moon Sweepers. The green band estimates where your brushes will sweep. Its near edge marks the brush position, and its side rails help you follow the edge of the last pass.

![Illustration of calibration mode with the green band, dashed rear guides and hotkeys](docs/preview.png)

*Illustrated example with the actual guide renderer. The calibration panel and rear dashes disappear when you finish adjusting.*

## First pass

1. Run **MoonSweepGuide.exe** on Windows 10 or 11 x64 with .NET Framework 4.8. Use windowed or borderless mode. The app waits in the notification area while the game is out of focus.
2. Drive straight across flat dust with the camera centered behind your sweeper. Stop without changing the camera.
3. Press **F9**. Pick a vehicle setup with **F7**, then press **F10** until the level matches your game's suction setting. Setup 1 starts on High.
4. Use **↑ / ↓** to place the near edge at the brushes. Use **← / →** to match the cleaned width. Compare the dashed rear lines with the track you just made. Use **Page Up / Page Down** if the angle differs.
5. Press **F9** again. Settings save automatically. On the next pass, keep one green rail just inside the clean strip.

## Width upgrades

Each of the four setups stores five separate widths (Eco, Normal, High, Max, Full), a shared width scale, camera alignment and the last selected level. Assign one setup to each sweeper you drive.

After buying a wider brush, press **F9** and use **+ / −** to scale all five widths in the current setup together. For example, if a measured strip grows from 250 to 300 pixels, change a 100% scale to 120%. Use **← / →** for an individual level if it needs a correction. The scale is relative to your calibration, independent of the game's upgrade numbers.

| While the game is focused | Action |
| --- | --- |
| F8 | Hide or show the guide |
| F9 | Start or finish calibration |
| F7 | Cycle four saved vehicle setups |
| F10 | Cycle five suction levels |
| F6 | Switch between filled and outline views |

| During calibration | Action |
| --- | --- |
| + or − (also numpad) | Increase or decrease the setup's scale by 1 percentage point |
| ← / → | Narrow or widen only the selected suction level |
| ↑ / ↓ | Move the brush line up or down |
| Shift + ← / → | Move the entire guide sideways |
| Shift + ↑ / ↓ | Extend or shorten the guide |
| Page Up / Page Down | Widen or narrow the far end |

Hold an adjustment key to repeat. The overlay leaves keyboard input available to the game. If a binding overlaps, use the green tray icon for the main controls or change the game's binding.

## What the guide can show

This is a manually calibrated screen overlay. Its starting widths are estimates. It follows the game window, scales with its height, and hides when you switch apps. It cannot tell whether you are driving, sweeping, changing suction or purchasing upgrades. Use F8 in menus or on foot. Use F10 when changing suction. Recheck alignment after changing camera angle or zoom. Turns, slopes and uneven terrain can shift the actual path.

The standalone app checks the foreground process name, window bounds and shortcut keys. It does not read game memory, capture gameplay, connect to a server or modify game files. No mod loader is required. This is an unofficial fan utility.

## Exit, reset or remove

Right-click the green icon in the Windows notification area to reset the current setup or exit. To uninstall, exit and delete the executable. To remove saved settings too, delete `%LOCALAPPDATA%\MoonSweepGuide\settings.xml` after exiting.

## Build from source

Run `.\build.ps1` in PowerShell on 64-bit Windows with .NET Framework 4.8. It uses the framework C# compiler, runs the geometry, persistence and window checks, renders the preview and icon, then produces `dist\MoonSweepGuide.exe`. The build needs no external packages. The public executable is unsigned. Compare its SHA-256 hash with the release notes to check your download.
