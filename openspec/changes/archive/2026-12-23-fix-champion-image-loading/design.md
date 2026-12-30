# Design

## Cache layering

`ChampionImageService` keeps a `ConcurrentDictionary<string, BitmapSource>` of decoded images and only inserts successful results. It delegates URL caching and fetching to `LoLSummTracker.Core.Images.ImageCache<TImage>`, which owns path construction (`<root>/<group>/<version>/<key>.png`), download retries, and disk writes.

## Corrupt cache and download handling

`ImageCache<TImage>.GetAsync` reads an existing PNG, decodes it through the supplied decoder, and returns it only if decoding succeeds. A read failure or decode failure logs the reason, deletes the file, and falls through to the download path. Download bytes are decoded before writing, so a corrupt or HTML error payload is never persisted. The WPF decoder also subscribes to `BitmapImage.DecodeFailed`, because WPF can silently substitute an empty placeholder for corrupt pixel data instead of throwing. Downloads retry up to a small bounded attempt count (default 2) before returning `null`; failures are not cached.

## Thread safety and diagnostics

Concurrent portrait loads from the overlay are normal. `ConcurrentDictionary` handles simultaneous memory writes, and `ImageCache` tolerates duplicate downloads of the same key by writing to a unique temporary file and atomically moving it into place, treating write failures as best-effort while still returning the decoded image. Failures are reported through an optional log callback; the App passes `DiagnosticsLog.Write`.
