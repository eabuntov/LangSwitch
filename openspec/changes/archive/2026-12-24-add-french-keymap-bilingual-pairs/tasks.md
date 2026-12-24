# Tasks

## 1. Keymap registry and conversion

- [x] 1.1 Add `src/LangSwitch/Keymaps.cs` with registry entries for US `00000409` (English), Russian `00000419` (Russian), French `0000040C` and French `0001040C` (French), and a scan-code table per keymap with unshifted and shifted characters transcribed from the Windows layout files; add the file to `build.cmd` and `tests/build-tests.cmd`, and verify both scripts compile with C# 5 syntax.
- [x] 1.2 Add `tests/KeymapTableTests.cs`, built by `tests/build-tests.cmd`, that reads `KBDUS.DLL`, `KBDRU.DLL`, `KBDFR.DLL`, and `KBDFRNA.DLL` through `KbdLayerDescriptor` when Windows has them and compares every table entry, naming any layout file it has to skip; verify it passes on a machine with the files and reports a notice for a missing one.
- [x] 1.3 Replace the static maps in `LayoutConverter.cs` with pair-based conversion over the registry (case preserved, dead keys composed, unavailable when a character sits on a non-convertible key or a dead key is incomplete) and rewrite `tests/LayoutConverterTests.cs` for the new API; verify the test exe passes with the English/Russian vectors and the French vectors from the `live-correction` delta (`;qison` to `maison`, `zqtch` to `watch`, `ыйдге` to `salut`, `cgfcb;j` to `спасибо`, `d2tqil` to `détail`, `qpr3s` to `après`, `h[opitql` to `hôpital`). *(The delta's original `cgfcb;o` and `e[etre` example texts were corrected to `cgfcb;j` and `[etre` during this task after positional verification.)*

## 2. Pair selection

- [x] 2.1 Add `src/LangSwitch/KeymapPairs.cs` with display-language detection from `CurrentUICulture` (English when no model exists), installed-layout enumeration through `GetKeyboardLayoutList`, and pair selection as a pure function of primary language, installed layout IDs, active layout ID, and fallback setting (design D4); add the file to both build scripts, and verify they compile.
- [x] 2.2 Add `tests/KeymapPairsTests.cs` covering each scenario of the `keymap-pairs` delta (Russian and unsupported display language, secondary, primary, and unsupported active layout, fallback default from installed order, changed, missing, and uninstalled fallback, no secondary layout, and which languages to load); verify the test exe passes and is built by `tests/build-tests.cmd`.
- [x] 2.3 Add the `fallback` value to `AppSettings` (a missing or invalid value loads as the default, `Save` writes it); verify a settings file without the key loads with today's values and a saved file round-trips the layout ID.

## 3. Language models and assessment

- [x] 3.1 Give `LanguageModel.Load` a per-language letter set (ASCII letters for English, Cyrillic for Russian, Latin letters with accents, `œ`, and `æ` for French) in place of the ASCII-or-Cyrillic check; verify a test that loads `fr_50k.txt` keeps accented words such as `détail` and drops apostrophe fragments such as `l'`.
- [x] 3.2 Replace the script-based logic in `OfflineScorer` with the pair-based assessment of design D6 (minimum length, no pair, known as typed, conversion, known candidate, margin); verify `OfflineScorerTests.exe` still reports 23/23 on `tests/data/scorer-cases.tsv` for the two English/Russian directions.
- [x] 3.3 Add labeled case files for the new language directions (French to Russian, Russian to French, French to English, English to French) with clear mistakes, words valid as typed, shared English/French words, names, short tokens, code-like tokens, and accented-letter digits; verify `OfflineScorerTests.exe` runs every file and prints the pass count per direction.
- [x] 3.4 Calibrate the minimum margin for each new language direction on its labeled cases; verify each direction passes its file with the chosen value, and record the values next to the existing English/Russian ones.
- [x] 3.5 Load models per design D5 (the primary language plus one per language of the installed supported layouts) instead of the two hard-coded paths; verify the three-model case (Russian primary, US and French installed) and the two-model case (Russian primary, US only) load the expected files, and record the idle working set of each against the 50 MB goal.

## 4. Input adapter

- [x] 4.1 Make the two French layouts available to Windows on the test machine, adding them to the input methods if needed; verify `GetKeyboardLayoutList` returns `0000040C` and `0001040C` and that English/Russian correction still works.
- [x] 4.2 Build the convertible-key table per pair and use it in the hook's character translation, so a keystroke joins the token only on a convertible key and the pair follows the active layout (design D7); verify a test shows `2`, `9`, and `[` join a token for US/French (Legacy) while a digit still discards it for US/Russian.
- [x] 4.3 Resolve the pair for each event from the active layout in `TokenProcessor` and treat no pair as unknown; verify a token typed under a layout outside the registry is never converted and a layout change mid-token discards it.
- [x] 4.4 Change manual conversion to read the text in the active keymap and fall back to the paired keymap (design D11); verify `zqtch` selected under French becomes `watch`, `ghbdtn` selected under Russian becomes `привет`, and undo restores both.
- [x] 4.5 Extend `ControlledTextHost` with scenarios for the French pairs (accented-letter digits, a dead key, delimiter preserved, layout change mid-token) and copy `fr_50k.txt` in `tests/build-tests.cmd`; verify each scenario leaves the expected text in the host.

## 5. Settings and documentation

- [x] 5.1 Add the detected-language label and the fallback layout list to `SettingsForm`, apply the choice without a restart, and read installed layouts again when Settings is saved; verify by switching the fallback between US English and French and observing the next correction typed with the Russian layout active.
- [x] 5.2 Show a clear state in Settings and the tray tooltip when no supported second layout is installed or the active layout is unsupported; verify the text shown for each state against the pair-selection test inputs.
- [x] 5.3 Document the supported layouts, the fallback setting, the breaking change for other layouts, and the dead-key and Shift limits in `docs/compatibility.md` and `README.md`, and update the Purpose line of `openspec/specs/live-correction/spec.md`; verify the documented behavior matches the built package.

## 6. Packaging and release checks

- [x] 6.1 Bundle `data/fr/fr_50k.txt` in `build.cmd` under a new package folder name, and add the French attribution to `data/NOTICE.md` after confirming the file comes from the same FrequencyWords release; verify the package contains the three models and the notice names all three.
- [x] 6.2 Run `build.cmd`, `tests/build-tests.cmd`, and every test exe, then type through the controlled host for all three pairs; verify every test exits 0 and the host shows no correction of valid words or of text typed under an unsupported layout.
- [x] 6.3 Re-check privacy with the wider French token alphabet (no network use, no logging of typed content, only the current token and undo pair retained); verify the host's diagnostic output reports lengths and outcomes only, and that the changed code adds no persistence.
