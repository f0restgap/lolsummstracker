# Fix champion portrait loading reliability

## Why

A single enemy portrait (reported for Janna) can stay a letter placeholder for the rest of a session even though Data Dragon serves the image. `ChampionImageService` caches failed `null` results in memory, never re-downloads a corrupt cached PNG, and mutates its memory cache from concurrent thread-pool continuations without synchronization. Any one of those leaves a row stuck on its placeholder with no diagnostic trail.

## What Changes

- Cache only successfully decoded images in memory and make the memory cache thread-safe.
- Move disk caching, corrupt-file replacement, and bounded download retries into a testable Core `ImageCache<T>`.
- Validate cached and downloaded image bytes before trusting or writing them; delete and re-download corrupt cache files.
- Log image download and decode failures to `diagnostics.log`.
- Keep failed loads retryable instead of latching an empty champion catalog or `null` cache entry.

## Out of Scope

- Changing champion identity parsing or the overlay layout.
- Adding a UI-thread retry timer for portraits that remain unavailable after the bounded download attempts.

## Impact

- `src/LoLSummTracker.Core/Images/ImageCache.cs`: new disk/network cache with validation and retries.
- `src/LoLSummTracker.App/Ui/ChampionImageService.cs`: thread-safe memory cache and Core cache wiring.
- `tests/LoLSummTracker.Core.Tests`: image cache, Janna parser/catalog coverage.
