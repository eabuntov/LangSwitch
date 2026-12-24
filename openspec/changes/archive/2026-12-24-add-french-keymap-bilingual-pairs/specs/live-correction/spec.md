# Spec Delta

## ADDED Requirements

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

## MODIFIED Requirements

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
