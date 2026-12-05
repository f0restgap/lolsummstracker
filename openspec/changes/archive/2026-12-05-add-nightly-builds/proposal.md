# Proposal

## Why

The only build users can download without waiting for a stable release is a seven-day workflow artifact linked from the Actions run. Nothing produces a downloadable build on a schedule, so testing the latest `master` requires digging through pipeline artifacts. Nightly releases should publish the current build automatically, with a version that advances on every night that actually contains changes, and no release at all when `master` has not moved since the previous nightly.

## What Changes

- Add a scheduled nightly workflow (plus a manual `workflow_dispatch` with a `force` input) that:
  - checks out full history and tags so it can find the previous nightly;
  - skips successfully when the newest `nightly-*` tag already points at `HEAD`, unless forced;
  - computes the next version as the third part of `max(<Version>, latest nightly version)` plus one (`0.1.0` → `0.1.1`);
  - runs the existing tests, publishes the same self-contained single-file `Gankable.exe`, and verifies the output;
  - creates a prerelease tagged `nightly-<version>` at `HEAD` with the executable attached.
- Do not commit the version bump: the computed version is passed to `dotnet publish` as `-p:Version`, leaving `<Version>` as the stable-release input.
- Leave the existing tag-driven `v*` draft-release workflow unchanged.
- Document the nightly scheme and how to download a nightly in the README.

## Capabilities

### New Capabilities

- `release-automation`: scheduled nightly prerelease builds, their change detection, version increment, and artifacts.

### Modified Capabilities

None. Cooldown tracking, overlay rendering, rune checks, role quests, the stable release path, and the product identity are unchanged.

## Impact

- `.github/workflows/nightly.yml`: new scheduled workflow.
- `README.md`: nightly build documentation.
- No application source, project metadata, settings, or stable release workflow changes.
