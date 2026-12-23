# overlay-tracking Specification

## Purpose

Defines the in-game overlay surface: how it coexists with a running game window without stealing focus or input, how enemy spell cells are clicked, and how a recorded cooldown is started, displayed, and cancelled.

## Requirements

### Requirement: Overlay stays above a windowed or borderless game

While a game is in progress and the game runs windowed or borderless, the overlay SHALL be visible on top of the game and remain topmost against other windows. The application SHALL NOT require exclusive fullscreen support.

#### Scenario: Borderless game

- **WHEN** the game is running borderless and a match is in progress
- **THEN** the overlay is drawn above the game window and stays on top of other applications

#### Scenario: Exclusive fullscreen game

- **WHEN** the game switches to exclusive fullscreen
- **THEN** the application informs the user once per session that borderless or windowed mode is required
- **AND** tracking state is preserved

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

### Requirement: The header control switches the spell time display

The overlay SHALL provide a compact display-mode control in its header. Activating it SHALL switch every running spell cell between remaining time and the absolute game-clock time at which the spell becomes available, and SHALL show which mode is active.

#### Scenario: Switching to up time

- **WHEN** the user activates the control to select up time
- **THEN** every running spell cell shows the game-clock time when that spell becomes available
- **AND** the control shows that up-time mode is active

#### Scenario: Switching back to remaining time

- **WHEN** the user activates the control to select remaining time
- **THEN** every running spell cell shows the remaining time instead

#### Scenario: Idle and unsupported cells are unaffected

- **WHEN** the display mode changes
- **THEN** idle cells keep their icon and show no time
- **AND** unsupported cells keep their `?` placeholder and show no time

### Requirement: The spell time display mode persists

The selected display mode SHALL default to remaining time when no saved value exists, and SHALL persist across matches and application launches.

#### Scenario: First launch

- **WHEN** no display-mode value has been saved
- **THEN** running spell cells show remaining time

#### Scenario: Restart

- **WHEN** the application is restarted after the user selected up time
- **THEN** running spell cells show up time

#### Scenario: New match

- **WHEN** a new match begins with a previously selected display mode
- **THEN** that mode applies without requiring another activation

### Requirement: Rune checking is a short-lived per-match phase

While a match's rune-check phase is active, each enemy row SHALL show a compact rune control that marks that enemy as having rune summoner spell haste, and the overlay SHALL show a Done control. Completing the phase SHALL remove every rune control, and the overlay SHALL accept no mark changes until the phase is reopened.

#### Scenario: Entering the check phase

- **WHEN** a supported match's roster becomes available
- **THEN** every enemy row shows a rune control
- **AND** the overlay shows a Done control

#### Scenario: Marking an enemy

- **WHEN** the user clicks the rune control on an unmarked enemy
- **THEN** that enemy is marked as having rune haste
- **AND** the control shows its active state
- **AND** that enemy's cooldowns include rune haste

#### Scenario: Correcting a mark during the phase

- **WHEN** the user clicks an active rune control while the check phase is still active
- **THEN** that enemy's mark is removed
- **AND** the control returns to its inactive state
- **AND** that enemy's cooldowns no longer include rune haste

#### Scenario: Completing the check phase

- **WHEN** the user clicks the Done control
- **THEN** the phase is completed
- **AND** every rune control disappears
- **AND** the overlay offers no further mark changes

#### Scenario: Reopening the check phase

- **WHEN** the user chooses the tray's Rune check action for the current match
- **THEN** every enemy row shows its rune control again in its current state
- **AND** the Done control is available again

#### Scenario: Marked and unmarked states are distinguishable

- **WHEN** one enemy is marked and another is not
- **THEN** their rune controls or indicators differ visibly without hovering

### Requirement: Rune-check controls do not disturb the game or the layout

Rune controls and the Done control SHALL consume their own clicks, SHALL NOT take activation or keyboard focus from the game, and SHALL NOT change the overlay's width, height, or screen position when a mark changes or the phase completes.

#### Scenario: Rune control click does not reach the game

- **WHEN** the user clicks a rune control while the game has focus
- **THEN** the overlay consumes the click and the game receives no click event
- **AND** the game remains the foreground window

#### Scenario: Done click does not reach the game

- **WHEN** the user clicks the Done control while the game has focus
- **THEN** the overlay consumes the click and the game receives no click event
- **AND** the game remains the foreground window

#### Scenario: Phase and mark changes keep the footprint stable

- **WHEN** an enemy's mark changes or the check phase completes
- **THEN** the overlay's width, height, and screen position are unchanged

### Requirement: Enemy roster is rendered per enemy with a champion portrait and both spell slots

The overlay SHALL display one row per enemy player, each showing the enemy's champion portrait and both summoner spell slots. Each row SHALL resolve the portrait from the locale-independent `rawChampionName` the live client reports, using the remainder after the `game_character_displayname_` prefix as the Data Dragon asset key, and SHALL fall back to the localized name lookup and normalization when that raw name is absent or malformed. Portrait and icon loading SHALL cache only successfully decoded images, SHALL retry a bounded number of failed downloads, and SHALL delete and re-download a cached file that fails to decode; failures SHALL be written to the diagnostics log. Each slot SHALL show the game's summoner spell icon, a visibly unavailable state while on cooldown, and a time whose meaning follows the display-mode setting.

#### Scenario: Match begins

- **WHEN** a match's enemy roster becomes available
- **THEN** one row appears per opponent in that roster
- **AND** each row shows the enemy's champion portrait and two summoner spell icons

#### Scenario: Non-English locale

- **WHEN** the game reports a localized `championName` together with `rawChampionName` such as `game_character_displayname_LeeSin`
- **THEN** the row requests the portrait for the `LeeSin` Data Dragon asset key
- **AND** the placeholder still uses the localized champion name

#### Scenario: Missing raw champion name

- **WHEN** the game does not report `rawChampionName`
- **THEN** the portrait falls back to resolving the localized `championName` through the champion catalog and normalization

#### Scenario: Portrait download fails transiently

- **WHEN** a portrait download fails but a later attempt succeeds
- **THEN** the overlay displays the portrait
- **AND** the failed attempt is not cached as a missing image

#### Scenario: Cached portrait is corrupt

- **WHEN** a cached portrait file cannot be decoded
- **THEN** the cache deletes the file, downloads a fresh copy, and displays it if it decodes
- **AND** the decode failure is written to the diagnostics log

#### Scenario: Portrait unavailable

- **WHEN** a champion portrait cannot be loaded
- **THEN** the row shows a placeholder of the same size instead
- **AND** tracking continues unaffected

#### Scenario: Spell icon unavailable

- **WHEN** a summoner spell icon cannot be loaded
- **THEN** the spell slot shows a neutral placeholder of the same size
- **AND** tracking and the time display continue unaffected

#### Scenario: Unsupported spell

- **WHEN** a spell slot holds a spell whose cooldown this build does not know
- **THEN** the slot shows a `?` placeholder and no time
- **AND** clicking it does not start a cooldown

#### Scenario: Idle spell slot

- **WHEN** a spell slot has no running cooldown
- **THEN** the slot shows the full-color summoner spell icon
- **AND** it shows no time

#### Scenario: Running spell slot

- **WHEN** a spell slot has a running cooldown
- **THEN** the icon is visually dimmed to show unavailability
- **AND** the time appears in a dark strip over the icon
- **AND** it refreshes at least once per second

### Requirement: Clicking an idle spell cell starts a cooldown

A click on an idle spell cell SHALL record that the enemy used that summoner spell at the current game time and SHALL start the cell's cooldown.

#### Scenario: Starting a cooldown

- **WHEN** the user clicks an idle spell cell
- **THEN** a usage event is recorded for that enemy and that spell at the current game time
- **AND** the cell enters a running state with remaining time equal to the effective cooldown

#### Scenario: Tracking two spells independently

- **WHEN** the user has started a cooldown on one spell slot of an enemy
- **THEN** the enemy's other spell slot remains independently startable and displayable

### Requirement: A repeat click cancels a running cooldown only after a debounce

A click on a cell that is already running SHALL be ignored while it occurs within the cancel debounce window, and SHALL cancel the running cooldown once that window has elapsed.

#### Scenario: Accidental repeat click

- **WHEN** the user clicks a running cell and clicks it again before the debounce elapses
- **THEN** the second click has no effect and the cooldown keeps running

#### Scenario: Deliberate cancel

- **WHEN** the user clicks a running cell after the debounce has elapsed
- **THEN** the cooldown is cancelled
- **AND** the cell returns to idle

#### Scenario: Debounce is configurable

- **WHEN** the user changes the cancel debounce setting
- **THEN** the new value applies to subsequent clicks without restarting the application

### Requirement: Expired cooldowns return to idle

When a running cooldown's remaining time reaches zero, the cell SHALL return to the idle state.

#### Scenario: Natural expiry

- **WHEN** a running cooldown reaches zero remaining time
- **THEN** the cell stops showing a remaining time
- **AND** the spell is no longer considered on cooldown

### Requirement: The overlay can be repositioned and its placement persists

The overlay SHALL provide a dedicated region for dragging it, and SHALL restore its last position on the next launch.

#### Scenario: Repositioning

- **WHEN** the user drags the overlay's drag region
- **THEN** the overlay moves without taking keyboard focus from the game
- **AND** the new position is used the next time the overlay is shown

### Requirement: The overlay is shown only during a match

The overlay SHALL be hidden when no match is in progress and SHALL appear when a match's data becomes available.

#### Scenario: No match running

- **WHEN** the game is not in a match
- **THEN** the overlay is not visible
- **AND** the application remains usable through its non-overlay controls

#### Scenario: Match ends

- **WHEN** a match ends or the game closes
- **THEN** the overlay is hidden and tracking state for that match is discarded

#### Scenario: Match data before the roster

- **WHEN** the game client reports a supported match but no roster yet
- **THEN** the overlay stays hidden rather than showing an empty panel
- **AND** it appears as soon as the roster is published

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

### Requirement: The portrait shows the level Teleport's cooldown uses

Every enemy holding Teleport SHALL show a compact level badge on the portrait, because Teleport's Unleashed cooldown scales with level. The badge SHALL show the level in effect, or `?` when neither the game nor the user supplied one, and SHALL NOT use a tooltip.

#### Scenario: Reported level

- **WHEN** the game reports the level of an enemy holding Teleport
- **THEN** the badge shows that level

#### Scenario: Missing level

- **WHEN** the game reports no level for an enemy holding Teleport
- **THEN** the badge shows `?` instead of a made-up level

#### Scenario: Level above the Unleashed curve

- **WHEN** the enemy's level is above the level at which Unleashed Teleport stops scaling
- **THEN** the badge still shows the enemy's real level, up to 20
- **AND** Teleport's cooldown stays at its lowest Unleashed value

#### Scenario: Enemies without a held Teleport

- **WHEN** an enemy does not hold Teleport, including one whose only Teleport is the Top quest's flat 390-second bonus spell
- **THEN** its portrait shows no level badge

#### Scenario: No tooltip

- **WHEN** the cursor rests on a level badge
- **THEN** no tooltip appears

### Requirement: Clicking the level badge sets the Teleport level

A left click on a level badge SHALL raise the level Teleport's cooldown uses, a right click or a downward wheel step SHALL lower it, and an upward wheel step SHALL raise it, all bounded to levels 1–20, and the overlay SHALL consume the input. A `?` badge SHALL start at the lowest valid level.

#### Scenario: Raising the level

- **WHEN** the user left-clicks a level badge below the highest champion level
- **THEN** the level rises by one and the badge shows it
- **AND** running Teleport cooldowns are recalculated from their recorded start

#### Scenario: Lowering the level

- **WHEN** the user right-clicks a level badge above the lowest champion level
- **THEN** the level falls by one and the badge shows it

#### Scenario: Scrolling

- **WHEN** the user scrolls the wheel while over a level badge
- **THEN** the level follows the scroll direction and the badge shows it

#### Scenario: Bounds

- **WHEN** the level is already the lowest or highest valid value
- **THEN** further clicks in that direction leave it unchanged

#### Scenario: Badge click is consumed

- **WHEN** the user clicks an interactive level badge
- **THEN** the overlay consumes the click and the game receives no click event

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
