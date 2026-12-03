# Proposal

## Why

The game's local Live Client Data API never exposes an enemy's minor runes, so rune-granted summoner spell haste cannot be known with certainty. The current implementation guesses +18 whenever either rune tree is Inspiration, which overstates haste for every Inspiration player who did not take Cosmic Insight. This tool's principle is that a wrong timer is worse than no timer, so a guess that cannot be verified should be replaced with an explicit, per-match confirmation. That confirmation is a one-time scoreboard check, not a runtime toggle: once every enemy has been checked, the controls have no further use, and unmarking a fixed rune choice mid-match is meaningless.

## What Changes

- Remove the automatic Inspiration-tree rune-haste inference; rune haste applies only to enemies the user explicitly marks.
- Start each supported match in a short-lived **rune-check phase**: each enemy row shows a compact mark control, and the overlay shows a Done control.
- Marking an enemy applies +18 rune haste and recomputes any cooldowns already running for that enemy. Clicking an active control during the check phase corrects a misclick.
- Completing the phase freezes the marks for the match: marked enemies keep a static indicator, unmarked enemies lose the control, and the overlay no longer accepts mark changes.
- Add a tray **Rune check…** action that reopens the phase for the current match so a mistake can be corrected; re-marking or unmarking recomputes in-flight timers.
- Keep marks as per-match state: they are cleared when the match ends, the roster changes, or tracking is unsupported, and they are never persisted in settings.
- Keep item-granted haste automatic; item and manually marked rune haste stack additively.
- Document the Tab-scoreboard check workflow, the Done step, and the tray reopen in the overlay tooltip and README.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `cooldown-engine`: effective cooldown no longer infers rune haste from rune trees; rune haste comes from a per-enemy manual mark, marking changes recompute usages already in flight, and marks freeze once the rune-check phase is completed.
- `overlay-tracking`: the overlay gains a short-lived rune-check phase with per-row mark controls, a Done control, static post-check indicators, and a footprint that stays stable while timers run.

## Impact

- Core: `SummonerHasteRules` (remove rune-tree inference), `CooldownEngine` (mark set, check-phase state, recomputation on mark change), `OverlayPresenter` (check-phase and mark state in the view).
- App: `OverlayWindow` (row controls, Done control, hit-testing tag, rendering), `AppController` (mark, complete, and reopen entry points), `App.xaml.cs` (tray **Rune check…** item).
- Tests: `CooldownEngineTests` (remove inference cases, add marking, freeze, and recompute cases), `OverlayPresenterTests` (check-phase and mark state in the row view).
- Documentation: README haste explanation and the in-overlay tooltip text.
- Unchanged: Live Client API usage, `PlayerState`, persisted settings schema, match polling.
