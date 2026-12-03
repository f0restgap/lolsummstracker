# Design

## Context

The repository contains no application code; this change creates the first one. The only hard external interfaces are the game's local Live Client Data API (`https://127.0.0.1:2999/liveclientdata/`, self-signed certificate, available only during a live match) and Windows itself (layered windows and per-region hit testing). Everything else — cooldown tables and timers — is local logic over a small amount of state.

The constraint driving most decisions here is that the overlay must be clickable *and* must not take focus from the game.

## Goals / Non-Goals

**Goals:**

- A single always-on-top window that is clickable only where the spell cells are, and that never becomes the active window.
- One authoritative time model: an up-time on the game clock, with remaining time derived from it.
- Cooldowns that are right because they use the enemy's actual items and runes, not a hardcoded 300 seconds.
- A codebase small enough that the data tables and formatting rules can be reviewed at a glance.

**Non-Goals:**

- Any input synthesis into the game client, and any attempt to deliver text into the game (see below).
- Overlay rendering over exclusive fullscreen; borderless is the supported mode.
- Other maps or modes, ally tracking, post-game statistics, or distribution packaging.
- Any cloud service, account, or persistent match history.

## Decisions

### Windows desktop stack: C# on .NET with WPF

The work is dominated by Windows UI plumbing, not by algorithms: layered topmost windows, `WM_NCHITTEST`, tray, HTTPS with a self-signed certificate, JSON. C# provides all of it in the base libraries, so the application stays in one project with no third-party runtime.

*Alternatives considered:* C++ with Qt (the author's stronger language, but requires Qt deployment and more interop for the overlay behavior); Rust with a GUI crate (best runtime properties, slowest iteration for dialog and DPI work); Python with PySide6 (fastest prototyping, weakest packaging and window-behavior story). Any of them can satisfy the specs; the decision is reversible at low cost because the cooldown logic is a pure function.

### Overlay window: `NOACTIVATE` + hit-test transparency, not click-through

`WS_EX_TRANSPARENT` (whole-window click-through) is rejected — the spell cells must be clickable, which is the whole interaction model. Instead the window is:

```
 extended styles   WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE
                   (+ WS_EX_LAYERED for per-pixel alpha)
 message handling  WM_MOUSEACTIVATE -> MA_NOACTIVATE   (never steal activation)
                   WM_NCHITTEST     -> HTTRANSPARENT over empty chrome,
                                       HTCLIENT over a spell cell or control,
                                       HTCAPTION over the drag grip
```

The consequence is deliberate and worth stating: a click on a cell is a click the game does not receive. Cells are therefore small, static, and placed in the least-used region of the HUD (top-right), with the drag grip kept separate from cells.

Each row is a 28 px champion portrait plus two 40x36 spell cells; the portrait's tooltip carries the champion name. The overlay has no status line: it is only visible during a match, so waiting and unsupported states were never reachable UI, and a bottom text area only added height.

### Portraits come from Data Dragon and are cached on disk

Champion art is not in the local game API. Assets come from Riot's Data Dragon (`champion.json` for the display-name-to-asset-key map, then `img/champion/<key>.png`), downloaded lazily, cached per patch under `%APPDATA%`, and never re-fetched once present. This is the only outbound request the application makes, and it is optional: if the network or cache is unavailable, rows fall back to a lettered placeholder of identical size so the layout never shifts.


*Alternatives considered:* a fully click-through overlay with no clickable regions (simpler, but the chosen interaction is the mouse); an interactive mode toggled by a hotkey (avoids stray clicks but adds a mode the user has to remember).

### Exclusive fullscreen: one-time notice, never a runtime probe

Exclusive fullscreen draws above every topmost window, so the overlay is not visible in that mode. A runtime probe was tried and removed: `WindowFromPoint` ignores layered windows, so it always reported the window *behind* the overlay and produced a warning while the overlay was plainly on screen. Worse, the warning text changed the window size under `SizeToContent`, which moved the probe point and made the warning oscillate.

The application therefore states the borderless requirement once per session and keeps its layout fixed. Status text always occupies a reserved footprint, so no message can resize the overlay.


### Interaction: click-to-trigger with a debounced second click to cancel

State per spell slot is `idle -> running -> idle`, with the cancel edge gated on elapsed time since the trigger:

```
 click (idle)                 -> running, started = gameTime
 click (running, < debounce)  -> ignored
 click (running, >= debounce) -> idle, usage removed
 gameTime >= up_at            -> idle, usage removed
```

The debounce (default 1000 ms, configurable) exists because the click that starts a cooldown is followed, in real play, by the click that resumes the game — the pair must not read as a cancellation. Clicking the *other* cell of the same enemy is always immediate, which covers the "wrong spell" correction.

*Alternative considered:* a dedicated undo control or hotkey (safer semantics, but adds a second target to hit); a long-press cancel (undiscoverable, and the game owns the mouse button timing).

### Time model: absolute up-time as the only stored value

Each usage stores `startedAtGameTime` and `upAt = startedAtGameTime + effectiveCooldown`. Nothing stores "remaining"; remaining is derived per frame as `max(0, upAt - currentGameTime)`.

```
 action        derived from
 ------------  ---------------------------------------------
 overlay tick  up_at - gameTime        (recomputed ~4 Hz)
 store         startedAtGameTime       (single source)
```

`gameTime` comes from the API's match statistics, so pausing the game, alt-tabbing, or a stalled poll does not skew the result. If the clock moves backwards (API restart, match reload), usages whose `startedAtGameTime` exceeds the new clock are re-anchored to the current clock rather than left in the future.

*Alternative considered:* a host-side stopwatch per usage (simpler, but drifts whenever the game pauses or the process is suspended).

### Player identity comes from the player, never from the champion

Tracking key precedence is Riot ID, then summoner name, then team-and-champion, with a numeric suffix if even that collides.

Champion name is **not** a unique key. A custom game fielded two Corkis on one team, which produced the key `ORDER:Corki` twice, made `ToDictionary` throw inside a UI timer tick, and killed the process — an assumption that had been written down as a comment as if it were a fact. Two consequences are now permanent:

- The parser assigns a unique key per player and only falls back to `Team:Champion` when the game reports no names.
- `CooldownEngine.Reconcile` indexes by assignment rather than `ToDictionary`, so a duplicate key can never throw from a timer path again.

### Data ingestion: one polling loop over `allgamedata`

A single poll of `/liveclientdata/allgamedata` every ~1 s supplies roster, teams, items, runes, spells, and game clock in one response. The API has no push channel, so polling is the only option; one endpoint keeps the state update atomic.

```
 policy            value
 ---------------   ------------------------------------------------
 interval          ~1 s, fixed, single in-flight request
 TLS               validate against Riot's published root certificate
                   (riotgames.pem), scoped to 127.0.0.1:2999
 failure           no exception surface; "no match" state
 timeout           short (<= 2 s), next tick retries
```

Spell identity is taken from `rawDisplayName` (`GeneratedTip_SummonerSpell_SummonerFlash_DisplayName` -> `SummonerFlash`) because `displayName` is localized and no numeric id is provided.

A live match showed the game does **not** always emit canonical keys: it reported `S12_SummonerTeleportUpgrade` and `SummonerSmiteAvatarOffensive`. Resolution therefore tries exact canonical keys first and then falls back to spell-family matching (`*Teleport*`, `*Smite*`, `*Flash*`, ...). Without that fallback the two most common summoner spells resolve to nothing and are silently untrackable.


The client is an interface behind a fake in tests; no test touches the network. The parsing fixture is Riot's own published sample (`static.developer.riotgames.com/docs/lol/liveclientdata_sample.json`), with hand-authored variants for cases the sample does not cover (full five-enemy roster, item sets, spectator payload).


### Haste and base cooldowns: two small data tables

Effective cooldown is `ceil(base / (1 + haste/100))`, where `haste` is the sum of summoner-spell-haste grants. Ability haste is explicitly *not* included — it does not affect summoner spells.

Base cooldowns come from Riot's Data Dragon `summoner.json` for the current patch (verified against 16.23.1: Barrier 180, Cleanse 240, Exhaust 240, Flash 300, Ghost 240, Heal 240, Ignite 180, Smite 15, Teleport 300, plus Howling Abyss's Mark 80 and Clarity 240).

Support is decided by a mode and map pair, never by assuming Summoner's Rift:

```
 mode            map  verdict      basis
 --------------  ---  -----------  -------------------------------------------------
 CLASSIC         11   supported    table matches; covers custom, tournament, Co-op vs AI
 PRACTICETOOL    11   supported    same values as Classic
 ARAM            12   supported    same values + Mark 80s + Clarity 240s
 URF / ARURF     11+  rejected     mode modifier is unpublished; values would be ~5x wrong
 CHERRY (Arena)  30   rejected     Flash is a per-round charge, not a cooldown
 ULTBOOK         11   rejected     slots swap mid-game, so spell identity is unstable
```

The gate lives in one place and its rejection reason is user-visible, because "why is my mode not tracked" is otherwise indistinguishable from a bug. The earlier hardcoded `map == 11 && mode == CLASSIC` check conflated "Summoner's Rift" with "the only mode I have data for", and excluded ARAM and Practice Tool for no reason.

Haste sources, and how much of each is actually observable:

```
 source                     value   observable for enemies?   how
 -------------------------  -----   -----------------------   ---------------------------
 Ionian Boots of Lucidity    +10    yes, exact                playeritems itemID
 Cosmic Insight              +18    no, inferred              rune tree 8300 present
```

The official Live Client Data API exposes `runes { keystone, primaryRuneTree, secondaryRuneTree }` for enemies — never their minor runes (`generalRunes` exists only under `activePlayer.fullRunes`). There is likewise no endpoint returning a computed summoner spell cooldown for another player, so the number shown by hovering the spell on the scoreboard cannot be read.

Chosen behavior (deliberate, approved approximation): apply +18 whenever either rune tree is Inspiration. This can overstate haste for players who took a different Inspiration minor, which makes the shown timer *early* rather than late — a conservative error for a tool whose purpose is to avoid being caught out.

Both tables are revised with the game's patch cycle. A spell missing from the base table is reported as unsupported rather than defaulted, because a wrong timer is worse than no timer.

*Alternatives considered:* items-only (never overstates haste, but runs up to 46 s late against the common Inspiration build); a per-enemy manual "Inspiration" toggle (exact, but adds an interaction the specs do not define).

### Local API access: pin Riot's root certificate as a chain anchor

The game client serves HTTPS with a leaf certificate (`CN=rclient`) **signed by** Riot's "LoL Game Engineering Certificate Authority", which is not installed in the Windows trust store. Windows therefore reports `RemoteCertificateChainErrors` / `PartialChain` and hands back a single-element chain.

Riot publishes that CA at `https://static.developer.riotgames.com/docs/lol/riotgames.pem`, so the client builds a chain with `X509ChainTrustMode.CustomRootTrust` using the published certificate as the only anchor. This validates the leaf's signature without disabling validation, and still rejects unrelated certificates.

Thumbprint comparison against the pinned certificate does **not** work and must not be reintroduced: the served leaf is not the root, so equality always fails and every connection is refused. This was a real defect caught only by running against a live game.



### No chat delivery: measured dead end

An earlier iteration shipped a compose action that copied a line of absolute up-times for teammates to
paste into chat. It was removed after measurement, and this is recorded so it is not rebuilt:

`
 clipboard copy               works  (UnicodeText + Text, flushed)
 Ctrl+V in game chat          blocked
 Shift+Insert / Ctrl+Shift+V  blocked
 text copied in Notepad       blocked in game chat too  -> not our clipboard
 SendInput typing             blocked  (22-190 events accepted by Windows, zero effect in game)
`

The SendInput row is decisive: Windows accepted the events while League of Legends owned the
foreground window, and the game displayed none of them � not even the leading Enter that should have
opened chat. The client filters synthetic keyboard input, which is Riot's anti-cheat working as
intended. No legal mechanism delivers text from another process into the client, so the feature was
deleted rather than left half-working.

One implementation detail is worth keeping: the Win32 INPUT struct must declare every union variant,
not only KEYBDINPUT, because Windows sizes it from the largest member (MOUSEINPUT). A keyboard-only
union is 32 bytes on x64 instead of 40, and SendInput then returns 0 for every event with
ERROR_INVALID_PARAMETER � indistinguishable from "the game ignored it".
### Configuration and process shape

A single tray application owns the overlay window and the poller; hiding the overlay does not exit. Settings (overlay position and cancel debounce) live in one JSON file under the user profile.

### Polling runs off the UI thread; events are marshalled back

The poll loop continues on the thread pool after its first `await`, so `StateChanged` fires there. The controller captures the UI `SynchronizationContext` at construction and posts events to it, because the first subscriber renders WPF visuals.

Skipping that marshalling is not a cosmetic problem: the off-thread render threw, the exception escaped the poll loop, and polling stopped silently. The overlay kept drawing the last snapshot, so every timer froze at its initial value while clicks still worked (clicks re-render synchronously on the UI thread). The loop also now survives a throwing subscriber and records the exception for diagnostics, so a future handler bug degrades into a visible "why" instead of a silent freeze.

### A mock data source for ergonomics testing

Starting a real match just to judge click ergonomics is expensive. The application therefore accepts `--mock`, which swaps the live client for a fixed ten-player roster with a clock that advances in real time, mixed haste (0/10/18), and one of every spell token.

The mock is a development aid, not a data path: it is opt-in, the tray and About surfaces label the source, and it is never the default. Its roster is covered by tests asserting every enemy spell resolves to a base cooldown, so the mock cannot silently drift into showing `?` cells.


## Risks / Trade-offs

- **[Focus behavior varies across Windows builds]** → validate `WS_EX_NOACTIVATE` + `WM_MOUSEACTIVATE`/`WM_NCHITTEST` on the target machine in the first spike, before any feature work depends on it.
- **[A click on a cell is a lost game click]** → small static cells in the emptiest HUD region.
- **[Anti-cheat posture]** → no memory reads, no injection, no hook, no synthetic input; only localhost HTTP and a window. Keep it that way: the client blocks text delivery anyway.
- **[Base cooldowns drift with patches]** → versioned table, unsupported spells reported explicitly, and a task that revisits the table each patch day.
- **[Spectator and replay sessions expose all ten players]** → the enemy set is derived by comparing teams against the local player's team, not by assuming five entries.
- **[Polling a self-signed endpoint]** → the certificate bypass is scoped to the loopback address in one place so it cannot leak into other HTTP usage.

## Migration Plan

Greenfield, so there is nothing to migrate. Operational notes: the base cooldown table is updated as part of patch-day maintenance, and the application ships without installers or auto-update because it is personal-use software.

## Open Questions

- Exact default of the cancel debounce (1000 ms is a starting value) after real playtesting.
- Whether the overlay needs a visible indicator when a spell is unsupported for the current patch.


