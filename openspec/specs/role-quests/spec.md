# role-quests Specification

## Purpose

Detects, marks, and applies Summoner's Rift role quest rewards that change how enemy summoner spells are tracked, including the Top bonus Teleport and the Bot boots relocation.

## Requirements

### Requirement: Role quest rewards are read from live match data

The system SHALL read the role-quest reward the game reports for an enemy, including a reward held in a slot outside the normal inventory, and SHALL apply every reward that changes summoner spell tracking.

#### Scenario: Top reward reported

- **WHEN** an enemy's role-quest slot reports the Top quest's empowered Teleport reward
- **THEN** that enemy's Top quest is treated as complete
- **AND** its Unleashed Teleport cooldown includes the 30-second upgrade

#### Scenario: Boots reported in the role-quest slot

- **WHEN** an enemy's role-quest slot reports a boots item that grants summoner spell haste
- **THEN** that haste is included in the enemy's summoner spell haste

#### Scenario: Mid boots reported in inventory

- **WHEN** an enemy's inventory contains the Mid quest's upgraded boots
- **THEN** that item's +20 summoner spell haste is included

#### Scenario: No reward reported

- **WHEN** the game reports no role-quest reward for an enemy
- **THEN** no role-quest effect is applied unless the user marks one

#### Scenario: Role quests unavailable

- **WHEN** the match's mode or map does not award Summoner's Rift role quests, or the enemy has no assigned position
- **THEN** no role-quest reward is applied
- **AND** no manual role-quest mark is offered

### Requirement: The user can mark Top and Bot quest completion manually

The system SHALL provide a per-enemy manual mark for the Top and Bot quests when the game does not report them, offered only to enemies in the role that owns that quest.

#### Scenario: Marking the Top quest

- **WHEN** the user marks the Top quest on a Top enemy that holds Teleport
- **THEN** that enemy's Unleashed Teleport cooldown includes the 30-second upgrade
- **AND** a running basic Teleport is left unchanged
- **AND** a running Unleashed Teleport is recalculated

#### Scenario: Marking the Bot quest

- **WHEN** the user marks the Bot quest on a Bot enemy
- **THEN** the haste of the last haste boots that enemy held is counted

#### Scenario: Mark is not offered for another role

- **WHEN** an enemy is assigned to Mid, Jungle, or Support
- **THEN** no Top or Bot quest mark is offered or accepted for that enemy

#### Scenario: Reported reward overrides the mark

- **WHEN** the game reports a role-quest reward for an enemy
- **THEN** the reward's state is shown as complete
- **AND** the manual mark cannot change that state

#### Scenario: Correcting a manual mark

- **WHEN** the user removes a manual mark before the match ends and the game does not report that reward
- **THEN** the reward's effect is removed
- **AND** affected running cooldowns are recalculated without it

### Requirement: The Top quest supplies a bonus Teleport to Top enemies without Teleport

A Top enemy who did not take Teleport SHALL have the Top quest's bonus Unleashed Teleport available as an additional tracked spell for the whole match.

#### Scenario: Top enemy without Teleport

- **WHEN** an enemy is assigned to Top and neither summoner spell slot holds Teleport
- **THEN** the enemy has a third tracked spell: the bonus Unleashed Teleport
- **AND** its base cooldown is 390 seconds before haste

#### Scenario: Top enemy with Teleport

- **WHEN** an enemy is assigned to Top and holds Teleport
- **THEN** the enemy has no bonus Teleport spell
- **AND** the Top quest's 30-second upgrade applies to the held Unleashed Teleport instead

#### Scenario: Another role without Teleport

- **WHEN** an enemy is not assigned to Top and does not hold Teleport
- **THEN** the enemy has no bonus Teleport spell

### Requirement: The Bot quest moves boots out of the normal inventory

When the game reports an enemy's boots in the role-quest slot, the system SHALL count that item's haste. When the slot is not reported, a Bot quest mark SHALL count the last haste boots the enemy held in the normal inventory.

#### Scenario: Boots reported in the role-quest slot

- **WHEN** the game reports a haste boots item in a Bot enemy's role-quest slot
- **THEN** the item's haste is counted without requiring a manual mark

#### Scenario: Manual Bot fallback

- **WHEN** no boots are reported in the role-quest slot and the user marks the Bot quest
- **THEN** the haste of the last haste boots the enemy held is counted

#### Scenario: No haste boots seen

- **WHEN** the user marks the Bot quest on an enemy whose inventory never contained haste boots
- **THEN** no boots haste is added

#### Scenario: Boots are not double counted

- **WHEN** the same boots are reported in both the inventory and the role-quest slot
- **THEN** its haste is counted once

### Requirement: Role-quest state is per match

Role-quest marks and remembered boots SHALL belong to the current match, SHALL NOT persist across matches or application launches, and SHALL start absent when a supported match begins.

#### Scenario: Match ends

- **WHEN** a match ends or tracking becomes unsupported
- **THEN** every role-quest mark and remembered boots item is discarded

#### Scenario: Same enemy in a later match

- **WHEN** a new match begins with an enemy whose identity matches a previously marked enemy
- **THEN** that enemy starts with no role-quest mark
- **AND** no remembered boots

#### Scenario: Reward appears mid-match

- **WHEN** the game begins reporting a role-quest reward during a match
- **THEN** the reward's effect applies from that point
- **AND** affected running cooldowns are recalculated from their recorded start times
