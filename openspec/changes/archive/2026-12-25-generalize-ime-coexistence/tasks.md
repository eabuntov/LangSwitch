# Tasks

## 1. Pass through unsupported layouts

- [x] 1.1 Gate keyboard interception on an available supported keymap pair; verify unsupported layouts pass character, Space, and hotkey events without LangSwitch injection.
- [x] 1.2 Clear token, pending-boundary, and undo state when the layout becomes unsupported; verify stale queued input is discarded and later supported input starts clean.

## 2. Generalize IME detection and protection

- [x] 2.1 Replace Chinese-language-only IME detection with foreground input-method detection that applies across language IDs; verify the language-neutral classifier handles open, closed, and unknown states.
- [x] 2.2 Apply the generalized IME gate before token tracking, boundary withholding, manual conversion, undo, and queued event processing; verify uncertain IME state leaves input and hotkeys untouched.
- [x] 2.3 Update the `ime-coexistence` main spec purpose during implementation and verify the synced requirements use language-neutral IME behavior.

## 3. Verify compatibility

- [x] 3.1 Verify existing correction and conversion tests pass unchanged for supported non-IME layouts.
- [ ] 3.2 Verify composition, candidate selection, commit, and return-to-layout behavior with representative Chinese, Japanese, and Korean IMEs in eligible text controls; record input methods that cannot be identified safely.
