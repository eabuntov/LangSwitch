# Tasks

## 1. Hold and replay infrastructure

- [x] 1.1 Move the input structures and builders (`Input`, `MakeInput`, `AddKey`, `AddUnicode`, new `AddBackspaces`, `Send`) into `src/LangSwitch/InjectedInput.cs` and verify `build.cmd` and `tests\build-tests.cmd` compile with `WindowsTextInjection` using them.
- [x] 1.2 Implement `KeystrokeHold` (start, capture, release-with-prefix, release-if-active, staleness, abort) with an injected sender, and verify `tests\KeystrokeHoldTests.exe` passes: capture order, release batch order and markers, single release, stale detection.
- [x] 1.3 Route `ReemitSpace`, the worker loop, and every decision path through the hold's release, and verify `tests\DriveControlledTextHost.ps1` passes sessions A-H unchanged (edit targets never start a hold).

## 2. Word target and read bridge

- [x] 2.1 Add `TargetKind` and the Word canvas branch to target capture (class `_WwG` in `WINWORD.EXE`, no password probe); put the pure rules in `CanvasTargets` and verify `tests\CanvasPolicyTests.exe` passes (target rule, trailing match, safe selection).
- [x] 2.2 Implement `CanvasTextBridge` (MTA thread, trailing read, selection read, 500 ms limit, 3 s cooldown, pre-warm, hold watchdog) and verify the bridge unit-checkable parts pass and that a read against the live Word probe still returns the typed token.
- [x] 2.3 Add the new sources and the UI Automation assembly references to `build.cmd` and `tests\build-tests.cmd`, and verify `build.cmd` produces `LangSwitch.exe` and the existing unit suites still build and pass.

## 3. Automatic correction in Word

- [x] 3.1 Start the hold when Space or a manual/undo hotkey is withheld in a Word target, capture following keyboard events, and pass through while Word support is suspended; verify in Word that typing continues after a correction and that no keystroke is swallowed when Word is excluded.
- [x] 3.2 Implement the verified Word replacement (trailing read, Backspace x N, Unicode text, space, in one release batch) for automatic correction and its undo, releasing the hold on every path; verify in Word: `ghbdtn` + Space gives `привет `, `hello` is untouched, undo restores `ghbdtn `, a read-only document gets the space with no replacement.
- [x] 3.3 Verify fast follow-on typing in Word: `ghbdtn`, Space, `hello` at 10 ms per key gives `привет hello`, and `ghbdtn`, Space, Space, `hello` gives `привет  hello`.

## 4. Manual conversion in Word

- [x] 4.1 Read and validate a Word selection (one range, letters only, at most 64 characters), re-read it before replacing with Backspace and the converted text, and verify selecting `ghbdtn` and pressing the conversion hotkey gives `привет`.
- [x] 4.2 Implement undo of a Word manual conversion (verify the trailing converted text, restore the original) and verify the undo hotkey restores `ghbdtn` and that an unsafe selection (paragraph mark, 65+ characters) is left unchanged.

## 5. End-to-end verification and documentation

- [x] 5.1 Add `tests/DriveWord.ps1` driving a private Word instance with the controlled host owning the hook and asserting document text through Word COM; verify scenarios W1-W6 pass and the instance is closed afterwards.
- [x] 5.2 Document Word support in `docs/compatibility.md` and `README.md` (what is covered, fail-closed cases, the keystroke hold, the `WINWORD.EXE` exclusion) and verify the documented exclusion disables Word support.
- [x] 5.3 Run every unit suite and both drivers green and verify `openspec validate add-word-document-support` passes.

## Workflow follow-up

- Archive the change after the project's review requirements are satisfied and verify the archived specs.
