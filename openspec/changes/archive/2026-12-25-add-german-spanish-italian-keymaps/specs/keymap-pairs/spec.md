# Spec Delta

## MODIFIED Requirements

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
