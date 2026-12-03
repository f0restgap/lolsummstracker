# LoL Summ Tracker

A personal-use Windows overlay that tracks enemy **summoner spell cooldowns** and shows live,
accurately adjusted remaining time over the game — including summoner haste from the enemy's items
and, when you confirm it during the rune check, their runes.

## Requirements

- Windows 10/11
- .NET 11 SDK (`dotnet --version` should report 11.x)
- League of Legends running in **Borderless** or **Windowed** mode. Exclusive fullscreen paints above
  every other window; the app says so once per session.

## Build, run, test

```powershell
dotnet build
dotnet run --project src/LoLSummTracker.App
dotnet test
```

The application has no main window: it lives in the tray. The overlay appears by itself when a
Summoner's Rift match starts and disappears when the match ends.

## Using it

To try the overlay without starting a match (Practice Tool has no enemy champions by default), run it
against a fixed mock roster:

```powershell
dotnet run --project src/LoLSummTracker.App -- --mock
```

The tray icon and the About panel both say when mock data is in use. The mock overlay starts in the
rune-check phase, so you can mark a row and see the shortened timer without a real match.

| Action | How |
| --- | --- |
| Start a cooldown | Left-click the spell cell for that enemy and spell |
| Cancel a cooldown | Click the same cell again after the cancel debounce (default 1000 ms) |
| Switch time display | Click the clock in the overlay header; the choice persists across launches |
| Mark rune haste | Left-click the Cosmic Insight icon at the end of the enemy's row during the rune check |
| Correct a rune mark | Click the icon again while the rune check is still open |
| Finish the rune check | Click **DONE** in the overlay header; marks freeze and the overlay narrows |
| Reopen the rune check | Tray icon → **Rune check…**; the overlay widens back |
| Change settings | Tray icon → **Settings…** (debounce) |
| Inspect what the game reported | Tray icon → **Match data…** |
| Move the overlay | Drag the `≡` grip; the position persists |

> **There is no copy-to-chat, by design.** An earlier build composed a line of absolute up-times for
> teammates (`f mid 1634 . i bot 1520`). It was removed after measuring that the game cannot receive
> text from another process at all: Ctrl+V, Shift+Insert and Ctrl+Shift+V do nothing in the in-game
> chat (even for text copied from Notepad), and synthetic keystrokes are accepted by Windows but
> ignored by the game. The clipboard line and its capability were deleted rather than left
> half-working. Details are in `openspec/changes/enemy-summoner-tracker-overlay/design.md`.

Spell slots show the game's summoner spell icons. An idle slot is full-color with no time; a running
cooldown dims the icon and shows the time in a dark strip. Unsupported spells show `?`. If an icon
cannot be downloaded, the slot shows a neutral placeholder and tracking continues.

The clock in the overlay header switches every running cell between **remaining time** and
**up time** — the absolute game-clock moment when the spell becomes available. The choice is saved
in `%APPDATA%\LoLSummTracker\settings.json` and survives matches and restarts.

The game reports some spells under variant internal names (for example the upgraded Teleport and the
Smite upgrades). These are normalised onto the canonical spell, so they track like any other.

If a cell shows `?` and refuses to start, the game reported a spell this build does not know. That is
deliberate: no timer is shown rather than a wrong one. Add the spell to
`src/LoLSummTracker.Core/Game/BaseCooldownTable.cs` (and its family marker in
`SummonerSpellKeys` if it is a new variant).

## How cooldowns are calculated

```
effective = base / (1 + summonerHaste / 100)
```

| Source | Haste | How it is known |
| --- | --- | --- |
| Ionian Boots of Lucidity | +10 | Read exactly from the enemy's items |
| Cosmic Insight | +18 | **Marked by you** during the per-match rune check |

The game's local API exposes only the keystone and the two rune trees for other players — never
their minor runes — and no endpoint returns a computed summoner spell cooldown. Rune haste is
therefore never guessed. Every supported match starts a short **rune check** phase: press Tab,
compare each enemy's summoner spell cooldown with the base value, click the Cosmic Insight icon for
enemies whose cooldown is shorter, then click **DONE**. Completing the check freezes the marks for the
match and removes the rune-check column, so the overlay narrows to fit what remains. Use
Tray → **Rune check…** to reopen it; the controls return and the overlay widens back.

A forgotten mark, or pressing **DONE** too early, leaves that enemy on the base cooldown, so the
timer runs *late* by up to ~46 s on Flash. That is deliberate: a confirmed value beats a guess.

Tracking covers modes whose cooldowns this build actually knows. Modes are matched by the game mode
and map pair, not by assuming Summoner's Rift:

| Mode | Map | Tracked | Notes |
| --- | --- | --- | --- |
| `CLASSIC` | 11 | yes | Summoner's Rift: matchmade, **custom**, **tournament**, Co-op vs AI |
| `PRACTICETOOL` | 11 | yes | same values; the tool's own cooldown reset is invisible to us |
| `ARAM` | 12 | yes | adds Mark (80 s) and Clarity (240 s) |
| `URF` / `ARURF` | any | no | Riot does not publish the mode modifier, so timers would be ~5x wrong |
| `CHERRY` (Arena) | 30 | no | Flash is a per-round charge, not a cooldown |
| `ULTBOOK` | 11 | no | spell slots swap mid-game |

Modes without data are refused rather than guessed, and the reason is shown in **Match data…**.

## Patch-day upkeep

Two tables encode game data and are refreshed when Riot patches. Both are plain C# constants, one
file each:

1. `src/LoLSummTracker.Core/Game/BaseCooldownTable.cs` — base cooldowns. Compare against Riot's
   official Data Dragon file for the new patch:
   `https://ddragon.leagueoflegends.com/cdn/<version>/data/en_US/summoner.json`
   (`cooldownBurn` per spell, `CLASSIC` mode only). Update the values and `GameVersion`.
2. `src/LoLSummTracker.Core/Game/SummonerHasteRules.cs` — item ids, their haste values, and the
   standard rune-haste value. Check the item descriptions in
   `https://ddragon.leagueoflegends.com/cdn/<version>/data/en_US/item.json` and the Cosmic Insight
   text in `.../runesReforged.json`. If an upgraded or variant haste item appears under a new id,
   add it here or it will not be counted.

Then:

```powershell
dotnet test
```

A spell missing from the base table is reported as unsupported rather than guessed; add it when the
table is next updated.

## Data source and privacy

The only access to the game is `https://127.0.0.1:2999/liveclientdata/allgamedata` — the game
client's own local endpoint, available only during a match. TLS is validated by building a chain
anchored on Riot's published root certificate (`riotgames.pem`, embedded from
`https://static.developer.riotgames.com/docs/lol/riotgames.pem`), because the game serves a leaf that
Windows does not trust by default.

The one outbound request is to Riot's official Data Dragon for champion portraits and summoner spell
icons (`champion.json`, `img/champion/<key>.png`, and `img/spell/<key>.png`). Images are cached under
`%APPDATA%\LoLSummTracker\images` and are never fetched twice for the same patch. If a download
fails, the overlay shows a placeholder and keeps working offline. There are no accounts, no Riot API
keys and no telemetry.

## What this deliberately does not do

- Read game memory, inject into the game process, or hook input.
- Synthesise keystrokes or paste into the client. The client blocks both anyway; see the note above.
- Track ally or enemy ultimate cooldowns (prohibited by Riot's game-integrity policy).- Support maps or modes other than Summoner's Rift.
- Publish, monetise, or distribute the tool.

## Legal

LoL Summ Tracker isn't endorsed by Riot Games and doesn't reflect the views or opinions of Riot
Games or anyone officially involved in producing or managing Riot Games properties. Riot Games, and
all associated properties are trademarks or registered trademarks of Riot Games, Inc.
