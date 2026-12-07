# Proposal

## Why

Some enemy items decide whether a play succeeds at least as much as a summoner spell, but the overlay tracks only spells. Zhonya's Hourglass and Guardian Angel are the usual first cases: a stasis or a revive has to be called out before committing. The local API already reports each enemy's inventory in `PlayerState.ItemIds`, so ownership is known, but it never reports item cooldowns or activation. A timer therefore has to be started by a click, exactly like a summoner spell; purchase detection only decides whether the cell exists.

## What Changes

- Add a small, versioned tracked-item catalog with Zhonya's Hourglass (3157, 120 s) and Guardian Angel (3026, 300 s).
- Track item uses as their own usages keyed by player and item id, separate from `SpellSlot`, reusing the game-clock anchoring, cancel debounce, display mode, and expiry behavior.
- Show an item cell immediately right of the spell cells and before the rune control when an enemy owns a tracked item.
- Reserve an item column for the rest of the match once any enemy owns that item, so a purchase or sale does not resize the overlay repeatedly; re-clamp the window when it grows so it cannot be pushed off screen.
- Model item haste separately from summoner spell haste: Cosmic Insight's +10 item haste applies to item cooldowns when the existing rune mark is set.
- Discard a recorded item usage when the item leaves the enemy's inventory, and keep Guardian Angel idle on purchase until the user clicks it after the proc.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `cooldown-engine`: item uses become click-started cooldowns anchored to the game clock, with their own ownership and item-haste rules.
- `overlay-tracking`: tracked items get cells and a per-match reserved column, and the stable-footprint rule gains an explicit item-column exception.

## Impact

- `src/LoLSummTracker.Core/Game/TrackedItemTable.cs`, `ItemHasteRules.cs`, `CooldownEngine.cs`, `SummonerHasteRules.cs`: item catalog, item usages, item haste.
- `src/LoLSummTracker.Core/Overlay/OverlayPresenter.cs`, `src/LoLSummTracker.App/Ui/OverlayWindow.cs`, `AppController.cs`, `ChampionImageService.cs`: item cells, icons, clicks, width clamping.
- Tests, mock roster, README.
- No settings or persistence change; item state is per match.
