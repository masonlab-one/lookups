<p align="center"><img src="https://raw.githubusercontent.com/masonlab-one/lookups/main/assets/logo.png" alt="MasonLab" width="96"></p>

# masonlab_lookups_http

[![CI](https://github.com/masonlab-one/lookups/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/masonlab-one/lookups/actions/workflows/ci.yml)
[![pub package](https://img.shields.io/pub/v/masonlab_lookups_http.svg)](https://pub.dev/packages/masonlab_lookups_http)
[![License: MIT OR Apache-2.0](https://img.shields.io/badge/license-MIT%20OR%20Apache--2.0-blue)](https://github.com/masonlab-one/lookups#licence)
[![Docs](https://img.shields.io/badge/docs-docs.masonlab.one-2563EB)](https://docs.masonlab.one/packages/lookups/)

The `package:http` transport for [`masonlab_lookups`](https://pub.dev/packages/masonlab_lookups): one lookup catalogue
for every dropdown and badge, revalidated by ETag. It exports `masonlab_lookups`, so one dependency is enough.

```dart
final lookups = LookupClient(
  'https://api.example.com/api/lookups',
  transport: httpLookupTransport(client: authenticatedClient),
);
await lookups.load();
lookups.label('priority', 5); // "Normal"
```

- Sends `If-None-Match` with the ETag held and reads `304 Not Modified` as unchanged.
- Goes through your own `http.Client`, so the one that adds a token or retries covers lookups too.
- Reads the body as UTF-8 whatever the content type says, so Urdu, Arabic and other labels arrive intact.
- Any status other than 2xx or 304 is a `LookupRequestException` with the status and URL; network failures come as
  your client raised them. Either way the client keeps it in `error`.
- `headers` adds headers to every request, such as an API version.

## Documentation

See the [Dart and Flutter guide](https://docs.masonlab.one/packages/lookups/flows/dart/).

## Licence

Licensed under either of [MIT](https://github.com/masonlab-one/lookups/blob/main/LICENSE-MIT) or
[Apache-2.0](https://github.com/masonlab-one/lookups/blob/main/LICENSE-APACHE), at your option.
