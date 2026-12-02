# Proposal

## Why

The current overlay is a blank window with a semi-transparent background. To make it useful as a tracker, it needs to display specific information about the enemy team's roles and their summoner spells. This change introduces the core UI structure for that data.

## What Changes

- Implement a 5x3 grid layout within the `OverlayWindow`.
- Column 1: Display the icon for the enemy role (TOP, JUNGLE, MID, ADC, SUPPORT).
- Column 2: Display the "Flash" summoner spell icon for all roles.
- Column 3: Display specific summoner spell icons based on the role:
    - TOP: Teleport (TP)
    - JUNGLE: Smite
    - MID: Ignite
    - ADC: Barrier
    - SUPPORT: Heal
- Use official role and summoner spell icons from https://developer.riotgames.com/docs/lol for all entries.
- Window should have only fixed height, width should be adjusted automatically from scaled icon size
- No title or extra headers will be added to the grid.

## Capabilities

### New Capabilities
- `overlay/role-grid`: Provides a structured grid display of enemy roles and their primary summoner spells.

### Modified Capabilities
-

## Impact

- `main.py`: Significant changes to the `OverlayWindow` class to include `QGridLayout`, role data mapping, and icon loading logic.
- New assets directory for summoner spell and role icons.
