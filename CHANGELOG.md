# Changelog

## Unreleased

- Changed the automatic battery refresh interval from 30 seconds to 10 minutes.
- When a connected mouse only has a stale reading and Synapse is stopped, start the installed Synapse app hidden and retry once after 30 seconds.
- Replaced the indefinite waiting label with a Synapse-aware status.
- Removed the dark rounded icon background so only the battery digits remain visible over a transparent tray icon.

## 1.0.1 - 2026-07-18

- Added a bilingual Windows Setup EXE with per-user installation and optional start-at-login.
- Added reproducible installer packaging and CI artifacts.
- Kept the ZIP and PowerShell installation path for advanced users.

## 1.0.0 - 2026-07-18

- Initial public release.
- Added large color-coded 3×5 dot-matrix battery digits.
- Added read-only Razer Synapse 4 log parsing.
- Added Windows PnP connection detection independent from charging status.
- Added Japanese and English UI with automatic detection and manual switching.
- Added start-at-login, manual refresh, low-battery notification, and uninstall support.
