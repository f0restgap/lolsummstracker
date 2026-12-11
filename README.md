# Gankable

An overlay for League of Legends that allows to manually track enemy summoner spell and item cooldowns and shows live,
accurately adjusted remaining time over the game — including summoner haste from the enemy's items,
confirmed runes, and Summoner's Rift role-quest rewards. It shows you who is vulnerable
while their summoner spells and defensive items are down to make better plays.

This overlay does not read any of game memory and is completely legal it terms of Riot rules because all of information used (enemy champions, their items and spells) is available in the game UI. Instead of using the overlay, player could press Tab, click on enemy summoner spell, then hover to know its current cooldown and add it to the time when the spell was used, then write up time in the chat. This is exactly what many skilled players have been doing for years. So the overlay simplifies arithmetic operations and provide convenient UI for manual activation of used enemy resource to track.

[Get latest published build](https://github.com/f0restgap/lolsummstracker/releases)
It's a standalone Windows executable - no installation needed. If you encounter any issues when running it - please [create an issue](https://github.com/f0restgap/lolsummstracker/issues) or just [report in chat](https://github.com/f0restgap/lolsummstracker/discussions).

## Limitations

Unfortunately, role quests are not tracked automatically at the moment. Overlay provides badges on enemy Top and Bot portraits to mark their role quest as completed manually. Other roles do not matter as their quests don't affect spell neither item cooldowns.

## Requirements

- Windows 10/11
- .NET 11 SDK (`dotnet --version` should report 11.x) to build from source; the published build needs no
  .NET install
- League of Legends running in **Borderless** or **Windowed** mode. Exclusive fullscreen paints above
  every other window; the app says so once per session.

## Build, run, test

```powershell
dotnet build
dotnet run --project src/LoLSummTracker.App
dotnet test
```

The built executable is `Gankable.exe`; the project folders and the
`%APPDATA%\LoLSummTracker` settings path keep their internal names for compatibility.

The application has no main window: it lives in the tray. The overlay appears by itself when a
Summoner's Rift match starts and disappears when the match ends.

## Release build

```powershell
dotnet publish src/LoLSummTracker.App -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeAllContentForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -p:PublishReadyToRun=true `
  -p:DebugType=none -p:SatelliteResourceLanguages=en `
  -o dist/Gankable-0.1.0-win-x64-single
```

This produces a single ~76 MB `Gankable.exe` that runs on a machine with no .NET installed. On first
launch it extracts the runtime to `%TEMP%\.net\Gankable` (about 165 MB); later launches reuse that
extraction and start in under a second.

`IncludeAllContentForSelfExtract` is required, not optional: WPF's `DirectWriteForwarder.dll` fails to
load from the in-memory single-file bundle, so a plain `PublishSingleFile` build crashes on startup with
`BadImageFormatException`. `dist/` is ignored by git.

GitHub Actions runs tests on pull requests and pushes to `master`, then publishes and uploads
`Gankable.exe` as a workflow artifact retained for 7 days. Pushing a `v*` tag reuses that artifact to
open a draft GitHub Release, which stays invisible until you publish it.

## Releasing

### Stable releases

```powershell
git tag -a v0.1.0 -m "Gankable 0.1.0"
git push origin master --follow-tags
```

The tag must match `<Version>` in `src/LoLSummTracker.App/LoLSummTracker.App.csproj`; the tag runs the
tests first, then drafts the release with the verified executable attached.

### Nightly builds

`.github/workflows/nightly.yml` runs once a day at 03:17 UTC and publishes a prerelease tagged
`nightly-<version>` from the tip of `master`. GitHub's scheduler is best-effort, so a run can start
hours after that time. The version takes the greater of the csproj `<Version>` and the highest
`nightly-<version>` tag, then increments the third part: with `<Version>` at `0.1.0` the first
nightly is `0.1.1`, then `0.1.2`, and so on. The computed version is passed to the build and never
committed to the csproj.

A night is skipped when the highest `nightly-<version>` tag already points at `master`'s tip and its
release carries `Gankable.exe`; the run summary names the tag and commit it matched. Push a change to
`master`, or run **Nightly build** from the Actions tab with `force` enabled, to get a new version.
Nightly tags never trigger the stable draft-release job, and nightlies stay prereleases.

## Using it

To try the overlay without starting a match (Practice Tool has no enemy champions by default), run it
against a fixed mock roster:

```powershell
dotnet run --project src/LoLSummTracker.App -- --mock
```

The tray icon and the About panel both say when mock data is in use. The mock overlay starts in the
rune-check phase, so you can mark a row and see the shortened timer without a real match. Its roster
also shows a Top enemy without Teleport (third spell cell), a Bot enemy with boots in the role-quest
slot, a Mid enemy holding Crimson Lucidity, a Support holding Teleport (portrait level badge), and
enemies holding Zhonya's Hourglass and Guardian Angel.

| Action | How |
| --- | --- |
| Start a cooldown | Left-click the spell cell for that enemy and spell |
| Start an item cooldown | Left-click the item cell beside the spell cells (Zhonya's, Guardian Angel) |
| Cancel a cooldown | Click the same cell again after the cancel debounce (default 1000 ms) |
| Switch time display | Click the clock in the overlay header; the choice persists across launches |
| Mark rune haste | Left-click the Cosmic Insight icon at the end of the enemy's row during the rune check |
| Correct a rune mark | Click the icon again while the rune check is still open |
| Finish the rune check | Click **DONE** in the overlay header; marks freeze and the overlay narrows |
| Reopen the rune check | Tray icon → **Rune check…**; the overlay widens back |
| Mark a role quest | Click the small badge on the enemy portrait (Top with Teleport, or Bot) |
| Change Teleport's level | Click the level badge on an enemy's portrait to raise the level used for Teleport; right-click lowers it, and the mouse wheel moves faster |
| Change settings | Tray icon → **Settings…** (debounce, start with Windows) |
| Inspect what the game reported | Tray icon → **Match data…** |
| Read the user guide | Tray icon → **Help…** |
| Move the overlay | Drag the `≡` grip; the position persists |

Gankable starts with Windows by default. It adds a per-user `Gankable` value under
`HKCU\Software\Microsoft\Windows\CurrentVersion\Run` that points at the running executable; because the
app lives in the tray, the launched instance idles until a supported match starts. Clear **Start Gankable
with Windows** in **Settings…** to remove the entry. The value is reconciled on every launch, so moving
the executable repairs the stored path, and a locked-down registry never blocks startup. Only one
instance runs per Windows session: launching a second copy exits immediately, so autostart plus a
manual double-click does not produce two tray icons or two pollers.

> **There is no copy-to-chat, by design.** An earlier build composed a line of absolute up-times for
> teammates (`f mid 1634 . i bot 1520`). It was removed after measuring that the game cannot receive
> text from another process at all: Ctrl+V, Shift+Insert and Ctrl+Shift+V do nothing in the in-game
> chat (even for text copied from Notepad), and synthetic keystrokes are accepted by Windows but
> ignored by the game. The clipboard line and its capability were deleted rather than left
> half-working. Details are in `openspec/changes/enemy-summoner-tracker-overlay/design.md`.

Spell slots show the game's summoner spell icons. An idle slot is full-color with no time; a running
cooldown dims the icon and shows the time in a dark strip. Unsupported spells show `?`. If an icon
cannot be downloaded, the slot shows a neutral placeholder and tracking continues. A Top enemy who
did not take Teleport gets a third cell for the Top quest's bonus Unleashed Teleport, drawn with item
icon 1220. That row's three cells are slightly narrower, so they occupy the same width as every
other row's two cells and no empty spell column is left behind.

Tracked items get cells between the spell cells and the rune control. Zhonya's Hourglass (3157) and
Guardian Angel (3026) appear when an enemy owns one, using the same idle/running/placeholder behavior
as spells. Item slots are shared by column, not reserved per item: the overlay keeps as many columns
as the most tracked items any one enemy has held at once, usually one, so an enemy holding Zhonya's
and another holding Guardian Angel use the same column. An enemy that does hold both gets two slots.
The game never reports item cooldowns or activation, so a click starts the timer; Guardian Angel
stays idle on purchase and should be clicked after it procs. Selling the item removes its timer and
leaves the slot blank for the rest of the match so the overlay does not resize on every purchase or
sale. If a new slot would push the overlay past the screen edge, it is re-clamped into the work area.

Role-quest badges are small icons on the portrait: the Top reward icon (1221) for a Top enemy holding
Teleport, and the Bot reward icon (1207) for a Bot enemy. They are dim when the quest is open and lit
when complete. A badge reported by the game is read-only; otherwise click it to toggle the mark. The
overlay deliberately has no tooltips anywhere.

The small number in the bottom-left corner of a portrait is the level Teleport's cooldown uses. It
appears only for enemies who hold Teleport, because the quest's free Teleport is a flat 390 s and does
not scale with level. Left-click it to raise the level, right-click to lower it (the mouse wheel does
the same), within 1–20. Do that when the game does not report a level (the badge shows `?`) or when
the reported level is wrong; a running Teleport is recalculated from its original start, and the
manual level lasts for that match only.

Items, spell slots, and levels are re-read on every poll, so a purchase, a spell swap, or a level-up
shows up on the overlay within about a second without restarting the app. A match whose roster is not
published yet keeps the overlay hidden instead of showing an empty panel.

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

The Top quest's reward replaces the Unleashed Teleport's base cooldown with one 30 seconds shorter, so
summoner haste applies to the upgraded value:

```
effective = (unleashedBase - 30) / (1 + haste / 100)     while the Top quest is complete
```

That applies only to an Unleashed Teleport — one cast at or after 10:00. The basic 300-second Teleport
before 10:00 is never shortened by it.

| Source | Haste | How it is known |
| --- | --- | --- |
| Ionian Boots of Lucidity (3158) | +10 | Read exactly from the enemy's items |
| Crimson Lucidity (3171) | +20 | Read exactly from the enemy's items; Mid quest upgrade |
| Bot role-slot boots | +10 or +20 | Read from the role-quest slot, or the last haste boots seen |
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

### Item cooldowns

Item cooldowns use item haste, not summoner spell haste or ability haste:

```
effective = base / (1 + itemHaste / 100)
```

| Item | Base cooldown | Notes |
| --- | --- | --- |
| Zhonya's Hourglass (3157) | 120 s | Click after the stasis |
| Guardian Angel (3026) | 300 s | Click after it procs, not on purchase |

Cosmic Insight is the only item-haste source this build tracks: **+10** item haste, applied whenever the
enemy is marked during the rune check. It also supplies its separate **+18** summoner spell haste.
Other minor-rune item haste cannot be read from the API and is not guessed, so an unmarked enemy's
item timers can run long rather than short. Marking or unmarking during a running item cooldown
recalculates that timer from its original start.

The game reports item ownership but never an item cooldown or activation, so every item timer is
started by a click. An item cell exists only while the enemy owns the item; selling it discards the
timer. The reserved slots last for the rest of the match, and a row without an item leaves them
blank so the rune control stays aligned. Slot count is the most tracked items one enemy has held at
once, so items that are never held together share one column.

### Role quests

Summoner's Rift role quests change enemy summoner cooldowns in three ways:

- **Top.** An enemy who did not take Teleport gets a third spell cell for the bonus Unleashed
  Teleport: a flat 390 s base that does not scale with level, reduced by summoner haste. An enemy who
  did take Teleport gets a portrait badge; marking it complete takes 30 s off the **Unleashed**
  Teleport's base cooldown, before haste (the basic 300 s Teleport before 10:00 is unaffected).
- **Mid.** Crimson Lucidity (item 3171) grants **+20** summoner haste. It is read from the enemy's
  items like any other item.
- **Bot.** The quest moves boots into a role-quest slot. Boots reported there are counted
  automatically. When the slot is not exposed, mark the Bot quest with the portrait badge after
  checking the enemy's boots; the last haste boots seen for that enemy are counted. The same
  fallback covers a reported Bot reward whose boots are hidden.

The live client does not document a role-quest slot, and some payloads do not contain one, so the
badge is always available as the manual fallback. When the game does report a reward, the badge is
lit and read-only. Role-quest marks and remembered boots belong to the current match and are never
persisted. Role quests apply only to `CLASSIC` on Summoner's Rift with assigned positions.

Teleport itself evolves: a flat 300 s before 10:00 for every role, then Unleashed Teleport's cooldown
of 330 s at level 1, falling by 10 s per level to 240 s at level 10 and above. The Top reward upgrades
only that Unleashed form to 300 s down to 210 s; the basic 300 s Teleport and the quest's flat 390 s
free Teleport are unaffected by it. The level comes from the game, and the portrait badge lets you
correct it when the game reports none. A Teleport already running when the clock reaches 10:00 is
capped at the new Unleashed cooldown without being restarted. Changing a role-quest mark or the manual
level recomputes a running Unleashed Teleport from its original start, the same way a rune mark does.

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

Several tables and rules encode game data and are refreshed when Riot patches. They are plain C#
constants, one file each:

1. `src/LoLSummTracker.Core/Game/BaseCooldownTable.cs` — base cooldowns. Compare against Riot's
   official Data Dragon file for the new patch:
   `https://ddragon.leagueoflegends.com/cdn/<version>/data/en_US/summoner.json`
   (`cooldownBurn` per spell, `CLASSIC` mode only). Update the values and `GameVersion`.
2. `src/LoLSummTracker.Core/Game/SummonerHasteRules.cs` — item ids, their haste values, and the
   standard rune-haste value. Check the item descriptions in
   `https://ddragon.leagueoflegends.com/cdn/<version>/data/en_US/item.json` and the Cosmic Insight
   text in `.../runesReforged.json`. If an upgraded or variant haste item appears under a new id,
   add it here or it will not be counted.
3. `src/LoLSummTracker.Core/Game/TrackedItemTable.cs` — tracked item ids and their base cooldowns.
   Use `effect.Effect3Amount` from the Data Dragon `item.json` entry (Zhonya's 120 s, Guardian Angel
   300 s at the recorded patch).
4. `src/LoLSummTracker.Core/Game/ItemHasteRules.cs` — item-haste values separate from summoner
   spell haste; Cosmic Insight currently supplies +10 item haste.
5. `src/LoLSummTracker.Core/Game/TeleportCooldownRules.cs` — Teleport's 10:00 transformation,
   the Unleashed level curve, and the Top quest reduction.
6. `src/LoLSummTracker.Core/Game/RoleQuestRules.cs` — the role-quest item ids, the bonus Teleport
   base and icon ids, and which boots count as haste boots. Check the role-quest item descriptions
   when Riot renumbers a reward.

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

The one outbound request is to Riot's official Data Dragon for champion portraits, summoner spell
icons, and role-quest item icons (`champion.json`, `img/champion/<key>.png`,
`img/spell/<key>.png`, and `img/item/<id>.png`). Images are cached under
`%APPDATA%\LoLSummTracker\images` and are never fetched twice for the same patch. If a download
fails, the overlay shows a placeholder and keeps working offline. There are no accounts, no Riot API
keys and no telemetry.

## What this deliberately does not do

- Read game memory, inject into the game process, or hook input.
- Read enemy item cooldowns or activation; item timers are click-started like summoner spells.
- Synthesise keystrokes or paste into the client. The client blocks both anyway; see the note above.
- Track ally or enemy ultimate cooldowns (prohibited by Riot's game-integrity policy).- Support maps or modes other than Summoner's Rift.
- Sell, monetise, or promote the tool. Releases are published on this repository only, as a personal
  build for people who ask for it; the Riot disclaimer below still applies.

## Legal

Gankable isn't endorsed by Riot Games and doesn't reflect the views or opinions of Riot Games or
anyone officially involved in producing or managing Riot Games properties. Riot Games, and all
associated properties are trademarks or registered trademarks of Riot Games, Inc.
