# Tasks

## 1. Product name

- [x] 1.1 Set the App project's assembly name to `Gankable`, add product/title/description/company/version metadata, and verify the build output is `Gankable.exe` with Gankable version metadata.
- [x] 1.2 Update the tray label, balloon titles, About title/body, Riot notice, and README title/legal text to Gankable; verify no user-facing `LoL Summ Tracker` string remains while `%APPDATA%\LoLSummTracker` references stay intact.

## 2. Application and tray icon

- [x] 2.1 Create a multi-resolution `AppIcon.ico` (16, 20, 24, 32, 40, 48, 64, 128, 256) with the original crossed-blades + broken cooldown-ring mark; verify all frames decode and the mark is legible at 16 px.
- [x] 2.2 Configure `ApplicationIcon` and embed `AppIcon.ico` as a WPF resource, load it for the tray with a generic-icon fallback and disposal on exit, and verify the built executable and tray both show the Gankable mark.

## 3. Compatibility and documentation

- [x] 3.1 Keep project/namespace names and `%APPDATA%\LoLSummTracker` settings, images, and diagnostics paths unchanged; document the `Gankable.exe` output and internal-path compatibility in the README; verify settings and caches still load after the rename.

## 4. Integration verification

- [x] 4.1 Build with zero warnings, run the full test suite, launch `Gankable.exe --mock`, and verify the executable icon, tray icon/label, About text, mock-data label, and unchanged tracking behavior.
- [x] 4.2 Verify the icon contains no Riot ping, champion, or logo asset and that the Riot disclaimer remains in the About surface and README.

## Workflow follow-up

- Review the completed change, then archive it and sync the `product-identity` main spec.
- Commit the archived change with the repository's required co-author trailer.
