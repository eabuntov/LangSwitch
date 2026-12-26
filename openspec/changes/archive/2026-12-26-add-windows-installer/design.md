# Design

## Context

See proposal.md for the motivation and specs/windows-installation/spec.md for the user-visible contract. The current `build.cmd` compiles a .NET Framework 4.8 WinForms executable and copies its offline language files, notices, license, and README into a versioned directory under `dist`. Runtime settings are stored separately in the user's Local AppData, and the application does not require elevation.

## Goals / Non-Goals

**Goals:**
- Produce a per-user setup executable from the existing offline package.
- Keep installation, upgrade, and uninstall behavior predictable without network access or administrator rights.
- Keep the installer source and build steps reproducible in the repository.

**Non-Goals:**
- Machine-wide installation, automatic launch at sign-in, application auto-update, code signing, or changes to runtime behavior.
- Replacing the existing extract-and-run offline package.

## Decisions

- Use Inno Setup for a conventional Windows setup executable with a Start Menu shortcut and an uninstall entry. Alternatives considered: MSI tooling adds more build and packaging machinery for this small per-user tray app; continuing with a ZIP folder does not provide installation or uninstall integration.
- Build the installer from the completed versioned `dist\LangSwitch-Offline-*` payload so the executable, all bundled model files, and legal/documentation files stay identical between portable and installed distributions. Keep the installer script separate from C# compilation and make the Inno Setup compiler requirement explicit in the installer build command.
- Install under the current user's Local AppData programs directory and use per-user shell registration. This matches the app's current privilege level and avoids writing under Program Files or machine-wide registry areas.
- Store settings only in the existing Local AppData settings path, outside the install directory. Upgrade replaces application files without touching settings; uninstall removes only files and shortcuts owned by setup and leaves settings in place.
- Create a Start Menu shortcut. Do not enable startup-at-login or create a desktop shortcut by default; neither is needed to fulfill the install and launch contract.
- Use the existing package version in the installer filename and metadata, with one documented version value as the source for both package directory and setup output naming.

## Risks / Trade-offs

- [Inno Setup compiler is not part of the current toolchain] → Keep ordinary `build.cmd` usable and provide a dedicated installer build command that reports the missing compiler clearly.
- [An application process may still be running during an upgrade] → Configure setup to detect/close the current user's LangSwitch process or ask the user to close it before replacing files.
- [Uninstall could accidentally remove settings if paths overlap] → Keep settings outside the install directory and verify uninstall on a disposable user profile.

## Migration Plan

1. Build the existing offline payload, then compile the setup package from that payload.
2. Install and launch the setup on a clean supported Windows user account; verify offline data resolution and Start Menu access.
3. Install a newer package over the previous one and verify settings remain intact; uninstall and verify application files and shortcuts are removed while settings remain.
4. Rollback is uninstalling the setup package or continuing to use the existing offline folder distribution.
