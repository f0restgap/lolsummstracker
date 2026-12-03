# Proposal

## Why

Spell cells currently show one- or two-letter tokens (`F`, `TP`, `S`), which are slow to recognize during play and ambiguous out of context. The game already publishes authoritative summoner spell icons, so the overlay should show those instead. Separately, some players coordinate with teammates by absolute up-time ("Flash up at 18:42") while others think in remaining time ("Flash in 4:12"). Both are useful, and the choice should not require a rebuild or a code edit.

## What Changes

- Replace letter tokens in spell cells with the game's summoner spell icons, loaded from Data Dragon and cached on disk like champion portraits.
- Keep a running cell visibly unavailable: the icon is dimmed and the time appears in a dark strip over it.
- Keep idle cells as full-color icons with no time text, and keep unsupported spells as a `?` placeholder.
- Add an "icon unavailable" fallback of the same size with the spell name on hover, so a failed download never breaks tracking or resizes the overlay.
- Add a persisted display mode with two values: **Remaining** (default) and **Up time** (the absolute game-clock time when the spell becomes available).
- Add a compact clock toggle in the overlay header. Switching modes updates every running cell immediately and persists across matches and application launches.
- Keep click-to-start, debounced click-to-cancel, the rune-check controls, and all cooldown math unchanged.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `overlay-tracking`: spell cells render summoner spell icons with an unavailable state, an up-time display mode, a persisted header toggle, and defined fallbacks.

## Impact

- Core: `OverlayPresenter` (cell view carries the spell icon identity and the selected time value), `AppSettings` / `SettingsStore` (persisted display mode).
- App: `OverlayWindow` (icon rendering, dim/time strip, header clock toggle, layout), `AppController` (display-mode state and toggle entry point), the Data Dragon image service (summoner spell icon download and cache).
- Tests: presenter tests for icon identity, fallbacks, and both time modes; settings round-trip for the new value; Data Dragon URL test.
- Documentation: README spell-display and settings sections.
- Unchanged: cooldown arithmetic, base cooldown data, spell-key normalization, Live Client API usage, click/cancel behavior.
