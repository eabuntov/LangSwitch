# Add French keymaps in bilingual display-language pairs

## Why

LangSwitch corrects only one hard-wired pair, US English and Russian. Anyone who types with another keyboard layout gets no help, and the app assumes that pair even when it does not match the user's Windows display language. French frequency data is already in `data/fr/`, so French can be added now, and pairing each keymap with the display language keeps every decision to two languages.

## What Changes

- Replace the fixed English/Russian pair with a pair between the Windows display language and a keymap. The pair follows the keyboard layout that is active in the focused window. While a supported secondary layout is active, the app converts between that layout and the display language. While the display language's own layout is active, it uses a fallback layout chosen in Settings.
- Add French with its bundled model (`fr_50k.txt`) and two keymaps: French (Legacy, AZERTY) and French (Standard, AZERTY). The two share letter positions but differ in the number row.
- Score every token with exactly two models: the active keymap's language and the paired keymap's language. A token that is a known word in the active keymap's language is never converted.
- Support pairs that share Latin letters, such as English and French. The active layout decides the conversion direction, so `zqtch` typed while French is active becomes `watch`, and `qvec` typed while English is active becomes `avec`.
- Convert accented letters and dead keys for French pairs. A digit-row key joins a token only when it carries a letter in the active or the paired keymap, so `d2tqil` becomes `détail` while `ghbdtn123` stays untouched.
- Read manually converted text in the active keymap first, and fall back to the paired keymap when the text could not have been typed in the active one.
- Bundle the French model, and update the attribution notice, README, and compatibility notes.
- **BREAKING**: LangSwitch no longer corrects text while an unsupported keyboard layout is active. Today the active layout is ignored, so layouts whose letters match US positions, such as UK English, are corrected as if they were US. The settings file gains a `fallback` value; existing settings files keep working.

## Capabilities

### New Capabilities

- `keymap-pairs`: Choosing the two keymaps and the two language models in play, from the Windows display language, the installed keyboard layouts, and the layout active in the focused window. Includes the fallback layout setting.

### Modified Capabilities

- `live-correction`: Assessment uses the active pair's two models and leaves known words alone; conversion covers the French keymaps, accented letters, and dead keys; token membership follows the paired keymaps; manual conversion direction follows the active layout; the code-like token protection is restated for pairs with accented-letter digits.

## Impact

- **Code**: `LayoutConverter.cs` (static English/Russian maps become per-keymap position tables), `OfflineScorer.cs` (two fixed models become a pair-based assessment that accepts accented letters), `WindowsInputAdapter.cs` (character acceptance in the keyboard hook, manual conversion direction, the active layout selects the pair), `AppSettings.cs` and the settings dialog in `Program.cs` (fallback layout, model loading).
- **Data and packaging**: `data/fr/fr_50k.txt` ships in the offline package; `data/NOTICE.md` gains the French attribution; `build.cmd` and `tests/build-tests.cmd` copy the French file.
- **Tests**: keymap and conversion tests, per-direction labeled scorer cases, token membership, pair selection, and the controlled text host.
- **Documentation**: `README.md`, `docs/compatibility.md`, and the Purpose line of the `live-correction` main spec.
- **Privacy**: No change. The app still holds only the current token and the latest undo pair, and the only new persisted value is a layout identifier.
- **Memory**: Idle memory may grow by about one model (the test process measured 23 MiB with two models); this is checked against the 50 MB goal.

## Assumptions

- "French" means the two French (France) AZERTY layouts.
- When the Windows display language has no bundled model (German, for example), English is used as the display-language side, so today's English/Russian behavior is preserved.
- `fr_50k.txt` comes from the same FrequencyWords release as the English and Russian files. This is confirmed when the attribution notice is updated.
- Shift, Ctrl, and Alt still reset the token, so automatic correction covers unshifted keys and shifted characters matter only for manual conversion.
- The default fallback layout is the first supported secondary layout Windows has installed.

## Out of Scope

- Belgian, Swiss, and Canadian French layouts and the French BÉPO layout.
- Languages other than English, Russian, and French. The keymap registry is built to be extended, but no other language ships in this change.
- Switching the Windows input language, translation, and spell checking.

## Risks

- English and French share letters and vocabulary, which raises the risk of false positives. The known-word rule, per-direction labeled cases, and calibrated margins address it.
- Thresholds tuned on English/Russian do not transfer to the new directions. Each direction needs its own labeled set before automatic correction is enabled for it.
- Identifying a French layout by the wrong variant converts digits to the wrong accents. Layouts are identified by their Windows layout ID.
- Users of unregistered layouts lose correction until their layout is added.
