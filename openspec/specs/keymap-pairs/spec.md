# keymap-pairs Specification

## Purpose

Define which two keyboard layouts and which two language models LangSwitch uses at a given moment, based on the Windows display language, the layouts installed in Windows, and the layout active in the focused window.

## Requirements

### Requirement: Derive the pair from the Windows display language

The application SHALL determine its primary language from the Windows display language and SHALL pair it with one installed secondary keyboard layout at a time. When the display language has no bundled language model, the application SHALL use English as the primary language and SHALL show that substitution in Settings.

#### Scenario: Russian display language

- **WHEN** the Windows display language is Russian and the US English layout is installed
- **THEN** the application converts only between Russian and English

#### Scenario: Supported German display language

- **WHEN** the Windows display language is German and the US English layout is installed
- **THEN** the application uses German as the primary language and pairs it with the active supported secondary layout

#### Scenario: Supported Spanish and Italian display languages

- **WHEN** the Windows display language is Spanish or Italian and the US English layout is installed
- **THEN** the application uses that language as the primary language and pairs it with the active supported secondary layout

#### Scenario: Unsupported display language

- **WHEN** the Windows display language is Japanese and the US English layout is installed
- **THEN** the application uses English as the primary language, and Settings shows that English is used instead of Japanese

### Requirement: Follow the active keyboard layout

The application SHALL select the pair from the keyboard layout active in the focused window when a token is typed. While a supported secondary layout is active, the pair SHALL be that layout and the primary language. While a layout of the primary language is active, the pair SHALL be the configured fallback layout. The application SHALL perform no conversion while an unsupported layout is active.

#### Scenario: Secondary layout is active

- **WHEN** the primary language is Russian and the user types with the French (Legacy, AZERTY) layout active
- **THEN** the application converts between Russian and that French layout

#### Scenario: Primary layout is active

- **WHEN** the primary language is Russian, the fallback layout is US English, and the user types with the Russian layout active
- **THEN** the application converts between Russian and US English

#### Scenario: Unsupported layout is active

- **WHEN** the user types with a UK English layout active
- **THEN** the application performs no conversion and leaves the text unchanged

#### Scenario: Layout changes during a token

- **WHEN** the active keyboard layout changes before the token reaches a delimiter
- **THEN** the application discards that token

### Requirement: Configure the fallback layout

The application SHALL let the user choose the fallback layout in Settings from the supported secondary layouts installed in Windows, and SHALL apply the choice without a restart. The default SHALL be the first of those layouts in the Windows installed order. The choice SHALL persist across sessions, and a missing or no longer installed value SHALL fall back to the default.

#### Scenario: Several secondary layouts are installed

- **WHEN** the primary language is Russian, and the US English and French (Legacy, AZERTY) layouts are installed with US English first
- **THEN** Settings lists both layouts for the fallback and selects US English by default

#### Scenario: Fallback is changed

- **WHEN** the user selects French (Legacy, AZERTY) as the fallback layout and saves Settings
- **THEN** text typed with the Russian layout active is converted between Russian and that French layout, and the selection is still present after the application restarts

#### Scenario: No secondary layout is installed

- **WHEN** only layouts of the primary language are installed
- **THEN** the application performs no conversion, and Settings explains that a supported second layout is needed

### Requirement: Keep every assessment bilingual

The application SHALL assess each token with exactly two language models: the primary language's model and the paired layout's model. It SHALL load only the models needed for the primary language and for supported layouts installed in Windows.

#### Scenario: Three supported layouts are installed

- **WHEN** the primary language is Russian and the US English and French layouts are installed
- **THEN** the application loads the Russian, English, and French models, and each token is assessed with Russian and exactly one of the other two

#### Scenario: One secondary layout is installed

- **WHEN** the primary language is Russian and the US English layout is the only secondary layout installed
- **THEN** the application loads only the Russian and English models

#### Scenario: German, Spanish, and Italian layouts are installed

- **WHEN** the primary language is German and the US English, Spanish, and Italian layouts are installed
- **THEN** the application loads the German, English, Spanish, and Italian models, and each token is assessed with German and exactly one active secondary language
