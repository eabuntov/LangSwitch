# Compatibility and privacy

## Supported environment

- Windows 10 version 22H2 (build 19045) and Windows 11.
- .NET Framework 4.8, already included with supported Windows releases.
- Supported keyboard layouts, identified by their Windows layout ID:
  - US English QWERTY (`00000409`),
  - Russian ЙЦУКЕН (`00000419`),
  - French AZERTY, Legacy (`0000040C`),
  - French AZERTY, Standard (`0001040C`).

Other layouts are not corrected. This is a change from earlier builds, which
corrected any layout whose letters matched US positions as if it were US; a
UK English layout now receives no correction. Settings shows which installed
layouts are recognized, and adding one is one keymap table, one language model,
and one labeled case set.

## Choosing the pair

LangSwitch works in one bilingual pair at a time, chosen from the Windows
display language, the installed layouts, and the layout active in the focused
window. When the display language has no bundled model (German, for example),
English is used as the primary language and Settings shows the substitution.
While a supported secondary layout is active, the pair is that layout and the
primary language; while a primary-language layout is active, the pair is that
layout and the fallback layout chosen in Settings. The default fallback is the
first supported secondary layout in the Windows installed order. The choice
applies without a restart and persists in `settings.ini` as a `fallback` value;
a missing or no-longer-installed value falls back to the default. Layouts
installed while the app runs are recognized when Settings is saved, and at
startup. When no supported second layout is installed, nothing is converted,
Settings explains that a supported second layout is needed, and the tray
tooltip says so.

## Microsoft Word

Desktop Word's document pane (class `_WwG` in `WINWORD.EXE`) is a supported
target alongside edit controls. Because Word ignores edit-control selection
messages, it uses its own replacement path: the characters immediately
before the caret are read back through the UI Automation text pattern and
compared with the tracked token, ignoring case; only on a match are they
deleted with Backspace keystrokes, the replacement typed as text input, and
the withheld space delivered, all in one input batch. Word then treats the
corrected word as typed text, so its AutoCorrect applies to it exactly as it
would to the user's own typing.

While a Word decision is pending, the keystrokes the user types are held
(modifiers included, so a following Shift+letter keeps its case) and replayed
in their original order after the decision's own input, in one atomic batch.
The decision's own hotkey chord is exempt: its key-ups pass through so the
modifiers are released before the batch is typed - otherwise Backspace under
Alt would undo and the space under Alt would open the window menu.

The behavior fails closed and leaves the document untouched, delivering the
withheld space, when the text before the caret does not match the token
(including a read-only or protected document, where typing itself has no
effect), when a selection rather than an insertion point is active, when the
document cannot be read within 500 ms (Word support then pauses for 3
seconds and passes input through), or when Word is elevated (UIPI blocks
both the read and the injection). An elevated process also fails the
process-name lookup and is never eligible. Manual conversion and undo work
in the document pane under the same verification: a selection is accepted
only as at most 64 letters, re-read right before it is replaced with one
Backspace and the converted text, and undo re-verifies the trailing replaced
text before restoring it.

Outlook's mail editor shares the document-pane class but is a different,
untested surface and stays pass-through. Word for the web runs in the
browser and is not covered. To disable Word support entirely, add
`WINWORD.EXE` to the excluded applications in Settings.

## Limitations and accessibility

The adapter uses a low-level keyboard hook and, for edit controls, Win32
edit-control selection messages; for the Word document pane it uses the UI
Automation text pattern as described above. It fails closed for unrecognized
control classes, password controls, excluded process names, and uncertain
focus/caret state. Custom editor widgets, browser-rendered fields, elevated
applications, and controls that do not expose standard edit selection
behavior may not work. The app does not switch the Windows input language.

The tray menu and settings are standard Windows Forms controls and can be
operated with the keyboard and common screen readers. Global hotkeys are
configurable in Settings; a hotkey already claimed by another application
cannot be used for pause/resume. Manual conversion and undo bindings are
handled by the low-level hook while the utility is enabled.

The manual command converts the tracked current token or a selected run of
letters up to 64 characters, provided the selection ends within the first 256
characters of a supported edit control. Other selections fail closed.

Dead keys and Shift limits: Shift, Ctrl, and Alt reset the current token, so
automatic correction covers unshifted typing only. When converting into a
French keymap, a dead key composes with the letter that follows it
(`^` + `o` becomes `ô`); a dead key not followed by a composable letter makes
the conversion unavailable. Pressing a dead key under an active French layout
discards the token, as any non-character key does. A composed character such
as `ê` can be converted back only under the French (Standard, AZERTY) layout,
which prints it on a key; French (Legacy, AZERTY) does not.

## Delimiter timing

The space key that ends a token is withheld from the target until the correction decision is made, then delivered exactly once: after a replacement, or on its own when the token is not corrected. This holds on every abandonment path - an uncertain or uncorrectable token, an empty token, pausing, a focus change, or a layout change - so the withheld space is never lost. The space is re-emitted as a plain keystroke to whatever is focused at that moment; unlike text replacement, it does not require a validated edit target. In elevated applications, UIPI blocks injection from this non-elevated process, so such a re-emitted space may be lost; automatic correction was already unavailable there.

## Privacy

Scoring and conversion run locally using the bundled English, Russian, and
French data. The application has no network client, telemetry, or text
logging. Settings persist only hotkey values, excluded executable names, and
the fallback layout identifier. Runtime processing retains the current token
and latest undo pair in memory; token and undo state are cleared on pause,
focus/target change, queue overflow, and exit. The wider French token
alphabet adds no persistence. The test host's status display reports event
types, token lengths, and outcomes only.

Memory: the test process measured about 23 MiB with the two English/Russian
models and 31 MiB with all three models loaded, against the 50 MB idle goal.

## Offline package

Run `build.cmd` from the repository root with the .NET Framework 4.x C# compiler
installed. It creates `dist/LangSwitch-Offline-2026.12.3/` with the executable, the three
50k frequency files, `README.md`, `LICENSE`, and the data attribution notice.
No restore, download, or network access is required. Launch `LangSwitch.exe`
from that folder. This folder is the offline package; it is not an installer.
