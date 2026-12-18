# GreyHack Input Theme Fix

Client-side BepInEx 5 plugin for Grey Hack that styles `TMP_InputField` textboxes and textareas using the active theme's dropdown colors (`dropdown_foreground`, `dropdown_text`, `dropdown_highlight` for text selection).

## Excluded

- `Terminal`, `MsVisualEditor`, `DesktopFinder`, `Apariencia`
- File/folder icon rename inputs (`IconoVentana`)
- Web page forms inside `HtmlBrowser` (only the URL bar is styled; configurable)

## Install

Copy `GreyHackInputThemeFix.dll` to `BepInEx/plugins/GreyHackInputThemeFix/`.

## Build

```bash
dotnet build -c Release
```
