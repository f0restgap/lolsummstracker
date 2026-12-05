# Design

## Context

`build-test-publish.yml` builds and tests on pull requests and pushes to `master`, uploads `Gankable.exe` as a seven-day workflow artifact, and drafts a Release only for `v*` tags whose name matches `<Version>` in `src/LoLSummTracker.App/LoLSummTracker.App.csproj` (currently `0.1.0`). Nothing runs on a schedule, and the version is hand-edited for stable releases.

The nightly feature needs no new application code: it reuses the existing test and publish commands, then publishes the same verified executable under a new version.

## Goals / Non-Goals

**Goals:**

- Produce a downloadable nightly build automatically once a day.
- Increment the third version part on each nightly that actually builds (`0.1.0` → `0.1.1`).
- Skip the build and release entirely when `master` has not changed since the last completed nightly.
- Keep the stable `v*` draft-release flow and its tag-equals-`<Version>` check intact.

**Non-Goals:**

- Auto-update, installers, code signing, or Store packaging.
- Committing version bumps to `master` or rewriting `<Version>` during a nightly.
- Changing the application, its tests, or the stable release process.
- Guaranteeing a nightly when the repository is unchanged or when tests fail.

## Decisions

### Decision: Use a separate `nightly.yml` workflow

A dedicated workflow keeps the schedule, `contents: write` permission, and its own concurrency group away from the pull-request and tag workflow. The existing `build-test-publish.yml` keeps its current triggers and behavior, so a broken nightly cannot block or reconfigure stable releases.

Alternative considered: adding a `schedule` trigger and a nightly job to the existing workflow. Rejected because the file would mix three unrelated release paths and its per-ref concurrency group does not cover scheduled runs cleanly.

### Decision: Use `nightly-<version>` tags and prereleases

Nightly releases use tags such as `nightly-0.1.1` and are published with `--prerelease`. The `nightly-` prefix keeps them out of the `v*` tag glob that triggers stable draft releases, so no stable-release logic needs to change. A prerelease also keeps nightlies from displacing the latest stable release.

Alternative considered: publishing `0.1.N` as a normal release. Rejected because a nightly would become the repository's "latest" release and could sort above the current stable release.

### Decision: Treat the latest nightly tag as the change marker

The workflow fetches full history and tags, finds the highest `nightly-*` tag with `git tag --sort=-version:refname`, and compares that tag's commit with `HEAD`. When they match, it also checks that the tag's release is published (not a draft) and carries the `Gankable.exe` asset; only then does it skip, unless the run is forced. Tags are durable, require no extra state file or branch, and survive workflow changes.

The release check matters because `gh release create` is not atomic: it creates the tag, uploads the asset, and publishes the release as separate API requests. A failure partway through leaves a tag at `HEAD` that does not represent a completed nightly. Treating that as "already built" would silently lose the nightly, so an incomplete release is rebuilt and repaired at the same version instead.

Alternative considered: comparing file hashes or a state file. Rejected because a second source of truth can drift from the tags that already record each release.

### Decision: Compute the version from the project and the last nightly, without committing it

The next version takes the greater of `<Version>` from the csproj and the version embedded in the last nightly tag, then increments the third part. The result is exported as a workflow output and passed to `dotnet publish` with `-p:Version=$VERSION`. Nothing is committed to `master`.

Basing the calculation on both values handles two cases: the first nightly increments the hand-edited stable version (`0.1.0` → `0.1.1`), and a stable version bump to `0.2.0` outranks older `0.1.N` nightlies, so the next nightly is `0.2.1` rather than continuing the stale sequence.

Not committing the bump avoids a push to `master` that would conflict with open pull requests and would desynchronize the stable tag check, which requires the tag to equal `<Version>`.

### Decision: Advance the version only when the release is created

The version is calculated before the build, but no tag or release exists until tests pass, publishing succeeds, and the executable is verified. A failed run therefore does not consume a version number; the next successful run uses the same next version. If a failure happens after the tag is created, the next run detects the incomplete release and reuses that version to finish it.

### Decision: Repair an incomplete release in place

When the tag exists but its release is a draft or lacks the asset, the release step uploads the freshly built `Gankable.exe` to that release and publishes it with `gh release edit --draft=false`. An orphan tag with no release at all is deleted and recreated at the resolved commit. Every `gh` call is checked for a nonzero exit code, and the final step reads the release back and fails unless it is a published prerelease containing `Gankable.exe`.

### Decision: Force runs still produce a new version

`workflow_dispatch` exposes a `force` boolean. Forcing a run with a completed nightly at `HEAD` builds and releases the next version rather than reusing the existing tag. If the tag at `HEAD` has no complete release, force repairs that release instead. Reusing a completed tag would require moving or deleting a published tag, which is riskier than tagging the same commit under the next version.

### Decision: Restrict manual runs to the default branch

The job is guarded with `github.ref == 'refs/heads/master'`. A manual dispatch can select any branch, but a nightly created from a branch would advance the version sequence from unreleased code and can fail with a 404 when the token cannot create a release for a commit that modifies workflow files. Nightlies always describe `master`, matching the schedule.

### Decision: Use a dedicated concurrency group that does not cancel

`concurrency: nightly-build` with `cancel-in-progress: false` lets an in-flight nightly finish and queues at most one follow-up. Nightly runs are independent of the per-ref group used by pull-request and push builds, so neither cancels the other.

## Risks / Trade-offs

- **A nightly tag can exist without a complete release if the release step fails after tag creation** → skip detection requires a published release with `Gankable.exe`; an incomplete one is rebuilt and repaired at the same version on the next run. Every `gh` call is exit-code checked and the final step asserts the published asset.
- **Comparing only commit SHAs misses a rerun of an old commit** → nightlies represent the tip of the default branch; a manual force run covers rebuilds.
- **The nightly version can collide with a future stable version** → the stable path still owns `v*` tags and `<Version>`; a stable bump outranks older nightlies because the calculation uses the greater base.
- **Nightly releases accumulate on the Releases page** → they are marked prerelease and share the `nightly-` prefix, making them filterable and easy to delete.
- **A scheduled workflow only starts from the default branch** → that is the intended source for nightlies; pull-request builds remain the way to test unmerged changes.

## Migration Plan

No data or configuration migration. The first scheduled or manual run after merge creates `nightly-0.1.1`. Rollback is deleting `.github/workflows/nightly.yml`; existing nightly tags, releases, and the stable path are unaffected.
