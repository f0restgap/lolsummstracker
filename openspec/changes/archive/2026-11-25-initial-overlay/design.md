# Design

## Context

The application is a new Python project using PySide6 to create a persistent overlay window. The requirements specify a fixed position (bottom-left) and size relative to the screen dimensions.

## Goals / Non-Goals

**Goals:**
- Create a frameless, always-on-top window.
- Dynamically calculate window size (1/8 width, 1/4 height) and position (20px offset from bottom-left) based on primary screen geometry.
- Ensure DPI awareness for high-resolution displays.

**Non-Goals:**
- Interactive elements or complex UI beyond the initial overlay structure.
- Support for multiple monitors (only primary screen is targeted for this initial version).
- Custom window decorations or title bars.

## Decisions

**1. Window Flags: `Qt.WindowStaysOnTopHint` and `Qt.FramelessWindowHint`**
- **Rationale**: `WindowStaysOnTopHint` ensures the overlay remains visible above other applications. `FramelessWindowHint` removes the standard OS title bar and borders, which is essential for an overlay feel.
- **Alternatives**: Using a standard window with a custom title bar (rejected as it adds unnecessary complexity and doesn't fit the "overlay" requirement).

**2. Geometry Calculation via `QScreen.geometry()`**
- **Rationale**: Fetching geometry from the primary screen at runtime allows the application to adapt to different resolutions and DPI settings automatically.
- **Alternatives**: Hardcoding pixel values (rejected as it fails on different screen sizes/resolutions).

**3. Styling with QSS**
- **Rationale**: Using `setStyleSheet` allows for easy management of transparency and background colors without complex custom painting logic.
- **Alternatives**: Overriding `paintEvent` (rejected as it's more complex than needed for a simple overlay).

## Risks / Trade-offs

- [Risk] DPI scaling might cause the "20 pixel" offset to appear different on high-DPI screens. → [Mitigation] Use logical screen geometry and ensure the application is DPI-aware.
- [Risk] Frameless windows can sometimes behave unexpectedly with OS-level window management. → [Mitigation] Keep the window size and position stable to minimize issues.

## Open Questions
- None at this stage.
