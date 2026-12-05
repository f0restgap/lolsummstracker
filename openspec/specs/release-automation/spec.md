# release-automation Specification

## Purpose

Defines scheduled nightly prerelease builds: when they run, when they are skipped, how their version advances, and what a nightly release contains.

## Requirements

### Requirement: Nightly builds run on a daily schedule

The repository SHALL provide a scheduled workflow that builds and publishes a nightly release from the default branch once per day, and SHALL allow a maintainer to start the same workflow manually.

#### Scenario: Scheduled nightly

- **WHEN** the daily schedule fires
- **THEN** the workflow runs against the default branch's latest commit

#### Scenario: Manual nightly

- **WHEN** a maintainer starts the nightly workflow manually on the default branch
- **THEN** the same build and release steps run

### Requirement: Nightly builds skip unchanged revisions

The workflow SHALL compare the newest `nightly-*` tag's commit with `HEAD` and SHALL skip the build and release only when they match and that nightly's release is published with `Gankable.exe`, unless the run was started with the force input.

#### Scenario: Nothing changed

- **WHEN** the newest nightly tag points at `HEAD`
- **AND** its release is published with `Gankable.exe`
- **AND** the run is not forced
- **THEN** the workflow completes successfully without testing, publishing, or creating a release

#### Scenario: Incomplete previous nightly

- **WHEN** the newest nightly tag points at `HEAD`
- **AND** its release is missing, still a draft, or lacks `Gankable.exe`
- **THEN** the workflow rebuilds and publishes that same nightly version

#### Scenario: New commits

- **WHEN** `HEAD` is not the commit of the newest nightly tag
- **THEN** the workflow builds and releases a new nightly

#### Scenario: Forced rebuild

- **WHEN** the newest nightly tag points at `HEAD`
- **AND** that nightly's release is published with `Gankable.exe`
- **AND** the run is forced
- **THEN** the workflow builds and releases a new nightly at that commit

### Requirement: Nightly version increments the third part

The next nightly version SHALL use the greater of the csproj `<Version>` and the newest nightly version as its base, and SHALL increment that base's third part by one. The computed version SHALL be applied to the build without modifying or committing the csproj.

#### Scenario: First nightly

- **WHEN** the csproj version is `0.1.0` and no nightly tag exists
- **THEN** the nightly version is `0.1.1`

#### Scenario: Subsequent nightly

- **WHEN** the newest nightly version is `0.1.1`
- **THEN** the next nightly version is `0.1.2`

#### Scenario: Stable version outranks nightlies

- **WHEN** the csproj version is `0.2.0` and the newest nightly version is `0.1.9`
- **THEN** the next nightly version is `0.2.1`

#### Scenario: No committed bump

- **WHEN** a nightly is built
- **THEN** the csproj `<Version>` is unchanged in the repository

### Requirement: Nightly releases carry the verified executable

A nightly SHALL run the existing test suite, publish the self-contained single-file `Gankable.exe` with the computed version, verify that the publish output contains exactly that executable, and then create a prerelease tagged `nightly-<version>` at `HEAD` with the executable attached. The job SHALL fail, rather than report success, if the release is not published with the executable.

#### Scenario: Tests gate the release

- **WHEN** any test fails
- **THEN** no nightly release or tag is created

#### Scenario: Verified single file

- **WHEN** publishing succeeds
- **THEN** the output directory contains exactly one file named `Gankable.exe`
- **AND** the workflow fails if it does not

#### Scenario: Nightly release

- **WHEN** the build and verification succeed
- **THEN** a prerelease named `nightly-<version>` is created at the built commit
- **AND** `Gankable.exe` is attached to it

### Requirement: Nightly builds do not disturb stable releases

Nightly tags and releases SHALL NOT trigger or alter the stable `v*` draft-release workflow, and SHALL NOT require changing the rule that a stable tag matches the csproj `<Version>`.

#### Scenario: Nightly tag is not a stable tag

- **WHEN** a `nightly-<version>` tag is created
- **THEN** the stable draft-release job does not run for it

#### Scenario: Stable path unchanged

- **WHEN** a `v*` tag is pushed
- **THEN** the existing tests, artifact upload, and draft-release behavior remain in effect

### Requirement: The nightly scheme is documented

The README SHALL describe how nightlies are triggered, how their version is chosen, when a run is skipped, and how users download the latest nightly executable.

#### Scenario: Release documentation

- **WHEN** a user reads the README release section
- **THEN** it explains that nightlies are prereleases tagged `nightly-<version>`
- **AND** it names the attached `Gankable.exe`
