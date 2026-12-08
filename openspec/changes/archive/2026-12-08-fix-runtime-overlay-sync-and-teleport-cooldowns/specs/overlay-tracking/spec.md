# Spec Delta

## ADDED Requirements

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

## MODIFIED Requirements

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
