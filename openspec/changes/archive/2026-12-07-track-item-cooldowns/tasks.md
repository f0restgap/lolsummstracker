# Tasks

## 1. OpenSpec change

- [x] 1.1 Write the proposal, design, and delta specs for the tracked-item catalog, click-started item cooldowns, item haste, and the item-column layout/width exception.

## 2. Core data and engine

- [x] 2.1 Add `TrackedItemTable` with ids 3157 and 3026, their base cooldowns, and a stable order; verify the table tests pass.
- [x] 2.2 Add `ItemHasteRules` with Cosmic Insight's +10 item haste, separate from `SummonerHasteRules`.
- [x] 2.3 Add `ItemUsage` and `_itemUsages` keyed by player and item id, with click/debounce/cancel, game-clock anchoring, stored base cooldown, expiry, and clock-jump re-anchoring.
- [x] 2.4 Discard item usages when the item is sold or the enemy leaves; recompute running item timers when item haste changes; reserve item ids per match and reset them in `Clear()`.
- [x] 2.5 Add engine tests for item bases, ownership gating, start/cancel/expiry, sale removal, item haste, reservation, and independence from spell usages.

## 3. Presenter

- [x] 3.1 Add `ItemCellView`/`ItemCellState`, `EnemyRowView.Items`, and the reserved item ids to `OverlayView`; emit hidden placeholders for rows without an owned item.
- [x] 3.2 Show idle/running item cells with the display-mode time and catalog order; union current ownership with the engine reservation.
- [x] 3.3 Add presenter tests for item visibility, hidden placeholders, running/expiry/up-time, reservation after sale, and the mock roster.

## 4. Overlay and application wiring

- [x] 4.1 Add item cells to each row after the spell cells and before the rune control; include reserved items in the row signature; keep hidden cells click-through.
- [x] 4.2 Paint item cells through the existing item-icon cache and handle idle, running, placeholder, and hidden states.
- [x] 4.3 Wire `AppController.ClickItem` and item-cell clicks with the existing cancel debounce.
- [x] 4.4 Re-clamp the overlay horizontally when a new item column widens it, without moving the window for rune-check resizing.
- [x] 4.5 Add Zhonya's Hourglass and Guardian Angel to the mock roster and add a mock test for both items.

## 5. Documentation and verification

- [x] 5.1 Update `README.md` for tracked items, item haste, the item-column layout, and patch-day upkeep.
- [x] 5.2 Build the solution and run `dotnet test`; verify all tests pass.
- [x] 5.3 Run the mock overlay on Windows if available, or record the Linux limitation; the Linux host cannot launch the WPF app, so Core tests and the Windows-targeted build stand in.
- [x] 5.4 Confirm `git status` is clean apart from the intended source, change, and documentation files.

## Workflow follow-up

- [x] 6.1 Archive the completed change and sync the delta specs into the main `cooldown-engine` and `overlay-tracking` specs.
