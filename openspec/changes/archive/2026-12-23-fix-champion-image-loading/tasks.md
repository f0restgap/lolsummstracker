# Tasks

## 1. OpenSpec change

- [x] 1.1 Write the proposal, design, and `overlay-tracking` delta spec for reliable portrait loading.

## 2. Core image cache

- [x] 2.1 Add `ImageCache<TImage>` with cached-file decode validation, corrupt-file removal/re-download, bounded download retries, and failure logging.
- [x] 2.2 Add tests for cached reuse, failed-then-successful download, transient retry, corrupt cache replacement, and not writing undecodable downloads.

## 3. App wiring

- [x] 3.1 Replace the unsynchronized `_memory` dictionary with `ConcurrentDictionary`, cache only successful images, catch and log load failures, and stop latching an empty catalog.
- [x] 3.2 Wire `ChampionImageService` to `ImageCache<BitmapSource>` and `DiagnosticsLog`.

## 4. Tests

- [x] 4.1 Add Janna parser and catalog key coverage.
- [x] 4.2 Run `dotnet test` for Core and `dotnet build -p:EnableWindowsTargeting=true` for the solution.

## Workflow follow-up

- [x] 5.1 Archive the completed change and sync the delta spec into `openspec/specs/overlay-tracking/spec.md`.
