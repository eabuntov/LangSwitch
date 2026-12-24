# Design

## Context

The working tree already contains most of the held-delimiter implementation: the hook swallows the space keydown (and its keyup, via `boundaryKeyUpPending`), queues a boundary event, and the worker either injects the converted token together with a space or calls `SendSpace`. See proposal.md for why the spec must follow. What remains is to close the paths where the withheld space is still lost and to make undo restore the delimiter.

## Goals / Non-Goals

**Goals:**

- Every abandonment path delivers the withheld space exactly once: no candidate, empty token, discarded token, pause, target/focus change, generation reset.
- Undo of an automatic correction restores the original token and the space in one injection.
- Keep the decision-then-deliver structure the uncommitted code introduced (single decision point, fail-open queue overflow unchanged).

**Non-Goals:**

- Extending the correction-trigger delimiter set (Enter, Tab, punctuation keep discarding the token without correction).
- Amending `add-french-keymap-bilingual-pairs`; its delta keeps delimiter handling out of scope and its "preserves the space" scenarios hold under this model.
- Automated unit tests for the hook; delimiter paths are verified through the controlled text host, consistent with the repo's existing test approach.

## Decisions

- **D1 — Plain-space delivery bypasses target eligibility.** Today `WindowsTextInjection.SendSpace` refuses to run unless the captured target still matches. That is right for replacements, but a withheld space is a re-emission of the user's own keystroke, not a replacement: the OS would have delivered it to whatever is focused now. On an abandonment path the app re-emits the plain space via `SendInput` to the current focus without requiring an eligible Edit target; corrections still require full target validation. Alternative considered — re-capture a valid target and drop the space if none — was rejected because losing a keystroke the app swallowed is worse than delivering it.
- **D2 — Single delivery point.** All space delivery goes through one helper (the plain-space re-emission); `ProcessBoundary` uses it for every non-correcting path (empty token, discarded token, no candidate, failed replacement). The worker loop uses it when a boundary event is discarded because the app is paused or the generation changed, after clearing processor state. This keeps "deliver exactly once" in one place instead of scattering SendInput calls.
- **D3 — Undo passes the space back.** After a correction the undo record already carries `HasSpace`. The undo call changes from injecting the original token alone to injecting the original token plus a space (selecting the replaced token plus the held space first), so `ghbdtn␣ → привет␣` undoes to `ghbdtn␣`, not `ghbdtn`. Manual-conversion undo (no space involved) is unchanged.
- **D4 — Spec fixes for behavior that is already correct.** Space-only correction trigger and fixed (not user-configured) thresholds were true in code but not in the spec; the delta states them so the next change starts from an accurate baseline.

## Risks / Trade-offs

- [Elevated targets lose the space] → The physical keystroke would have reached an elevated window; a re-emission from a non-elevated process is blocked by UIPI. Corrections never worked in elevated targets anyway; document in `docs/compatibility.md` rather than engineer around it.
- [Perceived space latency] → The space is echoed after scoring instead of immediately. Measured p95 scoring is well under a millisecond; the queue is bounded. Accept; revisit only if the controlled-host checklist shows perceptible delay.
- [Key-repeat bursts] → Each repeated space keydown is swallowed and re-emitted in order; token is empty between them, so each re-emits a plain space. Behavior matches an unmodified keyboard; covered by a host scenario.

## Migration Plan

The uncommitted adapter changes stay; this change completes them. Rollback before archive is `git checkout -- src/LangSwitch/WindowsInputAdapter.cs`, which also invalidates the spec delta, so the two revert together.

## Open Questions

None.
