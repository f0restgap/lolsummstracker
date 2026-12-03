# Tasks

## 1. Core haste, marks, and check phase

- [x] 1.1 Remove rune-tree inference from `SummonerHasteRules`: delete `FromRunes` and `InspirationTreeId`, rename `CosmicInsightHaste` to `RuneHaste`, and change `Total` to accept the mark instead of reading `enemy.Runes`. Verify `dotnet build` succeeds and no `FromRunes` reference remains.
- [x] 1.2 Add player-keyed marks and per-match check-phase state to `CooldownEngine`: `IsRuneHasteMarked`, `SetRuneHasteMark` (a no-op once complete), `IsRuneCheckComplete`, `CompleteRuneCheck`, and `ReopenRuneCheck`; make `Clear()` reset both marks and phase, and make `Reconcile` prune marks for players no longer in the roster. Verify `dotnet test --filter "FullyQualifiedName~CooldownEngineTests"` covers mark, complete, reopen, reset, and prune behavior.
- [x] 1.3 Recompute the enemy's running usages when an accepted mark change occurs, from the stored `SpellKey`, original start time, current items, and the new mark; remove a usage whose recalculated up-time is already past. Verify tests cover mark/unmark mid-cooldown, a change after reopening, and immediate expiry.
- [x] 1.4 Update `CooldownEngineTests`: replace the two Inspiration-inference tests with a no-inference assertion, and add marked-only, item-plus-mark stacking, both-slots, mid-cooldown recompute, unmark, rejected-change-after-complete, reopen, clear/reset, and prune cases. Verify `dotnet test --filter "FullyQualifiedName~CooldownEngineTests"` passes.

## 2. Phase and row view

- [x] 2.1 Add `bool RuneCheckActive` to `OverlayView` and `bool RuneHasteMarked` to `EnemyRowView`, populated from the engine in `OverlayPresenter.Build`. Verify `OverlayPresenterTests` assert phase and mark state together in one built view.
- [x] 2.2 Extend `OverlayPresenterTests` with an active-phase case, a completed-phase case that still exposes marks, a reopened-phase case, and an enemy with the Inspiration tree but no mark. Verify `dotnet test --filter "FullyQualifiedName~OverlayPresenterTests"` passes.

## 3. Overlay controls, controller, tray, and docs

- [x] 3.1 Add `AppController.ToggleRuneHaste`, `CompleteRuneCheck`, and `ReopenRuneCheck` that use the current game time and raise state change. Verify `dotnet build` succeeds and the toggle is ignored once the engine reports the phase complete.
- [x] 3.2 Add the check-phase UI to `OverlayWindow`: interactive rune controls while active, a header Done control, hover and filled/unfilled visuals, tooltips, a static non-interactive indicator for marked enemies after completion, no control for unmarked enemies, and click wiring for mark and Done. Widen the fixed panel enough to fit both controls. Verify with `dotnet run --project src/LoLSummTracker.App -- --mock` that pips appear, mark/unmark updates timers, Done retires the controls without moving the overlay, and clicks on retired areas reach the game.
- [x] 3.3 Add the tray **Rune check…** item in `App.xaml.cs` that reopens the phase for the current match and does nothing outside a supported match. Verify with `--mock` that reopening restores the controls with the existing marks.
- [x] 3.4 Update the README haste section and usage table: remove the inference description, describe the check phase, Done and freezing, the tray reopen, and the consequence of a forgotten mark. Verify the README text matches the implemented phase behavior.

## 4. Integration verification

- [x] 4.1 Run `dotnet build` and the full `dotnet test` suite, then drive the mock overlay through check → mark → Done → reopen and confirm timer values and control visibility. Verify both commands exit zero and the flow matches the specs.

## Workflow follow-up

- Archive the change after review, then re-read the archived `cooldown-engine` and `overlay-tracking` specs for the rename and modified requirement.
