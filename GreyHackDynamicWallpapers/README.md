# GreyHack Dynamic Wallpapers

Client-side BepInEx 5 plugin for Grey Hack that cycles desktop wallpapers on a timer, with transitions and folder-based context themes.

## Features

- Automatic cycling (`DefaultOnly`, `CustomOnly`, `All`; `Sequential` or `Random`)
- `.jpg`, `.jpeg`, `.png` support
- Hotkey to skip (`Ctrl + Alt + N`)
- Transitions: `ScanlineWipe`, `Crossfade`, `ZoomFade`, `Slide`, `CyberGlitch`, `CrtShutter`, `Random`, `None`
- Context themes under `Wallpapers/themes/`:
  - `remote/` — active during remote / SSH sessions
  - `root/` — active while running as `root`
  - `cmd_<name>/` — active after running a command (`cmd_nmap`, `cmd_decipher`, `cmd_ssh`, ...)
  - `app_hardware/`, `app_settings/`, `app_browser/`, `app_mail/`, `app_map/` (or `app_<classname>/`) — active while that window is open
  - `Exclusive` or `Blend` mode

## Install

1. Install BepInEx 5 (Unity Mono) in the Grey Hack directory.
2. Copy `GreyHackDynamicWallpapers.dll` to `BepInEx/plugins/GreyHackDynamicWallpapers/`.
3. Run the game once to generate `BepInEx/config/greyhack.dynamicwallpapers.cfg` and `Wallpapers/themes/`.

## Build

```bash
dotnet build -c Release
```

Custom game path:

```bash
dotnet build -c Release -p:GreyHackDir="D:\SteamLibrary\steamapps\common\Grey Hack"
```
