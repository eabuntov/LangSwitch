# Add live English/Russian layout correction

## Why

People regularly type a word or phrase while the wrong keyboard layout is active. Re-typing wastes time and often goes unnoticed until later. This project currently has no application behavior or product specifications.

## What changes

Define the first usable version of a small, open-source desktop utility that notices likely English/Russian layout mistakes while a person types and can correct them in place. The first release targets Windows, works offline, and supports the standard US English and Russian ЙЦУКЕН layouts in both directions.

The utility will score the current word as it is typed, then make an automatic correction only at a safe word boundary and only when one interpretation is strongly more likely. A user can also explicitly convert the current word or selection with a hotkey. Tray controls provide a clear pause/enable state and a way to undo the latest automatic change.

## Capabilities

- Live layout mistake detection and correction
- English/Russian keyboard mapping and language scoring
- User control, undo, and privacy safeguards

## Out of scope

- Other operating systems, languages, and keyboard layouts
- Translation, spelling correction, grammar correction, or text rewriting
- Cloud services, telemetry, account features, or online inference
- Correcting text in secure fields or applications the user has excluded
- Replacing the operating system's normal layout switching

## Risks

- Short words and names may look plausible in both languages; automatic correction must favor leaving text unchanged.
- Global keyboard observation and simulated input are sensitive capabilities; collection must stay local, minimize retained text, and be visibly controllable.
- Text-entry APIs vary across applications. The first release needs a narrow, documented compatibility policy and safe fallbacks.

## Success criteria

- A Windows user can install and run the utility without a network connection.
- A clear English-as-Russian-layout or Russian-as-English-layout mistake is corrected at the next delimiter, without changing the delimiter.
- Ambiguous, excluded, paused, and secure-field input remains untouched.
- A user can manually convert a word or selection and undo the latest automatic correction.
- The app exposes no typed content to a remote service and does not persist typed content.

## Decisions to revisit

- Choose a distribution license before the first public release.
- Decide whether non-Windows support belongs in a later change after validating the Windows interaction model.
