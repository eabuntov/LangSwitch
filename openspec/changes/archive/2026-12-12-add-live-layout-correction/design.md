# Design: live English/Russian layout correction

## Product shape

Build a small Windows desktop companion that lives in the notification area. Its main window is not part of the typing workflow: the tray menu shows whether correction is enabled, opens settings, and exits. A global enable/pause hotkey and a manual convert/undo hotkey make the utility usable without opening the window.

The MVP supports Windows 10 and 11, a US QWERTY English layout, and the standard Russian ЙЦУКЕН layout. It does not change the active Windows input language. It interprets the characters already entered under the wrong layout and replaces only the relevant text.

## Runtime flow

1. A Windows keyboard listener observes key events while the app is enabled. It tracks only printable input and editing/navigation events for the foreground application; it does not record arbitrary key histories.
2. A bounded in-memory buffer represents the current token since the most recent safe delimiter. Backspace updates the buffer; navigation, focus changes, unsupported editing patterns, or a configured exclusion clear it.
3. On each token update, a candidate generator maps characters by physical key position in both directions: English-layout text to Russian and Russian-layout text to English. Case and supported punctuation are preserved.
4. An offline scorer compares the original and converted candidates using compact, bundled word-frequency and character n-gram data for English and Russian. It also considers token length and whether the source string is plausible in its apparent language. The scorer returns a language/candidate and calibrated confidence, not just a binary language label.
5. While typing, the app only updates its internal decision. At a safe delimiter, it replaces the token only when the converted candidate is strongly supported, the original is unlikely, and all runtime safety checks pass. Otherwise it leaves the text unchanged. The delimiter is never removed.
6. A manual hotkey can convert the active token or selected text without the automatic confidence threshold, but it still requires supported layout characters and a text-entry target where replacement is safe. A one-step undo restores the last automatic or manual replacement while the target still has focus.

## Detection and scoring

- Use a deterministic local model: normalized word frequencies plus character 2–5-gram log probabilities for English and Russian. Package only the small model data needed by the app; do not download models at runtime.
- Score both the original and layout-converted forms. Include a neutral/unknown outcome so mixed-language strings, names, URLs, code, numbers, and weak evidence can remain unchanged.
- Require a minimum token length and a large calibrated score margin before automatic replacement. Keep thresholds configurable internally and tune them against a labeled corpus before release; expose a conservative sensitivity setting only if tuning demonstrates a useful user-facing tradeoff.
- Do not use a hosted LLM or a heavyweight neural model. The short-token task is constrained, must be immediate, and should remain deterministic, inspectable, offline, and inexpensive to ship.
- Keep mapping rules explicit and unit-testable, including upper/lower case, punctuation, and characters that do not have a one-to-one counterpart.

## Windows integration

- Use a small native Windows desktop process with a low-level keyboard hook for event observation and `SendInput` for the smallest necessary replacement sequence. Keep the hook callback fast: enqueue a compact event and return; scoring and UI work happen outside the callback.
- Read foreground-window and focused-control metadata to gate correction. Treat password/secure controls as prohibited targets. If secure-field detection or a safe replacement path is uncertain, do nothing.
- Support an exclusion list by executable identity. Clear token state on focus/window changes and whenever the user moves the caret, selects text, switches layout, or performs an unrecognized edit.
- Before injecting a correction, re-check the target and expected caret/token state. If that check fails, abandon the correction. Avoid clipboard-based replacement in the automatic path.
- Provide a visible tray indicator, pause state, manual exit, and startup preference. Do not elevate privileges or install a keyboard filter driver.

Implementation language and UI framework should be chosen during implementation after validating native hook, secure-control, packaging, and accessibility support. Keep the detector, layout maps, and scorer independent of the Windows adapter so later platform work can reuse them.

## Privacy and safety

- Process text locally. Never send typed content over the network or include it in telemetry, logs, crash reports, or diagnostics.
- Retain only the current token and the single latest undo payload in memory; clear them on focus change, pause, exit, or loss of target confidence.
- Make enable/pause state obvious and provide a simple way to disable automatic correction while retaining manual conversion.
- Do not auto-correct secure/password fields, excluded apps, code-like tokens, URLs, email addresses, or mixed-script tokens.
- If an input sequence cannot be mirrored reliably, fail closed and leave the user's text untouched.

## Performance and reliability goals

- Per-keystroke candidate generation and scoring should complete within 5 ms at the 95th percentile on a typical supported PC; the listener must not block the typing thread.
- The app should stay below 50 MB resident memory for the MVP, including bundled score tables, on an idle Windows session.
- Any uncertainty about target focus, caret position, token boundaries, or injected input suppresses correction rather than risking unrelated text.

## Validation plan

- Unit-test bidirectional key mapping, case, punctuation, tokenization, scorer ranking, and confidence abstention with labeled English/Russian examples, short ambiguous tokens, mixed-script text, names, URLs, and code.
- Integration-test typed-event sequences, delimiter preservation, backspace, navigation, focus changes, target exclusions, secure controls, injection echo suppression, and undo in a controlled test application.
- Manually verify the behavior in common Windows text fields and document the supported and unsupported targets before release.
- Benchmark scoring latency and memory against the goals above. Do not claim broad compatibility until the manual test matrix has been exercised.

## Open questions

- Select the exact native framework and package format after a prototype confirms keyboard-hook and text-replacement behavior in supported Windows controls.
- Select an open-source license and establish a reproducible process for sourcing and redistributing the bundled language data.
- Decide whether manual conversion should act on the current token, selected text, or both by default; the initial design supports both through context-sensitive target detection.
