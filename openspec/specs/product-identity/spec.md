# product-identity Specification

## Purpose

Defines the user-facing name, executable and tray icon, and the compatibility boundary between the Gankable brand and the application's internal project and storage identity.

## Requirements

### Requirement: The application presents Gankable as its user-facing name

The executable, tray label, balloon titles, About surface, README title, and legal notice SHALL present the product as Gankable.

#### Scenario: Executable identity

- **WHEN** the application is built
- **THEN** the executable is named `Gankable.exe`
- **AND** its product metadata identifies Gankable

#### Scenario: Tray label

- **WHEN** the application is running
- **THEN** the tray label reads `Gankable`
- **AND** mock mode reads `Gankable (MOCK data)`

#### Scenario: About surface

- **WHEN** the user opens About
- **THEN** the window title and body identify Gankable

#### Scenario: Legal notice

- **WHEN** the Riot disclaimer is shown
- **THEN** it names Gankable and preserves Riot's required third-party disclaimer

### Requirement: The executable and tray use the Gankable icon

The build SHALL embed a multi-resolution Gankable icon and use it for both the executable and the tray. The icon SHALL supply 16, 20, 24, 32, 40, 48, 64, 128, and 256 px frames, remain legible at tray sizes, and fall back to a generic application icon if loading fails.

#### Scenario: Executable icon

- **WHEN** the executable is inspected in Explorer
- **THEN** it shows the Gankable mark: crossed hilts-up swords over a segmented gold cooldown dial on a dark tile

#### Scenario: Tray icon

- **WHEN** the application is running
- **THEN** the tray shows the same Gankable mark

#### Scenario: Small icon frame

- **WHEN** Windows requests a small tray icon
- **THEN** the icon supplies a matching small frame rather than scaling only the largest frame
- **AND** the small frame keeps the crossed swords readable and the dial recognizable as a timer

#### Scenario: Icon load failure

- **WHEN** the embedded icon cannot be loaded
- **THEN** the application uses a generic application icon
- **AND** the application continues running

### Requirement: The Gankable mark uses original geometry

The Gankable mark SHALL be an original composition of two crossed swords with pommels and cross-guards up and blades angled down, over a segmented cooldown dial. It SHALL NOT reproduce Riot's ping icons, champion art, logos, or their exact asset colors.

#### Scenario: Original mark

- **WHEN** the icon is inspected
- **THEN** it contains the application's own crossed swords and segmented dial geometry
- **AND** it contains no Riot ping or champion asset

#### Scenario: Design references are not assets

- **WHEN** the icon is described as inspired by an all-in or on-my-way signal
- **THEN** the implementation uses only generic visual language and the application palette
- **AND** no Riot ping file, silhouette, outline weight, counters, or exact color scheme is reproduced

### Requirement: Internal identity remains compatible

Project and namespace names and the `%APPDATA%\LoLSummTracker` settings and image-cache path SHALL remain unchanged. The rebrand SHALL NOT migrate or discard existing settings or caches.

#### Scenario: Existing settings

- **WHEN** an existing installation starts the rebranded application
- **THEN** it loads settings from `%APPDATA%\LoLSummTracker`
- **AND** the overlay position and display preferences remain available

#### Scenario: Existing image cache

- **WHEN** the rebranded application loads a champion, spell, or item icon
- **THEN** it reuses `%APPDATA%\LoLSummTracker\images`

#### Scenario: No migration

- **WHEN** the application starts after the rebrand
- **THEN** it does not require a settings migration or create a second profile directory

### Requirement: Mock data remains visibly labeled

When mock data is active, the tray and About surface SHALL identify the data source as mock.

#### Scenario: Mock tray label

- **WHEN** the application runs with `--mock`
- **THEN** the tray label includes `(MOCK data)`

#### Scenario: Mock About text

- **WHEN** About is opened with mock data active
- **THEN** the data-source line identifies the MOCK roster

### Requirement: Branding does not change tracking behavior

The rebrand SHALL NOT change cooldown calculations, overlay content, rune checks, role quests, or user interaction behavior.

#### Scenario: Tracking remains unchanged

- **WHEN** the rebranded application tracks a match
- **THEN** the existing tracking behavior and tests remain valid

### Requirement: The Gankable icon renders without an opaque tile backing

The icon frames SHALL be transparent outside the rounded tile, so the mark composites onto the surface that draws it rather than carrying its own square backdrop.

#### Scenario: Transparent frame corners

- **WHEN** any icon frame is inspected
- **THEN** pixels outside the rounded tile are fully transparent
- **AND** the tile's rounded corners are not filled with a light color

#### Scenario: Taskbar rendering

- **WHEN** the tray icon is shown on a light or dark taskbar
- **THEN** no light rectangle appears behind the tile

#### Scenario: Explorer rendering

- **WHEN** Explorer draws the executable icon at a large size
- **THEN** the Explorer background shows through the tile's rounded corners
