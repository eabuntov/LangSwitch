# Proposal: Sync specs with implementation

## Why

The input adapter's delimiter handling was reworked (uncommitted changes in `WindowsInputAdapter.cs`): the keyboard hook now withholds the space key from the target until the correction worker has scored the token, then injects the replacement together with the space or the plain space itself. The `live-correction` main spec still describes the old pass-through model, and the audit found the new code silently drops the withheld space on several abandonment paths (empty token, discarded token, pause, target change) and that undo of a correction now deletes the user's space. The spec must describe the decision-then-deliver model, and the implementation must satisfy it.

## What Changes

- Restate the `live-correction` boundary requirement around the held-delimiter model: the space delimiter is withheld from the target, the correction decision is made, then the delimiter is delivered exactly once — after the replacement when correcting, on its own when not.
- Pin down unspecified behavior the audit found: Space is the only keystroke that triggers automatic correction (Enter, Tab, and punctuation discard the token without correction); the confidence and score-margin thresholds are fixed, not user-configured.
- Require that a withheld space is never lost: every abandonment path (no candidate, empty or discarded token, pause, target or focus change, generation reset) still delivers the space, and undo of an automatic correction restores the original token and its delimiter.
- Complete the half-finished implementation so it meets that requirement: fix the drop paths in `TokenProcessor.ProcessBoundary`, the worker loop, and the undo record handling.
- Add delimiter-path scenarios to the controlled text host and verify them manually; touch up `docs/compatibility.md`.
- Confirm the in-flight `add-french-keymap-bilingual-pairs` change is unaffected: its delta explicitly keeps delimiter handling unchanged and its scenarios ("preserves the space") hold under the held-delimiter model.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `live-correction`: the "Correct only at safe word boundaries" requirement changes from pass-through delimiter handling to the withheld, decision-then-deliver model, states which delimiter triggers automatic correction, and adds abandonment and undo-delimiter scenarios.

## Impact

- **Code**: `src/LangSwitch/WindowsInputAdapter.cs` — `TokenProcessor.ProcessBoundary` (deliver the held space on every non-correcting path), `KeyboardHook.WorkLoop` (deliver a pending space when paused or after a generation reset), and the undo record/`ReplaceToken` call so undo restores the delimiter. No changes to `LayoutConverter.cs`, `OfflineScorer.cs`, `AppSettings.cs`, or `Program.cs`.
- **Tests**: `tests/ControlledTextHost.cs` gains delimiter scenarios; the automated converter/scorer tests are unaffected.
- **Documentation**: one paragraph in `docs/compatibility.md` on delimiter timing.
- **Settings, packaging, privacy**: no change. The held space lives only in the existing in-memory queue and undo record and is covered by the existing clear-on-pause/target-change/exit rules.
