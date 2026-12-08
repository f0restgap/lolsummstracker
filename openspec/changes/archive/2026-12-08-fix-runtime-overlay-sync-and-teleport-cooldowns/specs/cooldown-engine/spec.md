# Spec Delta

## ADDED Requirements

### Requirement: Live match data is re-read while the match runs

The system SHALL re-read the roster from the local API on every poll, so that changes the game reports during a match — items bought or sold, a spell slot changing, a level rising, and a roster that was empty when the match started — take effect without restarting the application.

#### Scenario: Empty roster at match start

- **WHEN** the application is already running and the game client serves match data before it publishes the roster
- **THEN** the overlay appears once the roster is published
- **AND** no empty overlay is shown in the meantime
- **AND** no restart is needed

#### Scenario: Item purchased mid-match

- **WHEN** an enemy buys a summoner-haste item or a tracked item while the match runs
- **THEN** that enemy's haste and item columns reflect the purchase on the next poll
- **AND** the overlay shows the tracked item's cell without a restart

#### Scenario: Level rises mid-match

- **WHEN** the game reports a higher level for an enemy
- **THEN** Teleport cooldowns started after that point use the new level
- **AND** a Teleport already running keeps the cooldown it was started with

## MODIFIED Requirements

### Requirement: Teleport cooldown evolves with game time and level

Teleport SHALL use a flat 300-second cooldown before 10:00 for every role. From 10:00 it SHALL use Unleashed Teleport's cooldown: 330 seconds at level 1, reduced by 10 seconds per level to 240 seconds at level 10 and above. The Top quest's upgrade SHALL replace only the Unleashed Teleport's base cooldown — 300 seconds at level 1 down to 210 seconds at level 10 and above, before haste — and SHALL NOT shorten the basic Teleport. The level SHALL be the level the game reports, or a manual per-match level the user sets when the game reports none.

#### Scenario: Teleport before 10:00

- **WHEN** a tracked Teleport is used before 10:00, for any role
- **THEN** its effective cooldown is based on 300 seconds
- **AND** the Top quest's upgrade does not shorten it

#### Scenario: Teleport after 10:00

- **WHEN** a tracked Teleport is used at or after 10:00
- **THEN** its effective cooldown is based on the Unleashed cooldown for the enemy's level
- **AND** that cooldown is 330 seconds at level 1, 290 seconds at level 5, and 240 seconds at level 10 or above

#### Scenario: Top quest upgrades the Unleashed Teleport

- **WHEN** the Top quest reward is active for an enemy holding Teleport and that Teleport is used at or after 10:00
- **THEN** its base cooldown is 30 seconds shorter, before haste
- **AND** that base cooldown is 300 seconds at level 1, 260 seconds at level 5, and 210 seconds at level 10 or above

#### Scenario: Basic Teleport is never upgraded

- **WHEN** the Top quest reward is active and the enemy uses Teleport before 10:00
- **THEN** its effective cooldown is still based on 300 seconds

#### Scenario: Teleport transforms while running

- **WHEN** the game clock reaches 10:00 while Teleport is running
- **THEN** the remaining time is capped at the Unleashed cooldown for the enemy's current level
- **AND** the cap includes the Top quest's upgrade when the reward is active
- **AND** the cooldown is not restarted

#### Scenario: Teleport cooldown includes haste

- **WHEN** an enemy holding Teleport has summoner spell haste
- **THEN** Teleport's effective cooldown is reduced by that haste

#### Scenario: Level not reported by the game

- **WHEN** the game does not report a level for an enemy holding Teleport
- **THEN** the cooldown uses the lowest-level Unleashed value rather than guessing a higher one
- **AND** the overlay offers a manual level control for that enemy

#### Scenario: Manual level set during a running Teleport

- **WHEN** the user sets that enemy's level while a Teleport is running
- **THEN** Teleport's base cooldown comes from the new level
- **AND** the remaining time is recalculated from the recorded start

#### Scenario: Manual level replaces a reported level

- **WHEN** the user sets a level for an enemy whose level the game does report
- **THEN** the manual level is used for that match
- **AND** it is discarded when the match ends

### Requirement: The Top quest's bonus Teleport is a third tracked spell

A Top enemy without Teleport SHALL have the quest's bonus Unleashed Teleport tracked as a third spell with a flat 390-second base cooldown that does not scale with level, subject to the same summoner haste as the enemy's other spells.

#### Scenario: Starting the bonus Teleport

- **WHEN** the user clicks the bonus Teleport cell
- **THEN** a usage is recorded for that enemy and that spell
- **AND** its cooldown starts from 390 seconds reduced by the enemy's summoner haste

#### Scenario: Cancelling the bonus Teleport

- **WHEN** the user clicks a running bonus Teleport cell after the cancel debounce
- **THEN** the usage is cancelled
- **AND** the other spell slots are unaffected

#### Scenario: Bonus Teleport is independent of the two reported slots

- **WHEN** the bonus Teleport is running
- **THEN** both reported spell slots remain independently startable and displayable

#### Scenario: Bonus Teleport no longer qualifies

- **WHEN** an enemy's role or reported spells change so the bonus Teleport no longer qualifies
- **THEN** the third spell is no longer exposed
- **AND** its recorded usage is discarded

### Requirement: Role-quest changes recompute in-flight cooldowns

When a role-quest reward becomes active or a manual role-quest mark changes, the enemy's running cooldowns SHALL be recalculated from their recorded start times using the updated haste and Unleashed Teleport cooldown, without restarting them.

#### Scenario: Haste reward acquired while a cooldown runs

- **WHEN** a role-quest boots reward becomes active while a spell cooldown is running
- **THEN** the cooldown's remaining time reflects the added haste immediately
- **AND** its start time is unchanged

#### Scenario: Teleport upgrade applied while an Unleashed Teleport runs

- **WHEN** the Top quest reward becomes active while the enemy's Unleashed Teleport is running
- **THEN** the Teleport cooldown is recalculated with the 30-second upgrade

#### Scenario: Basic Teleport is untouched by the Top quest

- **WHEN** the Top quest reward becomes active while the enemy's basic (pre-10:00) Teleport is running
- **THEN** that Teleport cooldown keeps its 300-second value

#### Scenario: Manual mark removed while a cooldown runs

- **WHEN** the user removes a manual role-quest mark while an affected cooldown is running and the game does not report that reward
- **THEN** the cooldown is recalculated without the mark's effect

#### Scenario: Recalculation expires a cooldown

- **WHEN** a recalculated up-time is at or before the current game time
- **THEN** the cooldown is no longer running and the cell returns to idle
