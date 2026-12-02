# Design

## Context

The current overlay is a basic frameless window. This design details how to implement a 5x3 grid of widgets to display enemy roles and their summoner spells. See [proposal.md](/dev/lol_summs_tracker/openspec/changes/add-role-widget-grid/proposal.md) for motivation.

## Goals / Non-Goals

**Goals:**
- Implement a 5x3 grid layout using `QGridLayout`.
- Dynamically populate the grid with role and spell icons.
- Support specific spell mappings (e.g., Smite for Jungle).
- Ensure icons are correctly loaded from an assets directory.

**Non-Goals:**
- Real-time data fetching (this is a UI structure change only).
- Interactive widgets (buttons, sliders) within the grid.
- Complex animations or transitions.

## Decisions

**Decision: Use QGridLayout for the widget structure.**
- *Rationale:* `QGridLayout` provides the most straightforward way to manage a fixed 5x3 matrix of icons.
- *Alternatives:* Manual positioning with absolute coordinates (harder to maintain/scale) or nested `QHBoxLayout`s (more complex hierarchy).

**Decision: Use a dictionary-based mapping for role data.**
- *Rationale:* A simple mapping like `{ "TOP": {"spell2": "TP"}, ... }` makes it easy to iterate and populate the grid during initialization.
- *Alternatives:* Hardcoding each row's content (less maintainable).

**Decision: Centralized icon loading helper.**
- *Rationale:* A single method to fetch icons from a path ensures consistent scaling and error handling (e.g., fallback for missing icons).
- *Alternatives:* Loading icons directly inside the grid population loop.

## Risks / Trade-offs

- [Risk] Icons might not scale correctly on high-DPI displays. → [Mitigation] Use `Qt.AA_EnableHighDpiScaling` and ensure pixmaps are appropriately scaled.
- [Risk] Missing icon files could break the UI. → [Mitigation] Implement a fallback "missing" icon or text label if an asset is not found.

## Open Questions

- What is the preferred directory for assets (e.g., `assets/` or `resources/`)?
- Should we use a specific naming convention for the spell icons (e.g., `flash.png`, `smite.png`)?
