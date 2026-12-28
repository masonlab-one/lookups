# Changelog

All notable changes to this package are recorded here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow
[Semantic Versioning](https://semver.org/spec/v2.0.0.html). Before 1.0.0, a minor version may change the public API.
The three Dart packages are released together with the same version.

## [Unreleased]

## [0.1.0] - 2026-12-28

### Added

- `httpLookupTransport` sends lookup requests through a `package:http` client: `If-None-Match`, `304` as unchanged,
  the body read as UTF-8, other statuses as `LookupRequestException`, extra headers on every request.
