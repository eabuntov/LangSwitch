# Proposal

## Why

LangSwitch is inert in Microsoft Word. The document pane is not a recognized edit control, so no token is tracked and nothing is corrected in the application where users type the most. Word also ignores the edit-control selection messages (`EM_GETSEL`/`EM_SETSEL`) the replacement relies on, so Word needs its own verified way to read and replace text.

## What Changes

- Recognize desktop Word's document pane as an eligible target. Other Word windows keep their current behavior, and Outlook and Word for the web are unchanged.
- Read the text immediately before the caret through the UI Automation text pattern and replace only when that text equals the typed token. Anything else fails closed: a read-only or protected document, a caret that moved, or a Word that cannot be read in time.
- Replace in Word with Backspace per verified character, the replacement typed as Unicode, and the withheld space, sent as one input batch. Word's own AutoCorrect then treats the corrected word as typed text.
- While the Word read runs, hold the keystrokes that follow the withheld key and replay them after the decision, so typing is never lost, reordered, or raced against the replacement.
- Provide manual conversion (tracked token or a selected run of letters) and one-step undo in the document pane.
- Fail closed on a slow Word: a read that exceeds 500 ms delivers the space untouched and suspends Word support for 3 seconds; a stale hold is released by a watchdog.
- Document the behavior in the compatibility notes and README. No new settings: `exclude=WINWORD.EXE` disables Word support.

## Capabilities

### New Capabilities

- `word-document-support`: eligibility of the Word document pane, the verified read before any replacement, keystroke hold and replay, the Word replacement method, manual conversion and undo there, and fail-closed behavior on unavailable or slow reads.

### Modified Capabilities

- `live-correction`: the "Keep processing local and transient" requirement also covers the text read from Word and the keystrokes held during a Word decision.

## Impact

- `src/LangSwitch/WindowsInputAdapter.cs` (target capture, hook, worker loop, injection) plus new `InjectedInput.cs`, `KeystrokeHold.cs`, `CanvasTargets.cs`, and `CanvasTextBridge.cs`.
- Build: `build.cmd` and `tests/build-tests.cmd` reference the in-box UI Automation assemblies (`UIAutomationClient`, `UIAutomationTypes`, `WindowsBase`). Still .NET Framework 4.8; nothing new to install or ship.
- Tests: unit tests for the hold and the canvas rules, a new `tests/DriveWord.ps1` end-to-end driver against a private Word instance, and the existing edit-control driver unchanged.
- Out of scope: Outlook's mail editor (the same window class in a different process), Word for the web, and an elevated Word (blocked by UIPI).
