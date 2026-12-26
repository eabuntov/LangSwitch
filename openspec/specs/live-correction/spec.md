# live-correction Specification

## Purpose

Specify local Windows behavior for detecting and correcting text typed under the wrong keyboard layout, within the bilingual keymap pair chosen from the Windows display language, the installed layouts, and the layout active in the focused window.

## Requirements

### Requirement: Convert between French and paired keymaps

The application SHALL convert by physical key position between each supported French keymap, French (Legacy, AZERTY) and French (Standard, AZERTY), and the paired US or Russian keymap. Conversion SHALL preserve letter case, SHALL map accented letters, and SHALL compose a dead key with the letter that follows it. A dead key that is not followed by a composable letter, or a character with no counterpart, SHALL make the conversion unavailable.

#### Scenario: Convert US-typed text to French

- **WHEN** a user requests conversion of `;qison` from the US keymap to French (Legacy, AZERTY)
- **THEN** the application produces `maison`

#### Scenario: Convert French-typed text to US

- **WHEN** a user requests conversion of `zqtch` from French (Legacy, AZERTY) to the US keymap
- **THEN** the application produces `watch`

#### Scenario: Convert Russian-typed text to French

- **WHEN** a user requests conversion of `ыйдге` from the Russian keymap to French (Legacy, AZERTY)
- **THEN** the application produces `salut`

#### Scenario: Convert French-typed text to Russian

- **WHEN** a user requests conversion of `cgfcb;j` from the French keymap to the Russian keymap
- **THEN** the application produces `спасибо`

#### Scenario: Map accented letters

- **WHEN** a user requests conversion of `d2tqil` from the US keymap to French (Legacy, AZERTY)
- **THEN** the application produces `détail`

#### Scenario: Standard AZERTY number row

- **WHEN** a user requests conversion of `qpr3s` from the US keymap to French (Standard, AZERTY)
- **THEN** the application produces `après`

#### Scenario: Compose a dead key

- **WHEN** a user requests conversion of `h[opitql` from the US keymap to French (Legacy, AZERTY)
- **THEN** the application produces `hôpital`

#### Scenario: Dead key without a composable letter

- **WHEN** the text to convert contains a dead key that is not followed by a composable letter
- **THEN** the application leaves the text unchanged

### Requirement: Choose token characters from the paired keymaps

A keystroke SHALL join the current token only when its key carries a letter or a letter-producing dead key in the active keymap or in the paired keymap. Any other keystroke except the delimiter SHALL discard the token without correcting it.

#### Scenario: Digits that stand for accented letters

- **WHEN** the primary language is English, the fallback layout is French (Legacy, AZERTY), and the user types `d2tqil` followed by a space in an eligible field
- **THEN** the application replaces the token with `détail` and preserves the space

#### Scenario: Dead key in a token

- **WHEN** the primary language is English, the fallback layout is French (Legacy, AZERTY), and the user types `[etre` followed by a space in an eligible field
- **THEN** the application replaces the token with `être` and preserves the space

#### Scenario: Digits in the English-Russian pair

- **WHEN** the primary language is Russian, the fallback layout is US English, and the user types `ghbdtn123`
- **THEN** the application leaves the text unchanged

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

While enabled, the application SHALL update a local candidate assessment as the current token changes. The assessment SHALL compare the token, read in the active keymap, with its conversion into the paired keymap, using the two language models of the active pair and bundled offline language data. It SHALL return an unknown result for a token that is a known word in the active keymap's language and SHALL be able to return an unknown/ambiguous result.

#### Scenario: Assess a likely layout mistake

- **WHEN** a token's converted form is strongly supported by the paired language model and the original is unlikely
- **THEN** the assessment marks the converted form as a high-confidence correction candidate

#### Scenario: Abstain on ambiguous text

- **WHEN** neither language interpretation has sufficient evidence or a sufficient score margin
- **THEN** the assessment remains unknown and the application does not auto-correct the token

#### Scenario: Abstain on a word that is valid as typed

- **WHEN** a token is a known word in the active keymap's language, even if its conversion is a known word in the paired language
- **THEN** the assessment remains unknown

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

The application SHALL provide a user-invoked hotkey to convert the current token or selected text and a one-step undo for the most recent replacement when the original target remains safely identifiable. Manual conversion SHALL read the text in the active keymap and convert it into the paired keymap. When the text could not have been typed in the active keymap, it SHALL be read in the paired keymap instead.

#### Scenario: Manually convert selected text

- **WHEN** the user selects supported text and invokes the conversion hotkey
- **THEN** the application replaces the selection with the opposite-layout form

#### Scenario: Undo a replacement

- **WHEN** the user invokes undo immediately after a replacement while the original target remains focused and identifiable
- **THEN** the application restores the text that was replaced

#### Scenario: Convert a selection typed in the active keymap

- **WHEN** the primary language is English, the French (Legacy, AZERTY) layout is active, and the user selects `zqtch` and invokes the conversion hotkey
- **THEN** the application replaces the selection with `watch`

#### Scenario: Convert a selection typed in the paired keymap

- **WHEN** the primary language is Russian, the fallback layout is US English, the Russian layout is active, and the user selects `ghbdtn` and invokes the conversion hotkey
- **THEN** the application replaces the selection with `привет`

### Requirement: Respect enable, pause, and exclusions

The application SHALL expose a visible enabled/paused state and allow the user to pause or resume automatic correction. It SHALL support an exclusion list for applications and SHALL clear token state on pause, focus change, or target change.

#### Scenario: Paused input

- **WHEN** the application is paused
- **THEN** it observes no text for correction and performs no automatic replacement

#### Scenario: Excluded application

- **WHEN** the foreground application matches a user exclusion
- **THEN** the application performs no automatic or manual replacement in that application

### Requirement: Protect sensitive and unsupported input

The application SHALL NOT automatically correct secure/password controls, URLs, email addresses, code-like tokens, or mixed-script tokens. A token SHALL be corrected only when its conversion is a known word in the paired language. It SHALL fail closed when the target type, the active keymap, or replacement safety cannot be determined.

#### Scenario: Secure field

- **WHEN** input occurs in a control identified as a password or secure field
- **THEN** the application does not inspect or replace the token

#### Scenario: Unsupported replacement target

- **WHEN** the focused control cannot be safely observed or edited
- **THEN** the application leaves user input unchanged

#### Scenario: Code-like token with a French pair

- **WHEN** the primary language is English, the fallback layout is French (Legacy, AZERTY), and the user types `ab2cd` followed by a space in an eligible field
- **THEN** the application leaves the token unchanged

### Requirement: Keep processing local and transient

All detection and conversion SHALL run offline. The application SHALL NOT transmit, log, or persist typed content. In-memory text buffers SHALL be limited to the current token and the latest undo payload and SHALL be cleared when the target changes, the user pauses, or the application exits. The text read back from a Word document for verification and the keystrokes held during a Word decision SHALL be equally transient: they SHALL be discarded as soon as that decision is delivered.

#### Scenario: Offline operation

- **WHEN** the application detects and converts a token
- **THEN** the operation succeeds without a network connection or remote service

#### Scenario: Clear transient text

- **WHEN** focus changes, correction is paused, or the application exits
- **THEN** its buffered token and undo text are cleared

#### Scenario: Clear Word read-back text and held keystrokes

- **WHEN** a Word boundary decision is delivered, whether or not it replaced text
- **THEN** the text read back from the document and the keystrokes held during the decision are discarded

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
