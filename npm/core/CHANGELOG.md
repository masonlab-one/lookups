# Changelog

All notable changes to `@masonlab/lookups` are recorded here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.3.0] - 2026-12-30

### Added

- `isRetiredLookup(entry)`: whether an entry is a retired enum member the server kept only for its label
  (`"retired": "true"`, from MasonLab.Lookups 0.4.0 with `KeepRetiredEnumMembers`).

### Changed

- `lookupOptions`, and so `options` and `enumOptions` on both clients, leave retired entries out. `lookupLabel` and
  `label` still find them.

## [0.2.0] - 2026-12-28

### Added

- `ScopedLookupClient.enumOptions`: a scoped enum set as select options valued by member name, like
  `LookupClient.enumOptions`.

### Fixed

- The README sample uses the same sets as the other READMEs, and shows `enumOptions`.

## [0.1.0] - 2026-12-27

### Added

- First release: `LookupClient` (the shared catalogue, revalidated by ETag), `ScopedLookupClient` (per-scope sets
  that reset when the scope changes), `fetchTransport` and the `LookupTransport` contract for other HTTP clients,
  `LookupRequestError`, and the `lookupLabel` and `lookupOptions` helpers.
