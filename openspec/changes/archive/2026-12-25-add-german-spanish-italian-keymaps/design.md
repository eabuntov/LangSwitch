# Design: German, Spanish, and Italian in the bilingual pair system

## Context

The pairing system from `2026-12-24-add-french-keymap-bilingual-pairs` is in place: keymaps are identified by Windows layout ID in a fixed registry, pair selection is a pure function of primary language, installed layouts, active layout, and fallback, and one model per language is loaded at startup. Frequency lists for German, Spanish, and Italian are already in `data/de/`, `data/es/`, and `data/it/`, and the implementation of this change already exists in the working tree, uncommitted; the tasks verify it end to end rather than create it. The `keymap-pairs` main spec on disk already reflects the target state, and the change's delta matches it, so syncing at archive time is a no-op apart from the added Spanish/Italian scenario.

## Goals / Non-Goals

**Goals:**

- German, Spanish, and Italian work as the primary language and as the secondary layout, using the existing pair-selection, conversion, and assessment machinery unchanged.
- The three 50k models ship in the offline package with correct attribution.
- A calibration path for automatic correction in the new directions that follows the documented fail-closed rule.

**Non-Goals:**

- New keymap tables derived from Windows layout files at run time; tables stay hand-maintained transcriptions checked by the layout-table test.
- Changes to conversion, token membership, or manual direction logic (`LayoutConverter.cs`, `WindowsInputAdapter.cs`).
- Any Settings UI change; the existing detected-language label and fallback list already cover the new languages.

## Decisions

### D1. Three registry entries, one shared Spanish table

Add German QWERTZ (`00000407`), Spanish Traditional (`0000040A`), Spanish Modern (`00000C0A`), and Italian (`00000410`) to the registry. The two Spanish IDs share one table built by one builder parameterized by ID and display name. Alternative: two Spanish tables — rejected because the printable main blocks are identical for the characters that matter; only the ID distinguishes them, and the layout-table test can catch a divergence if one appears.

### D2. Detection falls back to the language's own keymap, not English

`ModelLanguages` gains `de`, `es`, `it`, so display-language detection returns the language itself instead of substituting English. A language whose layout is not installed still resolves to a keymap for conversion purposes: German QWERTZ, Spanish Modern, and Italian respectively. Alternative: keep the English substitution — rejected, the models exist and the substitution exists only for languages without one.

### D3. The letter set is shared, not per-language

The scorer's `AllModelLetters` routes `de`, `es`, and `it` through the same Latin set used for French (`Keymap.IsLetter`: ASCII plus Latin-1 accented letters plus `Œ œ Æ æ`) instead of adding per-language sets. German `ß` and Spanish `¡ ¿` behave through the same rule: letters are accepted, punctuation and digits drop the word. Alternative: a per-language letter set like Russian's — rejected until a language needs a distinction the shared set cannot express.

### D4. No conversion-engine changes

Conversion by physical key position, token membership from the pair's keys, and manual conversion direction are generic over the registry, so the new pairs work by registration alone. The new tables place accented letters on dedicated keys rather than dead keys, so no composition paths are exercised beyond those French already uses. Alternative: special-case umlaut dead keys on the German layout — rejected, the standard German layout's `ä ö ü ß` are direct keys and the dead keys (`´` `` ` `` `` ^ ``) are not needed for letter correction.

### D5. Automatic correction fails closed until a direction is calibrated

No `MinimumMargins` entries are added for the new directions up front, so every new direction returns "unknown" and never auto-corrects (manual conversion still works), per the documented rule. Calibration is part of this change's tasks: one labeled case file per direction, then a recorded margin. Minimum scope is the six directions against English (`de>en`, `en>de`, `es>en`, `en>es`, `it>en`, `en>it`); directions between the new languages or with Russian (for example `ru>es`) stay fail-closed until their own labeled cases justify margins. Alternative: ship margins copied from the French values — rejected, margins do not transfer between language pairs and the French calibration explicitly recorded per-direction values.

### D6. Provenance is verified before attribution

Before `data/NOTICE.md` names the new files, each 50k list is compared against the upstream FrequencyWords release for its language, the way the French file was byte-compared apart from line endings. Alternative: attribute without verification — rejected, the notice makes a specific claim about the upstream files and the CC BY-SA 4.0 distribution terms.

## Risks / Trade-offs

- [Shared Latin alphabet raises false-positive risk across `de/es/it/en`] → Fail closed: no margins until each direction's labeled cases pass; known-as-typed words are never converted.
- [Both Spanish layouts share one table] → The layout-table test compares against the Windows layout files for both IDs when present, so a real divergence surfaces as a test failure.
- [Six models can load at once] → Re-measure the idle working set against the 50 MB goal in the end-to-end task.
- [Hand-transcribed tables] → Extend the keymap-table test to the new layout IDs.

## Migration Plan

No settings or data migration: existing settings files keep working, and the new models load automatically from the package layout. Rollback is reverting the commit; the only persisted value affected is none — no new settings keys.

## Appendix: verification tools

`tests/DriveControlledTextHost.ps1` drives `ControlledTextHost` end to end (typed tokens, delimiters, correction outcomes) and is the automated substitute for manual typing checks; the per-area test executables are built by `tests/build-tests.cmd`.
