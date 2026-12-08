# cooldown-engine Specification

## Purpose

Turns the game's own publicly visible match data into accurate enemy summoner spell cooldowns: who the enemies are, which spells they hold, how much summoner spell haste they have, and when each spell becomes usable again on the game clock.

## Requirements

### Requirement: Enemy roster is read from the local game client API

The system SHALL obtain the match roster from the game's official local Live Client Data API and SHALL distinguish the player's team from the opposing team.

#### Scenario: Match detected

- **WHEN** a match is running and the local API responds
- **THEN** the system identifies the player's own team
- **AND** exposes exactly the five opposing players as the tracked enemies

#### Scenario: API not reachable

- **WHEN** the local API is unreachable, as during lobby or after the game closes
- **THEN** the system reports that no match is active and exposes no roster

#### Scenario: Two enemies share a champion

- **WHEN** a mode allows duplicate champions and two or more enemies (or allies) share one
- **THEN** each player is tracked under its own identity
- **AND** a cooldown started on one of them does not appear on the other

### Requirement: Live match data is re-read while the match runs

The system SHALL re-read the roster from the local API on every poll, so that changes the game reports during a match — items bought or sold, a spell slot changing, a level rising, and a roster that was empty when the match started — take effect without restarting the application.

#### Scenario: Empty roster at match start

- **WHEN** the application is already running and the game client serves match data before it publishes the roster
- **THEN** the overlay appears once the roster is published
- **AND** no empty overlay is shown in the meantime
- **AND** no restart is needed

#### Scenario: Item purchased mid-match

- **WHEN** an enemy buys a summoner-haste item or a tracked item while the match runs
- **THEN** that enemy's haste and item slots reflect the purchase on the next poll
- **AND** the overlay shows the tracked item's cell without a restart

#### Scenario: Level rises mid-match

- **WHEN** the game reports a higher level for an enemy
- **THEN** Teleport cooldowns started after that point use the new level
- **AND** a Teleport already running keeps the cooldown it was started with

### Requirement: Each enemy's summoner spells come from game data, not user entry

The tracked spell slots of an enemy SHALL be the summoner spells the game reports for that player, identified from the locale-independent spell key rather than the localized display name, and SHALL be refreshed while the match runs. A role-quest bonus spell MAY be tracked as a third spell when the enemy's role and reported spells qualify for it; it SHALL NOT replace either reported slot.

#### Scenario: Initial spell discovery

- **WHEN** an enemy's roster entry is first read
- **THEN** both of that enemy's summoner spell slots reflect the spells reported by the game

#### Scenario: Spell slot changes mid-match

- **WHEN** an enemy's reported summoner spells change during the match
- **THEN** the tracked slots follow the new spells on the next refresh

#### Scenario: Bonus quest spell added

- **WHEN** an enemy is assigned to Top without Teleport and the Top quest supplies a bonus Teleport
- **THEN** the enemy's two reported spell slots are unchanged
- **AND** the bonus Teleport is tracked as an additional third spell

### Requirement: Effective cooldown combines base cooldown with summoner spell haste

An enemy's effective cooldown for a spell SHALL be the spell's base cooldown reduced by that enemy's summoner spell haste. Item-granted haste SHALL be read from the enemy's owned items, including a role-quest item and the last haste boots counted for a Bot quest mark. Rune-granted haste SHALL be applied only when the user has marked that enemy as having rune summoner spell haste for the current match, and SHALL NOT be inferred from the enemy's rune trees.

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

#### Scenario: Mid quest upgraded boots

- **WHEN** an enemy holds the Mid quest's upgraded boots
- **THEN** the enemy's effective cooldown includes +20 boots haste

#### Scenario: Bot quest boots outside the inventory

- **WHEN** an enemy's role-quest slot reports a haste boots item
- **THEN** the boots haste is included without a manual mark

#### Scenario: Bot quest boots remembered manually

- **WHEN** the user marks the Bot quest and no boots are reported in the role-quest slot
- **THEN** the last haste boots the enemy held are included

#### Scenario: Role quest haste without a rune mark

- **WHEN** an enemy has role-quest haste and is not marked as having rune haste
- **THEN** the role-quest haste applies and no rune haste is added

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

### Requirement: Base cooldowns are maintained as versioned game data

Base summoner spell cooldowns SHALL be resolved from an explicit, versioned table that can be updated without changing tracking behavior.

#### Scenario: Known spell

- **WHEN** a spell present in the base cooldown table is tracked
- **THEN** its base cooldown comes from that table

#### Scenario: Unknown spell

- **WHEN** a spell has no entry in the base cooldown table
- **THEN** the system does not start a cooldown for it
- **AND** it reports the spell as unsupported instead of guessing a duration

### Requirement: Cooldowns are anchored to game time, not wall-clock time

Cooldown start times, remaining time, and up-times SHALL be derived from the match's game clock as reported by the local API.

#### Scenario: Recording a usage

- **WHEN** a usage is recorded
- **THEN** its start is stamped with the current game time
- **AND** its up-time equals that start plus the effective cooldown

#### Scenario: Clock discontinuity

- **WHEN** the game clock drops or jumps, as when the API restarts mid-match
- **THEN** running cooldowns are recomputed against the new clock rather than drifting

### Requirement: Tracking is available only for modes whose cooldowns are known

The system SHALL track a match only when both its game mode and map are covered by the base cooldown data. Support SHALL be decided by the mode and map pair, not by an assumption that all matches are Summoner's Rift.

#### Scenario: Summoner's Rift

- **WHEN** a match reports `CLASSIC` on map 11
- **THEN** tracking is available, including custom games, tournament games, and Co-op vs AI

#### Scenario: Practice Tool

- **WHEN** a match reports `PRACTICETOOL` on map 11
- **THEN** tracking is available using the same cooldown values as Classic

#### Scenario: Howling Abyss

- **WHEN** a match reports `ARAM` on map 12
- **THEN** tracking is available, including the mode's own Mark and Clarity spells

#### Scenario: Unsupported mode

- **WHEN** a match reports a mode this build has no cooldown data for, such as URF or Arena
- **THEN** the system reports tracking as unsupported for that match
- **AND** does not present cooldowns computed from another mode's values
- **AND** states the reason, for example that URF's modifiers are unpublished

#### Scenario: Mode and map disagree

- **WHEN** a game mode is reported on a map it does not belong to
- **THEN** tracking is unavailable rather than guessing

### Requirement: A usage can be cancelled

Recorded usages SHALL be cancellable, and a cancelled usage SHALL stop contributing to remaining time and up-times.

#### Scenario: Concurrent usages

- **WHEN** several enemies have running cooldowns and one usage is cancelled
- **THEN** only that usage is removed and every other cooldown is unaffected

### Requirement: Teleport cooldown evolves with game time and level

Teleport SHALL use a flat 300-second cooldown before 10:00 for every role. From 10:00 it SHALL use Unleashed Teleport's cooldown: 330 seconds at level 1, reduced by 10 seconds per level to 240 seconds at level 10 and above. The Top quest's upgrade SHALL replace only the Unleashed Teleport's base cooldown — 300 seconds at level 1 down to 210 seconds at level 10 and above, before haste — and SHALL NOT shorten the basic Teleport. The level SHALL be the level the game reports, unless the user sets a manual per-match level, which takes precedence for that match even when a level is reported.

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
- **THEN** that item's cell becomes an empty slot
- **AND** any recorded usage for that enemy and item is discarded

#### Scenario: Not owned

- **WHEN** an enemy does not own a tracked item
- **THEN** the empty slot starts no cooldown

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
