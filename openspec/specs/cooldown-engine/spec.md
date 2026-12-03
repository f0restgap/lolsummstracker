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

### Requirement: Each enemy's summoner spells come from game data, not user entry

The tracked spell slots of an enemy SHALL be the summoner spells the game reports for that player, identified from the locale-independent spell key rather than the localized display name, and SHALL be refreshed while the match runs.

#### Scenario: Initial spell discovery

- **WHEN** an enemy's roster entry is first read
- **THEN** both of that enemy's summoner spell slots reflect the spells reported by the game

#### Scenario: Spell slot changes mid-match

- **WHEN** an enemy's reported summoner spells change during the match
- **THEN** the tracked slots follow the new spells on the next refresh

### Requirement: Effective cooldown combines base cooldown with summoner spell haste

An enemy's effective cooldown for a spell SHALL be the spell's base cooldown reduced by that enemy's summoner spell haste. Item-granted haste SHALL be read from the enemy's owned items. Rune-granted haste SHALL be inferred from the enemy's primary and secondary rune trees, because the game's local API does not expose individual minor runes for other players.

#### Scenario: Enemy with haste items and runes

- **WHEN** an enemy holds an item or rune that grants summoner spell haste
- **THEN** the effective cooldown is shorter than the base cooldown by the corresponding amount

#### Scenario: Haste acquired mid-match

- **WHEN** an enemy acquires a summoner-haste item after tracking began
- **THEN** cooldowns started after that point use the reduced value

#### Scenario: Inspiration tree present

- **WHEN** an enemy's primary or secondary rune tree is Inspiration
- **THEN** summoner spell haste from Cosmic Insight is applied
- **AND** the inference is treated as an approximation that may overstate haste

#### Scenario: No haste

- **WHEN** an enemy has no summoner spell haste
- **THEN** the effective cooldown equals the spell's base cooldown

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
