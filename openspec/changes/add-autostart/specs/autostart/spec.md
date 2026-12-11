# Spec Delta

## Purpose

Defines how the application starts with the Windows session: the default-on setting, the per-user startup entry it controls, reconciliation of that entry with the current executable, and the single-instance guard that keeps autostart and a manual launch from duplicating the app.

## ADDED Requirements

### Requirement: Start with Windows is a saved setting, on by default

The application SHALL persist a `StartWithWindows` boolean in `%APPDATA%\LoLSummTracker\settings.json`, SHALL default it to `true` for a new installation and for a settings file that does not contain the field, and SHALL preserve it through normalization and save/load round trips.

#### Scenario: Fresh installation

- **WHEN** no settings file exists
- **THEN** the loaded setting has `StartWithWindows` set to `true`

#### Scenario: Existing settings without the field

- **WHEN** a settings file written by an older build omits `startWithWindows`
- **THEN** the loaded setting has `StartWithWindows` set to `true`

#### Scenario: Round trip

- **WHEN** the setting is saved as `false` and reloaded
- **THEN** it is still `false`

### Requirement: The setting controls a per-user startup entry

When the setting is on, the application SHALL write a string value named `Gankable` under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` whose data is the quoted `Environment.ProcessPath`. When the setting is off, the application SHALL delete that value if it exists. The application SHALL NOT require administrator rights, SHALL NOT write a machine-wide entry, and SHALL NOT fail to start when the registry cannot be read or written.

#### Scenario: Enable on save

- **WHEN** the user enables the option and saves Settings
- **THEN** the `Run` key contains `Gankable` pointing at the current executable

#### Scenario: Disable on Save

- **WHEN** the user disables the option and saves Settings
- **THEN** the `Gankable` value is removed from the `Run` key
- **AND** saving again with the value already absent does not fail

#### Scenario: Single-file build

- **WHEN** the published single-file executable registers itself
- **THEN** the stored command is the full path of `Gankable.exe`, quoted, not an empty assembly location

#### Scenario: Locked-down registry

- **WHEN** the `Run` key cannot be written because of policy or permissions
- **THEN** the failure is logged
- **AND** the application continues to start and track normally

### Requirement: The startup entry is reconciled with the executable

On every normal launch the application SHALL compare the `Run` value with the quoted current executable path. It SHALL write the value when the setting is on and the value is missing or different, and SHALL delete it when the setting is off. This SHALL repair the entry after the executable moves and SHALL keep the registry consistent with the saved setting. A `--mock` launch SHALL NOT write or delete the entry, so the developer workflow never registers a build output for sign-in.

#### Scenario: Executable moved

- **WHEN** the executable was moved and the setting is on
- **THEN** the next launch rewrites `Gankable` to the new path

#### Scenario: Setting off but value present

- **WHEN** the setting is off and the `Run` value still exists
- **THEN** the next launch deletes the value

#### Scenario: Value already current

- **WHEN** the value already matches the current executable and the setting is on
- **THEN** the launch leaves the registry unchanged

#### Scenario: Mock run

- **WHEN** the application is launched with `--mock`
- **THEN** it does not write or delete the `Gankable` value

### Requirement: Only one instance runs

The application SHALL acquire a named mutex in the current user session before creating the tray icon or starting polling. A launch that cannot acquire it SHALL exit without creating any window, tray icon, or poller, and SHALL leave the running instance unaffected.

#### Scenario: Manual launch while autostarted instance runs

- **WHEN** the user launches the executable while an instance is already running
- **THEN** the second process exits
- **AND** the running instance keeps its tray icon and overlay

#### Scenario: First instance

- **WHEN** no instance is running
- **THEN** the launch acquires the mutex and starts normally

### Requirement: The option is exposed and documented

The application SHALL show a **Start Gankable with Windows** checkbox in **Settings…**, checked when the setting is on, and SHALL apply its value on save. The in-app guide SHALL explain what the option does and that it needs no administrator rights; the README SHALL document the startup entry and the single-instance behavior.

#### Scenario: Checkbox reflects the setting

- **WHEN** **Settings…** opens
- **THEN** the checkbox is checked if the saved setting is on and unchecked otherwise

#### Scenario: Checkbox applies on save

- **WHEN** the user changes the checkbox and saves
- **THEN** the setting is saved
- **AND** the startup entry is reconciled to the chosen value

#### Scenario: Guide covers autostart

- **WHEN** the in-app guide is read
- **THEN** it explains that the app can start with Windows, that it waits in the tray, and that no administrator rights are required
