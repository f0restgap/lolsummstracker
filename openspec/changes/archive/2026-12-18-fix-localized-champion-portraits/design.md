# Design: locale-independent champion portraits

## Context

The live client reports both a localized `championName` and a locale-independent `rawChampionName` shaped like `game_character_displayname_<asset key>`. `ChampionCatalog` maps English display names from Data Dragon's `champion.json` onto asset keys and falls back to `Normalize` for unknown names. Under a non-English locale both the catalog lookup and normalization miss, so `ChampionImageService.GetAsync` requests a URL such as `img/champion/李青.png` and gets a 404.

## Decision

### Derive the asset key in Core

Add `ChampionCatalog.AssetKeyFromRawChampionName` to strip the exact `game_character_displayname_` prefix and reject absent, unprefixed, or empty remainders. `LiveClientDataParser.ParsePlayer` runs it over `rawChampionName` and stores the result on a new `PlayerState.ChampionImageKey` init property. `ChampionName` stays untouched because it is the localized display text used by the placeholder and diagnostics.

### Prefer the key, fall back to existing resolution

`ChampionCatalog.ResolveImageKey(championName, imageKey = null)` returns `imageKey` when it is present and otherwise runs the existing catalog and normalization lookup. `ChampionImageService.GetAsync` accepts the optional key and caches by the derived key when available, so a localized name can never poison the cache with a failed lookup.

### Carry the key to the overlay

`EnemyRowView` gains a `ChampionImageKey` init property populated from the player state. `OverlayWindow.BuildPortrait` passes both the localized name and the key to `ChampionImageService.GetAsync`; the placeholder still uses the localized name's first letter.

## Risks / Trade-offs

- **Raw name format varies** → only an exact prefix with a non-empty remainder is accepted; anything else falls through to the existing catalog and normalization path.
- **Raw key does not exist in Data Dragon** → the CDN request fails and degrades to the letter placeholder exactly as before.
