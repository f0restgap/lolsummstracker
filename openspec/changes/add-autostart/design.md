# Design

## Context

See `proposal.md` and `specs/` for the behavior contract. The relevant current state:

- `AppSettings` is a JSON-serialized settings object loaded by `SettingsStore.ForCurrentUser()`; a missing field keeps the property initializer, so a new default-true property turns autostart on for existing installations on their next launch.
- `App.OnStartup` creates `AppController`, the overlay, and the tray, then starts the poller. There is no single-instance guard today.
- The app publishes as one self-contained `Gankable.exe`; `Assembly.Location` is not a reliable path in that build, while `Environment.ProcessPath` points at the executable.
- The app has no main window and `ShutdownMode.OnExplicitShutdown`; a process started at sign-in stays alive invisibly.
- The App project targets `net11.0-windows` and is the only place registry APIs belong; `LoLSummTracker.Core` targets plain `net11.0` so settings and their tests stay OS-neutral.

## Goals / Non-Goals

**Goals:**

- Launch Gankable at Windows sign-in without an installer or administrator rights.
- Keep the startup entry consistent with the saved option across launches and executable moves.
- Make autostart safe to combine with a manual launch by allowing only one instance.
- Expose the option in the existing Settings dialog and explain it in the guide.

**Non-Goals:**

- Starting the app when League of Legends starts; that requires injection or a client plugin and is out of scope.
- Registering a scheduled task, Windows service, or machine-wide (`HKLM`) entry.
- Adding a first-run prompt or migration dialog.
- Changing tracking, overlay content, or cooldown behavior.

## Decisions

### Decision: Per-user Run key instead of a scheduled task or installer

The `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` value is the simplest per-user autostart mechanism on Windows and needs no elevation. A scheduled task would add configuration surface and a second code path for a single-exe app; an installer would contradict the "standalone executable, no installation" distribution.

### Decision: Write `Environment.ProcessPath`, quoted

The published build is a single-file executable, where `Assembly.Location` is not a dependable source. `Environment.ProcessPath` is the running image path, and wrapping it in quotes keeps paths with spaces unambiguous to the Windows loader. The value is written as `REG_SZ` under the name `Gankable`.

### Decision: Reconcile on every launch, not only on toggle

Writing only when the user toggles would let the registry drift: moving the executable leaves a stale path, and a settings file edited by hand or restored from backup would disagree with the registry. Re-evaluating on startup, and again after Settings is saved, makes the setting authoritative. The side effect is that upgrading to this build registers existing installations because the missing setting deserializes to `true`; the checkbox turns it off, so this matches the requested default-on behavior. A `--mock` launch skips reconciliation so the documented development command cannot overwrite a real installation's entry with a debug build path.

### Decision: Swallow registry failures

`OpenSubKey`, `SetValue`, and `DeleteValue` can throw `UnauthorizedAccessException`, `IOException`, or `SecurityException` on policy-managed machines. Autostart is a convenience, so failures are logged to `DiagnosticsLog` and startup continues.

### Decision: Named mutex for single-instance

`new Mutex(initiallyOwned: true, @"Local\Gankable.SingleInstance", out var isFirstInstance)` in `OnStartup` uses the per-session namespace, so a second launch in the same Windows session sees `isFirstInstance == false`, disposes its mutex, calls `Shutdown()`, and returns before constructing the tray or poller. The field keeps the mutex alive for the process lifetime and it is disposed in `OnExit`.

## Risks / Trade-offs

- **Default-on registers existing installations on their next launch** → requested behavior; the Settings checkbox removes the entry immediately, and the README explains it.
- **The app polls while League is closed** → already the case for a manually launched tray instance; the poll hits the local endpoint only and the overlay stays hidden.
- **Registry policies can block writes** → caught and logged; the app runs normally without autostart.
- **A crashed instance could leave a named mutex** → the OS releases it when the process handle closes; a fresh process creates it again.
- **Moving the executable while autostart is on** → the next manual launch rewrites the Run value to the new path.

## Migration Plan

No data migration. The new setting is additive and defaults to `true`; the registry value is created on the next launch. Rollback is a source revert, with the checkbox available to delete the entry without recompiling.
