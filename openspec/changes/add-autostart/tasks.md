# Tasks

## 1. OpenSpec change

- [x] 1.1 Write the proposal, design, and `autostart` delta spec for the default-on setting, registry reconciliation, and single-instance guard.

## 2. Setting and Core tests

- [x] 2.1 Add `AppSettings.StartWithWindows` defaulting to `true` and carry it through `Normalize()`.
- [x] 2.2 Extend `SettingsStoreTests` for the default, a missing field, and a save/load round trip.

## 3. Startup registration

- [x] 3.1 Add `Startup/AutostartRegistration.cs` with a `Reconcile(bool)` that writes or deletes the per-user `Run` value using the quoted `Environment.ProcessPath`, logging registry failures instead of throwing.
- [x] 3.2 Reconcile on `App.OnStartup` from the loaded setting and again after Settings is saved.
- [x] 3.3 Add the named-mutex single-instance guard and dispose the mutex on exit.

## 4. Settings surface

- [x] 4.1 Add `AppController.UpdateStartWithWindows(bool)` mirroring `UpdateCancelDebounce`.
- [x] 4.2 Add the **Start Gankable with Windows** checkbox and `AcceptedStartWithWindows` to `SettingsWindow`, and apply both values in `App.ShowSettings`.

## 5. Documentation

- [x] 5.1 Extend the in-app guide's settings section and the README settings row/paragraph.
- [x] 5.2 Add the `autostart` capability spec to the OpenSpec change.

## 6. Verification

- [x] 6.1 Run `dotnet test` for Core and `dotnet build -p:EnableWindowsTargeting=true` for the solution.
- [ ] 6.2 Verify on Windows: toggle off/on and check with `reg query`, sign in with autostart enabled, move the executable, and launch manually while an instance is running.
