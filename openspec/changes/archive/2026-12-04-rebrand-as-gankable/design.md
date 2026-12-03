# Design

## Context

See `proposal.md` for the motivation. The current build uses the internal project name `LoLSummTracker.App`, a generic `SystemIcons.Application` tray icon, and “LoL Summ Tracker” in the tray, About, README, and Riot notice. Settings and image caches already live under `%APPDATA%\LoLSummTracker`.

The rebrand is a presentation change, not a tracking change. The design keeps the existing project and storage identity so existing installations do not need a migration.

## Goals / Non-Goals

**Goals:**

- Make `Gankable.exe`, the tray, About, balloons, README, and legal notice consistently use the Gankable name.
- Give the executable and tray the same recognizable icon at 16–256 px.
- Keep the icon original and avoid Riot ping assets or exact Riot visual assets.
- Preserve the existing settings and image-cache paths.

**Non-Goals:**

- Renaming projects, namespaces, the solution, or `%APPDATA%\LoLSummTracker`.
- Adding an installer, code signing, auto-update, or Store packaging.
- Changing cooldown tracking, overlay behavior, rune checks, role quests, or settings.
- Reworking the overlay’s visual theme beyond the application/tray icon.

## Decisions

### Decision: Use Gankable as the product name

“Gankable” describes the state the overlay reveals — an enemy who can be ganked while summoner spells are down. It is short, mode-agnostic, and does not use Riot’s ping names. Alternatives considered:

- “All-In” / “On My Way”: Riot ping names; avoid as product names.
- “Insecure”: emotional connotation and less immediate.
- “SummReady” / “SummClock”: clear, but less tied to the play the user described.

### Decision: Use an original crossed-blades + broken cooldown-ring mark

The icon combines two generic visual ideas: crossed blades for an all-in/gank play, and a broken cyan ring for a cooldown window. It is drawn in the overlay palette — dark tile, cyan ring, blue and orange spell pips — and contains no Riot ping icon, champion art, logo, or exact Riot color scheme. The ring is open at the top-right so the mark does not read as a prohibition/close icon at tray size.

A single multi-resolution `.ico` supplies 16, 20, 24, 32, 40, 48, 64, 128, and 256 px frames. The small frames are drawn with the same geometry and thicker relative strokes rather than downscaling only the 256 px frame.

### Decision: Change the executable name without renaming the project

Set `<AssemblyName>Gankable</AssemblyName>` and the application icon/product metadata in the App project. The project file, assembly namespace, solution, and Core assembly stay `LoLSummTracker*`. This yields `Gankable.exe` without a repository-wide namespace migration.

### Decision: Load the tray icon from the WPF resource, with a fallback

The icon is included as a WPF `Resource` and as `<ApplicationIcon>`. At startup, the tray loads `pack://application:,,,/Assets/AppIcon.ico`, clones the `Icon`, and keeps it in a field disposed on exit. If that load fails, it logs the failure and clones `SystemIcons.Application`; the app keeps running.

Alternative considered: `Icon.ExtractAssociatedIcon(Environment.ProcessPath)`. Rejected because `dotnet run` can make the process path the host rather than the app executable, and resource loading is explicit.

### Decision: Keep `%APPDATA%\LoLSummTracker` and existing namespaces

The rebrand is user-facing only. Settings remain at `%APPDATA%\LoLSummTracker\settings.json`, images at `%APPDATA%\LoLSummTracker\images`, and diagnostics at `%APPDATA%\LoLSummTracker\diagnostics.log`. No migration is required.

### Decision: Keep the existing Riot disclaimer and update its product name

The legal notice names Gankable and retains Riot’s required third-party boilerplate. The stale claim that composed text is placed on the clipboard is removed because that feature no longer exists.

## Risks / Trade-offs

- **At 16 px the crossed blades can read as a close icon** → the ring is broken at the top-right, the blade tips carry the blue/orange accents, and the 16/20/24 px frames were checked in the actual tray.
- **The embedded icon can fail to load** → fallback to the generic application icon, with the failure written to diagnostics.
- **Changing the executable name breaks old shortcuts** → the README documents `Gankable.exe`; internal project and storage names remain stable.
- **The icon could be mistaken for a Riot ping** → it uses generic crossed blades and a custom broken ring, no Riot assets or exact colors; the disclaimer remains.
- **A multi-frame ICO can bloat the executable** → the icon is under 25 KB and the executable remains small.

## Migration Plan

No data migration. Existing installs keep their settings, images, and diagnostics under `%APPDATA%\LoLSummTracker`. The only user action is launching `Gankable.exe` instead of the old executable name. Rollback is a source revert; the storage path is unchanged.
