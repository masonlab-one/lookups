# Changelog

All notable changes to this project are recorded here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow
[Semantic Versioning](https://semver.org/spec/v2.0.0.html). From 1.0.0 on, a breaking change to the public API (tracked
in `PublicAPI.*.txt`) needs a new major version.

## [Unreleased]

## [0.1.0] - 2026-12-27

### Added

- First release of `MasonLab.Lookups` and `MasonLab.Lookups.AspNetCore`, targeting .NET 10 and 11: `AddLookups()`
  with enum sets (`AddEnum`), table-backed providers (`ILookupProvider`), per-scope sets (`IScopedLookupProvider`,
  `ILookupScope`), one strong ETag over the whole catalogue, per-set caching through `HybridCache` with tag eviction,
  and the `MapLookups()` and `MapScopedLookups()` endpoints with `304 Not Modified` revalidation, problem details and
  an OpenAPI enum of every key (`AddLookupKeys()`).
- The npm packages have their own changelogs: `@masonlab/lookups` in `npm/core/CHANGELOG.md`, `@masonlab/ng-lookups`
  in `npm/CHANGELOG.md`.
