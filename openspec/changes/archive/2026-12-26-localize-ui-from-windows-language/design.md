# Design

## Context

See proposal.md for motivation. The app currently creates its tray menu and Settings controls in `Program.cs` with literal English strings. The project compiles an explicit list of C# source files with the .NET Framework compiler in `build.cmd`. `CultureInfo.CurrentUICulture` is already used to read the Windows display language for correction-language selection.

## Goals / Non-Goals

**Goals:**
- Provide consistent translations for the complete user-visible UI in English, Russian, French, German, Spanish, and Italian.
- Use the Windows GUI culture at process startup and fall back to English for unsupported language codes.
- Keep UI locale selection separate from correction-language and keymap selection.

**Non-Goals:**
- Let users select or override the UI language in Settings.
- Change the correction models or their Windows display-language behavior.
- Change the UI language dynamically while the application is running.

## Decisions

- Add a centralized UI text catalog with an English default and translations keyed by supported language code. Use a lookup method that falls back to the English value for any missing translation.
- Resolve the catalog language from `CultureInfo.CurrentUICulture.TwoLetterISOLanguageName` once at startup. This matches the existing use of the Windows display/UI culture and treats regional variants as the same language.
- Route tray menu labels, Settings labels and status strings, and dialog titles/messages through the catalog. Keep non-user-facing diagnostics and correction logic independent of the catalog.
- Keep translations as C# data and include the catalog source in the explicit `build.cmd` compilation list. This avoids introducing a resource compiler or external localization dependency.
- Verify catalog selection, regional language matching, English fallback, and that UI surfaces use catalog entries with focused tests and manual UI review.

## Risks / Trade-offs

- [A translation can be omitted or become stale when UI text changes] → Keep all user-facing strings in the catalog and cover the catalog's supported languages in tests and review.
- [A Windows GUI language change is not reflected in an already-running tray process] → Apply selection at startup and document that restarting LangSwitch picks up the new Windows GUI language.

## Migration Plan

No user data migration is needed. Existing settings remain unchanged. The previous executable can be restored to roll back the UI localization change.
