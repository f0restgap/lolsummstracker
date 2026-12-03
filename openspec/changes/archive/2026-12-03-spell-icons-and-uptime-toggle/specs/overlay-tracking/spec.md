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

### Requirement: Only interactive controls consume mouse input

Clicks outside interactive regions SHALL reach the game unchanged. Clicks inside a spell cell SHALL be consumed by the overlay and SHALL NOT reach the game.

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

### Requirement: Enemy roster is rendered per enemy with a champion portrait and both spell slots

The overlay SHALL display one row per enemy player, each showing the enemy's champion portrait and both summoner spell slots. Each slot SHALL show the game's summoner spell icon, a visibly unavailable state while on cooldown, and a time whose meaning follows the display-mode setting.

#### Scenario: Match begins

- **WHEN** a match's enemy roster becomes available
- **THEN** one row appears per opponent in that roster
- **AND** each row shows the enemy's champion portrait and two summoner spell icons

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

### Requirement: The overlay keeps a stable footprint

The overlay's size SHALL depend only on the enemy roster and whether the rune-check controls are shown, so timers, icon loads, and display-mode changes cannot resize or move it. Status text and display mode are not rendered as free-standing overlay content.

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

## ADDED Requirements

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
