# Changelog

All notable changes to this package are recorded here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow
[Semantic Versioning](https://semver.org/spec/v2.0.0.html). Before 1.0.0, a minor version may change the public API.
The three Dart packages are released together with the same version.

## [Unreleased]

## [0.1.0] - 2026-12-28

### Added

- `LookupClient` holds the shared catalogue: one request for callers at the same time, revalidation by ETag (`304`
  keeps the sets), failures kept in `error` while the sets held stay in use, `entries`, `label`, `options`,
  `enumOptions`, `subscribe` and a `changes` stream.
- `ScopedLookupClient` holds a scope's own sets, fetched by key on first use; `reset` on a scope switch drops them and
  ignores late answers for the scope left; `options`, `enumOptions` and `forget`.
- `LookupCatalogue`, `LookupSet` and `LookupEntry` read the server's JSON; `lookupLabel`, `lookupOptions`,
  `LookupOption`, `LookupOptionValue`, `LookupRequest`, `LookupTransport` and `LookupRequestException`.
- `isRetiredLookup`: whether an entry is a retired enum member the server kept only for its label
  (`"retired": "true"`). `lookupOptions`, and so `options` and `enumOptions`, leave such entries out; `lookupLabel` and
  `label` still find them.
