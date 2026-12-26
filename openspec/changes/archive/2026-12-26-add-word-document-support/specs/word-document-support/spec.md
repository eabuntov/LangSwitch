# Spec Delta

## Purpose

Defines how LangSwitch corrects wrong-layout text inside the document pane of desktop Microsoft Word, where edit-control messages do not apply: eligibility, the verified read before any replacement, keystroke holding during a decision, and fail-closed behavior.

## ADDED Requirements

### Requirement: Treat the Word document pane as an eligible target

The application SHALL track tokens and apply conversion in the focused document pane of desktop Microsoft Word (`WINWORD.EXE`) under the same layout, IME, pause, and exclusion rules as edit controls. Other applications, Outlook, and an excluded Word SHALL pass input through unchanged.

#### Scenario: Correct a wrong-layout token in a Word document

- **WHEN** the user types `ghbdtn` followed by Space in the Word document pane with the US layout active and Russian in the pair
- **THEN** the application replaces the token with `привет` and leaves the caret after the space

#### Scenario: Valid word in a Word document

- **WHEN** the user types `hello` followed by Space in the Word document pane
- **THEN** the application leaves the text unchanged and delivers the space

#### Scenario: Word is excluded

- **WHEN** `WINWORD.EXE` is in the exclusion list
- **THEN** the application tracks nothing and replaces nothing in Word, and every keystroke passes through unchanged

#### Scenario: Standard edit control inside Word

- **WHEN** the focus is in a standard edit control of a Word dialog rather than the document pane
- **THEN** the edit-control behavior applies and the Word document behavior does not

### Requirement: Verify the text before the caret before replacing in Word

The application SHALL read from the focused Word document exactly as many characters as the tracked token, immediately before the caret, and SHALL replace only when that text equals the token, ignoring letter case. Otherwise it SHALL leave the document text unchanged and deliver the withheld space.

#### Scenario: Text before the caret matches the token

- **WHEN** the characters immediately before the caret equal the tracked token, ignoring case
- **THEN** the application replaces exactly those characters

#### Scenario: Caret or text no longer matches

- **WHEN** the text before the caret differs from the tracked token, for example after the caret moved
- **THEN** the application replaces nothing and delivers the space

#### Scenario: Document cannot be edited

- **WHEN** the user types a token followed by Space in a read-only or protected Word document where typing has no effect
- **THEN** the application replaces nothing and delivers the space

#### Scenario: Selection is not an insertion point

- **WHEN** a range of text is selected in the document when the space keystroke arrives
- **THEN** the application replaces nothing and delivers the space

### Requirement: Replace Word text with Backspace and typed characters

In a Word document the application SHALL delete exactly the verified characters with Backspace keystrokes, type the replacement as text input, and deliver the withheld space, all in one input batch, so that Word applies its own typing behavior to the corrected word.

#### Scenario: Replacement replaces the whole token

- **WHEN** the verified token `ghbdtn` is replaced by `привет` in a Word document
- **THEN** the document shows the replacement followed by the space and no part of the original token

#### Scenario: Word AutoCorrect applies to the corrected word

- **WHEN** a corrected word begins a sentence and Word's capitalization AutoCorrect is enabled
- **THEN** Word capitalizes the corrected word as it capitalizes typed text

#### Scenario: Undo restores the token and the space in Word

- **WHEN** the user invokes undo immediately after an automatic correction while the same Word document remains focused
- **THEN** the application restores the original token and the space, leaving the caret after the space

### Requirement: Hold and replay keystrokes during a Word decision

From the moment the application withholds a key in the Word document pane until that decision is delivered, the application SHALL hold the keystrokes that follow instead of delivering them. It SHALL release them in their original order, once and unchanged, in the same input batch as, and after, its own replacement and space, and SHALL count them as the user's typed input.

#### Scenario: Fast follow-on typing after a correction

- **WHEN** the user types `ghbdtn`, Space, `hello` with 10 ms between keys
- **THEN** the document shows `привет hello` with no lost, duplicated, or reordered characters

#### Scenario: Follow-on typing after an uncorrected token

- **WHEN** the user types `hello`, Space, `world` quickly
- **THEN** the document shows `hello world` in order

#### Scenario: Consecutive spaces

- **WHEN** the user types `ghbdtn`, Space, Space, `hello`
- **THEN** the document shows `привет  hello`

#### Scenario: Shifted follow-on character keeps its case

- **WHEN** the user types `ghbdtn`, Space, then Shift+H, e, l, l, o
- **THEN** the document shows `привет Hello`

### Requirement: Fail closed when Word cannot be read

The application SHALL bound the time it waits for a Word read. When the read does not complete within that limit, the application SHALL leave the text unchanged, deliver the withheld space and any held keystrokes, and pass input through in Word for a cooldown period before reading again.

#### Scenario: Word does not answer in time

- **WHEN** the document cannot be read within the time limit
- **THEN** the application replaces nothing, delivers the space and the following keystrokes, and leaves Word alone until the cooldown ends

#### Scenario: A held state outlives its decision

- **WHEN** keystrokes have been held longer than the staleness limit
- **THEN** the application stops holding keystrokes and releases the ones it holds so that typing continues

#### Scenario: Elevated Word

- **WHEN** Word runs elevated and cannot be inspected or typed into
- **THEN** its document pane is not an eligible target and input passes through unchanged

### Requirement: Provide manual conversion and undo in Word documents

The application SHALL convert the tracked token or a selected run of letters on the manual-conversion hotkey in the Word document pane, and SHALL undo that conversion or an automatic correction on the undo hotkey, verifying the text it is about to replace each time.

#### Scenario: Convert a selected token in Word

- **WHEN** the user selects `ghbdtn` in a Word document with the US layout active and invokes the conversion hotkey
- **THEN** the application replaces the selection with `привет`

#### Scenario: Undo a manual conversion in Word

- **WHEN** the user invokes undo immediately after a manual conversion in Word
- **THEN** the application restores `ghbdtn`

#### Scenario: Convert the tracked token in Word

- **WHEN** the user types `ghbdtn` without a space and invokes the conversion hotkey
- **THEN** the application replaces the token with `привет`

#### Scenario: Unsafe selection in Word

- **WHEN** the selection contains a paragraph mark, a table cell mark, a non-letter character, or more than 64 characters
- **THEN** the application replaces nothing
