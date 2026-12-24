# Tasks

## 1. Deliver the withheld space on every abandonment path

- [x] 1.1 Add a plain-space re-emission path in `WindowsTextInjection` that sends the space keystroke (with the injection marker) without requiring an eligible Edit target, and keep the existing target-validated `SendSpace` for corrected replacements; verify `build.cmd` compiles.
- [ ] 1.2 In `TokenProcessor.ProcessBoundary`, use the re-emission for the no-candidate, empty-token, and discarded-token paths so each boundary delivers the space exactly once; verify in the controlled host that a second consecutive space produces two spaces and that an uncorrectable token followed by Space leaves the token and shows the space.
- [ ] 1.3 In the worker loop and event validation, deliver the space when a boundary event is abandoned because the app is paused, the generation changed, or the captured target no longer validates; verify in the controlled host that pausing right after pressing Space still shows the space and that clicking another field mid-token and pressing Space delivers the space without any replacement.

## 2. Undo restores the delimiter

- [ ] 2.1 Change the undo of an automatic correction to select the replaced token plus the held space and inject the original token plus a space in one batch, keeping manual-conversion undo unchanged; verify in the controlled host that `ghbdtn␣` corrected to `привет␣` undoes to `ghbdtn␣` with the caret after the restored space, and that undo of a manual token conversion still restores the token without a space.

## 3. Test host scenarios and documentation

- [ ] 3.1 Extend `tests/ControlledTextHost` instructions to walk through the seven scenarios of the `live-correction` delta (correction with space, uncertain token, empty-token space, other delimiters, target change, pause mid-decision, undo with space); verify each run leaves the expected text visible in the host.
- [x] 3.2 Add a delimiter-timing paragraph to `docs/compatibility.md` covering the withheld space, its delivery on abandonment, and the elevated-target UIPI limitation; verify the text matches the built package's behavior.

## 4. Integration checks

- [ ] 4.1 Run `build.cmd`, `tests/build-tests.cmd`, `LayoutConverterTests.exe`, and `OfflineScorerTests.exe` (23/23 labeled cases), then type through the controlled-host scenario list end to end; verify every automated test exits 0 and every host scenario shows the expected final text with no correction of valid words.

## Workflow follow-up

- Commit the completed delimiter work and archive the change after review.
