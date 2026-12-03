# Design

## Context

See `proposal.md` for motivation and `specs/` for the behavior contract.

Relevant current state:

- `CooldownEngine.Click` computes a usage's duration once, from `SummonerHasteRules.Total(enemy)`, which currently sums item haste and an Inspiration-tree guess. The stored `SpellUsage` keeps `DurationSeconds` and derives remaining time from the game clock.
- `Engine.Reconcile` only drops expired or stale usages and re-anchors future start times; nothing recomputes a running duration.
- `OverlayPresenter` emits `EnemyRowView(PlayerKey, ChampionName, One, Two)`; the row view has no concept of a rune-haste mark.
- `OverlayWindow` builds each row as a 28 px portrait followed by two 40×36 spell cells inside a fixed 136 px panel. `WM_NCHITTEST` returns `HTCLIENT` only when a hit element has the `interactive` tag, so any new clickable control must carry that tag.
- `AppController` owns the engine and gets the current game time from `_poller.Current.GameTime`.

## Goals / Non-Goals

**Goals:**

- Replace the rune-tree guess with an explicit per-enemy mark owned by the current match.
- Keep item haste automatic and combine it additively with a marked +18 rune haste.
- Treat marking as a one-time check: a short-lived phase with compact row controls and an explicit Done, after which controls retire and marks freeze.
- Keep marking non-disruptive during play: no focus change and no layout shift.
- Make the phase, freeze, and recompute behavior testable without a WPF window.

**Non-Goals:**

- Reading enemy minor runes (the API does not expose them).
- Persisting marks between matches or launches, or adding a settings entry.
- Changing base cooldown data, item haste data, polling, or roster resolution.
- A multi-step or configurable haste value: the only rune source is Cosmic Insight at +18.

## Decisions

### Marks and the check phase live in `CooldownEngine`, keyed by player key

`CooldownEngine` gains `IsRuneHasteMarked(playerKey)`, `SetRuneHasteMark(PlayerState enemy, bool marked, double gameTime)`, `IsRuneCheckComplete`, `CompleteRuneCheck()`, and `ReopenRuneCheck()`, backed by a `HashSet<string>` of player keys and one per-match phase flag. `SetRuneHasteMark` is a no-op when the phase is complete. `Clear()` empties the marks and resets the phase to active, and `Reconcile` prunes keys that are no longer in the roster.

Rationale: the engine already owns per-match spell state and is the only component cleared when a match ends. `PlayerState` instances are rebuilt on every poll, so marks cannot live there, and `AppSettings` is explicitly the wrong home because marks must not persist. Keeping the freeze in the engine rather than only in the window means a stale UI path cannot change a frozen mark.

Alternative considered: store marks in `AppController`. Rejected because the recompute needs to touch usages atomically with the flag change, and the engine is the only object that can do that safely.

### The check phase ends explicitly, and marks freeze until reopened

The overlay starts each supported match in the check phase. A Done control calls `CompleteRuneCheck`; the tray's **Rune check…** item calls `ReopenRuneCheck` for the current match. Frozen marks still apply to new and running usages; reopening re-enables changes, and any resulting change recomputes in-flight usages.

Rationale: the absent state is ambiguous between "not checked" and "checked, no Cosmic Insight". An explicit completion is the only honest way to retire the controls, and freezing matches the fact that rune choices cannot change during a match. A tray reopen is the escape hatch for a misclick without turning the overlay back into a permanent toggle.

Alternatives considered: auto-hiding after the first spell click or a timeout (races the player and guesses when checking ended); a one-way mark with controls left visible (does not retire the controls); a separate checklist window (cleaner overlay, but heavier focus handling for a one-time step).

### `SummonerHasteRules` takes the mark as an input

`FromRunes` and `InspirationTreeId` are removed. `Total` becomes `Total(PlayerState enemy, bool runeHasteMarked)` and returns `FromItems(enemy.ItemIds) + (runeHasteMarked ? RuneHaste : 0)`. `CosmicInsightHaste` is renamed to `RuneHaste` because the constant now represents "the standard rune haste value", not an inferred tree.

Rationale: keeping the rune-tree lookup while adding a flag would either double-count Inspiration enemies or need a three-state override. The user chose the replace semantics, so removing the guess is the simplest accurate model.

### Mark changes recompute running usages in place

When an accepted `SetRuneHasteMark` changes the flag, for every usage whose `PlayerKey` matches the enemy it recomputes `DurationSeconds = SummonerHasteRules.EffectiveCooldown(base, Total(enemy, marked))` using the usage's stored `SpellKey`, preserving `StartedAtGameTime` and `TriggeredAtUtc`. A usage whose recalculated up-time is already at or before `gameTime` is removed immediately (the presenter's expiry check would hide it anyway). This runs identically during the check phase and after a tray reopen, and never after completion, because the engine rejects changes then.

Rationale: the mark describes a fixed fact about the match (the enemy's runes), not a mid-match acquisition, so a late mark should correct timers already on screen. Resetting the start time would invent a usage that never happened; keeping it is the honest arithmetic.

Alternative considered: apply the mark only to future usages, matching the item-acquisition rule. Rejected because the user explicitly chose immediate recompute and because rune haste is present from the first second of the match.

### The view carries the phase and mark state; the window only renders it

`OverlayView` gains `bool RuneCheckActive`, and `EnemyRowView` gains `bool RuneHasteMarked`, both populated from the engine. While the phase is active, `OverlayWindow` renders an 18×36 rune control after the second spell cell and a small Done control in the header. The control shows the Cosmic Insight icon, embedded in the app assembly: Data Dragon publishes the rune metadata but not the perk image, and embedding avoids adding a second runtime CDN. A neutral dot covers a decode failure so the control never looks like a spell token. Both controls carry the same `interactive` tag as the spell cells (so `WM_NCHITTEST` already routes clicks to them), a hover border, and filled/dimmed visuals. The rune tooltip names Cosmic Insight, +18 rune summoner haste, and the Tab-scoreboard check; the Done tooltip states that it freezes the marks for the match.

When the phase completes, the rune control becomes a non-interactive 18×36 indicator for marked enemies and disappears for unmarked enemies. Dropping the `interactive` tag is the click-through mechanism, so the retired area cannot change a frozen mark and a click there lands in the game.

Rationale: rendering state stays in `OverlayPresenter` and is covered by existing presenter tests; the window remains a dumb view. Reusing the `interactive` tag avoids a second hit-test branch.

The panel width grows from 136 to 152 px to fit the rune control and the header Done control with the same margins; this is a one-time static change, so the "stable footprint" requirement still holds while timers run, marks change, or the phase completes.

Alternative considered: badge on the portrait. Rejected because it obscures the champion image and makes the click target ambiguous with the portrait tooltip.

### Mock data stays a manual demonstration

`MockMatchDataSource` keeps its mixed rune trees, but those trees no longer produce haste. The mock starts in the check phase, so the rune controls and Done control are visible immediately; marking and completing are exercised by hand. Because the roster has one enemy with Lucidity boots and none marked, it still demonstrates the idle state plus one item-haste enemy. No mock changes are required beyond the tests and README wording.

## Risks / Trade-offs

- **A forgotten mark makes timers late (up to ~46 s on Flash) instead of early.** → The deliberate accuracy trade-off the user chose; mitigate with the rune tooltip and a README note that the mark is the user's responsibility.
- **Completing without marking an enemy treats it as having no rune haste.** → The Done tooltip and README say the phase freezes the current state; a mistake can be corrected through the tray's Rune check action.
- **A forgotten Done leaves the controls on screen.** → The Done control sits in the header with an explicit tooltip; the phase is visible rather than silently active, and a later tray reopen behaves the same way.
- **Marks can be lost if a player's API identity changes mid-match.** → Keys come from `RosterResolver` and are normally stable for a match; the mark is a convenience, not a persisted record.
- **The rune control is small (16 px) next to 40 px cells and can be misclicked.** → Hover border plus tooltip; a misclick is corrected during the phase or through the tray reopen, and the control is kept small because the overlay must stay compact.
- **Recompute uses the item snapshot from the last poll.** → Same staleness the engine already tolerates for item haste; once the poll refreshes, later mark changes use current items.
- **Removing the guess changes existing timer values even when the user takes no action.** → Expected and documented; the spec now requires no inference.

## Migration Plan

No persisted data or settings change, so there is no migration. Deploying replaces the old guess immediately; every match starts in the check phase, and an enemy that was previously shortened by the Inspiration heuristic shows its base cooldown until marked. Rollback is a code revert; no stored state is affected.
