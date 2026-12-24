# Design: keymap pairs that follow the active layout

## Context

See `proposal.md` for motivation. The current state that shapes the approach:

- `LayoutConverter` holds two static dictionaries built from a US string and a Russian string. Unmapped characters pass through unchanged.
- `OfflineScorer` loads exactly two models from `en_50k.txt` and `ru_50k.txt`. `LanguageModel.Load` keeps a word only if every character is an ASCII letter or Cyrillic, so accented French words would be dropped. `Assess` picks the direction from the token's script and requires a known candidate, a length of at least 5, and a margin of 0.48.
- The keyboard hook translates each keystroke with `ToUnicodeEx` under the active layout and already records that layout in `TargetIdentity.Layout`. It accepts only ASCII letters and Cyrillic characters into a token. Any other key, and any key pressed with Shift, Ctrl, or Alt held, clears the token.
- `TokenProcessor.ManualConvert` picks the direction from the selection's script.
- `build.cmd` and `tests/build-tests.cmd` compile explicit file lists with the .NET Framework 4.x `csc.exe`, which accepts C# 5 syntax only.
- `data/fr/fr_50k.txt` has the same format as the other two files: 50,000 `word count` lines, UTF-8, accents included.

Facts verified on the development machine (Windows 11, build 26300):

- Windows registers two French (France) AZERTY layouts: `0000040C` "French (Legacy, AZERTY)" and `0001040C` "French (Standard, AZERTY)". They share letter positions and differ in the number row.
- French layouts assign virtual keys by character, not by position. The key that produces `a` (scan code 0x10) is `VK_A`, where the US layout has `VK_Q`. Scan codes identify positions; virtual keys do not.
- The display language is available as `CultureInfo.CurrentUICulture` (`ru-RU` on the machine).
- Baseline: p95 scoring 0.005 ms, test-process working set 23 MiB with two models, and two models load in well under 0.16 s.

## Goals / Non-Goals

**Goals:**

- Exactly one pair in play at a time, chosen from the display language and the active layout.
- French works through both AZERTY variants, with conversion tables verified against the Windows layout files.
- Users with only the US and Russian layouts keep today's results on the existing labeled cases.
- Adding a language means one table, one data file, one labeled case set, and one build-script entry.
- Pair selection and conversion stay pure functions of their inputs so they can be unit-tested without installed layouts.

**Non-Goals:**

- Deriving keymap tables from Windows layout files at run time.
- Changing how Shift, Ctrl, Alt, and delimiters affect the token.
- Choosing or switching the Windows input language.

## Decisions

### D1. Identify keymaps by Windows layout ID in a fixed registry

Each supported keymap is one registry entry: layout ID (the low word of the keyboard layout handle), display name, language code, and position table. This change ships US `00000409` (English), Russian `00000419` (Russian), French `0000040C` and French `0001040C` (both French).

*Why:* the active layout handle is already captured per keystroke, and the two French variants need different tables while sharing one language model.

*Alternatives:* identifying a layout by its language cannot tell the French variants apart. Identifying it by virtual keys fails because French assigns them by character.

### D2. Positions are scan codes, and every keymap has a table

Each table lists, for the main block of the keyboard, the unshifted and shifted character of every scan code. A key is convertible for a pair when it carries a letter or a letter-producing dead key in either keymap. Conversion requires every character of the text to sit on a convertible key of the source keymap, and then takes the paired keymap's character at the same key and shift state. Any other character makes the conversion unavailable, and the text is left unchanged.

*Why:* scan codes are physical positions on every layout, and the hook already receives them. This reproduces today's English/Russian results: punctuation that is a letter in the other layout converts, and text with other symbols is refused, as manual conversion refuses it today.

*Alternatives:* mapping by character name (for example `q` to `й`) cannot be composed from tables and does not scale to new layouts. Converting every key, digits included, would rewrite digits and punctuation that the user typed on purpose.

### D3. The active layout is the source side of every conversion

A token is converted from the active keymap into the paired keymap, never the other way round. This applies to automatic correction and to manual conversion of the current token.

*Why:* the characters in the token were produced by the active layout, so reading them in it is the only consistent interpretation. For pairs that share Latin letters, the script cannot choose a direction, but the active layout can.

*Consequence:* conversion is possible only when the active layout is one of the pair's two keymaps, which is how the pair is selected (D4).

*Alternatives:* keeping the script-based choice and scoring both directions for English/French. That is ambiguous and doubles the scoring work for no benefit.

### D4. Pair selection rule

Pair selection is a pure function of the primary language, the installed layout IDs, the active layout ID, and the fallback setting:

1. Let `G` be the primary language: the display language, or English when it has no model.
2. Let `S` be the installed supported keymaps whose language is not `G`.
3. If the active layout is in `S`, the pair is that keymap and a keymap of `G`.
4. If the active layout belongs to `G`, the pair is that layout and the fallback keymap from Settings. The default fallback is the first entry of `S` in the order returned by `GetKeyboardLayoutList`.
5. Otherwise there is no pair and nothing is converted.

When `G` has more than one keymap installed (both French variants), the one installed first is used as its keymap. When none of its keymaps is installed, the language default is used: US, Russian, or French (Legacy, AZERTY).

*Why:* this is the behavior chosen for the change. The display language gives the primary side without configuration, and the active layout says which other language the user is in.

*Alternatives:* a fixed pair chosen in Settings, which was considered and declined. Scoring a token against every installed layout would make the decision multilingual.

### D5. Load one model per language at startup

The app loads the primary language's model and one model for the language of each installed supported keymap, which is at most three in this change. Every assessment uses exactly two of them: the active keymap's language and the paired keymap's language.

*Why:* loading is cheap and happens before any typing. It avoids a state in which a delimiter arrives before its model is ready.

*Alternatives:* loading lazily on first use adds that state for a saving of about 50 ms at startup. Swapping models when the layout changes would reload on every switch.

### D6. Assessment for a pair

1. Tokens shorter than 5 characters are unknown.
2. With no pair for the active layout, the result is unknown.
3. A token that is a known word in the active keymap's language is unknown.
4. Convert the token into the paired keymap. An unavailable conversion or one equal to the token is unknown.
5. The converted form is a candidate when it is a known word in the paired language and its score exceeds the original's by the margin for that conversion direction.

*Why:* steps 3 and 5 are the two protections against converting correct text. Step 3 is new as an explicit rule. Today it is only implied by the margin, and a shared-vocabulary pair such as English/French needs it to hold independently of the data.

*Margins:* each language direction (the language of the active keymap to the language of the paired keymap) has its own minimum margin, calibrated on its labeled cases. Both French variants share the French model, so they share a threshold. The English/Russian values stay as they are.

*Alternatives:* one global threshold is simpler, but the n-gram tables differ per language, so a margin does not mean the same thing in two pairs.

### D7. Token membership comes from the pair's keys

A keystroke joins the token when its scan code is a convertible key of the pair (D2) in its unshifted state. Any other keystroke discards the token, as it does today.

*Why:* this reproduces today's letters-only behavior for US/Russian, where digits and punctuation carry no letters. For US/French (Legacy) it admits the digit keys that carry `é`, `è`, `ç`, and `à`, and `[` (the circumflex dead key), which is what makes `d2tqil` and `e[etre` correctable.

The hook callback checks a 256-entry boolean table per pair, built once, so the check is one array read with no allocation.

*Alternatives:* accepting every printable character and relying on the scorer would buffer code and symbols needlessly. A fixed character whitelist cannot express keys that depend on the pair.

### D8. Dead keys compose, and incomplete compositions fail closed

When converting into a French keymap, a dead character followed by a composable letter becomes one character (`^` + `e` becomes `ê`). A dead character followed by anything else makes the conversion unavailable.

Under an active French layout, pressing a dead key produces no character and discards the token, which is the existing behavior for non-character keys. A composed character counts as a token character only when it is printed on a key of that keymap: Standard prints `ê`, Legacy does not.

*Why:* composing keeps common words such as `être` and `hôpital` correctable when typed with the wrong layout active, without guessing what an incomplete dead key meant.

### D9. Settings gain one value and one control

`settings.ini` gains `fallback=<layout ID>`; an empty value means the default. Settings shows the detected Windows language, any substitution, and a list of installed supported secondary layouts to choose the fallback from. If none is installed, it says a supported second layout is needed. The choice applies without a restart.

*Why:* the fallback is the only thing the user must be able to control under D4. A layout ID is the only new persisted value, so the privacy position does not change.

### D10. The display language comes from `CurrentUICulture`

The primary language is the two-letter code of `CultureInfo.CurrentUICulture` when a model exists for it, and English otherwise. Settings shows the substitution.

*Why:* on .NET Framework 4.8 it follows the Windows display language, and it needs no interop. The English fallback keeps today's English/Russian behavior for display languages without a model.

*Alternatives:* `GetUserDefaultUILanguage` returns the same value through P/Invoke. Letting the user pick the primary language adds a control that the rule does not need.

### D11. Manual conversion of a selection

The selection is read in the active keymap. If it contains a character the active keymap cannot produce, it is read in the paired keymap instead.

*Why:* this keeps today's result for selections in the other script (Russian active, `ghbdtn` selected) and gives same-script selections a deterministic direction (French active, `zqtch` becomes `watch`).

### D12. New source files

The keymap registry and tables go in a new `Keymaps.cs`; display-language detection, installed-layout enumeration, and pair selection go in a new `KeymapPairs.cs`. Both build scripts list files explicitly, so they must be updated.

*Why:* keeping tables and pair logic out of the hook and scorer files leaves those files about the size they are now.

## Risks / Trade-offs

- [Layouts outside the registry are no longer corrected (breaking)] → The compatibility notes list the supported layouts, Settings shows which installed layouts are recognized, and adding one is a table plus tests.
- [A French table is transcribed wrongly, or the wrong variant is matched] → Tables are checked by a test that reads the Windows layout files when they are present, and by fixed conversion vectors.
- [English/French false positives on shared vocabulary] → The known-word rule, a minimum length of 5, labeled cases that include shared words and names, and per-direction margins.
- [New directions may not reach the quality of English/Russian] → A direction enables automatic correction only when its labeled cases pass. Until then manual conversion still works for it, and automatic correction fails closed.
- [A third model raises memory] → Measured against the 50 MB goal in the tasks. Only languages with an installed supported layout are loaded.
- [The token alphabet widens for French pairs] → Limited to keys that carry a letter in one of the two keymaps. Only the current token is held, as before.
- [Layouts installed while the app runs are not recognized] → Installed layouts are read again when Settings is saved, and at startup.

## Migration Plan

- `settings.ini` is additive: existing files load unchanged, and the new `fallback` value is optional. An older build ignores it.
- The offline package gains `data/fr/fr_50k.txt` and an updated `NOTICE.md`. Rollback is a revert and rebuild; a leftover French data file is harmless.
- `README.md`, `docs/compatibility.md`, and the Purpose line of the `live-correction` main spec are updated in the same change.

## Appendix: verified unshifted key positions

Read from `KBDUS.DLL`, `KBDRU.DLL`, `KBDFR.DLL`, and `KBDFRNA.DLL` on Windows 11 build 26300. Windows exposes them through `KbdLayerDescriptor` in each layout file, which is how the verification test reads them.

How to read a layout file, for the verification test:

- `KbdLayerDescriptor` returns a `KBDTABLES` structure. Its second pointer field is the array of character tables, and its seventh pointer field is the scan-code-to-virtual-key array.
- Each array entry is 16 bytes on x64: a pointer to the rows and a byte giving the number of shift states in that table. The array ends with a null pointer.
- A row is `VirtualKey`, `Attributes`, then one UTF-16 character per state, so rows are 2 + 2 × states bytes long. A row with virtual key 0 ends the table.
- Main-block keys sit in the tables with two or more states. A dead key is the character `0xFFFF`, followed by a row for the same virtual key that holds the dead character itself.

```
Scan codes  US 00000409        Russian 00000419     French Legacy 0000040C   French Standard 0001040C
02-0B       1 2 3 4 5 6 7 8 9 0   (same digits)       & é " ' ( - è _ ç à       à é è ê ( ) ‘ ’ « »
0C-0D       - =                 - =                  ) =                       ' ^dead
10-1B       q w e r t y u i o p [ ]                  a z e r t y u i o p ^ $   a z e r t y u i o p - +
1E-28       a s d f g h j k l ; '                    q s d f g h j k l m ù     q s d f g h j k l m /
29, 2B      ` \                 ё \                  ² *                       @ *
2C-35       z x c v b n m , . /  я ч с м и т ь б ю .  w x c v b n , ; : !      w x c v b n . , : ;
56          \                   \                    <                         <
```

Shifted characters are transcribed from the same source and matter only for manual conversion, because Shift still clears the token.
