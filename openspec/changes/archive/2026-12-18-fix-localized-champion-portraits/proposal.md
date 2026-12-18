# Fix localized champion portraits

## Why

Champion portraits are resolved from the localized `championName` the live client reports. `ChampionImageService` looks that value up in a catalog built from `en_US/champion.json` and then normalizes it, so when League runs in a non-English locale neither step produces the Data Dragon asset key. The portrait request fails and the overlay keeps showing the letter placeholder even though the live payload already carries a locale-independent identifier, `rawChampionName` (for example `game_character_displayname_LeeSin`).

## What Changes

- Parse `rawChampionName` in `LiveClientDataParser.ParsePlayer` and carry the derived Data Dragon asset key on `PlayerState`, leaving `ChampionName` as the localized display name.
- Prefer that asset key when `ChampionImageService` builds the Data Dragon portrait URL, falling back to the existing catalog and normalization lookup when the raw name is absent or malformed.
- Pass the asset key through `EnemyRowView` to the overlay's portrait loader while keeping the localized name for the placeholder and diagnostics.
- Add parser, catalog, and presenter tests covering a localized `championName` paired with `rawChampionName` and the missing-raw-name fallback.

## Out of Scope

- Localizing Data Dragon data or display text.
- Changing spell or item icon resolution.
- Changing how the overlay behaves when a portrait still cannot be downloaded.

## Impact

- `src/LoLSummTracker.Core/LiveClient/LiveClientDataParser.cs`, `MatchModels.cs`: parse and store the derived asset key.
- `src/LoLSummTracker.Core/Images/ChampionCatalog.cs`: extract the asset key and prefer it in resolution.
- `src/LoLSummTracker.Core/Overlay/OverlayPresenter.cs`, `src/LoLSummTracker.App/Ui/OverlayWindow.cs`, `ChampionImageService.cs`: thread the key to the portrait request.
- `tests/LoLSummTracker.Core.Tests`: parser, catalog, and presenter coverage.
