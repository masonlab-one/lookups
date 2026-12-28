# Dart and Flutter

_Step 9 of 11 in the [reading order](../README.md#reading-order)._

Three pub.dev packages read the catalogue in a Dart or Flutter app. They follow the same rules as
[`@masonlab/lookups`](javascript.md): one request for every set, revalidation by ETag, failures kept without emptying
the screen, and scoped sets that reset on a tenant switch.

| Package | What it gives you |
| --- | --- |
| [`masonlab_lookups`](https://pub.dev/packages/masonlab_lookups) | `LookupClient`, `ScopedLookupClient`, the JSON types, `lookupLabel` and `lookupOptions`. Pure Dart, no dependencies. |
| [`masonlab_lookups_http`](https://pub.dev/packages/masonlab_lookups_http) | `httpLookupTransport()`: requests through a `package:http` client. |
| [`masonlab_lookups_dio`](https://pub.dev/packages/masonlab_lookups_dio) | `dioLookupTransport(dio)`: requests through a `Dio` and its interceptors. |

The transport packages export the core, so an app depends on one of them only.

## Install

```sh
dart pub add masonlab_lookups_http   # or masonlab_lookups_dio
```

## Load the catalogue

```dart
final lookups = LookupClient('https://api.example.com/api/lookups', transport: httpLookupTransport(client: client));

await lookups.load();
lookups.label('priority', 5); // "Normal"
lookups.label('priority', Priority.normal); // an enum is matched by its name
lookups.options('priority'); // value and label for a dropdown
lookups.enumOptions('priority'); // bound by name, for an API that reads enums by name
```

When the server sets `LookupOptions.EnumValuesByName`, enum entries carry the member name as their value, so
`options` and `enumOptions` give the same list and a label lookup by number finds nothing. Look labels up by name or
by a Dart enum, which `label` matches by its name either way.

Call `load()` at start-up and again whenever the data may have moved: on resume, after a sign-in, or on a timer.

```mermaid
sequenceDiagram
    autonumber
    participant W as Widgets
    participant L as LookupClient
    participant T as Transport (http or Dio)
    participant S as Server

    W->>L: load()
    L->>T: GET /api/lookups
    T->>S: GET (no If-None-Match)
    S-->>T: 200, ETag "v1", every set
    T-->>L: Catalogue
    L-->>W: changes event, labels and options ready
    W->>L: load() on resume
    L->>T: GET /api/lookups, eTag "v1"
    T->>S: GET, If-None-Match: "v1"
    S-->>T: 304 Not Modified
    T-->>L: null: sets unchanged
    L-->>W: changes event
```

| Member | What it does |
| --- | --- |
| `load()` | Fetches the catalogue, or confirms the one held is current. Callers at the same time share one request. Never throws. |
| `loaded` | True once a load has answered, even with a `304`. |
| `error` | The last load's failure, or null. The sets already held stay in use. |
| `eTag`, `keys` | The version and the keys of the sets held. |
| `entries(key)` | A set's entries; empty before the first load or for a key the server does not serve. |
| `label(key, value, fallback:)` | The label for a value or a name. An unknown value shows `fallback`, or the value itself. |
| `subscribe(listener)`, `changes` | A callback or a broadcast stream after every load. `dispose()` closes the stream. |

## Rebuild a widget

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

With Riverpod, Provider or Bloc, hold the client in your own notifier and call `subscribe` to forward changes.

## Scoped sets

```dart
final teams = ScopedLookupClient(
  'https://api.example.com/api/organization-lookups',
  scope: session.organizationId,
  transport: dioLookupTransport(dio),
);

await teams.load(['team', 'ledger']); // GET .../organization-lookups/ledger,team
session.onSwitch(teams.reset); // drops every set; a late answer for the old organization is ignored
teams.forget(['team']); // after this screen added a team: the next load fetches it again
```

The server finds the scope from the request (see [Scoped sets](scoped-sets.md)), so the transport must send what it
reads, such as the token or an organization header.

## Failures

| What happened | What the client keeps in `error` |
| --- | --- |
| A status other than 2xx or 304 | `LookupRequestException` with `status` and `url`. |
| No connection (http) | The exception your `http.Client` threw, such as `ClientException`. |
| No connection (Dio) | The `DioException` Dio raised. |
| A body that is not a catalogue | `FormatException`. |

In each case the sets already held stay in use, so a screen that loaded once keeps its labels offline.

## A transport of your own

A `LookupTransport` is a function from a `LookupRequest` to the catalogue, or null on `304`:

```dart
import 'dart:developer';

LookupTransport timed(LookupTransport inner) => (request) async {
  final watch = Stopwatch()..start();
  final catalogue = await inner(request);
  log('lookups: ${catalogue == null ? 'unchanged' : 'new version'} in ${watch.elapsedMilliseconds} ms');
  return catalogue;
};

final lookups = LookupClient(url, transport: timed(httpLookupTransport()));
```

Send `request.eTag` as `If-None-Match` when it is not null, return null on `304`, and throw on any other failure.

## Previous and next

- Previous: [Any JavaScript app](javascript.md)
- Next: [API reference](../reference.md)
