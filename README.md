# Razer Viper V3 Pro Battery Tray

[日本語](README.ja.md) | English

[![build](https://github.com/shirokuronoir/razer-viper-battery-tray/actions/workflows/build.yml/badge.svg)](https://github.com/shirokuronoir/razer-viper-battery-tray/actions/workflows/build.yml)

A lightweight Windows tray app that displays the battery level of a Razer Viper V3 Pro as large, color-coded dot-matrix digits.

![Tray icon preview](assets/tray-icon-preview.png)

## Features

- Large 3×5 dot-matrix battery digits with a transparent background in the Windows notification area
- Green: 50–100%
- Yellow: 20–49%
- Red: 0–19%
- Blue: charging
- Gray: no battery reading is available yet
- Windows PnP device detection, independent from the Synapse charging state
- Automatic refresh every 10 minutes (starts the installed Synapse app hidden when a fresh reading is needed)
- Japanese and English UI with automatic OS-language detection and a manual language selector
- Optional start-at-login registration
- No HID commands or device writes

## Requirements

- Windows 10 or Windows 11
- Razer Synapse 4
- Razer Viper V3 Pro

The app reads Synapse's local `products_192_mw*.log` files in read-only mode. If the connected mouse only has a stale reading and Synapse is stopped, the app starts the installed Synapse app hidden and checks again after 30 seconds. The last valid value remains visible while the mouse sleeps.

## Download and install

### Setup EXE (recommended)

1. Download [RazerViperBatteryTray-Setup-v1.0.1.exe](https://github.com/shirokuronoir/razer-viper-battery-tray/releases/download/v1.0.1/RazerViperBatteryTray-Setup-v1.0.1.exe).
2. Run the setup and follow the on-screen instructions.

The installer supports English and Japanese, installs per user without administrator privileges, and enables start-at-login by default.

### ZIP / PowerShell

1. Download the latest ZIP from [GitHub Releases](https://github.com/shirokuronoir/razer-viper-battery-tray/releases/latest).
2. Extract the ZIP.
3. Right-click `Install.ps1` and run it with PowerShell, or use:

```powershell
powershell -ExecutionPolicy Bypass -File .\Install.ps1
```

The app is installed to `%LOCALAPPDATA%\Programs\RazerViperBatteryTray` and registered for the current user's Windows startup.

This release is not code-signed. Windows SmartScreen may show a warning for the downloaded installer, executable, or script.

## Language

The first launch follows the Windows UI language: Japanese on Japanese Windows, English otherwise. Right-click the tray icon and select `Language` / `言語` to switch at any time.

## Uninstall

For the Setup EXE version, open Windows Settings, go to **Apps > Installed apps**, and uninstall **Razer Viper V3 Pro Battery Tray**.

For the ZIP version, run the included script:

```powershell
powershell -ExecutionPolicy Bypass -File .\Uninstall.ps1
```

## Build

```powershell
pwsh -File .\scripts\build.ps1
```

Output: `dist\RazerViperBatteryTray.exe`

To build both the Setup EXE and ZIP release packages, install Inno Setup 6 and run:

```powershell
pwsh -File .\scripts\package.ps1 -Version 1.0.1
```

## Local device test

```powershell
pwsh -File .\scripts\test.ps1
```

The full test expects a Viper V3 Pro and Synapse logs on the local machine.

## Privacy and safety

- Reads only local Razer Synapse product logs and Windows PnP device metadata.
- Does not transmit telemetry.
- Does not send HID commands or modify Razer Synapse.
- Starts the installed Razer Synapse app hidden only when needed for a fresh reading. It does not change the Windows startup setting.
- Stores the last reading and error log under `%LOCALAPPDATA%\RazerViperBatteryTray`.

## Disclaimer

This is an independent community project and is not affiliated with, endorsed by, or sponsored by Razer Inc. Razer and product names are trademarks of their respective owners.

## License

[MIT License](LICENSE)
