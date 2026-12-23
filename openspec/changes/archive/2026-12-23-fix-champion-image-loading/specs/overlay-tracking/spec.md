# Spec Delta

## MODIFIED Requirements

### Requirement: Enemy roster is rendered per enemy with a champion portrait and both spell slots

The overlay SHALL display one row per enemy player, each showing the enemy's champion portrait and both summoner spell slots. Each row SHALL resolve the portrait from the locale-independent `rawChampionName` the live client reports, using the remainder after the `game_character_displayname_` prefix as the Data Dragon asset key, and SHALL fall back to the localized name lookup and normalization when that raw name is absent or malformed. Portrait and icon loading SHALL cache only successfully decoded images, SHALL retry a bounded number of failed downloads, and SHALL delete and re-download a cached file that fails to decode; failures SHALL be written to the diagnostics log. Each slot SHALL show the game's summoner spell icon, a visibly unavailable state while on cooldown, and a time whose meaning follows the display-mode setting.

#### Scenario: Match begins

- **WHEN** a match's enemy roster becomes available
- **THEN** one row appears per opponent in that roster
- **AND** each row shows the enemy's champion portrait and two summoner spell icons

#### Scenario: Non-English locale

- **WHEN** the game reports a localized `championName` together with `rawChampionName` such as `game_character_displayname_LeeSin`
- **THEN** the row requests the portrait for the `LeeSin` Data Dragon asset key
- **AND** the placeholder still uses the localized champion name

#### Scenario: Missing raw champion name

- **WHEN** the game does not report `rawChampionName`
- **THEN** the portrait falls back to resolving the localized `championName` through the champion catalog and normalization

#### Scenario: Portrait download fails transiently

- **WHEN** a portrait download fails but a later attempt succeeds
- **THEN** the overlay displays the portrait
- **AND** the failed attempt is not cached as a missing image

#### Scenario: Cached portrait is corrupt

- **WHEN** a cached portrait file cannot be decoded
- **THEN** the cache deletes the file, downloads a fresh copy, and displays it if it decodes
- **AND** the decode failure is written to the diagnostics log

#### Scenario: Portrait unavailable

- **WHEN** a champion portrait cannot be loaded
- **THEN** the row shows a placeholder of the same size instead
- **AND** tracking continues unaffected

#### Scenario: Spell icon unavailable

- **WHEN** a summoner spell icon cannot be loaded
- **THEN** the spell slot shows a neutral placeholder of the same size
- **AND** tracking and the time display continue unaffected

#### Scenario: Unsupported spell

- **WHEN** a spell slot holds a spell whose cooldown this build does not know
- **THEN** the slot shows a `?` placeholder and no time
- **AND** clicking it does not start a cooldown

#### Scenario: Idle spell slot

- **WHEN** a spell slot has no running cooldown
- **THEN** the slot shows the full-color summoner spell icon
- **AND** it shows no time

#### Scenario: Running spell slot

- **WHEN** a spell slot has a running cooldown
- **THEN** the icon is visually dimmed to show unavailability
- **AND** the time appears in a dark strip over the icon
- **AND** it refreshes at least once per second
