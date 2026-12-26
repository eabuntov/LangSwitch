# Proposal

## Why

LangSwitch currently presents its tray menu, Settings, and dialogs in English even when Windows uses another GUI language. Selecting the application UI language from the host Windows display language will make the controls easier to understand without changing the language pair used for text correction.

## What Changes

- Localize user-visible application text based on the Windows display language.
- Provide English as the fallback when a display language does not have an application translation.
- Keep UI localization independent from the primary correction language and keyboard-layout selection.

## Capabilities

### New Capabilities
- `ui-localization`: Select and display LangSwitch UI text in the host Windows GUI language, with a defined fallback.

### Modified Capabilities

## Impact

- Affects tray menu, Settings, dialogs, and other user-visible text in `src/LangSwitch/Program.cs` and related UI code.
- Adds localized UI resources and locale selection based on the Windows display language.
- Does not change the correction language/model selection defined by `keymap-pairs`.
