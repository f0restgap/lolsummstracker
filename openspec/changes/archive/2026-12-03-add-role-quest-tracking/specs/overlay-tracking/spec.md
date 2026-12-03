# Spec Delta

## MODIFIED Requirements

### Requirement: The overlay never takes activation or keyboard focus

Interacting with the overlay SHALL NOT move foreground activation, keyboard focus, or the game's mouse state away from the game.

#### Scenario: Clicking a spell cell during play

- **WHEN** the user clicks a spell cell while the game window has focus
- **THEN** the game remains the foreground window and keeps receiving keyboard input
- **AND** the user's held movement or camera input is not interrupted

#### Scenario: Overlay does not appear in task switching

- **WHEN** the user opens the task switcher
- **THEN** the overlay is not listed as a switchable window
- **AND** it does not appear in the taskbar

#### Scenario: Clicking the display-mode toggle

- **WHEN** the user clicks the header display-mode toggle while the game has focus
- **THEN** the game remains the foreground window and keeps receiving keyboard input

#### Scenario: Clicking an interactive role-quest badge

- **WHEN** the user clicks an interactive role-quest badge while the game has focus
- **THEN** the game remains the foreground window and keeps receiving keyboard input
- **AND** the user's held movement or camera input is not interrupted

### Requirement: Only interactive controls consume mouse input

Clicks outside interactive regions SHALL reach the game unchanged. Clicks inside a spell cell or on an interactive role-quest badge SHALL be consumed by the overlay and SHALL NOT reach the game.

#### Scenario: Click on empty overlay area

- **WHEN** the user clicks an area of the overlay that is not a spell cell or a control
- **THEN** the game receives that click as normal

#### Scenario: Click on a spell cell

- **WHEN** the user clicks a spell cell
- **THEN** the overlay handles the click and the game receives no click event

#### Scenario: Hover feedback

- **WHEN** the cursor enters a spell cell
- **THEN** the cell shows a visible hover state
- **AND** hovering alone changes no tracking state

#### Scenario: Click on the display-mode toggle

- **WHEN** the user clicks the header display-mode toggle
- **THEN** the overlay handles the click and the game receives no click event

#### Scenario: Click on an interactive role-quest badge

- **WHEN** the user clicks an interactive role-quest badge
- **THEN** the overlay handles the click and the game receives no click event

#### Scenario: Click on a non-interactive role-quest badge

- **WHEN** the user clicks a role-quest badge whose reward the game reports
- **THEN** the overlay passes the click through to the game

### Requirement: The overlay keeps a stable footprint

The overlay's size SHALL depend only on the enemy roster and whether the rune-check controls are shown, so timers, icon loads, role-quest cell or mark changes, and display-mode changes cannot resize or move it. Status text, display mode, and role-quest badges are not rendered as free-standing overlay content.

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

## ADDED Requirements

### Requirement: Eligible enemies show a role-quest badge on their portrait

The overlay SHALL show a compact role-quest badge on the portrait of every Top enemy holding Teleport and every Bot enemy, reflecting whether that enemy's role quest is complete. The badge SHALL use the role's quest reward icon, SHALL show complete and incomplete states without hovering, and SHALL NOT use a tooltip.

#### Scenario: Top enemy holding Teleport

- **WHEN** a Top enemy holds Teleport
- **THEN** its portrait shows the Top role-quest badge

#### Scenario: Bot enemy

- **WHEN** an enemy is assigned to Bot
- **THEN** its portrait shows the Bot role-quest badge

#### Scenario: Other enemies

- **WHEN** an enemy is assigned to Mid, Jungle, or Support, or is a Top enemy without Teleport
- **THEN** its portrait shows no role-quest badge

#### Scenario: Complete and incomplete states

- **WHEN** one eligible enemy's quest is complete and another's is not
- **THEN** their badges differ visibly without hovering

#### Scenario: No tooltip

- **WHEN** the cursor rests on a role-quest badge
- **THEN** no tooltip appears

### Requirement: The role-quest badge toggles a manual mark

Clicking a role-quest badge SHALL toggle the manual role-quest mark for that enemy when the game does not report the reward, and SHALL consume the click. A reward reported by the game SHALL be shown as complete and SHALL NOT be changeable from the badge.

#### Scenario: Marking from the badge

- **WHEN** the user clicks an incomplete badge whose reward is not reported by the game
- **THEN** the mark becomes complete
- **AND** the badge shows the complete state

#### Scenario: Removing a manual mark

- **WHEN** the user clicks a manually completed badge whose reward is not reported by the game
- **THEN** the mark becomes incomplete
- **AND** the badge shows the incomplete state

#### Scenario: Reported reward is not changeable

- **WHEN** the user clicks a badge whose reward the game reports
- **THEN** the mark stays complete
- **AND** no manual state change occurs

#### Scenario: Badge click is consumed

- **WHEN** the user clicks an interactive role-quest badge
- **THEN** the overlay consumes the click and the game receives no click event

### Requirement: The Top quest's bonus Teleport is shown as a third spell cell

A row for a Top enemy without Teleport SHALL show a third spell cell for the bonus Unleashed Teleport, in addition to the two reported spell slots. The row's three cells SHALL use the compact width so they occupy the same width as another row's two cells. The cell SHALL behave like the other spell cells for idle, running, display-mode, cancel, and icon-failure states, and SHALL NOT use a tooltip.

#### Scenario: Third cell appears

- **WHEN** a row belongs to a Top enemy without Teleport
- **THEN** the row shows a third spell cell with the bonus Unleashed Teleport icon
- **AND** the row uses three compact cells

#### Scenario: Compact cells keep the row width

- **WHEN** a Top row shows three spell cells
- **THEN** its three cells together use the same width as the two cells in every other row
- **AND** the other rows show no empty spell column

#### Scenario: Third cell starts a cooldown

- **WHEN** the user clicks the idle third cell
- **THEN** its cooldown starts and the cell shows the running state and time

#### Scenario: Third cell follows the display mode

- **WHEN** the user switches between remaining time and up time
- **THEN** a running third cell shows the selected form of time

#### Scenario: Third cell is cancelled

- **WHEN** the user clicks a running third cell after the cancel debounce
- **THEN** the cell returns to idle

#### Scenario: Third cell icon unavailable

- **WHEN** the bonus Teleport icon cannot be loaded
- **THEN** the cell shows a neutral placeholder of the same size
- **AND** tracking and the time display continue unaffected

#### Scenario: Third cell is not shown for other enemies

- **WHEN** an enemy is not a Top enemy without Teleport
- **THEN** the row shows only the two reported spell cells
- **AND** no empty third spell cell is reserved
- **AND** no tooltip is added to either cell
