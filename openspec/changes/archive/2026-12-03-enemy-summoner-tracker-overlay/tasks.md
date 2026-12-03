# Tasks

## 1. Spike and scaffold

- [x] 1.1 Spike a minimal always-on-top window with `WS_EX_NOACTIVATE` and per-region `WM_NCHITTEST`, run it over a borderless game, and confirm: cells receive clicks, empty areas pass clicks to the game, and the game keeps keyboard focus throughout
- [x] 1.2 Create the solution layout (application project, core logic project, test project) and verify `dotnet build` and `dotnet test` both run green on the empty skeleton
- [x] 1.3 Add the settings store (overlay position, cancel debounce) with a JSON file under the user profile, and verify a round-trip test covers defaults and a partial file

## 2. Game data ingestion

- [x] 2.1 Define the match-data model and the client interface, plus a fake implementation; verify parsing tests pass against Riot's published `allgamedata` sample and hand-authored fixtures stored with the tests
- [x] 2.2 Implement the live client against `https://127.0.0.1:2999/liveclientdata/`, validating against Riot's pinned root certificate for loopback only, and verify a manual smoke run during a real match lists the ten players
- [x] 2.3 Add the polling loop with a single in-flight request, a short timeout, and an explicit no-match state; verify tests cover start, mid-match, and API-drop transitions
- [x] 2.4 Derive the player's team and the enemies from the roster, and verify tests cover a normal match and a spectator payload containing ten non-mirrored players

## 3. Cooldown engine

- [x] 3.1 Add the versioned base cooldown table with explicit unsupported handling for unknown spells, and verify unit tests cover a known spell and an unknown spell
- [x] 3.2 Derive summoner spell haste from items and runes (Cosmic Insight and Ionian Boots of Lucidity) and verify tests cover no haste, each source alone, and both together
- [x] 3.3 Implement up-time as the stored value with remaining time derived from game clock, and verify tests cover expiry, mid-match haste acquisition, and a backwards clock jump
- [x] 3.4 Decide mode coverage from a mode/map table rather than a hardcoded Summoner's Rift check, and verify tests cover CLASSIC, PRACTICETOOL, ARAM, and rejected modes (URF, Arena, Ultimate Spellbook)

## 4. Overlay rendering

- [x] 4.1 Build the overlay window using the spike's findings (topmost, tool window, no activation, hit-test map, drag grip) and verify every case in the `overlay-tracking` spec's window-behavior scenarios in a real game
- [x] 4.2 Render one row per enemy with a champion portrait and two spell cells, idle/running states with a ticking remaining time, and a placeholder portrait when the image is unavailable; verify with a fake roster that all five rows and both cells respond as specified
- [x] 4.3 Persist and restore overlay placement, and verify that moving the overlay survives an application restart
- [x] 4.4 Add the tray entry point with an About surface containing Riot's third-party disclaimer, and verify the text is present in the About content

## 5. Trigger and cancel

- [x] 5.1 Implement the spell-slot state machine with configurable debounce, and verify unit tests cover start, ignored repeat click inside the window, cancel after the window, and natural expiry
- [x] 5.2 Wire cell clicks to the state machine and verify in a live game that a start followed by an immediate second click keeps the timer running
- [x] 5.3 Apply a debounce change at runtime and verify the next clicks honour the new value without a restart

## 6. Integration and upkeep

- [x] 6.1 Run a full in-match pass through the scenarios in both specs (window behavior, engine math, mode coverage) and record any deviation as a follow-up task rather than an inline change
- [x] 6.2 Write the README covering the borderless requirement, mode support, and the patch-day procedure for updating both data tables, and verify every command it lists runs as written

## Workflow follow-up

- Archive the change once the in-match pass is complete and the owner is satisfied with the tracking accuracy.

## Dropped scope

- The `chat-compose` capability and all of its work were removed. The game cannot receive text from
  another process: clipboard paste (Ctrl+V, Shift+Insert, Ctrl+Shift+V) is ignored in its chat, and
  synthetic keystrokes are accepted by Windows but ignored by the game. Measurements are recorded in
  `design.md` so the dead end is not reopened.