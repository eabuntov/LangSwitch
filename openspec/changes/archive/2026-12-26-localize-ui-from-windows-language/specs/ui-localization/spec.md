# Spec Delta

## Purpose

Defines how LangSwitch selects and presents its user interface language using the host Windows GUI language, including behavior when no matching translation is available.

## ADDED Requirements

### Requirement: Select UI language from Windows GUI language
At startup, the application SHALL select its UI language from the Windows GUI language. The supported UI languages SHALL be English, Russian, French, German, Spanish, and Italian, resolved by language regardless of region.

#### Scenario: Supported regional GUI language
- **WHEN** Windows uses French (Canada) as its GUI language
- **THEN** LangSwitch displays its UI in French

#### Scenario: Supported GUI language
- **WHEN** Windows uses Russian, German, Spanish, Italian, or English as its GUI language
- **THEN** LangSwitch displays its UI in the matching language

#### Scenario: Unsupported GUI language
- **WHEN** Windows uses Japanese as its GUI language
- **THEN** LangSwitch displays its UI in English

### Requirement: Localize all application UI text
The tray menu, Settings window, and application dialogs SHALL display user-facing text in the selected UI language.

#### Scenario: Open Settings in a supported language
- **WHEN** Windows uses Spanish as its GUI language and the user opens Settings
- **THEN** the window title, labels, buttons, and status text are displayed in Spanish

#### Scenario: Show an application warning
- **WHEN** Windows uses French as its GUI language and LangSwitch displays a warning dialog
- **THEN** the dialog text and title are displayed in French
