# Spec Delta

## RENAMED Requirements

- FROM: `### Requirement: Only spell cells consume mouse input`
- TO: `### Requirement: Only interactive controls consume mouse input`

## ADDED Requirements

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
