# Spec Delta

## MODIFIED Requirements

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

## ADDED Requirements

### Requirement: Teleport cooldown evolves with game time and level

Teleport SHALL use a 300-second cooldown before 10:00. From 10:00 it SHALL use Unleashed Teleport's cooldown: 330 seconds at level 1, reduced by 10 seconds per level to 240 seconds at level 10 and above. The Top quest's 30-second reduction SHALL apply to a Teleport the enemy holds.

#### Scenario: Teleport before 10:00

- **WHEN** a tracked Teleport is used before 10:00
- **THEN** its effective cooldown is based on 300 seconds

#### Scenario: Teleport after 10:00

- **WHEN** a tracked Teleport is used at or after 10:00
- **THEN** its effective cooldown is based on the Unleashed cooldown for the enemy's level
- **AND** that cooldown is 330 seconds at level 1, 290 seconds at level 5, and 240 seconds at level 10 or above

#### Scenario: Top quest reduces Teleport

- **WHEN** the Top quest reward is active for an enemy holding Teleport
- **THEN** Teleport's effective cooldown is 30 seconds shorter
- **AND** the reduction applies both before and after 10:00

#### Scenario: Teleport transforms while running

- **WHEN** the game clock reaches 10:00 while Teleport is running
- **THEN** the remaining time is capped at the Unleashed cooldown for the enemy's current level
- **AND** the cooldown is not restarted

#### Scenario: Teleport cooldown includes haste

- **WHEN** an enemy holding Teleport has summoner spell haste
- **THEN** Teleport's effective cooldown is reduced by that haste

### Requirement: The Top quest's bonus Teleport is a third tracked spell

A Top enemy without Teleport SHALL have the quest's bonus Unleashed Teleport tracked as a third spell with a 390-second base cooldown, subject to the same summoner haste as the enemy's other spells.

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

When a role-quest reward becomes active or a manual role-quest mark changes, the enemy's running cooldowns SHALL be recalculated from their recorded start times using the updated haste and Teleport cooldown, without restarting them.

#### Scenario: Haste reward acquired while a cooldown runs

- **WHEN** a role-quest boots reward becomes active while a spell cooldown is running
- **THEN** the cooldown's remaining time reflects the added haste immediately
- **AND** its start time is unchanged

#### Scenario: Teleport reduction applied while Teleport runs

- **WHEN** the Top quest reward becomes active while the enemy's Teleport is running
- **THEN** the Teleport cooldown is recalculated with the 30-second reduction

#### Scenario: Manual mark removed while a cooldown runs

- **WHEN** the user removes a manual role-quest mark while an affected cooldown is running and the game does not report that reward
- **THEN** the cooldown is recalculated without the mark's effect

#### Scenario: Recalculation expires a cooldown

- **WHEN** a recalculated up-time is at or before the current game time
- **THEN** the cooldown is no longer running and the cell returns to idle
