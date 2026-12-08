# Spec Delta

## RENAMED Requirements

- FROM: `### Requirement: Item columns are reserved for the match`
- TO: `### Requirement: Item slots are reserved for the match`

## MODIFIED Requirements

### Requirement: The overlay keeps a stable footprint

The overlay's size SHALL depend only on the enemy roster, whether the rune-check controls are shown, and the tracked-item slots reserved for the match, so timers, icon loads, role-quest cell or mark changes, display-mode changes, and per-row item ownership changes cannot resize or move it. Status text, display mode, and role-quest badges are not rendered as free-standing overlay content. Adding a tracked-item slot MAY widen the overlay once when that slot is first needed, and the overlay SHALL re-clamp to remain on screen.

#### Scenario: Timer updates

- **WHEN** a cooldown's remaining time changes
- **THEN** the overlay's width and height are unchanged
- **AND** its screen position is unchanged

#### Scenario: Roster changes

- **WHEN** the enemy roster becomes available or is cleared
- **THEN** the overlay may resize once to fit the roster

#### Scenario: Spell icons load

- **WHEN** a summoner spell icon finishes loading
- **THEN** its slot keeps the same size
- **AND** the overlay's width, height, and screen position are unchanged

#### Scenario: Display mode changes

- **WHEN** the user switches between remaining time and up time
- **THEN** the overlay's width, height, and screen position are unchanged

#### Scenario: Rune check completes

- **WHEN** the user completes the rune-check phase
- **THEN** the overlay's width shrinks to remove the rune-control column
- **AND** its height and screen position are unchanged

#### Scenario: Rune check reopens

- **WHEN** the user reopens the rune-check phase from the tray
- **THEN** the overlay's width grows back to show the rune controls
- **AND** its height and screen position are unchanged

#### Scenario: Role-quest mark changes

- **WHEN** a manual role-quest mark changes
- **THEN** the overlay's width, height, and screen position are unchanged

#### Scenario: Third spell cell at roster

- **WHEN** a row carries the role-quest third spell cell as the roster appears
- **THEN** that row's three spell cells are compact and together occupy the width of another row's two cells
- **AND** no empty spell column is reserved in the other rows
- **AND** the overlay's width matches the two-cell layout

#### Scenario: Third spell cell changes mid-match

- **WHEN** a row gains or loses the role-quest third spell cell because the enemy's role or reported spells changed
- **THEN** the row rebuilds with compact or standard cells
- **AND** the overlay's width, height, and screen position are unchanged

#### Scenario: Tracked item slot first appears

- **WHEN** an enemy first holds more tracked items than the item slots reserved so far
- **THEN** the overlay may widen once to add the needed item slots
- **AND** its position is re-clamped so the window remains within the work area

#### Scenario: Item ownership changes

- **WHEN** an enemy buys or sells a tracked item after the slot capacity is reserved
- **THEN** that row's item slots show the items it owns, packed left, and blank padding otherwise
- **AND** the overlay's width, height, and screen position are unchanged

#### Scenario: Reserved item slot persists

- **WHEN** the last enemy sells the tracked items that needed the reserved slots
- **THEN** the blank reserved slots remain for the rest of the match
- **AND** the overlay's width and screen position are unchanged

### Requirement: Tracked items get a cell beside the spell cells

The overlay SHALL show a cell for each tracked item an enemy owns, packed into the reserved item slots immediately right of the spell cells and before the rune control. Each owned item SHALL use the item's Data Dragon icon, SHALL show idle, running, and icon-failure states like a spell cell, SHALL follow the display-mode setting, and SHALL NOT use a tooltip. A reserved slot the row does not use SHALL stay blank.

#### Scenario: Item owned

- **WHEN** an enemy owns a tracked item
- **THEN** a cell with that item's icon appears in the leftmost reserved item slot
- **AND** it shows no time while idle

#### Scenario: Different enemies, different items

- **WHEN** one enemy owns Guardian Angel and another owns Zhonya's Hourglass
- **THEN** each item appears in the shared item slot on its own row
- **AND** no second item slot is reserved

#### Scenario: One enemy owns both items

- **WHEN** one enemy owns two tracked items
- **THEN** both appear in the two leftmost reserved slots in catalog order

#### Scenario: Item cell runs

- **WHEN** a running item cooldown exists
- **THEN** the icon is dimmed and the time appears in the dark strip
- **AND** the time follows the remaining-time/up-time display mode

#### Scenario: Item icon unavailable

- **WHEN** a tracked item's icon cannot be loaded
- **THEN** the cell shows a neutral placeholder of the same size
- **AND** tracking and the time display continue unaffected

#### Scenario: No tooltip

- **WHEN** the cursor rests on an item cell
- **THEN** no tooltip appears

### Requirement: Item slots are reserved for the match

The overlay SHALL reserve item slot capacity for the rest of the match equal to the most tracked items any single enemy has held at once. A row SHALL pack the tracked items it owns into the leftmost slots in catalog order and SHALL leave the remaining slots blank rather than shifting the rune control or other rows. The reserved capacity SHALL be discarded when the match ends.

#### Scenario: Row without an item

- **WHEN** reserved item slots exist but an enemy owns no tracked item
- **THEN** every item slot in that row is blank
- **AND** the blank cells show no icon or time

#### Scenario: Shared slot across rows

- **WHEN** two enemies own different tracked items
- **THEN** each row shows its own item in the same single slot
- **AND** no slot is reserved for the other item in addition

#### Scenario: Two items on one enemy

- **WHEN** one enemy holds two tracked items
- **THEN** two item slots are reserved for the match
- **AND** every other row leaves the unused slot blank

#### Scenario: Sale

- **WHEN** the last enemy sells a tracked item
- **THEN** that item's timer is discarded and its slot becomes blank
- **AND** the reserved slot capacity remains for the rest of the match
- **AND** the overlay's width and screen position are unchanged

#### Scenario: Match ends

- **WHEN** the match ends
- **THEN** every reserved item slot is discarded

### Requirement: Item cell clicks do not disturb the game

Item cells SHALL consume their own clicks, SHALL NOT take activation or keyboard focus from the game, and SHALL NOT be clickable when the slot is empty.

#### Scenario: Clicking an item cell

- **WHEN** the user clicks an owned item cell while the game has focus
- **THEN** the overlay consumes the click and the game receives no click event
- **AND** the game remains the foreground window

#### Scenario: Different items in the same slot

- **WHEN** different rows show different items in the same slot
- **THEN** clicking one row's cell starts only that row's item cooldown

#### Scenario: Clicking an empty slot

- **WHEN** the user clicks an empty item slot
- **THEN** the click passes through to the game
