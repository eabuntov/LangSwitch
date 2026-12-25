# Tasks

## 1. Detect Chinese IME input safely

- [x] 1.1 Add foreground input-method state detection and verify it distinguishes a Chinese IME path from the display language and ordinary supported layouts.
- [x] 1.2 Add focused tests for IME state classification and unknown-state handling; verify uncertain state selects pass-through behavior.

## 2. Gate LangSwitch processing

- [x] 2.1 Bypass token tracking and delimiter withholding when the IME policy is active or unknown; verify the hook passes input through and clears pending correction state.
- [x] 2.2 Apply the same gate before hotkeys and replacement processing; verify manual conversion and undo cannot edit input while Chinese IME state is active or unknown.
- [x] 2.3 Verify state transition policy resumes normal handling on a supported non-IME layout, and existing token processing does not retain the prior token after reset.

## 3. Validate Windows IME coexistence

- [ ] 3.1 Manually verify Microsoft Pinyin and Microsoft Bopomofo composition, candidate selection, commit, and return to supported layout in representative eligible text fields.
- [x] 3.2 Run the available non-IME layout, conversion, and scorer regression checks and verify supported layout behavior remains unchanged.
