# Spec Delta

## MODIFIED Requirements

### Requirement: Item ownership gates item tracking

An item cell SHALL be startable only while the enemy owns the item. Buying the item SHALL create an idle cell; selling it SHALL make the cell non-interactive and discard that enemy's recorded usage for the item. Guardian Angel SHALL remain idle on purchase because its cooldown starts when it procs, not when it is bought.

#### Scenario: Purchase

- **WHEN** an enemy buys a tracked item during a match
- **THEN** the item's cell appears in idle state
- **AND** no cooldown starts automatically

#### Scenario: Guardian Angel procs

- **WHEN** the user clicks the Guardian Angel cell after it procs
- **THEN** its cooldown starts from the click's game time

#### Scenario: Sale

- **WHEN** an enemy sells a tracked item
- **THEN** that item's cell becomes an empty slot
- **AND** any recorded usage for that enemy and item is discarded

#### Scenario: Not owned

- **WHEN** an enemy does not own a tracked item
- **THEN** the empty slot starts no cooldown

## ADDED Requirements

### Requirement: Tracked-item slot capacity is reserved per match

The engine SHALL reserve tracked-item slot capacity for the current match equal to the most tracked items any single enemy has held at once. The reserved capacity SHALL NOT shrink when tracked items are sold and SHALL be discarded when the match ends.

#### Scenario: Different items on different enemies

- **WHEN** two enemies hold different tracked items at the same time
- **THEN** the reserved capacity is one slot

#### Scenario: One enemy holds both items

- **WHEN** one enemy holds two tracked items at once
- **THEN** the reserved capacity is two slots

#### Scenario: Selling after both were held

- **WHEN** an enemy that held two tracked items sells one
- **THEN** the reserved capacity remains two slots for the rest of the match

#### Scenario: Match ends

- **WHEN** the match ends
- **THEN** the reserved capacity is discarded
