# Spec Delta

## Purpose

Defines how users install and remove LangSwitch on supported Windows systems while preserving its offline operation and per-user settings.

## ADDED Requirements

### Requirement: Install LangSwitch for the current user
The installer SHALL install the complete offline application payload for the current Windows user without requiring administrator elevation or network access.

#### Scenario: Install on a supported Windows system
- **WHEN** a user runs the installer on supported Windows 10 or Windows 11
- **THEN** LangSwitch and its required offline language data are installed for that user and can run without downloading additional components

#### Scenario: Install without elevation
- **WHEN** a standard user installs LangSwitch
- **THEN** setup completes without requesting administrator credentials or changing machine-wide configuration

### Requirement: Provide Windows launch access
After installation, LangSwitch SHALL be launchable from a Start Menu shortcut, and setup MAY offer an optional desktop shortcut.

#### Scenario: Launch from Start Menu
- **WHEN** the user selects the installed LangSwitch shortcut from the Start Menu
- **THEN** the installed tray application starts with its bundled offline data available

### Requirement: Upgrade an existing installation
Installing a newer LangSwitch version for the same user SHALL update the application files while preserving that user's settings.

#### Scenario: Upgrade while settings exist
- **WHEN** the user installs a newer version over an existing per-user installation
- **THEN** application files are updated and existing hotkeys, exclusions, and fallback-layout settings remain available

### Requirement: Uninstall LangSwitch
Windows SHALL provide an uninstall entry for the current user's LangSwitch installation, and uninstall SHALL remove installed application files and installer-created shortcuts while preserving user settings.

#### Scenario: Remove the application
- **WHEN** the user uninstalls LangSwitch from Windows installed apps
- **THEN** the installed application files and installer-created shortcuts are removed, while settings under the user's Local AppData remain available

#### Scenario: Uninstall without elevation
- **WHEN** the current user uninstalls their LangSwitch installation
- **THEN** removal completes without administrator elevation or changes to another user's files
