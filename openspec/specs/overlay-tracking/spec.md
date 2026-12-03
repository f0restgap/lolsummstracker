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

### Requirement: Only spell cells consume mouse input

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
