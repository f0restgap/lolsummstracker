# Design

## Context

See `proposal.md` for motivation and `specs/` for the behavior contract. The relevant current state:

- `PlayerState.ItemIds` already contains each enemy's inventory; `DiagnosticsText` prints it.
- `CooldownEngine` stores `SpellUsage` by `(playerKey, slot)` and derives remaining time from the game clock.
- `SummonerHasteRules` describes summoner spell haste: item ids plus a per-match rune mark worth +18.
- `OverlayPresenter` emits two `CellView`s per row and an optional role-quest third cell.
- `OverlayWindow` builds one row per enemy, uses `SizeToContent`, and places the rune control after the spell cells.
- The overlay has no tooltips by requirement.

The live API reports item ownership but never an item cooldown or activation, and no item in the current catalog grants item haste. Cosmic Insight is the only item-haste source in the supported data, at +10 item haste and +18 summoner spell haste.

## Goals / Non-Goals

**Goals:**

- Track Zhonya's Hourglass and Guardian Angel with a manual, click-started timer like summoner spells.
- Make purchase and sale change only whether the cell exists and is clickable, never an automatic timer.
- Keep item haste separate from summoner spell haste.
- Add item cells without breaking row alignment, the rune-check width behavior, or click-through.
- Keep the overlay on screen when a new item column widens it.

**Non-Goals:**

- Reading enemy item cooldowns or activation from the game; the API does not expose them.
- Tracking every item or predicting when Guardian Angel procs.
- Changing the settings schema or persisting item state across matches.
- Adding tooltips, a separate window, or tray actions.

## Decisions

### Decision: A small versioned tracked-item catalog

`TrackedItemTable` owns the supported ids and their base cooldowns:

- Zhonya's Hourglass (3157): 120 s, from `effect.Effect3Amount` in Data Dragon `item.json`.
- Guardian Angel (3026): 300 s, from the same field.

The table uses `BaseCooldownTable.GameVersion` so both data sets refresh together, and preserves a stable display order (3157 then 3026). An item absent from the table is intentionally untrackable: the API reports it in the inventory, but no cell appears and no timer can start. This keeps the catalog small because each tracked item adds overlay width.

### Decision: Item usages are their own records, not spell slots

Forcing items into `SpellSlot` would collide with the existing spell keys, the quest third slot, and the spell-only `BaseCooldownTable`. Instead `CooldownEngine` gains:

- `ItemUsage(PlayerKey, ItemId, StartedAtGameTime, DurationSeconds, TriggeredAtUtc)` with an init-only `BaseCooldownSeconds`, mirroring `SpellUsage`.
- `_itemUsages` keyed by `"{playerKey}|item:{itemId}"`.
- `ClickItem`, `TryGetRunningItem`, `RemainingItemSeconds`, and `CancelItem`.

`ClickItem` uses the existing cancel debounce: a repeat click inside the window is ignored; a repeat click after it cancels. Only an owned, tracked item can start. The stored base cooldown lets a running timer survive a table refresh.

An item usage is discarded when the item leaves the inventory, the enemy leaves the roster, the usage expires, or the match ends. `Clear()` resets item usages alongside spell usages. Guardian Angel therefore appears idle on purchase and only starts when the user clicks it after the proc; 3157 starts when the user clicks it after the stasis.

### Decision: Item haste is a separate rule

`ItemHasteRules` holds the item-haste data and its formula:

```
effective = base / (1 + itemHaste / 100)
```

The only supported source is Cosmic Insight, at +10 item haste, applied through the existing per-match rune mark that already means "this enemy has Cosmic Insight" for its +18 summoner spell haste. `SummonerHasteRules` is untouched, so item cooldowns never receive summoner spell haste and spell cooldowns never receive item haste.

`RecomputeUsages` recomputes an enemy's running item timers from their original start as well as their spell timers. Marking or unmarking rune haste during a running item cooldown therefore changes the remaining time without restarting it. The current catalog has no item that grants item haste; if one is added later, the item-ownership change path already calls the same recompute.

### Decision: The engine reserves item columns for the match

`Reconcile` keeps a catalog-ordered `ReservedItemIds` list. It adds an id when any current enemy owns it and never removes it during the match; only `Clear()` empties it. This is what makes the overlay's width change at most once per tracked item per match instead of on every purchase or sale.

The presenter unions the engine's reservation with current ownership so it also behaves correctly in tests and on the first render before `Reconcile`. It emits one `ItemCellView` per reserved id for every row, in catalog order. A row that does not own the item gets `Hidden`, which renders a blank placeholder so the rune control stays aligned. `EnemyRowView.Items` carries the ordered list.

### Decision: Item cells sit between the spell cells and the rune control

`OverlayWindow` builds one standard 40×40 item cell per entry in `row.Items`, after the spell cells and before the rune control. The row signature includes the reserved item ids, so a new column rebuilds every row once; a purchase or sale inside an existing column only toggles visibility and icon state, without a rebuild.

Hidden cells use `Visibility.Hidden`, which reserves layout width but is not hit-testable, so clicking a blank reserved column passes through to the game. Owned cells are interactive, reuse the existing item-icon cache, and share the spell-cell idle/running/placeholder behavior. The overlay stays tooltip-free.

Growing right can push a window anchored near the right edge off screen. `SizeChanged` tracks the previous width and, only when the width changes, clamps `Left` so the window stays inside the work area. Rune-check completion shrinks the width, so it does not move the window and the existing position rule still holds. The initial restore and roster appearance are clamped the same way.

## Risks / Trade-offs

- **The catalog grows overlay width** → it starts with two items, and only items owned by the roster get columns. Further items should be added carefully.
- **Guardian Angel's proc is invisible** → the cell stays idle until clicked; the user already has to watch for the proc.
- **An item sold and re-bought in the same match** → the column stays reserved, the old usage is discarded, and the new cell starts idle.
- **Item haste is only Cosmic Insight today** → the rule is explicit and separate; adding another source is a data change, not a formula change.
- **Clamping can move the window on first appearance or first item purchase** → it only moves when the window would otherwise leave the work area.

## Migration Plan

No settings or persisted state change. Existing installs pick up item cells automatically; every item timer is per match. Rollback is a source revert; there is no stored schema to undo.
