<p align="center"><img src="https://raw.githubusercontent.com/masonlab-one/lookups/main/assets/logo.png" alt="MasonLab" width="96"></p>

# masonlab_lookups

[![CI](https://github.com/masonlab-one/lookups/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/masonlab-one/lookups/actions/workflows/ci.yml)
[![pub package](https://img.shields.io/pub/v/masonlab_lookups.svg)](https://pub.dev/packages/masonlab_lookups)
[![License: MIT OR Apache-2.0](https://img.shields.io/badge/license-MIT%20OR%20Apache--2.0-blue)](https://github.com/masonlab-one/lookups#licence)
[![Docs](https://img.shields.io/badge/docs-docs.masonlab.one-2563EB)](https://docs.masonlab.one/packages/lookups/)

Every dropdown's options and every badge's label in a Dart or Flutter app, from one lookup catalogue: fetched once,
revalidated by ETag so an unchanged catalogue costs a `304`, and per-tenant sets that reset when the tenant changes.
Pure Dart, no dependencies. Send requests with
[`masonlab_lookups_http`](https://pub.dev/packages/masonlab_lookups_http),
[`masonlab_lookups_dio`](https://pub.dev/packages/masonlab_lookups_dio), or a transport of your own.

The server side is [MasonLab.Lookups](https://www.nuget.org/packages/MasonLab.Lookups) for ASP.NET Core; any server
that sends the same JSON works.

```dart
final lookups = LookupClient('https://api.example.com/api/lookups', transport: httpLookupTransport());
await lookups.load();

lookups.label('priority', 5); // "Normal"
lookups.options('priority'); // [LookupOption(0, Low), LookupOption(5, Normal), ...]
```

- **One request for every list:** priorities, statuses, countries and every other small set arrive together under
  one ETag. Callers loading at the same time share one request.
- **Cheap to refresh:** `load()` again sends `If-None-Match`; an unchanged catalogue answers `304` with no body.
- **Never a blank cell:** `label` matches by value or by name, an enum by its name, and shows the value itself when
  it is unknown.
- **Failures don't empty the screen:** `load()` never throws. The error is kept in `error`, and the sets already held
  stay in use.
- **Per-tenant sets:** `ScopedLookupClient` fetches a scope's sets on first use, and `reset(scope)` on a tenant switch
  drops them and ignores answers for the tenant the user left.

## In Flutter

`changes` is a broadcast stream, so a `StreamBuilder` rebuilds after each load:

```dart
StreamBuilder<void>(
  stream: lookups.changes,
  builder: (context, _) => DropdownButton<String>(
    value: priority,
    items: [
      for (final option in lookups.options('priority'))
        DropdownMenuItem(value: option.value, child: Text(option.label)),
    ],
    onChanged: (value) => setState(() => priority = value),
  ),
);
```

Or call `subscribe(listener)` from any state holder; it returns the function that unsubscribes.

## Documentation

The [Dart and Flutter guide](https://docs.masonlab.one/packages/lookups/flows/dart/) covers both clients, the
transports, scoped sets, and writing a transport of your own.

## Licence

Licensed under either of [MIT](https://github.com/masonlab-one/lookups/blob/main/LICENSE-MIT) or
[Apache-2.0](https://github.com/masonlab-one/lookups/blob/main/LICENSE-APACHE), at your option.
