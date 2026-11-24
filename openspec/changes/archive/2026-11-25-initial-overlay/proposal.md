# Proposal

## Why

The goal is to create a simple, persistent overlay window for the "LolSummsTracker" application. This provides a consistent UI element that remains visible on top of other windows, allowing for quick access to information or controls without needing to switch focus away from the primary activity.

## What Changes

- Create a new Python application using PySide6.
- Implement an overlay window that is always on top of other windows.
- Fix the window position to 20 pixels from the bottom and 20 pixels from the left.
- Set the window size to 1/8th of the screen width and 1/4th of the screen height.
- Set the project name and window title to "LolSummsTracker".

## Capabilities

### New Capabilities
- `overlay-window`: Provides a persistent, fixed-position overlay window that stays on top of other applications.

### Modified Capabilities
- None

## Impact

- New Python application with PySide6 dependencies.
- No existing APIs or systems are affected as this is the initial project setup.
