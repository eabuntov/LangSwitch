# Tasks

## 1. Build the setup package

- [x] 1.1 Add an Inno Setup definition for a per-user install under Local AppData, Start Menu shortcut, per-user uninstall entry, payload files, and upgrade handling; verify the definition references only files present in the offline package.
- [x] 1.2 Add a dedicated installer build command that builds or consumes the versioned offline payload and invokes Inno Setup; verify it produces a versioned setup executable and reports a clear error when the compiler is unavailable.
- [x] 1.3 Verify the produced setup package contains the executable, every required language model, and the applicable README, license, and data notice by inspecting its compiled file list or install result.

## 2. Verify installation lifecycle

- [x] 2.1 Install on a clean standard-user Windows 10/11 profile and verify setup needs no elevation or network, the Start Menu shortcut launches LangSwitch, and offline scoring data loads.
- [x] 2.2 Upgrade an existing install with settings configured and verify the new application version is installed while hotkeys, exclusions, and fallback layout remain intact.
- [x] 2.3 Uninstall through Windows installed apps and verify installed files and installer-created shortcuts are removed while the user's settings remain available and no other user's files are affected.

## 3. Document distribution

- [x] 3.1 Update the project README with installer prerequisites, build command, output location, install/upgrade/uninstall behavior, and the existing portable-package option; verify each documented path and command matches the build scripts.
