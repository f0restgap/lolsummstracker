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

### Requirement: Rune checking is a short-lived per-match phase

While a match's rune-check phase is active, each enemy row SHALL show a compact rune control that marks that enemy as having rune summoner spell haste, and the overlay SHALL show a Done control. Completing the phase SHALL retire the controls: marked enemies keep a static indicator, unmarked enemies show no rune control, and the overlay SHALL accept no mark changes until the phase is reopened.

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
- **AND** marked enemies keep a static rune indicator
- **AND** unmarked enemies show no rune control
- **AND** the overlay offers no further mark changes

#### Scenario: Reopening the check phase

- **WHEN** the user chooses the tray's Rune check action for the current match
- **THEN** every enemy row shows its rune control again in its current state
- **AND** the Done control is available again

#### Scenario: Marked and unmarked states are distinguishable

- **WHEN** one enemy is marked and another is not
- **THEN** their rune controls or indicators differ visibly without hovering

#### Scenario: Rune control tooltip explains the workflow

- **WHEN** the user hovers the rune control
- **THEN** the tooltip states that it applies +18 rune summoner haste
- **AND** mentions checking the enemy's cooldown on the scoreboard at match start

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

The overlay SHALL display one row per enemy player, each showing the enemy's champion portrait and both summoner spell slots.

#### Scenario: Match begins

- **WHEN** a match's enemy roster becomes available
- **THEN** one row appears per opponent in that roster
- **AND** each row shows the enemy's champion portrait and two spell slots

#### Scenario: Portrait unavailable

- **WHEN** a champion portrait cannot be loaded
- **THEN** the row shows a placeholder of the same size instead
- **AND** the champion's name is still available on hover
- **AND** tracking continues unaffected

#### Scenario: Idle spell slot

- **WHEN** a spell slot has no running cooldown
- **THEN** the slot shows an idle state with no remaining time

#### Scenario: Running spell slot

- **WHEN** a spell slot has a running cooldown
- **THEN** it shows the remaining time and refreshes at least once per second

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

### Requirement: The overlay keeps a stable footprint

The overlay's size SHALL depend only on the enemy roster, so nothing that changes while a match runs can resize or move it. Status text is not rendered inside the overlay.

#### Scenario: Timer updates

- **WHEN** a cooldown's remaining time changes
- **THEN** the overlay's width and height are unchanged
- **AND** its screen position is unchanged

#### Scenario: Roster changes

- **WHEN** the enemy roster becomes available or is cleared
- **THEN** the overlay may resize once to fit the roster
