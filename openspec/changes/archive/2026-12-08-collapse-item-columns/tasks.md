# Tasks

## 1. OpenSpec change

- [x] 1.1 Write the proposal, design, and delta specs replacing per-item columns with shared item slots.

## 2. Core data and engine

- [x] 2.1 Replace `ReservedItemIds` with `ReservedItemSlots`, the maximum number of tracked items any one enemy has held at once, and reset it in `Clear()`.
- [x] 2.2 Update engine tests for the shared slot capacity, including two enemies with different items and one enemy holding both.

## 3. Presenter

- [x] 3.1 Replace `OverlayView.TrackedItemIds` with `ItemSlotCount`; pack owned tracked items left in catalog order and pad the remaining slots as empty.
- [x] 3.2 Allow `ItemCellView` to represent an empty slot with a nullable item id.
- [x] 3.3 Update presenter tests for shared slots, two-slot enemies, padding, and reservation after sale.

## 4. Overlay and application wiring

- [x] 4.1 Key item cells by player and slot, include packed item ids in the row signature, and resolve the clicked item from the cell.
- [x] 4.2 Update the diagnostics line to report the reserved item slot count.

## 5. Documentation and verification

- [x] 5.1 Update the README item-cell and item-cooldown paragraphs for shared slots.
- [x] 5.2 Build the solution and run `dotnet test`; verify all tests pass.
- [x] 5.3 Confirm `git status` is clean apart from the intended source, change, and documentation files.

## Workflow follow-up

- [x] 6.1 Archive the completed change and sync the delta specs into the main `cooldown-engine` and `overlay-tracking` specs.
