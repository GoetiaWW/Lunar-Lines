# Lunar Lines

**By Dev.Goetia**

[**Download Windows x64 Setup**](https://github.com/GoetiaWW/Moon-Sweep-Guide/releases/latest/download/LunarLinesSetup.exe) · [Plugin only](https://github.com/GoetiaWW/Moon-Sweep-Guide/releases/latest/download/MoonSweepGuide.zip) · [Release notes](https://github.com/GoetiaWW/Moon-Sweep-Guide/releases)

## Automatic installation

1. Close Moon Sweepers and run **LunarLinesSetup.exe** on Windows 10 or 11 x64 with .NET Framework 4.8.
2. Check the detected Steam folder and click **Yes**. If Steam detection fails, select the folder containing MoonSweepers.exe.
3. Launch the game through Steam. Allow a few minutes for the first launch. Drive a sweeper and press **F8** to toggle the lines.

Setup is unsigned. It includes the plugin and downloads the [unofficial BepInEx pack 0.1.0](https://github.com/Andrew1431/MoonSweepers-BepInExPack/releases/tag/v0.1.0) from GitHub, checking its SHA-256 before extraction. Internet and write access to the game folder are required. If an unrecognized loader is present, setup stops to preserve it. See manual installation below.

## Uninstall or reinstall

Close the game, open **LunarLinesSetup.exe** again and select **Uninstall**. This also works with the original Moon Sweep Guide 1.1.0 plugin from setup 1.1.1. Download the new installer once if you still have the old EXE. The guide DLL is removed after a hash check. Settings, saves, BepInEx and other mods stay in place. Run setup again to reinstall offline with the same loader.

## Features

Two narrow lines mark the projected edges of your next pass in **Moon Sweepers**. The lines turn with the vehicle and follow the ground. The guide reads the game's current cleaning width every frame, so a suction change or a width upgrade can move both lines automatically.

**F8** hides or shows the guides. Active brushes use mint green. Idle brushes use muted blue-gray. The guides disappear when you leave the vehicle. No calibration panel or filled box covers the driver.

## Setup 1.1.2 · Plugin 1.1.0

Built against Steam build 27529147 on Windows x64. Game logs confirmed plugin startup and a live width reading. Visual alignment and multiplayer remain unverified. The loader is experimental. Try a solo session first.

## Manual installation

1. Close Moon Sweepers. In Steam, right-click the game and select **Manage → Browse local files**.
2. Use a BepInEx 6 IL2CPP installation compatible with Unity 6000.6 and metadata v108. For a clean game folder, the [unofficial Moon Sweepers pack 0.1.0](https://github.com/Andrew1431/MoonSweepers-BepInExPack/releases/tag/v0.1.0) is the build reference. Extract the contents of its **BepInExPack** folder beside **MoonSweepers.exe**. Avoid mixing different loaders or overwriting a working setup.
3. Extract **MoonSweepGuide.zip** into the game folder. Check that the file is at `BepInEx\plugins\MoonSweepGuide\MoonSweepGuide.dll`.
4. Start the game from Steam. The first launch may take several minutes while the loader prepares game references. Enter a cleaning vehicle and make a straight pass. Change suction and check the spacing. You do not need the old desktop overlay.

## How it works

The plugin uses the mounted vehicle's sweeping frame, brush offset and computed cleaning width. It prefers the last cleaning sample when it is close and aligned. Each rail samples the terrain in 11 places along the current heading. The lines show the current direction. Steering changes the heading continuously, so a future curved path can differ.

The guide reads vehicle data and draws two Unity line renderers. It does not change cleaning, upgrades, saves or networking. No game files, third-party loader, player data or screenshots are distributed with the plugin. This is an unofficial fan project.

## Settings and removal

After the first run, edit `BepInEx\config\dev.goetia.moonsweepguide.cfg` with the game closed. Defaults are 3.4 m of forward reach, 0.028 m line thickness, 0.055 m lift and idle lines on. Set `ShowIdle = false` to hide the lines when the brushes are off.

To remove the plugin, close the game and remove only **BepInEx/plugins/MoonSweepGuide/MoonSweepGuide.dll**. If a newly added loader prevents launch, close the game and rename that loader's **winhttp.dll** to **winhttp.dll.disabled**. This disables other mods using the same loader. Keep any pre-existing mod setup intact.

Check `BepInEx\LogOutput.log` for **Moon Sweep Guide** (the original plugin name), the reported width in metres and any errors. Share only the relevant lines after removing personal information.

## Development

After building the plugin, run `installer\build.ps1` in Windows PowerShell to compile the installer. Run `installer\test.ps1` to test a real loader download and installation in a temporary game folder.

Use the .NET 8 SDK and a local game installation that has generated **BepInEx/interop**. The plugin targets .NET 6. Replace the example path with your Steam game directory.

```powershell
dotnet build plugin/MoonSweepGuide.csproj -c Release "-p:GameDir=C:\Games\Moon Sweepers"
dotnet run --project tests/GuideChecks.csproj -c Release
```

The output is `plugin/bin/Release/net6.0/MoonSweepGuide.dll`. The tests link the plugin source against small stand-ins for game types, so they run without the game installed. The earlier manual overlay is archived in [legacy](legacy/) for reference.
