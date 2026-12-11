# Proposal

## Why

The overlay is only useful if it is already running when a match starts, but today the player has to remember to launch it. Starting it together with League of Legends is not achievable cleanly: a normal Windows process cannot be launched by another application's start, so "start with League" would mean injecting into the game or shipping a client plugin, both of which are fragile and against the project's rule of never touching game memory. Starting with the Windows session delivers the same experience because the app already has no main window (`ShutdownMode.OnExplicitShutdown`) and lives in the tray: an instance launched at sign-in idles until a supported match appears, then shows the overlay.

## What Changes

- Add `AppSettings.StartWithWindows` (default `true`) to the saved settings and expose it as a checkbox in **Settings…**.
- Register the executable in the current user's `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` key under the value name `Gankable`, using `Environment.ProcessPath` (quoted) because `Assembly.Location` is not a reliable path in the single-file build.
- Reconcile the registry entry on every launch and when the checkbox is saved: write it when the setting is on and the value is missing or points elsewhere, delete it when the setting is off. This repairs the entry after the executable moves and keeps the registry from drifting away from the setting.
- Absorb registry failures so a locked-down machine never blocks startup; log them through `DiagnosticsLog`.
- Add a single-instance guard: a named `Mutex` acquired in `OnStartup` exits the second instance before it creates a tray icon or poller, so autostart plus a manual launch does not duplicate the app.
- Document the option in the in-app guide and the README.

## Capabilities

### New Capabilities

- `autostart`: per-user Windows sign-in registration driven by a default-on setting, reconciled on launch, together with the single-instance guard that keeps autostart from duplicating the app.

### Modified Capabilities

None.

## Impact

- `src/LoLSummTracker.Core/Settings/AppSettings.cs`, `tests/LoLSummTracker.Core.Tests/Settings/SettingsStoreTests.cs`: the new setting and persistence tests.
- `src/LoLSummTracker.App/Startup/AutostartRegistration.cs`, `App.xaml.cs`, `Ui/AppController.cs`, `Ui/SettingsWindow.cs`: registry reconciliation, single-instance guard, and the Settings checkbox.
- `src/LoLSummTracker.App/Ui/HelpContent.cs`, `README.md`, and the OpenSpec artifacts.
- No new dependency and no administrator requirement; the published single-exe build is unchanged.
