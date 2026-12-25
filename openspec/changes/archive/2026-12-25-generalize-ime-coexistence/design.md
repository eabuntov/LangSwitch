# Design

## Context

See `proposal.md` for motivation and scope. Today, pair selection returns no pair for unsupported layouts, but the low-level hook still reaches hotkey and Space-boundary handling. IME detection also checks only Chinese language IDs through IMM32, while Windows input methods may use different language IDs and TSF-backed services.

## Goals / Non-Goals

**Goals:**

- Make the existence of a supported keymap pair a prerequisite for any LangSwitch keyboard interception.
- Apply IME pass-through to active input methods across languages, including composition, candidate selection, commit, manual hotkeys, and undo.
- Clear token and undo state on entry to an unsupported layout or active/unknown IME path.

**Non-Goals:**

- Adding layout conversion or language models for unsupported languages.
- Detecting or interpreting the language of committed text.
- Changing user IME settings or implementing text correction during IME composition.

## Decisions

- **Gate unsupported layouts before all hook actions.** Select the active pair immediately after capturing the foreground target. If no pair exists, reset transient correction state and pass the key event to Windows before matching hotkeys or queueing a boundary. This addresses every unsupported layout without needing to identify whether its input method is an IME.
- **Generalize IME classification beyond Chinese language IDs.** For an otherwise supported layout, determine whether the foreground target is using an active IME from its input method/layout state. Use Windows-provided IME state rather than a hard-coded language list. IMM-backed state can use the active input context and open status; account for TSF-backed services where the state is exposed. If the app cannot establish that input is ordinary direct keyboard input, pass it through.
- **Keep the safety check at both hook and queued-action boundaries.** Check before key interception and recheck before processing queued boundaries, manual conversion, or undo. This covers state changes while work is queued and prevents stale correction state from crossing into IME input.
- **Preserve ordinary supported-layout correction.** When a supported pair exists and the foreground input method is positively known not to be in an IME path, retain current behavior. Reset generations invalidate any older queued token events when the state changes.
- **Update the capability purpose during implementation.** OpenSpec delta merging does not update an existing `## Purpose`; the apply task will revise the `ime-coexistence` main spec purpose after syncing its requirements.

## Risks / Trade-offs

- [Some TSF services may not expose equivalent state through the APIs available to this desktop app] → Treat ambiguous state as pass-through and document the tested IME families.
- [A broad IME check could disable correction for ordinary supported layouts] → Require a positive active-IME signal for a supported layout; keep unsupported-layout pass-through separate.
- [A layout can change after Space-down was withheld] → Revalidate queued boundary work and deliver a withheld delimiter exactly once while discarding the old token.

## Migration Plan

No settings or stored data migration is required. Ship the generalized gate; rollback consists of reverting the hook policy and IME classifier while retaining existing keymap behavior.
