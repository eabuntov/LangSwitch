# live-correction Specification

## Purpose

Specify local Windows behavior for detecting and correcting text typed under the wrong English or Russian keyboard layout.

## Requirements

### Requirement: Support English and Russian layout conversion

The application SHALL provide bidirectional conversion between the standard US English QWERTY and Russian ЙЦУКЕН keymaps by physical key position. Conversion SHALL preserve letter case and SHALL define behavior for supported punctuation and unmapped characters.

#### Scenario: Convert English-layout text to Russian

- **WHEN** a user requests conversion of `ghbdtn` from English layout to Russian layout
- **THEN** the application produces `привет`

#### Scenario: Convert Russian-layout text to English

- **WHEN** a user requests conversion of `руддщ` from Russian layout to English layout
- **THEN** the application produces `hello`

#### Scenario: Preserve case

- **WHEN** a user converts text containing uppercase and lowercase letters
- **THEN** the converted text preserves the corresponding case

### Requirement: Determine likely layout while typing

While enabled, the application SHALL update a local candidate assessment as the current token changes. The assessment SHALL compare the original token with its English-to-Russian and Russian-to-English layout conversions using bundled offline language data and SHALL be able to return an unknown/ambiguous result.

#### Scenario: Assess a likely layout mistake

- **WHEN** a token's converted form is strongly supported by one bundled language model and the original is unlikely
- **THEN** the assessment marks the converted form as a high-confidence correction candidate

#### Scenario: Abstain on ambiguous text

- **WHEN** neither language interpretation has sufficient evidence or a sufficient score margin
- **THEN** the assessment remains unknown and the application does not auto-correct the token

### Requirement: Correct only at safe word boundaries

Automatic correction SHALL happen only at a space delimiter, only when the converted candidate exceeds the fixed confidence and score-margin thresholds, and only while the same eligible text target remains focused. The application SHALL withhold the space until the boundary decision, then deliver it exactly once: with the replacement when correcting, otherwise alone. An abandoned decision SHALL still deliver the withheld space. Undoing a correction SHALL restore the original token and its space.

#### Scenario: Correct a clear mistake at a delimiter

- **WHEN** the user types a high-confidence wrong-layout token followed by Space in an eligible field
- **THEN** the application replaces only the token with its converted form, delivers the space after the replacement, and leaves the caret after the space

#### Scenario: Leave uncertain input untouched

- **WHEN** a token is ambiguous, too short, or below the automatic-correction threshold and the user presses Space
- **THEN** the application leaves the token unchanged and delivers the space

#### Scenario: Space with no tracked token

- **WHEN** the user presses Space while no token is tracked, for example a second consecutive space
- **THEN** the application delivers the space and performs no replacement

#### Scenario: Other delimiters discard without correction

- **WHEN** a tracked token is followed by Enter, Tab, or a punctuation keystroke
- **THEN** the application discards the token without correction and passes the keystroke through unchanged

#### Scenario: Target changes before correction

- **WHEN** focus, caret, selection, or target identity changes before a pending boundary decision is applied
- **THEN** the application abandons that correction, does not replace other text, and still delivers the withheld space to the focused target

#### Scenario: Paused while a boundary decision is pending

- **WHEN** the application is paused between the space keystroke and the boundary decision
- **THEN** the application delivers the space and performs no replacement

#### Scenario: Undo restores the token and the space

- **WHEN** the user invokes undo immediately after an automatic correction while the original target remains focused
- **THEN** the application restores the original token and the space, leaving the caret after the restored space

### Requirement: Provide explicit manual conversion and undo

The application SHALL provide a user-invoked hotkey to convert the current token or selected text and a one-step undo for the most recent replacement when the original target remains safely identifiable.

#### Scenario: Manually convert selected text

- **WHEN** the user selects supported text and invokes the conversion hotkey
- **THEN** the application replaces the selection with the opposite-layout form

#### Scenario: Undo a replacement

- **WHEN** the user invokes undo immediately after a replacement while the original target remains focused and identifiable
- **THEN** the application restores the text that was replaced

### Requirement: Respect enable, pause, and exclusions

The application SHALL expose a visible enabled/paused state and allow the user to pause or resume automatic correction. It SHALL support an exclusion list for applications and SHALL clear token state on pause, focus change, or target change.

#### Scenario: Paused input

- **WHEN** the application is paused
- **THEN** it observes no text for correction and performs no automatic replacement

#### Scenario: Excluded application

- **WHEN** the foreground application matches a user exclusion
- **THEN** the application performs no automatic or manual replacement in that application

### Requirement: Protect sensitive and unsupported input

The application SHALL NOT automatically correct secure/password controls, URLs, email addresses, code-like tokens, or mixed-script tokens. It SHALL fail closed when the target type or replacement safety cannot be determined.

#### Scenario: Secure field

- **WHEN** input occurs in a control identified as a password or secure field
- **THEN** the application does not inspect or replace the token

#### Scenario: Unsupported replacement target

- **WHEN** the focused control cannot be safely observed or edited
- **THEN** the application leaves user input unchanged

### Requirement: Keep processing local and transient

All detection and conversion SHALL run offline. The application SHALL NOT transmit, log, or persist typed content. In-memory text buffers SHALL be limited to the current token and the latest undo payload and SHALL be cleared when the target changes, the user pauses, or the application exits.

#### Scenario: Offline operation

- **WHEN** the application detects and converts a token
- **THEN** the operation succeeds without a network connection or remote service

#### Scenario: Clear transient text

- **WHEN** focus changes, correction is paused, or the application exits
- **THEN** its buffered token and undo text are cleared
