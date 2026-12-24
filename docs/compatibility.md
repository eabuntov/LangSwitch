# Compatibility and privacy

## Supported environment

- Windows 10 version 22H2 (build 19045) and Windows 11.
- .NET Framework 4.8, already included with supported Windows releases.
- Standard US QWERTY English and Russian ЙЦУКЕН keyboard layouts.

The first implementation edits focused standard Win32 Edit, RichEdit, and
Windows Forms text boxes. Other controls and applications are unsupported and
are left unchanged. The app runs at the current user's integrity level; it does
not elevate or install a driver.

## Limitations and accessibility

The adapter uses a low-level keyboard hook and Win32 edit-control selection
messages. It fails closed for unrecognized control classes, password controls,
excluded process names, and uncertain focus/caret state. Custom editor widgets,
browser-rendered fields, elevated applications, and controls that do not expose
standard edit selection behavior may not work. The app does not switch the
Windows input language.

The tray menu and settings are standard Windows Forms controls and can be
operated with the keyboard and common screen readers. Global hotkeys are
configurable in Settings; a hotkey already claimed by another application
cannot be used for pause/resume. Manual conversion and undo bindings are
handled by the low-level hook while the utility is enabled.

The manual command converts the tracked current token or a selected run of
letters up to 64 characters, provided the selection ends within the first 256
characters of a supported edit control. Other selections fail closed.

## Delimiter timing

The space key that ends a token is withheld from the target until the correction decision is made, then delivered exactly once: after a replacement, or on its own when the token is not corrected. This holds on every abandonment path - an uncertain or uncorrectable token, an empty token, pausing, or a focus change - so the withheld space is never lost. The space is re-emitted as a plain keystroke to whatever is focused at that moment; unlike text replacement, it does not require a validated edit target. In elevated applications, UIPI blocks injection from this non-elevated process, so such a re-emitted space may be lost; automatic correction was already unavailable there.

## Privacy

Scoring and conversion run locally using the bundled English and Russian data.
The application has no network client, telemetry, or text logging. Settings
persist only hotkey values and excluded executable names. Runtime processing
retains the current token and latest undo pair in memory; token and undo state
are cleared on pause, focus/target change, queue overflow, and exit. The test
host's status display reports event types, token lengths, and outcomes only.

## Offline package

Run `build.cmd` from the repository root with the .NET Framework 4.x C# compiler
installed. It creates `dist/LangSwitch-Offline-2026.12.2/` with the executable, the two
50k frequency files, `README.md`, `LICENSE`, and the data attribution notice.
No restore, download, or network access is required. Launch `LangSwitch.exe`
from that folder. This folder is the offline package; it is not an installer.
