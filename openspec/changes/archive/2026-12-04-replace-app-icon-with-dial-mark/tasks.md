# Tasks

## 1. Prepare the icon asset

- [x] 1.1 Confirm the supplied `E:\AppIcon.ico` frame inventory matches the spec (16, 20, 24, 32, 40, 48, 64, 128, 256 px; 32 bpp) with `magick identify E:\AppIcon.ico`, and record the starting size (381,038 bytes).
- [x] 1.2 Flood-fill the near-white background to transparent from each frame's four corners with a low tolerance, then verify per frame that pixels outside the rounded tile are fully transparent (`%[pixel:p{0,0}]` alpha 0) and that rendering each frame over a magenta background shows no holes inside the tile and no lost blade highlight.
- [x] 1.3 Re-pack the prepared frames as PNG-compressed ICO entries and verify the file drops to roughly the previous asset's size (tens of KB, not hundreds) while all nine frames still load through `new System.Drawing.Icon(stream)` — the same call `App.xaml.cs` uses — without throwing.
- [x] 1.4 Copy the prepared file over `src/LoLSummTracker.App/Assets/AppIcon.ico`, keeping the path and name, and verify `git status` reports one modified binary file and no `.csproj` or loader edits.

## 2. Verify the built product

- [x] 2.1 Build with `dotnet build` and verify it succeeds, so the `ApplicationIcon` and `Resource` entries still resolve against the replaced file.
- [x] 2.2 Extract the icon back out of `src/LoLSummTracker.App/bin/Debug/net11.0-windows/Gankable.exe` with `[System.Drawing.Icon]::ExtractAssociatedIcon(...)` and verify the embedded image is the new crossed-swords-and-dial mark, not the previous ring mark.
- [x] 2.3 Run `dotnet run --project src/LoLSummTracker.App -- --mock` and verify the tray shows the new mark legible at 100% and at a scaled DPI (e.g. 150%), with no light rectangle behind the tile, and that the overlay still appears and responds as before.
- [x] 2.4 Verify no `app icon load failed` line was added to `%APPDATA%\LoLSummTracker\diagnostics.log` for the run, confirming the resource path still loads.
- [x] 2.5 Run `dotnet test` and verify the suite passes unchanged, since no tracking behavior changes.

## 3. Documentation alignment

- [x] 3.1 Search the repository for the superseded wording (`cooldown-ring`, `broken cooldown-ring`, `crossed-blades`) and verify occurrences remain only in `openspec/changes/archive/` history and in `openspec/specs/product-identity/spec.md`, which this change's delta replaces when archived; no code, README, or new artifact uses the old wording.

## Workflow follow-up

- Archive the change after review so the `product-identity` delta updates the main spec to the crossed hilts-up swords and segmented dial description.
- Verify the archived main spec no longer describes a broken cooldown ring.
