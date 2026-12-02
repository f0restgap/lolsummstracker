# overlay/role-grid Specification

## Purpose

Provides a structured grid display of enemy roles and their primary summoner spells within the overlay window.

## Requirements

### Requirement: Role Grid Layout
The system SHALL display a 5x3 grid of widgets.
- Column 1: Name of the enemy role (TOP, JUNGLE, MID, ADC, SUPPORT).
- Column 2: Summoner spell 1 (always Flash).
- Column 3: Summoner spell 2 based on the role (TP for TOP, Smite for JUNGLE, Ignite for MID, Barrier for ADC, Heal for SUPPORT).

#### Scenario: Displaying the grid
- **WHEN** the overlay window is shown
- **THEN** a 5x3 grid of widgets is visible with correct role names and spell icons.

### Requirement: Summoner Spell Icons
The system SHALL use official summoner spell icons for all entries in the grid.

#### Scenario: Icon rendering
- **WHEN** the grid is rendered
- **THEN** the icons for Flash, TP, Smite, Ignite, Barrier, and Heal are displayed correctly.
