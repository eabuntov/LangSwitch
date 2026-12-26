# Spec Delta

## MODIFIED Requirements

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
