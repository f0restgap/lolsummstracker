# user-guide Specification

## Purpose

Defines the in-app user guide: the tray action that opens it, the interactions it covers, and the guarantee that using it changes nothing about tracking.

## Requirements

### Requirement: The tray offers a Help action

The application SHALL add a **Help…** action to the tray menu, placed above **About…**, and SHALL open the user guide when the action is chosen. The action SHALL be available whether the app is running against live or mock data and SHALL NOT require a match.

#### Scenario: Help action is present

- **WHEN** the tray menu is opened
- **THEN** it shows **Help…** above **About…**

#### Scenario: Help opens the guide

- **WHEN** the user chooses **Help…**
- **THEN** the user guide window opens

#### Scenario: Help outside a match

- **WHEN** the user chooses **Help…** with no match in progress
- **THEN** the user guide opens normally

#### Scenario: Help with mock data

- **WHEN** the app runs with `--mock` and the user chooses **Help…**
- **THEN** the same guide opens

### Requirement: The guide covers the player-facing interactions

The guide SHALL explain getting started, starting and cancelling spell timers, switching between remaining and up time, the rune check and reopening it, role quests, settings, match data, and common troubleshooting. It SHALL describe the in-app surfaces rather than maintainer or release procedures.

#### Scenario: Overlay interactions are documented

- **WHEN** the guide is read
- **THEN** it explains starting a cooldown, cancelling it after the debounce, and the header time-display toggle

#### Scenario: Rune check is documented

- **WHEN** the guide is read
- **THEN** it explains checking enemies for Cosmic Insight, the Done control, freezing, and the tray **Rune check…** action

#### Scenario: Role quests are documented

- **WHEN** the guide is read
- **THEN** it explains the Top, Mid, and Bot role-quest effects and their portrait badges

#### Scenario: Tray surfaces are documented

- **WHEN** the guide is read
- **THEN** it explains **Settings…** and **Match data…**

#### Scenario: Troubleshooting is documented

- **WHEN** the guide is read
- **THEN** it explains the borderless/windowed requirement and what an unsupported `?` spell means

### Requirement: The guide is readable on small screens

The guide window SHALL be scrollable and resizable, SHALL wrap its text to the window width, and SHALL open centered. It SHALL NOT rely on a size that always fits its content.

#### Scenario: Long content scrolls

- **WHEN** the guide is taller than the window
- **THEN** a vertical scrollbar lets the user reach the remaining sections

#### Scenario: Window resizes

- **WHEN** the user resizes the guide window
- **THEN** the text rewraps to the new width
- **AND** the window does not shrink below a usable minimum

#### Scenario: Window opens centered

- **WHEN** the guide opens
- **THEN** it is centered on the screen

### Requirement: Opening and closing the guide does not affect tracking

Opening or closing the guide SHALL NOT start, cancel, reset, or relabel any cooldown, SHALL NOT change the overlay's visibility, position, dimensions, or display mode, SHALL NOT write settings, and SHALL NOT interrupt match polling.

#### Scenario: Timers keep running

- **WHEN** the guide is opened while a cooldown is running
- **THEN** the cooldown continues and its remaining time is unchanged on close

#### Scenario: Overlay is unchanged

- **WHEN** the guide is opened and closed
- **THEN** the overlay keeps its visibility, position, size, and display mode

#### Scenario: No settings write

- **WHEN** the guide is opened and closed
- **THEN** the settings file is not modified

### Requirement: The guide works offline

The guide text SHALL be embedded in the executable and SHALL NOT require network access or a file beside the executable.

#### Scenario: Offline launch

- **WHEN** the machine has no network access
- **THEN** **Help…** still opens the complete guide
