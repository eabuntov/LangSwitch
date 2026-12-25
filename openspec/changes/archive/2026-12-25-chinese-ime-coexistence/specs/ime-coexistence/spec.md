# Spec Delta

## Purpose

Defines how LangSwitch detects and safely coexists with Chinese input method editors while preserving their composition, candidate selection, and committed input.

## ADDED Requirements

### Requirement: Pass through Chinese IME input
When a Chinese input method editor is active for the focused text target, LangSwitch SHALL pass its keystrokes and text through without tracking a correction token, withholding input, or automatically replacing text.

#### Scenario: Chinese IME composition
- **WHEN** a user types Pinyin while a Chinese IME composition is active
- **THEN** LangSwitch leaves the composition and candidate interaction to the IME and passes input through unchanged

#### Scenario: Chinese text is committed
- **WHEN** a Chinese IME commits Chinese text to the focused target
- **THEN** LangSwitch does not inspect or replace the committed text

#### Scenario: Composition ends and a supported layout becomes active
- **WHEN** Chinese IME composition ends and the focused target uses a supported non-IME layout
- **THEN** LangSwitch may resume its existing behavior for subsequent input without reprocessing prior IME input

### Requirement: Avoid manual conversion during Chinese IME input
While a Chinese IME is active for the focused target, LangSwitch SHALL NOT apply its manual layout conversion or undo replacement to the IME composition or committed Chinese input.

#### Scenario: Manual conversion hotkey during composition
- **WHEN** the user invokes the manual conversion hotkey while Chinese IME composition is active
- **THEN** LangSwitch leaves the composition and selection unchanged

#### Scenario: Undo hotkey during IME input
- **WHEN** the user invokes undo while the latest input belongs to an active Chinese IME composition or committed Chinese input
- **THEN** LangSwitch does not replace or alter that IME input

### Requirement: Fail closed when IME state is uncertain
When LangSwitch cannot determine whether input is being handled by a Chinese IME, it SHALL pass input through without automatic or manual text replacement until the input method state is known.

#### Scenario: Input method state cannot be determined
- **WHEN** the focused target's Chinese IME state cannot be determined
- **THEN** LangSwitch does not withhold or replace input
