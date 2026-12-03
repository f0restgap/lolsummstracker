# Spec Delta

## MODIFIED Requirements

### Requirement: Effective cooldown combines base cooldown with summoner spell haste

An enemy's effective cooldown for a spell SHALL be the spell's base cooldown reduced by that enemy's summoner spell haste. Item-granted haste SHALL be read from the enemy's owned items. Rune-granted haste SHALL be applied only when the user has marked that enemy as having rune summoner spell haste for the current match, and SHALL NOT be inferred from the enemy's rune trees.

#### Scenario: Enemy with haste items and runes

- **WHEN** an enemy holds an item that grants summoner spell haste and is marked as having rune haste
- **THEN** the effective cooldown is shorter than the base cooldown by both haste amounts

#### Scenario: Haste acquired mid-match

- **WHEN** an enemy acquires a summoner-haste item after tracking began
- **THEN** cooldowns started after that point use the reduced value

#### Scenario: Inspiration tree present

- **WHEN** an enemy's primary or secondary rune tree is Inspiration and the user has not marked that enemy
- **THEN** no rune haste is applied

#### Scenario: No haste

- **WHEN** an enemy has no summoner spell haste
- **THEN** the effective cooldown equals the spell's base cooldown

#### Scenario: Item haste without a rune mark

- **WHEN** an enemy holds a haste item and is not marked as having rune haste
- **THEN** only the item's haste applies

#### Scenario: Enemy marked with rune haste

- **WHEN** the user marks an enemy as having rune summoner spell haste
- **THEN** the enemy's effective cooldown includes +18 rune haste

#### Scenario: Mark applies to both spell slots

- **WHEN** an enemy is marked as having rune haste
- **THEN** cooldowns on both of that enemy's spell slots use rune haste

## ADDED Requirements

### Requirement: Marking rune haste recomputes in-flight cooldowns

Changing an enemy's rune-haste mark SHALL recompute that enemy's running cooldowns from their recorded start time using the updated haste, without restarting the cooldown or changing its start time.

#### Scenario: Marking during a running cooldown

- **WHEN** an enemy has a running cooldown and the user marks that enemy as having rune haste
- **THEN** the running cooldown's duration is recalculated with the rune haste included
- **AND** its remaining time reflects the recalculation immediately

#### Scenario: Unmarking during a running cooldown

- **WHEN** the user removes the rune-haste mark while a cooldown for that enemy is running
- **THEN** the running cooldown's duration is recalculated without rune haste
- **AND** item-granted haste continues to apply

#### Scenario: Recalculation expires a cooldown

- **WHEN** a recalculated up-time is at or before the current game time
- **THEN** the cooldown is no longer running and the cell returns to idle

### Requirement: Rune-haste marks are per-match state

Rune-haste marks SHALL belong to the current match, SHALL NOT be persisted across matches or application launches, and SHALL start absent for every enemy when a supported match begins.

#### Scenario: Match ends

- **WHEN** a match ends or tracking becomes unsupported
- **THEN** every rune-haste mark is discarded
- **AND** the rune-check phase is reset for the next match

#### Scenario: Same enemy in a later match

- **WHEN** a new match begins with an enemy whose identity matches a previously marked enemy
- **THEN** that enemy starts unmarked
- **AND** the rune-check phase is active

### Requirement: Rune-haste marks freeze after the check phase

Rune-haste marks SHALL be changeable only while the current match's rune-check phase is active. Completing the phase SHALL freeze the marks until the phase is reopened for that match or the match ends.

#### Scenario: Completing the check phase

- **WHEN** the user completes the rune-check phase
- **THEN** subsequent mark changes for that match are ignored
- **AND** the existing marks remain in effect

#### Scenario: Frozen marks keep applying

- **WHEN** a rune-haste mark is frozen
- **THEN** it still applies to cooldowns started or running after the phase completes

#### Scenario: Reopening the check phase

- **WHEN** the user reopens the rune-check phase for the current match
- **THEN** marks can be added or removed again
- **AND** in-flight cooldowns are recomputed from any resulting mark change
