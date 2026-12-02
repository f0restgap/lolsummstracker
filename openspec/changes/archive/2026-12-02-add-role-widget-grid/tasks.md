# Tasks

## 1. Setup & Data Mapping

- [x] 1.1 Define a data structure (e.g., a dictionary) mapping roles to their respective summoner spells and verify it is accessible in `OverlayWindow`.
- [x] 1.2 Create an assets directory for icons and verify the folder exists.
- [x] 1.3 Implement a helper method to load icons as `QPixmap` and verify it returns a valid pixmap for known files.

## 2. UI Implementation

- [x] 2.1 Integrate `QGridLayout` into the `OverlayWindow` and verify the grid is initialized with 5 rows and 3 columns.
- [x] 2.2 Populate the grid with role icons (Column 1) and spell icons (Columns 2 & 3) based on the data mapping and verify the layout is correct.
- [x] 2.3 Apply styling to ensure icons are clearly visible against the semi-transparent background and verify visual consistency.

## 3. Verification

- [x] 3.1 Run the application and verify that the grid displays the correct roles and spell icons (e.g., Smite for Jungle, TP for Top).
- [x] 3.2 Verify that the window maintains its fixed size and position as specified in the original requirements.

## Workflow follow-up

- Archive the change after the project's review requirements are satisfied.
- Verify the archived result.
