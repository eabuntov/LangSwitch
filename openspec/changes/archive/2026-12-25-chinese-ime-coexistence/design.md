# Design

## Context

See `proposal.md` for motivation and scope. The current app identifies layouts from the foreground window thread, selects a physical-keymap pair, and processes key events through a global hook. Chinese IMEs may expose a Chinese locale while accepting Latin Pinyin keystrokes, so locale identity alone does not establish that each key corresponds directly to committed text.

## Goals / Non-Goals

**Goals:**

- Make IME eligibility a gate before token tracking, delimiter withholding, automatic correction, manual replacement, and undo replacement.
- Preserve existing correction for ordinary supported layouts when the focused thread is not using a Chinese IME.
- Clear any pending token or replacement state when input transitions into a Chinese IME path.

**Non-Goals:**

- Correcting, segmenting, or scoring Chinese text.
- Replacing, configuring, or controlling the user's IME.
- Claiming support for every input method solely because it uses Chinese characters.

## Decisions

- **Determine IME status in the context of the focused input thread.** Use Windows input-method state associated with the foreground window/thread and the active layout, rather than inferring IME use from the display language or the characters eventually committed. This distinguishes a Chinese display language from an active composition path.
- **Gate all mutating and text-buffering paths.** When Chinese IME input is detected, bypass token tracking and delimiter interception, and reject manual conversion/undo replacement. Clear transient correction state on entry so a prior token cannot be applied to IME text.
- **Fail open for user input and fail closed for LangSwitch edits.** If IME state is unavailable or ambiguous, pass keys through and do not replace text. Resume normal processing only after a supported non-IME state is positively established.
- **Use the existing Windows APIs without adding a dependency.** Verify the selected API behavior against supported Windows versions and input methods during implementation; do not treat a Chinese language KLID by itself as proof that composition is active.

## Risks / Trade-offs

- [IME status APIs may differ across applications or IME implementations] → Treat uncertain status as pass-through and validate with representative Microsoft Pinyin and Microsoft Bopomofo configurations.
- [The global hook may observe physical keystrokes before the IME handles them] → Bypass processing before token state changes or boundary interception whenever IME state indicates an IME path.
- [Overly broad IME detection could disable correction for ordinary Chinese-layout typing] → Scope the gate to an active IME path and test transitions back to ordinary supported layouts.

## Migration Plan

No user settings or stored data migration is required. Ship the IME gate with the application; rollback consists of reverting the gate while retaining the existing supported-layout behavior.
