# overlay-window Specification

## Purpose

Provides a persistent, fixed-position overlay window that remains visible on top of all other application windows for consistent UI access.

## Requirements

### Requirement: Window stays on top
The system SHALL ensure the overlay window remains visible above all other windows in the operating system.

#### Scenario: Overlay remains visible
- **WHEN** the user switches focus to another application
- **THEN** the overlay window remains visible on top of that application

### Requirement: Fixed position and size
The system SHALL display the overlay window at a fixed position (20 pixels from bottom, 20 pixels from left) and a fixed size (1/8th of screen width, 1/4th of screen height).

#### Scenario: Window is correctly positioned and sized on startup
- **WHEN** the application is launched
- **THEN** the window is rendered at the specified coordinates and dimensions relative to the primary screen geometry.
