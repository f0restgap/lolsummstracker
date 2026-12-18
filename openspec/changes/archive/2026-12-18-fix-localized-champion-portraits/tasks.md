# Tasks

## 1. OpenSpec change

- [x] 1.1 Write the proposal, design, and `overlay-tracking` delta spec for locale-independent champion portraits.

## 2. Core parsing and resolution

- [x] 2.1 Add `ChampionCatalog.AssetKeyFromRawChampionName` and let `ChampionCatalog.ResolveImageKey` prefer an explicit asset key before the existing catalog and normalization lookup.
- [x] 2.2 Parse `rawChampionName` in `LiveClientDataParser.ParsePlayer` and carry the derived key on `PlayerState.ChampionImageKey`.

## 3. Overlay wiring

- [x] 3.1 Expose `ChampionImageKey` on `EnemyRowView` and populate it from `PlayerState`.
- [x] 3.2 Accept the optional asset key in `ChampionImageService.GetAsync` and pass it from `OverlayWindow` when loading a portrait.

## 4. Tests

- [x] 4.1 Add parser tests for a localized `championName` paired with `rawChampionName` and for the missing-raw-name fallback.
- [x] 4.2 Add catalog tests for raw-name extraction, explicit asset-key preference, and localized-name fallback.
- [x] 4.3 Add a presenter test that propagates the champion image key onto the row view.

## 5. Verification

- [x] 5.1 Run `dotnet test` for Core and `dotnet build -p:EnableWindowsTargeting=true` for the solution.

## Workflow follow-up

- [x] 6.1 Archive the completed change and sync the delta spec into `openspec/specs/overlay-tracking/spec.md`.
