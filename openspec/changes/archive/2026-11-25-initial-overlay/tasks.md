# Tasks

## 1. Project Setup

- [x] 1.1 Create a virtual environment and install PySide6, and verify installation with `pip list`.
- [x] 1.2 Create the basic project structure (e.g., `main.py`) and verify file creation.
- [x] 1.3 Verify that the application can launch a blank window with the title "LolSummsTracker".

## 2. Core Overlay Implementation

- [x] 2.1 Implement the `OverlayWindow` class inheriting from `QWidget` and set `Qt.WindowStaysOnTopHint` and `Qt.FramelessWindowHint`.
- [x] 2.2 Implement logic to fetch primary screen geometry and calculate window size (1/8th width, 1/4th height) and position (20px offset from bottom-left).
- [x] 2.3 Verify that the window is correctly positioned and sized by checking its `geometry()` on startup.

## 3. Styling & Verification

- [x] 3.1 Apply a QSS stylesheet to set background color and transparency.
- [x] 3.2 Verify that the overlay remains visible on top of other applications when they are in focus.
- [x] 3.3 Verify that the window dimensions remain consistent across different screen resolutions.

## Workflow follow-up

- Sync the delta specs to the main specs once the implementation is verified.
- Archive the change after final review.

