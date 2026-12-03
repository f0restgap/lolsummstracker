# Tasks

## 1. Display model and presenter

- [x] 1.1 Replace `CellView.Token` with `CellView.SpellKey`, add a `showUpTimes` argument to `OverlayPresenter.Build`, and generalize the time formatter to `FormatClock` so it serves both remaining time and absolute `UpAtGameTime`. Remove `SummonerSpells.Token` and update the tests that only asserted tokens. Verify `dotnet build` succeeds and no `SummonerSpells.Token` reference remains.
- [x] 1.2 Extend `OverlayPresenterTests` with idle, running-remaining, running-up-time, and unsupported cells, asserting the canonical spell key, the null key for unsupported spells, both time texts, and `CellState`. Verify `dotnet test --filter "FullyQualifiedName~OverlayPresenterTests"` passes.

## 2. Persisted display setting and controller

- [x] 2.1 Add `bool ShowUpTimes` (default `false`) to `AppSettings`, copy it in `Normalize`, and add `AppController.ShowUpTimes` plus `ToggleTimeDisplay()` that flips the value, saves it, and raises state change. Verify `dotnet build` succeeds and settings tests cover the default and round-trip.
- [x] 2.2 Extend `SettingsStoreTests` with a default-false case, a save/load round-trip for `ShowUpTimes = true`, and a partial-file case. Verify `dotnet test --filter "FullyQualifiedName~SettingsStoreTests"` passes.

## 3. Summoner spell icon loading

- [x] 3.1 Add `DataDragonUrls.SpellIcon(version, spellKey)`, generalize the image service loader to accept a cache group/key/URL, and add `GetSpellIconAsync(spellKey)` using a `spells` cache group and namespaced memory key. Verify `dotnet build` succeeds and the existing champion image path still compiles unchanged.
- [x] 3.2 Extend the Data Dragon URL test with the spell icon URL for `SummonerFlash`. Verify `dotnet test --filter "FullyQualifiedName~ChampionCatalogTests"` passes.

## 4. Overlay rendering, header toggle, and docs

- [x] 4.1 Rework the spell cell in `OverlayWindow` to a 40×40 icon cell with per-cell spell-key tracking, an async icon load that verifies the key before applying, a neutral placeholder on failure, a `?` for unsupported spells, a dimmed icon while running, and a bottom time strip. Verify with `dotnet run --project src/LoLSummTracker.App -- --mock` that icons or placeholders appear, a started cooldown dims the icon and shows the strip, and the overlay does not resize while timers tick.
- [x] 4.2 Add the header clock toggle wired to `AppController.ToggleTimeDisplay`, place it beside Done, and give it active/inactive visuals. Verify with `--mock` that switching modes changes running cells immediately, the choice appears in `%APPDATA%\LoLSummTracker\settings.json`, and the overlay position and size do not change.
- [x] 4.3 Update the README usage table and cooldown-display section for spell icons, the unavailable appearance, and the remaining/up-time toggle. Verify the README matches the implemented controls and wording.
- [x] 4.4 Remove every overlay hover tooltip and the `SUMMONERS` caption, then shrink the panel to the row width. Verify no `ToolTip` remains in `OverlayWindow`, the mock overlay runs, and the full test suite passes.
- [x] 4.5 Remove the fixed panel width, collapse every rune control and Done after completion, and let the window auto-size. Verify the overlay is 150 px wide during the check, 130 px after Done, and 150 px again after reopening from the tray.

## 5. Integration verification

- [x] 5.1 Run `dotnet build` and the full `dotnet test` suite, then exercise the mock overlay through idle → running → remaining/up-time switch → restart and confirm icon/placeholder, dim state, time text, and persisted mode. Verify both commands exit zero and the mock flow matches the specs.

## Workflow follow-up

- Archive the change after review, then re-read the archived `overlay-tracking` spec for the icon and display-mode requirements.
