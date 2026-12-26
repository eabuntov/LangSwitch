# LangSwitch

LangSwitch is a local Windows tray utility for detecting common keyboard-layout
mistakes. It works in bilingual pairs: the Windows display language paired with
a supported secondary layout, chosen from the layout active in the focused
window. Correction covers standard edit controls and the document pane of
desktop Microsoft Word; see `docs/compatibility.md` for the Word behavior and
its fail-closed cases.

## Supported layouts

- US English QWERTY (`00000409`, English)
- Russian ЙЦУКЕН (`00000419`, Russian)
- French AZERTY, Legacy (`0000040C`, French)
- French AZERTY, Standard (`0001040C`, French)
- German QWERTZ (`00000407`, German)
- Spanish QWERTY, Traditional (`0000040A`, Spanish)
- Spanish QWERTY, Modern (`00000C0A`, Spanish)
- Italian QWERTY (`00000410`, Italian)

The pair always contains two languages: the Windows display language and one
supported secondary layout. The pair follows the active layout: while a
supported secondary layout is active, LangSwitch converts between that layout
and the display language;
while the display language's own layout is active, it uses the fallback layout
chosen in Settings. Text typed under any other layout is left unchanged. The
French layouts convert accented letters and dead keys (`h[otel` becomes
`hôtel` when the US layout is active with French as the fallback). Shift, Ctrl,
and Alt still reset the current token, so automatic correction covers unshifted
typing only; dead-key composition applies to text typed with the paired layout.

## Framework and supported Windows versions

LangSwitch uses C# and Windows Forms on .NET Framework 4.8. This keeps
the notification-area UI, global hotkeys, Win32 keyboard hook, and `SendInput`
adapter on Windows APIs that are available without a network connection.
The supported baseline is Windows 10 version 22H2 (build 19045) and Windows 11.
The app runs at the user's integrity level and does not install a driver or
request elevation.

The detector and key-position maps are independent of the Windows input
adapter. The adapter must fail closed whenever it cannot confirm an eligible
foreground target and a safe replacement path. See `docs/` for compatibility
and privacy notes as implementation progresses.

## Windows installer

To build the per-user setup executable, install Inno Setup 6 and make
`ISCC.exe` available on `PATH` (or install it in the standard Inno Setup 6
Program Files directory). From the repository root, run:

```bat
build-installer.cmd
```

The command first runs `build.cmd` to create the offline payload, then writes
`dist\LangSwitch-Setup-2026.12.3.exe`. Setup installs LangSwitch for the
current user under Local AppData, adds a Start Menu shortcut, and registers a
per-user uninstall entry. It does not require network access or administrator
elevation. A newer setup updates the application files and keeps existing user
settings. Uninstall removes the installed files and Start Menu shortcut but
leaves settings under `%LOCALAPPDATA%\LangSwitch`.

The existing `dist\LangSwitch-Offline-2026.12.3` folder remains available as
the portable distribution; launch `LangSwitch.exe` directly from that folder.
