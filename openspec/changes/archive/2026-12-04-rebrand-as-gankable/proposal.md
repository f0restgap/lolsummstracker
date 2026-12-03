# Proposal

## Why

The tracker still presents the generic Windows application icon and the long internal name “LoL Summ Tracker” in its tray, executable, About panel, balloons, and README. A distinct identity makes the tool recognizable at tray size and names the play it enables — knowing who is gankable while their summoner spells are down — without changing any cooldown behavior.

## What Changes

- Adopt **Gankable** as the user-facing product name:
  - Executable: `Gankable.exe`
  - Tray label: **Gankable**, with the existing mock-data marker
  - About title/body, balloon titles, README title, and Riot disclaimer
- Add an original crossed-blades + broken cooldown-ring icon, supplied as a multi-resolution `.ico` and used by both the executable and the tray.
- Keep the internal `LoLSummTracker` project/namespace names and the `%APPDATA%\LoLSummTracker` settings/image-cache path unchanged, so existing installs keep their configuration.
- Use only original branding geometry; do not copy Riot’s “All-In” or “On My Way” ping assets, colors, or silhouettes.

## Capabilities

### New Capabilities

- `product-identity`: the user-facing name, executable/tray icon, and compatibility rules for the application’s internal identity.

### Modified Capabilities

None. Cooldown tracking, overlay rendering, rune checks, and role quests are unchanged.

## Impact

- `src/LoLSummTracker.App/LoLSummTracker.App.csproj`: assembly name, executable metadata, application icon.
- `src/LoLSummTracker.App/Assets/AppIcon.ico`: new multi-resolution icon asset.
- `src/LoLSummTracker.App/App.xaml.cs`: tray icon loading, tray/About/balloon names.
- `src/LoLSummTracker.App/Ui/RiotNotice.cs`, `ChampionImageService.cs`, and `README.md`: user-facing identity and user-agent text.
- No settings schema, storage path, protocol, or tracking behavior changes.
