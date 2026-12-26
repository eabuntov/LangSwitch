# Proposal

## Why

LangSwitch currently ships as an offline folder that users must extract and launch themselves. A Windows installer will make first-time setup, launching, upgrades, and removal easier while keeping the app local and usable without administrator access.

## What Changes

- Add a per-user Windows installer for the existing offline application payload.
- Add Start Menu launch access and a Windows uninstall entry.
- Preserve user settings when the application is upgraded or uninstalled; remove installed application files and shortcuts cleanly.
- Document how to build and use the installer alongside the existing offline package.

## Capabilities

### New Capabilities

- `windows-installation`: Install, launch, upgrade, and uninstall LangSwitch on supported Windows versions.

### Modified Capabilities

None.

## Impact

- Windows packaging and build scripts, the release payload under `dist`, and installation documentation.
- No changes to keyboard correction behavior, application settings format, or runtime dependencies are intended.
- The installer is assumed to be per-user and not require elevation, consistent with the current application’s integrity level and Local AppData settings location.
