# Design

## Context

See [proposal.md](./proposal.md) - Why. Three constraints shape the approach:

- The local client API is polled by a background loop, while the overlay renders from a WPF
  dispatcher timer. `CooldownEngine` is not thread-safe, so every write must happen on one thread.
- `PlayerState` records are rebuilt on every poll from the API payload. Nothing about a player is
  stable except `Key`, so a cached `PlayerState` is stale by definition.
- The game reports a champion's level, but not always (spectator/pre-10 payloads and bots can omit it),
  and the harness cannot query Riot for a correction.

## Goals / Non-Goals

**Goals:**
- Every haste source, item column, spell slot, and level reflects the latest poll.
- Teleport's cooldown for all four measured forms matches training-mode observation exactly.
- A user can fix a missing or wrong Teleport level without leaving the overlay.

**Non-Goals:**
- Changing how rune haste is confirmed (still a manual per-match mark).
- Inferring an enemy's level from CS, KDA, or timers; only the API's level or the user's value count.
- Persisting a manual level across matches or launches.

## Decisions

**Re-resolve the roster inside the existing tick instead of only on a status change.**
`MatchPoller.Changed` fires only when `MatchStatus` transitions, which happens once per match. `Tick()`
now compares the snapshot reference and re-resolves `RosterResolver.Resolve` when it differs, which is
every poll. Alternative rejected: diffing the roster to emit change events - the roster is five players,
so re-resolving is cheaper than the diff and cannot miss a field.

**Keep all engine mutation on the UI thread.**
`Tick()` runs from the dispatcher timer, but `OnMatchChanged` ran on the poller's thread. Resetting the
engine from the poller while a tick reconciled it could interleave. Both paths now go through one
`PostToUi` helper, so the engine has a single writer.

**Hide the overlay until the roster exists rather than showing an empty panel.**
An empty `OverlayView` produced a visible, zero-row window. Visibility now requires
`Status == InMatch && Enemies.Count > 0`, so an app started before the match appears when the roster
publishes. Alternative rejected: keeping the panel visible with a placeholder row - it occupies screen
space over the game while carrying no information.

**Store the manual level in the engine as an override, not in `PlayerState`.**
`PlayerState` is produced by the parser and replaced every poll; writing a level into it would be
undone within a second. `CooldownEngine._levelOverrides` is keyed by `Player.Key`, is pruned by
`Reconcile` when a key leaves the roster, cleared by `Clear()`, and consulted through `LevelFor(enemy)`,
which every Teleport calculation already funnels through. Alternative rejected: a settings-backed map -
the value is per match, and persisting it would apply a stale level to the next game.

**Re-derive a running Teleport's base only when the level changes, not when the game reports a new level.**
An ordinary level-up must not shorten a cooldown the game already fixed at cast time. Only
`SetLevelOverride` rewrites `BaseCooldownSeconds` (and the stored Unleashed cap) from the usage's start
time, then recomputes. This mirrors the existing "level-up does not rewrite a running cooldown" rule.

**Model the Top reward as a base-cooldown replacement applied before haste.**
Training-mode measurements give the four forms: free quest Teleport 390 s flat; basic Teleport 300 s
flat for every role; Unleashed 330 s down to 240 s; Top-upgraded Unleashed 300 s down to 210 s. The
upgrade is therefore `unleashedBase - 30` fed into the haste division, not `effective - 30`. Applying it
after haste under-shortened upgraded Teleports by up to ~3 s with a haste item and mis-ordered the
game's own arithmetic. `TeleportCooldownRules.IsUnleashed(spellKey, castGameTime)` gates it, so a
Teleport cast before 10:00 is never upgraded - previously the Top badge shortened the basic Teleport,
which the game does not do.

**Put the level control on the portrait as a badge.**
The overlay has no free-standing text and no tooltips by design; a portrait badge matches the existing
role-quest badge pattern, survives the rune-check column disappearing, and costs no width outside the
portrait. Click raises, right click lowers, wheel steps in the scroll direction, and the badge shows `?`
when no level is known so the state is visible without a hover. Alternative rejected: a settings list -
it would be off-screen during play and would need a roster description to disambiguate rows.

**Bound the manual level at 20 but the Unleashed curve at 10.**
Levels 11–20 exist and must be settable/displayable, while the cooldown stops falling at level 10. Two
constants make the distinction explicit rather than reusing one number for both meanings.

## Risks / Trade-offs

- **A manual level goes stale when the enemy levels up** → the badge keeps showing the override, and
  **Match data…** labels it `(manual)`, so the user can see the value is pinned; only that enemy's
  Teleport is affected until they change it.
- **A reported level arriving mid-cooldown leaves the timer as cast** → intentional, matching the
  game; documented in the level requirement's scenario.
- **Re-resolving the roster every 250 ms** → five players and a few items per poll; the poll itself
  already parses a larger JSON payload each second, so the added allocation is not measurable in play.
- **Wheel over the badge could scroll the game** → the badge carries the interactive tag, so
  `WM_NCHITTEST` returns `HTCLIENT` for that region and the overlay consumes the wheel event.
- **The 10:00 transformation cap** still assumes a basic Teleport running through 10:00 is capped at
  the Unleashed value; that remains the documented rule and is not re-measured by this change.
