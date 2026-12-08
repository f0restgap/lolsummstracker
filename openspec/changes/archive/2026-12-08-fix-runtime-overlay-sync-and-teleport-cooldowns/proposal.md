# Proposal

## Why

A real game exposed three defects the mock roster could not: the overlay froze every haste value, item
column, and Teleport level because the enemy roster was resolved once when the match started, an app
launched before the match showed an empty overlay until restarted, and Teleport's cooldown rules were
wrong for the forms the game actually uses. The first two make the overlay unusable for a whole match;
the third makes the most consequential summoner spell wrong by up to 90 seconds.

## What Changes

- Re-resolve the enemy roster from the live client on every poll, so items bought or sold, spell-slot
  changes, and level-ups reach the engine during the match instead of being frozen at match start.
- Keep the overlay hidden while a supported match reports no roster yet, so launching before the match
  no longer leaves an empty panel on screen until a restart.
- Make the Top quest upgrade only the **Unleashed** Teleport: the basic 300-second Teleport before
  10:00 stays 300 seconds for every role, and the upgrade replaces the Unleashed base (300 s at level 1
  down to 210 s at level 10+) instead of subtracting 30 seconds after haste.
- Show a level badge on the portrait of every enemy holding Teleport, showing the level Teleport's
  cooldown uses or `?` when the game reports none, and let the user raise or lower it (click, right
  click, wheel) bounded to levels 1–20. A running Unleashed Teleport is re-derived from its start.
- Keep the Top quest's free bonus Teleport a flat, level-independent 390 seconds.
- Discard a manual level when the match ends, and report the level and whether it is manual in
  **Match data…**.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `cooldown-engine`: live match data is re-read while the match runs; Teleport's basic and Unleashed
  forms follow the measured rules; the Top quest upgrades the Unleashed base before haste and never the
  basic Teleport; a manual per-match level feeds the level-dependent cooldown.
- `overlay-tracking`: the overlay stays hidden until the roster exists; the portrait shows the level
  Teleport's cooldown uses and lets the user set it.
- `role-quests`: the Top quest's reward upgrades the held Unleashed Teleport rather than a running
  basic Teleport.

## Impact

- `src/LoLSummTracker.App/Ui/AppController.cs`: per-poll roster resolution, level adjustment, all engine
  mutation posted to the UI thread.
- `src/LoLSummTracker.App/App.xaml.cs`: overlay visibility requires a resolved roster.
- `src/LoLSummTracker.App/Ui/OverlayWindow.cs`, `DiagnosticsText.cs`, `HelpContent.cs`: level badge,
  its input handling, and the diagnostics/help text.
- `src/LoLSummTracker.Core/Game/CooldownEngine.cs`, `TeleportCooldownRules.cs`: level overrides,
  Teleport base re-derivation, Unleashed-only upgrade.
- `src/LoLSummTracker.Core/Overlay/OverlayPresenter.cs`: `LevelBadgeView` on `EnemyRowView`.
- Tests, mock roster, README, and the `cooldown-engine`, `overlay-tracking`, and `role-quests` specs.
- No settings, persistence, or API-surface change; all new state is per match.
