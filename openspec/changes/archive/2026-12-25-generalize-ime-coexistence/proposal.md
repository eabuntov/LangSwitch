# Proposal

## Why

LangSwitch currently treats unsupported layouts as having no conversion pair, but its global hook can still intercept boundaries or hotkeys. Its IME safeguard is also limited to Chinese layouts. Users of Japanese, Korean, and other input methods should be able to type without LangSwitch delaying or altering their input.

## What Changes

- Pass through every keystroke for an unsupported active keyboard layout, including spaces and LangSwitch hotkeys, while clearing transient correction state.
- Generalize IME coexistence behavior beyond Chinese so active IME composition and committed input are never tracked, withheld, converted, or undone by LangSwitch.
- Keep the existing behavior for supported non-IME layouts and pass input through when IME state is uncertain.
- Update the existing IME capability purpose to cover all languages and input methods.

## Capabilities

### New Capabilities

None.

### Modified Capabilities
- `ime-coexistence`: Generalize safe pass-through and manual-action safeguards to IMEs across languages and input methods.
- `live-correction`: Require unmodified pass-through for unsupported layouts.

## Impact

Affected areas include keyboard-hook eligibility and key-boundary handling, foreground layout and input-method state detection, token reset and manual/undo paths, and the corresponding Windows behavior tests. No new language model or text correction for unsupported layouts is introduced.
