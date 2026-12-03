# Design

## Context

See `proposal.md` for motivation and `specs/overlay-tracking/spec.md` for the behavior contract.

Relevant current state:

- `OverlayPresenter.BuildCell` turns a canonical spell key into a short token via `SummonerSpells.Token`, then returns `CellView(Token, TimeText, State)`.
- `SpellUsage` already stores `StartedAtGameTime`, `DurationSeconds` and exposes `UpAtGameTime`; no engine change is needed to show an absolute up time.
- `OverlayWindow` renders each spell cell as a 40×36 `Border` holding two `TextBlock`s (token and time). `ApplyCell` updates those texts and toggles the red running background.
- `ChampionImageService` already resolves the current Data Dragon version, downloads images, and caches them per patch under `%APPDATA%\LoLSummTracker\images`; its loader is currently champion-specific.
- `AppSettings` / `SettingsStore` serialize a small object with `System.Text.Json`; unknown or missing properties fall back to defaults.
- All canonical summoner spell keys (`SummonerFlash`, `SummonerTeleport`, `SummonerDot`, …) have matching Data Dragon icons at `img/spell/<key>.png`.

## Goals / Non-Goals

**Goals:**

- Make spell slots recognizable at a glance with the game's own icons.
- Preserve a clear unavailable state while a cooldown runs.
- Let the user switch between remaining time and absolute up time from the overlay, with the choice remembered.
- Keep the footprint stable against timers, icon loads, and display-mode changes, while letting the width follow the rune-check phase.
- Show no hover tooltips anywhere in the overlay.

**Non-Goals:**

- Changing cooldown math, base cooldown data, or spell-key normalization.
- Reintroducing chat/copy-to-chat.
- Adding per-spell display preferences or per-cell mode overrides.
- Changing the rune-check phase or its controls.

## Decisions

### `CellView` carries the canonical spell key and the prepared time text

`CellView` becomes `CellView(string? SpellKey, string TimeText, CellState State)`. `OverlayPresenter.Build` gains a `bool showUpTimes` parameter. `TimeText` is computed there:

- Idle or unsupported: empty.
- Running, remaining mode: `FormatClock(usage.RemainingSeconds(gameTime))`.
- Running, up-time mode: `FormatClock(usage.UpAtGameTime)`.

`FormatRemaining` is generalized into `FormatClock`, which keeps the existing ceil-to-whole-seconds `M:SS` output. Keeping the value selection in the presenter makes both modes testable without a window.

### The letter-token API is removed

`SummonerSpells.Token` and its dictionary are deleted; the display no longer has a use for chat tokens, and leaving them would invite a second, ambiguous rendering path. Tests that only asserted token presence are updated to assert the canonical spell key or base-cooldown coverage instead. `SummonerSpellKeys` and canonical keys are unchanged.

### Spell icons reuse `ChampionImageService`

The image service gains `GetSpellIconAsync(spellKey)` and a generic loader that takes a cache group, cache key, and URL. Champion portraits keep the `champions` cache group and `ChampionSquare` URL; spell icons use `spells` plus a new `DataDragonUrls.SpellIcon(version, spellKey)` returning `.../img/spell/<spellKey>.png`. Both share the existing version resolution, disk cache, memory cache, and failure behavior.

Rationale: the host, versioning, cache layout, and offline fallback already exist; a second service would duplicate all of it. The cache key is namespaced (`spell:<key>` in memory, `spells/<version>/<key>.png` on disk) so a champion and a spell can never collide.

Alternative considered: embedding all eleven spell icons like the Cosmic Insight asset. Rejected because spell icons are patch-dependent and already available from the same Data Dragon host used for portraits; runtime loading keeps the repository free of a growing image set.

### All overlay hover tooltips are removed

Every `ToolTip` on the overlay is removed: the drag grip, champion portraits, spell cells, the rune control, Done, and the clock. State is conveyed by the icon's full/dim appearance, the red time strip, the clock's active background, and done's visibility. The README carries the workflow explanation that a tooltip used to provide.

Alternative considered: keep the portrait/spell-name tooltips for failed downloads. Rejected because the requirement is no tooltips at all; a neutral placeholder is sufficient and tracking remains unaffected.

### Each cell keeps its own icon visual state

A cell's visual record holds the `Border`, the `Image`, a placeholder, the time `TextBlock`, and the spell key currently displayed. `ApplyCell` compares the requested key with that record and only starts an icon load when the key changes, so the 250 ms render tick does not re-trigger downloads. When a load completes, the key is checked again before assigning the image, so a spell-slot swap mid-match cannot show a stale icon.

The icon sits in a 40×40 cell and fills its content area. A 12–13 px bottom strip, collapsed when idle, shows the time over a dark red translucent background. While running the icon opacity drops to about 0.4; idle icons are full opacity. Unsupported spells show `?` and never request an icon. No tooltip is attached; a failed download leaves the neutral placeholder.

Rationale: async image loading and spell-slot changes are the two ways a naive implementation flickers or shows the wrong icon. Per-cell key tracking handles both without engine changes.

### The header gains a vector clock toggle; the choice lives in settings

`AppSettings` gains `bool ShowUpTimes` (default `false`), copied by `Normalize` and round-tripped by the existing serializer. `AppController` exposes `ShowUpTimes` and `ToggleTimeDisplay()`, which flips the setting, saves it, and raises state change. `OverlayWindow` passes the value into `OverlayPresenter.Build`.

The toggle is a small clock drawn with shapes (circle plus two hands), docked right in the header next to **DONE**; using shapes avoids font/Unicode dependencies. Its active background is the up-time mode; no tooltip is attached. It carries the existing `interactive` tag, so `WM_NCHITTEST` already routes clicks without a new branch.

The `SUMMONERS` caption is removed, so the header becomes a docked grip on the left and Done plus clock on the right with `LastChildFill = false`. The outer panel no longer has a fixed width: the window keeps `SizeToContent = WidthAndHeight`, and the widest row determines the width.

### The width follows the rune-check phase

During the check the row includes the 18 px rune control plus its 2 px margin, so the panel is 150 px wide. Completing the phase collapses every rune control (no static replacement indicator) and hides Done; the row narrows by 20 px and the panel becomes 130 px. Reopening from the tray makes the controls and Done visible again, and `SizeToContent` grows the panel back to 150 px. Timer updates, icon loads, and display-mode switches do not change the width.

Rationale: the user's requirement is that the retired rune-check column must not leave empty space on the right. Letting WPF measure the content is simpler and less error-prone than switching between two hardcoded widths, and it automatically matches the row's real margins.

Alternative considered: keep a fixed width and change a constant when the phase completes. Rejected because it duplicates layout arithmetic and can drift from the actual row content.

Alternative considered: a checkbox in the Settings window. Rejected because switching during a match would require opening the tray; the header control is the whole point of a quick toggle. The persisted setting keeps the choice across launches.

## Risks / Trade-offs

- **Icon downloads fail or the user is offline.** → The slot shows a neutral placeholder; tracking and time display continue. Cached icons survive restarts.
- **Dimming reduces icon recognizability.** → Keep the icon at ~0.4 opacity rather than hiding it, and show the time in a high-contrast strip so unavailability remains obvious.
- **A spell-slot swap mid-match races an in-flight icon download.** → Verify the cell's current key before applying each loaded image; the memory cache makes the replacement load cheap.
- **Up time can be mistaken for remaining time.** → The header clock's active background shows the mode; with no tooltip, the README explains the two readouts.
- **The window resizes when the rune check completes or reopens.** → Width changes by exactly the rune-control column (150 ↔ 130 px) while height and the persisted top-left position stay fixed; the right edge moves, which is the requested behavior.
- **Removing the token API touches tests.** → Update only the assertions that referenced display tokens; no production behavior outside the display changes.

## Migration Plan

No data migration. `ShowUpTimes` is absent from existing settings files and defaults to `false`, so existing users keep the current remaining-time behavior until they toggle it. Rollback is a code revert; the extra JSON property is ignored by older builds.
