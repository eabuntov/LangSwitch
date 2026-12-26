# Design

## Context

See `proposal.md` for motivation and scope. The adapter recognizes a target by the focused window's class and replaces text with `EM_GETSEL`/`EM_SETSEL` plus Unicode `SendInput`, all decided within microseconds of the withheld Space. Word's document pane (class `_WwG` in `WINWORD.EXE`) answers none of those messages. A probe on the target machine (`tests/ProbeWord.ps1`) established what the design relies on: the pane has no IMM input context under plain layouts, `AutomationElement.FromHandle` on it returns the document with the UI Automation TextPattern, warm reads take about 1 ms per call while the first call takes about 110 ms, and a batch of Backspace x N, Unicode text, and Space replaces a token exactly while Word's AutoCorrect then capitalizes the result at a sentence start.

## Goals / Non-Goals

**Goals:**

- Give Word the same fail-closed guarantees as edit controls: replace only text that was just verified to be the tracked token, and deliver every withheld or held keystroke exactly once.
- Keep the input worker responsive when Word is slow or hung.
- Leave the edit-control path behaviorally unchanged.

**Non-Goals:**

- Outlook's mail editor, Word for the web, or other custom editors.
- Reading or using Word's object model, document structure, or formatting.
- Any new setting or UI text.

## Decisions

- **D1 - Gate Word on process name and document-pane class.** A Word canvas target is a focused `_WwG` window in `WINWORD.EXE`. Class alone would silently enable Outlook's WordMail, which shares the class but is untested; "anything exposing a text pattern" would enable browser fields and other editors with unknown latency. The password probe stays edit-only, since `EM_GETPASSWORDCHAR` is meaningless on Word.
- **D2 - Read through the UI Automation TextPattern on a dedicated MTA thread.** The managed UI Automation assemblies ship with .NET Framework 4.8, need no Office binding, and extend to other custom editors later. A windowless MTA thread follows Microsoft's threading guidance for UIA clients. The input worker waits at most 500 ms, so a hung Word never stalls input processing. The Word object model (`AccessibleObjectFromWindow` with `OBJID_NATIVEOM`) was considered as the primary: it is faster and exposes exact offsets, but binds the utility to Office COM automation and the C# binder; it remains the fallback if latency proves unacceptable elsewhere.
- **D3 - Verify content, not caret arithmetic.** UIA gives no absolute offsets, and an index could be stale after an AutoCorrect or caret move. Read exactly N characters before the caret (`GetSelection` must be a single collapsed range, `MoveEndpointByUnit` by Character, `GetText`) and compare with the token ignoring case: the hook's view of CapsLock and Shift comes from the hook thread's keyboard state and may lag, and case never changes the number of characters. Anything else fails closed with the space delivered.
- **D4 - Erase with one Backspace per verified character.** Tokens are single-unit letters, so character counts cannot diverge from Word's deletion units. `TextPatternRange.Select` plus typing over it depends on the "typing replaces selection" option and, if it completed late after a timeout, could select the wrong text; Shift+Left x N depends on Word's selection options. AutoCorrect's revert-on-Backspace cannot fire here: the space was withheld, so no AutoCorrect ran on the token, and the replacement's own delivered space makes Word treat the corrected word as typed.
- **D5 - Hold and replay keystrokes around a Word decision.** From the callback that withholds a key in a Word target until the decision is delivered, the hook captures every keyboard event verbatim (virtual key, scan code, extended flag, key-up), modifiers included so a following Shift+letter keeps its case. The release is one `SendInput` batch of `[our keys] + [held keys]` issued under the hold's lock; SendInput is atomic, so user input cannot interleave. Replayed keys carry a second marker so the hook treats them as ordinary user input (token tracking, boundary handling, a new hold if they contain a Space) while the injection marker stays ignored. Invariants: the hold starts in the same callback that swallows the key; every path that delivers a withheld key goes through the hold's release, and for edit targets that release degrades to today's plain send; no `SendInput` runs on the hook thread. Holding only character keys was rejected because a released Shift would change the case of the replayed letter; translating held keys to Unicode at capture time was rejected because it depends on the hook thread's keyboard state.
- **D6 - Bound the wait and add a watchdog.** On timeout the worker releases the hold, fails closed, and suspends Word for 3 s, during which the hook treats the pane as an unsupported target. The bridge thread doubles as the watchdog: a hold older than 1.5 s is released from there, and the hook stops capturing for a stale hold so typing never stops. Elevated Word fails the process-name lookup and is never eligible.
- **D7 - Pre-warm on the first canvas keystroke.** The first accessibility call costs about 110 ms; acquiring the element and pattern when the first character of a word arrives keeps boundary reads warm.
- **D8 - Manual conversion and undo reuse the same reads.** A selection is read with `GetText(65)`, accepted only as at most 64 letters, and re-read before one Backspace deletes it and the converted text is typed. Undo of a selection conversion verifies the trailing converted text the same way an automatic correction's undo verifies the trailing token and space.
- **D9 - No new settings.** `exclude=WINWORD.EXE` is the off switch, so no settings persistence or localized UI text changes.

## Risks / Trade-offs

- [UI Automation latency spikes or hangs while Word is busy] → The wait is bounded at 500 ms, a timeout suspends Word support for a cooldown, and the hold is released by the watchdog; edit targets are untouched.
- [A hold that is never released would swallow typing] → Every decision path releases, the worker loop releases again after processing as a safety net, and a stale hold passes through at the hook within 1.5 s.
- [Keystrokes can reorder in the pathological stale-hold path] → Accepted: it takes a decision stuck for 1.5 s, and typing continuing matters more than strict order there.
- [Word AutoCorrect changes the replacement after it is typed] → Expected: Word treats the corrected word as typed. LangSwitch's undo matches case-insensitively and restores the token, after which Word applies the same AutoCorrect it would to the typed token.
- [Word's hidden characters (fields, cell marks) sit between the caret and the token] → The read-back does not match and nothing is replaced in those positions.
- [Cold first correction] → Pre-warm on the first canvas character; the hold keeps typing safe even when a read is slow.
- [Extra assemblies loaded] → UI Automation assemblies load lazily on the first Word keystroke only.

## Migration Plan

No settings or stored data migration is required. Rollback is reverting the change or adding `WINWORD.EXE` to the exclusion list. Enabling Outlook's editor later is a one-line addition to the canvas rule after it is tested there.
