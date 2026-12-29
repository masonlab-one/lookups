# Changelog

All notable changes to `@masonlab/ng-lookups` are recorded here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- Re-exports `isRetiredLookup`.

### Changed

- `options` and `enumOptions` on `LookupStore` and `ScopedLookupStore` leave retired enum entries out; `label` still
  finds them. Needs `@masonlab/lookups` 0.3.0.

## [0.2.0] - 2026-12-28

### Added

- `ScopedLookupStore.enumOptions`: a scoped enum set as select options valued by member name, like
  `LookupStore.enumOptions`. Needs `@masonlab/lookups` 0.2.0.

### Fixed

- `repository.directory` in `package.json` points at `npm/lib`, where the package lives.
- The README sample uses the same sets as the other READMEs.

## [0.1.0] - 2026-12-27

### Added

- First release, for Angular 20 to 22: `provideLookups`, `LookupStore` and `injectLookups` (the shared catalogue,
  revalidated by ETag), `ScopedLookupStore` and `injectScopedLookups` (per-scope sets that reset when the scope
  changes), and `httpClientTransport`. Built on `@masonlab/lookups`, whose types and `lookupLabel` and
  `lookupOptions` helpers it re-exports.
