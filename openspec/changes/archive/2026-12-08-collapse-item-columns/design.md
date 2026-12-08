# Design

## Context

The overlay currently reserves one column per tracked item id, in catalog order. `CooldownEngine.ReservedItemIds` grows as items are seen and never shrinks; `OverlayPresenter` emits one `ItemCellView` per reserved id for every row, with `Hidden` for rows that do not own that item. `OverlayWindow` keys item cells by `(playerKey, itemId)`.

That layout is only necessary when a single enemy can hold two tracked items at once. In practice most enemies hold at most one, and the two supported items — Zhonya's Hourglass and Guardian Angel — are rarely bought together, so the per-item columns mostly add blank cells.

## Decisions

### Reserve slot capacity, not item ids

`CooldownEngine` tracks `ReservedItemSlots`, the maximum number of tracked items any one enemy has held at once during the match. It only grows, so the overlay widens at most once, when an enemy first holds an additional tracked item. It is reset in `Clear()` with the rest of the match state.

This replaces `ReservedItemIds`. The engine does not need to remember which items were seen: the presenter derives each row's packed items from the live roster, and the reserved capacity from the engine.

### Pack owned items left into shared slots

`OverlayView.ItemSlotCount` carries the reserved capacity. For each row, `OverlayPresenter` collects the tracked items the enemy owns in catalog order, emits an `ItemCellView` for each in slots `0..n-1`, and pads the remaining slots with an empty cell. This makes the same column show Guardian Angel for one enemy and Zhonya's for another, and preserves catalog order when one enemy owns both.

`ItemCellView.ItemId` becomes nullable: `null` means an empty padding slot, which renders blank and is not clickable. The engine's per-item usage dictionaries are unchanged, so a running cooldown still follows its actual item id, not its slot. If an item is sold, its usage is dropped and its slot becomes empty; if a different tracked item is later packed into that slot, the row rebuilds and the cell paints the new icon.

### Key overlay cells by player and slot

`OverlayWindow` keys `_itemCells` by `(playerKey, slot)`. The row signature includes the packed item ids, so buying, selling, or reordering a tracked item rebuilds the rows once. The click handler resolves the item id from the clicked cell (`CellVisuals.ItemIconId`) instead of the dictionary key, so it always starts the cooldown for the item currently shown.

An empty slot uses `Visibility.Hidden`: it keeps its width so the rune control stays aligned, and it is not hit-testable, so clicks pass through to the game.

## Risks / Trade-offs

- **A future item that is never held alongside another still shares a slot** → the user's case; the shared slot shows each enemy's own item, so this is the intended layout.
- **An enemy holds both items, then sells one** → the reserved capacity stays at two, so one blank slot remains for the rest of the match, preserving the stable footprint rule.
- **Row rebuilds when an item is bought or sold** → already true when the item set changed; icon painting is cached per item id.
