# Spec Delta

## ADDED Requirements

### Requirement: Pass through unsupported keyboard layouts
When the foreground target uses a keyboard layout that has no supported keymap pair, LangSwitch SHALL pass all keyboard input through unchanged, SHALL NOT consume LangSwitch hotkeys, and SHALL clear any pending correction or undo state for that target.

#### Scenario: Unsupported layout types a word and space
- **WHEN** the focused target uses an unsupported layout and the user types text followed by Space
- **THEN** LangSwitch passes every keystroke through without withholding or re-emitting the Space

#### Scenario: LangSwitch hotkey is pressed under an unsupported layout
- **WHEN** the focused target uses an unsupported layout and the user presses a LangSwitch conversion or undo hotkey
- **THEN** LangSwitch passes the hotkey through and performs no replacement

#### Scenario: Layout changes from supported to unsupported
- **WHEN** the active layout changes to an unsupported layout while a token or undo record is pending
- **THEN** LangSwitch clears that state and passes subsequent input through unchanged

#### Scenario: Supported layout becomes active again
- **WHEN** a supported layout becomes active after an unsupported layout
- **THEN** LangSwitch resumes its existing behavior for new input without processing text entered under the unsupported layout
