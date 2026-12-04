# Spec Delta

## MODIFIED Requirements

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

## ADDED Requirements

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
