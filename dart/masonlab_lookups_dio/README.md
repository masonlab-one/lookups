<p align="center"><img src="https://raw.githubusercontent.com/masonlab-one/lookups/main/assets/logo.png" alt="MasonLab" width="96"></p>

# masonlab_lookups_dio

[![CI](https://github.com/masonlab-one/lookups/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/masonlab-one/lookups/actions/workflows/ci.yml)
[![pub package](https://img.shields.io/pub/v/masonlab_lookups_dio.svg)](https://pub.dev/packages/masonlab_lookups_dio)
[![License: MIT OR Apache-2.0](https://img.shields.io/badge/license-MIT%20OR%20Apache--2.0-blue)](https://github.com/masonlab-one/lookups#licence)
[![Docs](https://img.shields.io/badge/docs-docs.masonlab.one-2563EB)](https://docs.masonlab.one/packages/lookups/)

The Dio transport for [`masonlab_lookups`](https://pub.dev/packages/masonlab_lookups): one lookup catalogue for every
dropdown and badge, revalidated by ETag. It exports `masonlab_lookups`, so one dependency is enough.

```dart
final dio = Dio(BaseOptions(baseUrl: 'https://api.example.com/api'))..interceptors.add(authInterceptor);

final lookups = LookupClient('/lookups', transport: dioLookupTransport(dio));
await lookups.load();
lookups.label('priority', 5); // "Normal"
```

- A relative URL resolves against `baseUrl`, and every request passes through your interceptors, so authentication,
  logging and retries apply.
- Sends `If-None-Match` with the ETag held and reads `304 Not Modified` as unchanged, not as an error.
- Any status other than 2xx or 304 is a `LookupRequestException` with the status and URL; a connection failure comes
  as the `DioException` Dio raised. Either way the client keeps it in `error`.

## Documentation

See the [Dart and Flutter guide](https://docs.masonlab.one/packages/lookups/flows/dart/).

## Licence

Licensed under either of [MIT](https://github.com/masonlab-one/lookups/blob/main/LICENSE-MIT) or
[Apache-2.0](https://github.com/masonlab-one/lookups/blob/main/LICENSE-APACHE), at your option.
