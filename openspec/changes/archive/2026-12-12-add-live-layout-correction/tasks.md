# Tasks: live English/Russian layout correction

## 1. Windows app shell

- [x] 1.1 Choose and document the native Windows framework and supported OS baseline.
- [x] 1.2 Create the tray app, enabled/paused state, settings entry point, and clean exit behavior.
- [x] 1.3 Add user-configurable hotkeys for pause/resume, manual conversion, and undo.

## 2. Layout mapping and language scoring

- [x] 2.1 Implement and unit-test bidirectional US English/Russian key-position maps, case, punctuation, and unsupported characters.
- [x] 2.2 Select license-compatible English/Russian word-frequency and character n-gram data; document provenance and distribution terms.
- [x] 2.3 Implement deterministic offline scoring with minimum length, confidence margin, and unknown/abstain outcomes.
- [x] 2.4 Evaluate thresholds against a labeled set containing clear mistakes, ambiguous short words, mixed scripts, names, URLs, and code.

## 3. Windows input adapter

- [x] 3.1 Implement a non-blocking keyboard event listener with bounded tokenization and safe reset behavior.
- [x] 3.2 Identify eligible foreground controls and fail closed for secure, excluded, or unsupported targets.
- [x] 3.3 Implement safe token replacement at delimiters without losing the delimiter or caret position.
- [x] 3.4 Add injection echo suppression and one-step undo without clipboard-based automatic replacement.
- [x] 3.5 Validate behavior in a controlled test application before testing common Windows text fields.

## 4. Privacy, packaging, and release readiness

- [x] 4.1 Verify that typed content is never transmitted, logged, or persisted and that transient buffers clear on all specified transitions.
- [x] 4.2 Benchmark scoring latency and idle memory against the design goals.
- [x] 4.3 Document supported Windows versions, target compatibility, limitations, and accessibility behavior.
- [x] 4.4 Choose an open-source license and prepare a reproducible offline installer/package.
