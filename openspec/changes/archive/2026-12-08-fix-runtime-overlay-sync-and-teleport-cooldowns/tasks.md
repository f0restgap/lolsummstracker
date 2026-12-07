# Tasks

## 1. Live match data on every poll

- [x] 1.1 Re-resolve the roster in `AppController.Tick()` whenever the poller's snapshot changes, and keep the overlay hidden until the roster exists — verify with a mock run whose first snapshot has no players, observing the panel appears without a restart.
- [x] 1.2 Route every engine mutation (match reset, level change) through one UI-thread helper so the dispatcher tick is the only writer — verify the solution builds and the mock overlay still renders and ticks.
- [x] 1.3 Add an engine test proving a re-read roster applies a mid-match purchase to the next cooldown.

## 2. Teleport rules measured in training mode

- [x] 2.1 Add `TeleportCooldownRules.IsUnleashed` and `ApplyTopQuestUpgrade`, replacing the post-haste subtraction with a base-cooldown replacement — verify the level-1..10 curves for non-Top (330→240) and Top (300→210) in tests.
- [x] 2.2 Gate the Top upgrade on the Unleashed form so the basic pre-10:00 Teleport is 300 s for every role — verify tests for a basic Teleport with the reward reported and with the mark set, running and newly cast.
- [x] 2.3 Keep the quest's free Teleport a flat, level-independent 390 s and apply the upgraded base to both the running recompute and the 10:00 transformation cap — verify the cap and recompute tests.

## 3. Per-match Teleport level

- [x] 3.1 Add `LevelFor`, `HasLevelOverride`, and `SetLevelOverride` to `CooldownEngine`, with re-derivation of running Unleashed usages and their cap, pruning on roster exit, and reset in `Clear()` — verify with engine tests for override, clamping, deletion, and running recalc.
- [x] 3.2 Expose `LevelBadgeView` on `EnemyRowView` for every enemy holding Teleport, showing `?` when unknown — verify presenter tests for reported level, unknown level, and enemies with only the free Teleport.
- [x] 3.3 Render the badge on the portrait with click/right-click/wheel input and `AppController.AdjustEnemyLevel` — verify by running the mock app and stepping the level up and down.
- [x] 3.4 Report the level and whether it is manual in **Match data…**, and describe the badge in the in-app help — verify the match-data text shows `level=N (manual)` after a change.

## 4. Documentation and verification

- [x] 4.1 Update `README.md` for the live re-read, the level badge, and the corrected Teleport forms — verify the numbers match the spec scenarios.
- [x] 4.2 Update the `cooldown-engine`, `overlay-tracking`, and `role-quests` specs with the new and corrected requirements — verify `openspec validate` passes.
- [x] 4.3 Build the solution and run `dotnet test`; verify all tests pass.

## Workflow follow-up

- Archive this change and confirm the delta specs match the main specs.
