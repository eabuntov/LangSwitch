# LangSwitch

LangSwitch is a local Windows tray utility for detecting common English/Russian
keyboard-layout mistakes.

## Framework and supported Windows versions

The first release uses C# and Windows Forms on .NET Framework 4.8. This keeps
the notification-area UI, global hotkeys, Win32 keyboard hook, and `SendInput`
adapter on Windows APIs that are available without a network connection.
The supported baseline is Windows 10 version 22H2 (build 19045) and Windows 11.
The app runs at the user's integrity level and does not install a driver or
request elevation.

The detector and key-position maps are independent of the Windows input
adapter. The adapter must fail closed whenever it cannot confirm an eligible
foreground target and a safe replacement path. See `docs/` for compatibility
and privacy notes as implementation progresses.
