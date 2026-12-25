# Spec Delta

## REMOVED Requirements

### Requirement: Pass through Chinese IME input
**Reason**: The pass-through guarantee is being generalized to input methods for all languages.
**Migration**: Apply the new active IME pass-through requirement to every supported input method.

### Requirement: Avoid manual conversion during Chinese IME input
**Reason**: Manual conversion and undo safeguards must apply to all IMEs.
**Migration**: Use the new language-neutral IME action safeguard.

## MODIFIED Requirements

### Requirement: Fail closed when IME state is uncertain
When LangSwitch cannot determine whether the focused target is handling input through an IME, it SHALL pass input through without automatic or manual text replacement until the input method state is known.

#### Scenario: Input method state cannot be determined
- **WHEN** the focused target's IME state is unavailable or ambiguous
- **THEN** LangSwitch does not withhold, consume, or replace input

## ADDED Requirements

### Requirement: Pass through active IME input
When an input method editor is active for the focused text target, LangSwitch SHALL pass composition keystrokes, candidate-selection input, and committed text through without tracking a correction token, withholding input, or automatically replacing text.

#### Scenario: Japanese IME composition and candidates
- **WHEN** a user types romaji and selects a candidate while a Japanese IME is active
- **THEN** LangSwitch leaves composition and candidate interaction to the IME and passes input through unchanged

#### Scenario: Korean IME input is committed
- **WHEN** a user types with a Korean IME and it commits Hangul text
- **THEN** LangSwitch does not inspect or replace the committed text

#### Scenario: Chinese IME input remains supported
- **WHEN** a user composes and commits Chinese text through a Chinese IME
- **THEN** LangSwitch passes composition, candidate interaction, and committed text through unchanged

#### Scenario: IME composition ends
- **WHEN** IME input ends and the focused target uses a supported non-IME layout
- **THEN** LangSwitch resumes its existing behavior for subsequent input without processing prior IME input

### Requirement: Avoid manual edits during IME input
While an IME is active for the focused target, LangSwitch SHALL NOT consume its manual-conversion or undo hotkeys or replace text belonging to the IME composition or commit.

#### Scenario: Manual conversion hotkey during IME composition
- **WHEN** the user invokes the manual conversion hotkey while an IME is active
- **THEN** the hotkey and composition remain available to the focused application and IME without LangSwitch replacement

#### Scenario: Undo hotkey during IME input
- **WHEN** the user invokes undo while the latest input belongs to an active IME composition or commit
- **THEN** LangSwitch does not replace or alter that input
