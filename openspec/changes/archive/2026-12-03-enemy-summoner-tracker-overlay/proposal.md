# Proposal

## Why

Enemy summoner spell cooldowns are the most decision-dense timers in League of Legends, yet the feature that tracked them in popular overlays (Porofessor, Mobalytics) no longer exists, leaving players to count cooldowns in their head while laning. A stopwatch guesses 300 seconds; the actual value depends on the enemy's items and runes, which the game client already reports.

This change builds a personal-use Windows overlay that records enemy summoner spell usage from clicks and shows live, accurately adjusted remaining time over the game — information a player cannot reliably compute under pressure while trading.

The design deliberately stays inside Riot's game-integrity policy: every input is information the client already shows (champion, items, runes, summoner spells, game clock) read from the official local Live Client Data API. No memory reading, no process injection, no input synthesis into the game client.

> **Deliberately dropped:** an earlier version of this proposal promised a clipboard line of absolute up-times that teammates could paste into game chat. That is not achievable: the game's chat ignores clipboard paste entirely (Ctrl+V, Shift+Insert and Ctrl+Shift+V) and filters synthetic keystrokes, so no legal mechanism exists to deliver text from another process into the client. The `chat-compose` capability was removed rather than shipped as a broken promise. Measurements are recorded in `design.md`.

## What Changes

- New standalone Windows desktop application, distributed to the author only; no publishing, no Riot Developer Portal registration, no monetization surface.
- A borderless always-on-top overlay that renders over a windowed or borderless game window and never takes focus from the game.
- Clickable spell cells on the overlay: a click records a summoner spell usage event for one enemy and one spell; a second click after a debounce cancels it.
- A cooldown engine that derives effective cooldowns from base cooldown plus summoner spell haste read from the enemy's items and runes, anchored to the game clock, with mode coverage limited to modes whose cooldown data is known.
- Champion portraits loaded from Riot's Data Dragon and cached locally, with a placeholder when unavailable.
- Explicitly out of scope: any text delivery to the game client (the client blocks both paste and synthetic input), modes whose cooldowns this build cannot know (URF and Arena), team/ally tracking, statistics or post-game analysis, and any distribution to other players.

## Capabilities

### New Capabilities
- `overlay-tracking`: the overlay surface itself — window behavior over the game, focus preservation, per-region click hit-testing, clickable spell cells, portrait and timer rendering, and trigger/cancel semantics with debounce.
- `cooldown-engine`: ingestion of the local Live Client Data API, roster and enemy spell discovery, mode and map support decisions, summoner haste derivation from items and runes, base cooldown resolution, and the up-time arithmetic anchored to game time.

### Modified Capabilities

None. The project has no existing specs.

## Impact

- Greenfield repository: no application code, build system, or dependencies exist yet; this change introduces the first of each.
- Windows-only by nature: layered topmost windows and per-region hit testing are platform services with no cross-platform requirement.
- Runtime dependency on the official Live Client Data API at `https://127.0.0.1:2999/liveclientdata/` (self-signed certificate, available only during an active game). No Riot API key and no account data.
- One outbound dependency: Riot's Data Dragon for champion portraits, cached per patch and optional.
- Patch coupling: summoner spell base cooldowns change with game patches, so the engine carries a versioned table and must be reviewable as game data rather than behavior.
- Policy coupling: the product must show Riot's third-party disclaimer and must never read game memory or synthesize input into the game client, which constrains future feature requests as much as this one.
