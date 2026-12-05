# Tasks

## 1. Nightly workflow

- [x] 1.1 Create `.github/workflows/nightly.yml` with a daily `schedule`, a `workflow_dispatch` input for `force`, `contents: write`, a non-cancelling `nightly-build` concurrency group, and a full-history/tag checkout.
- [x] 1.2 Implement change detection against the newest `nightly-*` tag and a computed version from `max(csproj <Version>, latest nightly)` with the third part incremented; export whether to build and the version as step outputs.
- [x] 1.3 Run the existing tests, publish the single-file executable with `-p:Version`, and verify the output contains exactly `Gankable.exe`.
- [x] 1.4 Create a `nightly-<version>` prerelease at `HEAD` with the verified executable attached.

## 2. Documentation and verification

- [x] 2.1 Document the nightly scheme in the README release section: schedule, version increment, unchanged-revision skip, and where to download `Gankable.exe`.
- [x] 2.2 Validate the workflow YAML, run the test suite, and confirm the stable `v*` release workflow is unchanged.

## Workflow follow-up

- Review the completed change, then archive it and sync the `release-automation` main spec.
