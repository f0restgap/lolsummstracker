# Proposal

## Why

The tray exposes the overlay's actions, but nothing in the app explains what they do. The README documents them, yet the published build is a single `Gankable.exe` with `README.md` left behind, so a player using the released build has no in-app reference. A Help action and a curated guide close that gap offline.

## What Changes

- Add a **Help…** tray action between **Match data…** and **About…**.
- Add a scrollable, resizable Help window that opens from that action.
- Curate the guide for players: getting started, starting and cancelling timers, time display, the rune check, role quests, settings, match data, and troubleshooting.
- Add **Help…** to the README action table.
- Keep `README.md` as the detailed reference; do not mirror it into the app.

## Capabilities

### New Capabilities

- `user-guide`: the tray Help action, the in-app guide window, its content, and its independence from tracking.

### Modified Capabilities

None. Cooldown tracking, the overlay, rune checks, role quests, and settings are unchanged.

## Impact

- `src/LoLSummTracker.App/App.xaml.cs`: **Help…** tray item and handler.
- `src/LoLSummTracker.App/Ui/HelpWindow.cs`: new scrollable window.
- `src/LoLSummTracker.App/Ui/HelpContent.cs`: curated guide text embedded in the executable.
- `README.md`: **Help…** in the action table.
- No Core, settings-schema, protocol, or test changes. The UI layer has no automated tests; verification is a build, the full test suite, and a manual `--mock` run.
