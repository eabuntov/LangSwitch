# Add German, Spanish, and Italian keymaps in bilingual pairs

## Why

LangSwitch pairs the Windows display language with one supported secondary layout, but only English, Russian, and French have keymaps and models. A user whose display language is German, Spanish, or Italian gets English substituted as the primary language and has no supported secondary layout, so nothing is ever corrected for them. Frequency data for the three languages is already in the repository (`data/de/`, `data/es/`, `data/it/`), so they can join the pairing system built for French now.

## What Changes

- Add three keymaps: German QWERTZ (`00000407`), Spanish QWERTY Traditional (`0000040A`) and Modern (`00000C0A`) sharing one table under two layout IDs, and Italian QWERTY (`00000410`). The accented letters (`ä ö ü ß`, `ñ ç ¡ ¿`, `à è é ì ò ù`) sit on dedicated keys, so no new dead-key composition is introduced.
- Make German, Spanish, and Italian supported display languages: primary-language detection recognizes `de-DE`, `es-ES`, and `it-IT` instead of substituting English, and a language whose layout is not installed falls back to its own keymap (German QWERTZ, Spanish Modern, Italian QWERTY).
- Load a language model for every supported language in play: the primary language, English, and each language of the supported layouts installed in Windows. The scorer's per-language letter set accepts the shared Latin letter set (with accents) for the three new languages, dropping words with digits or punctuation.
- Bundle the three 50k frequency lists in the offline package; the full and ignored lists stay in the repository as generation inputs only. Copy the new lists in `build.cmd` and `tests/build-tests.cmd`, and extend the attribution notice to the new files.
- Automatic correction for the new directions stays disabled until each direction has a labeled case file and a calibrated minimum margin, exactly as French was; a direction without a margin entry fails closed (manual conversion still works).
- Document the three layouts in `README.md` and state that the pair always contains two languages: the Windows display language and one supported secondary layout.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `keymap-pairs`: display-language detection and model loading extend to German, Spanish, and Italian; the unsupported-display-language example moves from German to Japanese; a new scenario covers the Spanish and Italian display languages.

## Impact

- **Code**: `Keymaps.cs` (three new tables and registry entries), `KeymapPairs.cs` (`ModelLanguages`, display-language detection, per-language fallback keymaps), `OfflineScorer.cs` (letter-set acceptance for `de`, `es`, `it`). `LayoutConverter.cs` and `WindowsInputAdapter.cs` are untouched — conversion, token membership, and manual direction are already generic over the keymap registry.
- **Data and packaging**: `data/de`, `data/es`, `data/it` (`*_50k.txt` ships; `*_full.txt` and `*_ignored.txt` stay as repository inputs); `build.cmd` and `tests/build-tests.cmd` copy the 50k lists; `data/NOTICE.md` gains the German, Spanish, and Italian attribution.
- **Tests**: `KeymapPairsTests.cs` covers the new display languages, pair selection with mixed installs, languages to load, and uninstalled-layout fallbacks; the keymap-table test reads the Windows layout files for the new layout IDs; labeled scorer cases and per-direction margins for the new pairs enable automatic correction.
- **Documentation**: `README.md` supported-layouts list and the two-language pair description.
- **Privacy**: No change. The app still holds only the current token and the latest undo pair, and the new models are local files.
- **Memory**: Up to six models can load once all three new layouts are installed (primary, English, and one per installed secondary language); the idle working set is re-checked against the 50 MB goal.

## Assumptions

- The three wordlists come from the same FrequencyWords release (OpenSubtitles 2018) as the English, Russian, and French files; this is confirmed when the attribution notice is updated.
- Spanish Traditional and Modern differ only by Windows layout ID and share one key table; the active layout's ID decides which is in play.
- Automatic correction for a new direction ships only after its labeled case file passes with a recorded margin, following the French pattern.
- Shift, Ctrl, and Alt still reset the token, so automatic correction covers unshifted typing, as documented for the existing pairs.

## Out of Scope

- Swiss German, Latin American Spanish, Swiss Italian, and other layouts; languages beyond the three added here.
- Changes to conversion or correction behavior for the existing English/Russian/French pairs.
- A Settings control for choosing supported languages; the detected-language label continues to show the primary.

## Risks

- German, Spanish, Italian, and English share the Latin alphabet and much vocabulary, which raises the false-positive risk. Until each direction has labeled cases and a calibrated margin, the scorer fails closed and auto-corrects nothing for the new pairs.
- The two Spanish layouts share one table; a Windows layout that deviates from the assumed table converts punctuation to the wrong characters. The layout-table test against the Windows layout files is the guard.
- The new tables are manual transcriptions; a mistyped entry corrupts conversion silently unless the table test covers the new layout IDs.
