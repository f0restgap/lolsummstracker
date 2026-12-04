# Design

## Context

See `proposal.md` for motivation. Current state that shapes the approach:

- `src/LoLSummTracker.App/Assets/AppIcon.ico` holds 9 frames (16-256 px), all PNG-compressed entries, transparent rounded corners, 20,443 bytes.
- `LoLSummTracker.App.csproj` lists the file as a WPF `Resource` and sets it as `ApplicationIcon`; `App.xaml.cs` loads `pack://application:,,,/Assets/AppIcon.ico`, clones the `Icon`, and falls back to `SystemIcons.Application`.
- The supplied replacement (`E:\AppIcon.ico`) holds the same 9 sizes but as raw 32 bpp DIB entries, 381,038 bytes total, fully opaque, with near-white fill outside the tile's rounded corners (`#FCFDFD` at 256 px, mid-gray at 16-24 px where the tile nearly fills the frame).
- The mark: two crossed swords with gold pommels and cross-guards at the top, ice-blue blades angled down to the lower left and right, over a segmented gold dial; dark navy tile `#0F111D`, gold `#FBAC03`, blade `#6FD0F9`/`#DEF5FC`.

## Goals / Non-Goals

**Goals:**

- Ship the supplied artwork unredrawn, at the sizes it was drawn for.
- Keep the existing embedding and tray-loading path; no code change unless verification fails.
- Restore the transparent-corner behavior the current icon has.

**Non-Goals:**

- Redrawing, re-tinting, or re-composing the mark.
- Changing overlay colors to match the icon's gold.
- Adding a logo to About, README, or packaging/installer art.

## Decisions

### Decision: Replace the asset in place

Keep the path and file name `Assets/AppIcon.ico`. The `.csproj` `Resource` and `ApplicationIcon` entries and the `pack://` URI in `App.xaml.cs` stay untouched, so the change is one binary file plus docs. Alternative considered: a new file name to make the swap obvious in diffs — rejected because it forces project and loader edits for no user-visible gain.

### Decision: Prepare the asset with ImageMagick, preserving each frame's own drawing

All frames already exist at the target sizes, so no frame is regenerated from the 256 px artwork (the 16 px frame is drawn with bolder relative strokes and would turn to mush if downscaled). Two preparation steps:

1. **Corner transparency.** Flood-fill the near-white background in from the four corners of every frame to transparent, with a tolerance that keeps the pale blade highlight (`#DEF5FC`) intact. Connectivity is the safeguard: the blade highlight is enclosed by the dark tile and gold outlines, so a corner-origin flood cannot reach it.
2. **PNG re-pack.** Re-encode the prepared frames as PNG-compressed ICO entries. The currently shipped icon already uses PNG entries for all nine frames, which proves this loader (`new Icon(stream)`) accepts them; the re-pack only returns the file to the encoding the app already ships, dropping it from 381 KB to roughly the current size.

Alternative considered: ship the supplied bytes untouched and accept 381 KB embedded in `Gankable.exe` — rejected because the size is avoidable with an encoding already proven in this app.

### Decision: Keep the icon's gold accent separate from the overlay palette

The icon uses gold for the dial and hilts; the overlay uses cyan and blue (`#7CC4FF`, `#2C5F8A`). Matching them was considered and rejected: the overlay's colors encode cooldown state (idle, running, rune-marked), while the icon is a static brand mark, and gold separates the dial from the ice-blue blades at small sizes. The delta spec therefore keeps "application palette" language generic instead of naming one set of colors.

### Decision: Leave the archived rebrand artifacts alone

`openspec/changes/archive/2026-12-04-rebrand-as-gankable/` still describes the superseded ring geometry. It is the historical record of that change, so it is not rewritten; updating the main spec through this change's delta is the authoritative replacement. `README.md` does not describe the icon geometry, so it needs no edit.

## Risks / Trade-offs

- **Corner flood-fill leaks into the tile and punches holes** → flood only from the four corner pixels, keep the tolerance low, and verify every frame rendered over a magenta background has no holes; if a frame shows a light fringe instead, trim the fringe rather than raising the tolerance.
- **Re-packed frames fail to decode in the tray path** → the current asset already proves PNG entries work here; still verify by loading the prepared file through the same `Icon` constructor the app uses, and confirm the tray renders in a real run.
- **Small frames keep a pale 1 px fringe where the tile nearly fills the frame** → inspect 16/20/24 px frames at 200-400% zoom before committing; a visibly light edge is a defect, not a nicety, because it shows on a dark taskbar.
- **Icon file size grows if the re-pack step is skipped** → treat the re-pack as part of the asset preparation task, not an optional cleanup.
- **Blade highlight could be mistaken for background by the fill** → it is enclosed by the tile; verified by the magenta-background render check.

## Migration Plan

Replace the asset, rebuild, and confirm both surfaces (Explorer icon, tray at 100% and scaled DPI). No settings or cache migration; existing installations pick the new icon up on the next launch. Rollback is `git checkout -- src/LoLSummTracker.App/Assets/AppIcon.ico` followed by a rebuild.

## Open Questions

- Whether the icon's gold dial should later be re-tinted toward the overlay's cyan for tighter brand consistency. Deferred: it changes supplied artwork and has no effect on any requirement.
- Whether About or a future installer should carry a larger logo cut from the same art.
