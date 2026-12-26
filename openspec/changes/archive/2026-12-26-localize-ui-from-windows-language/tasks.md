# Tasks

## 1. UI Language Catalog

- [x] 1.1 Add a centralized catalog with English, Russian, French, German, Spanish, and Italian text and GUI-language selection with regional matching and English fallback; verify selection and fallback with focused tests.
- [x] 1.2 Add translations for the existing tray, Settings, status, and dialog strings; verify every catalog entry has a value in each supported language.

## 2. Localize Application Surfaces

- [x] 2.1 Route tray menu labels and dynamic tray status through the selected catalog; verify pause/resume and status text appear in the selected language.
- [x] 2.2 Route Settings labels, buttons, detected-language/status descriptions, and validation dialogs through the catalog; verify the complete Settings window in each supported language.
- [x] 2.3 Route startup and hotkey warning dialogs through the catalog; verify dialog titles and messages are localized.

## 3. Build and Verification

- [x] 3.1 Include the catalog source in the explicit compiler input list in `build.cmd`; verify the standard build succeeds and packages a runnable executable.
- [x] 3.2 Add or update tests for all supported language codes, regional variants, unsupported-language fallback, and catalog completeness; verify the test suite passes.
- [ ] 3.3 Manually launch the built app under representative supported and unsupported Windows GUI languages; verify the tray, Settings, and dialogs use the expected language and correction-language behavior remains unchanged.
