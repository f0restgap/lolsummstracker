# Spec Delta

## ADDED Requirements

### Requirement: Tracked items are versioned game data

Tracked item ids and their base cooldowns SHALL come from an explicit, versioned table that can be updated without changing tracking behavior. The catalog SHALL start with Zhonya's Hourglass (3157, 120 seconds) and Guardian Angel (3026, 300 seconds).

#### Scenario: Known item

- **WHEN** an enemy owns an item present in the tracked-item table
- **THEN** that item can be tracked and its base cooldown comes from the table

#### Scenario: Unknown item

- **WHEN** an enemy owns an item with no entry in the tracked-item table
- **THEN** no item cell is shown and no cooldown can be started for it

### Requirement: Item usages are click-started and anchored to game time

An item cooldown SHALL start only from a click on an idle item cell, because the local API does not report enemy item cooldowns or activation. A recorded item usage SHALL be stamped with the game-clock time, and its remaining time SHALL be derived from that start and the effective item cooldown.

#### Scenario: Starting an item cooldown

- **WHEN** the user clicks an idle cell for a tracked item the enemy owns
- **THEN** a usage is recorded at the current game time
- **AND** the cell enters a running state with remaining time equal to the effective cooldown

#### Scenario: Accidental repeat click

- **WHEN** the user clicks a running item cell again before the cancel debounce elapses
- **THEN** the second click has no effect and the cooldown keeps running

#### Scenario: Deliberate cancel

- **WHEN** the user clicks a running item cell after the cancel debounce has elapsed
- **THEN** only that item cooldown is cancelled
- **AND** the cell returns to idle

#### Scenario: Expiry

- **WHEN** a running item cooldown reaches zero remaining time
- **THEN** the usage is discarded and the cell returns to idle

#### Scenario: Clock discontinuity

- **WHEN** the game clock drops or jumps while an item cooldown is running
- **THEN** the item cooldown is recomputed against the new clock rather than drifting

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
- **THEN** that enemy's item cell is no longer startable
- **AND** any recorded usage for that enemy and item is discarded

#### Scenario: Not owned

- **WHEN** an enemy does not own a tracked item
- **THEN** clicking that item's reserved column starts no cooldown

### Requirement: Item haste is separate from summoner spell haste

Item cooldowns SHALL be reduced only by item haste, using `base / (1 + itemHaste / 100)`. Summoner spell haste and ability haste SHALL NOT apply. Cosmic Insight's +10 item haste SHALL be applied when the user has marked that enemy as having the rune, alongside its +18 summoner spell haste.

#### Scenario: Unmarked enemy

- **WHEN** an enemy owns a tracked item and is not marked as having rune haste
- **THEN** the item cooldown equals the item's base cooldown

#### Scenario: Cosmic Insight marked

- **WHEN** an enemy is marked as having rune haste
- **THEN** that enemy's item cooldowns include +10 item haste
- **AND** summoner spell cooldowns still use the separate +18 summoner spell haste

#### Scenario: Mark changes during a running item cooldown

- **WHEN** the user marks or unmarks rune haste while an item cooldown is running
- **THEN** the item cooldown is recalculated from its original start with the updated item haste
- **AND** it is not restarted

### Requirement: Item usages are independent of spell usages

Item cooldowns SHALL be tracked separately from summoner spell cooldowns. Starting, cancelling, expiring, or discarding an item usage SHALL NOT affect any spell usage, and vice versa.

#### Scenario: Same enemy, item and spell

- **WHEN** an enemy has a running item cooldown and a running spell cooldown
- **THEN** both timers run and can be cancelled independently

#### Scenario: Cancelling an item

- **WHEN** the user cancels a running item cooldown
- **THEN** only that item usage is removed
- **AND** the enemy's spell usages are unaffected
