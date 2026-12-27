# Changelog

All notable changes to `@masonlab/lookups` are recorded here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.1.0] - 2026-12-27

### Added

- First release: `LookupClient` (the shared catalogue, revalidated by ETag), `ScopedLookupClient` (per-scope sets
  that reset when the scope changes), `fetchTransport` and the `LookupTransport` contract for other HTTP clients,
  `LookupRequestError`, and the `lookupLabel` and `lookupOptions` helpers.
