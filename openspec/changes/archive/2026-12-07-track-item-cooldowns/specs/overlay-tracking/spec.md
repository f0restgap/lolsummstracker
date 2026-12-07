# Spec Delta

## MODIFIED Requirements

### Requirement: The overlay keeps a stable footprint

The overlay's size SHALL depend only on the enemy roster, whether the rune-check controls are shown, and the tracked-item columns reserved for the match, so timers, icon loads, role-quest cell or mark changes, display-mode changes, and per-row item ownership changes cannot resize or move it. Status text, display mode, and role-quest badges are not rendered as free-standing overlay content. Adding a tracked-item column MAY widen the overlay once when that item is first seen, and the overlay SHALL re-clamp to remain on screen.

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

#### Scenario: Tracked item column first appears

- **WHEN** any enemy first owns a tracked item
- **THEN** the overlay may widen once to add that item's column
- **AND** its position is re-clamped so the window remains within the work area

#### Scenario: Item ownership changes

- **WHEN** an enemy buys or sells a tracked item after that item's column is reserved
- **THEN** that row's item cell becomes owned or blank
- **AND** the overlay's width, height, and screen position are unchanged

#### Scenario: Reserved item column persists

- **WHEN** the last enemy sells an item whose column is reserved
- **THEN** the blank reserved column remains for the rest of the match
- **AND** the overlay's width and screen position are unchanged

## ADDED Requirements

### Requirement: Tracked items get a cell beside the spell cells

The overlay SHALL show a cell for each tracked item an enemy owns, immediately right of the spell cells and before the rune control. The cell SHALL use the item's Data Dragon icon, SHALL show idle, running, and icon-failure states like a spell cell, SHALL follow the display-mode setting, and SHALL NOT use a tooltip.

#### Scenario: Item owned

- **WHEN** an enemy owns a tracked item
- **THEN** a cell with that item's icon appears immediately right of the spell cells
- **AND** it shows no time while idle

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

### Requirement: Item columns are reserved for the match

Once any enemy owns a tracked item, the overlay SHALL reserve that item's column for the rest of the match. A row that does not own the item SHALL leave the reserved column blank rather than shifting the rune control or other rows. The reservation SHALL be discarded when the match ends.

#### Scenario: Row without the item

- **WHEN** a reserved item column exists but an enemy does not own that item
- **THEN** that row leaves the column blank
- **AND** the blank cell shows no icon or time

#### Scenario: Sale

- **WHEN** the last enemy sells a reserved item
- **THEN** the blank reserved column remains for the rest of the match
- **AND** the overlay's width and screen position are unchanged

#### Scenario: Match ends

- **WHEN** the match ends
- **THEN** every reserved item column is discarded

### Requirement: Item cell clicks do not disturb the game

Item cells SHALL consume their own clicks, SHALL NOT take activation or keyboard focus from the game, and SHALL NOT be clickable when the row does not own the item.

#### Scenario: Clicking an item cell

- **WHEN** the user clicks an owned item cell while the game has focus
- **THEN** the overlay consumes the click and the game receives no click event
- **AND** the game remains the foreground window

#### Scenario: Clicking a blank reserved cell

- **WHEN** the user clicks a reserved column where the row does not own the item
- **THEN** the click passes through to the game
