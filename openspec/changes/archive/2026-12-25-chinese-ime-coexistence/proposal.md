# Proposal

## Why

Chinese input commonly uses a Windows IME that composes Latin keystrokes into candidates before committing Chinese text. LangSwitch's global keyboard hook and layout-pair logic should not interfere with that composition, candidate selection, or committed text when a Chinese IME is active.

## What Changes

- Detect and safely exclude Chinese IME input from token tracking, automatic correction, and manual layout conversion.
- Preserve normal IME composition, candidate interaction, and committed Chinese text without LangSwitch injecting replacements or withholding boundary keys.
- Keep existing supported-layout behavior unchanged when a Chinese IME is not active.

## Capabilities

### New Capabilities
- `ime-coexistence`: Safe coexistence with IME-based input methods, beginning with Chinese IMEs.

### Modified Capabilities

None.

## Impact

Affected areas include foreground keyboard-layout identification and pair selection in `KeymapPairs`, keyboard-hook and token processing in `Program`, and manual conversion eligibility. No Chinese language model or Chinese text correction is introduced. The implementation should use Windows input-method state available to the app and fail closed when IME state cannot be determined.
