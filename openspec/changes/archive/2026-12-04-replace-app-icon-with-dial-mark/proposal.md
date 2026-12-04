# Proposal

## Why

The Gankable icon shipped with the rebrand is a schematic drawing: dark blades on a dark tile with an open cyan ring that reads as decoration rather than a cooldown, and the swords are reversed (blades up) relative to the all-in signal the mark is meant to echo. A finished illustrated mark now exists, and the executable and tray should carry it instead.

## What Changes

- Replace `src/LoLSummTracker.App/Assets/AppIcon.ico` with the supplied 9-frame mark: crossed swords with pommels and cross-guards up, ice-blue blades, over a segmented gold cooldown dial on a dark navy rounded tile.
- Flatten the tile's rounded corners to transparency so the icon keeps the current behavior of sitting on the taskbar instead of showing a light rectangle behind it. The supplied frames are fully opaque with near-white corners.
- Update the product-identity specification and the rebrand design notes so the described mark matches the shipped icon: geometry is "crossed hilts-up swords over a segmented cooldown dial", not "crossed blades and a broken cooldown-ring".
- Keep the embedding mechanism unchanged: one multi-resolution `.ico` as both the WPF `Resource` and the `ApplicationIcon`, loaded by the tray at startup with the generic-icon fallback.
- No change to the executable name, product metadata, tray label, About surface, legal notice, settings path, or tracking behavior.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `product-identity`: the icon requirement and the original-geometry requirement now describe the new mark, and a new requirement states that the icon must render without an opaque light corner fill.

## Impact

- `src/LoLSummTracker.App/Assets/AppIcon.ico` (replaced; 381 KB, 9 frames, 16-256 px).
- `openspec/specs/product-identity/spec.md` (via the delta at archive time) and the archived rebrand design notes, which describe the superseded ring geometry.
- No code changes expected: `LoLSummTracker.App.csproj` already embeds the file and `App.xaml.cs` already loads it from the resource with a fallback. Verification covers both surfaces.
- Embedding a 381 KB icon grows `Gankable.exe` by roughly that amount; the frames are uncompressed 32 bpp, so the file can be re-packed smaller if that matters.
