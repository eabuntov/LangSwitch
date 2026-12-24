# Spec Delta

## MODIFIED Requirements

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
