import 'dart:async';

import 'package:masonlab_lookups/src/lookup_entry.dart';
import 'package:masonlab_lookups/src/lookup_label.dart';
import 'package:masonlab_lookups/src/lookup_listeners.dart';
import 'package:masonlab_lookups/src/lookup_option.dart';
import 'package:masonlab_lookups/src/lookup_option_value.dart';
import 'package:masonlab_lookups/src/lookup_options.dart';
import 'package:masonlab_lookups/src/lookup_request.dart';
import 'package:masonlab_lookups/src/lookup_transport.dart';

/// Holds the shared lookup catalogue: fetched once, then revalidated by ETag so an unchanged catalogue costs a `304`.
/// Read entries, labels and options here instead of copying a list into a widget, and [subscribe] (or listen to
/// [changes]) to rebuild when a load changes them.
///
/// ```dart
/// final lookups = LookupClient('https://api.example.com/api/lookups', transport: httpLookupTransport());
/// await lookups.load();
/// lookups.label('priority', 5); // "Normal"
/// ```
final class LookupClient with LookupListeners {
  /// A client for the catalogue endpoint at [url], such as `https://api.example.com/api/lookups`, sending requests
  /// through [transport].
  LookupClient(this.url, {required LookupTransport transport}) : _transport = transport;

  /// The catalogue endpoint.
  final String url;

  final LookupTransport _transport;
  Map<String, List<LookupEntry>> _held = const {};
  String? _eTag;
  bool _loaded = false;
  Object? _error;
  Future<void>? _inFlight;

  /// True once a load has answered, even with a `304`.
  bool get loaded => _loaded;

  /// The last load's failure, or null. The sets already held stay in use.
  Object? get error => _error;

  /// The version of the sets held, or null before the first load.
  String? get eTag => _eTag;

  /// The keys of the sets held.
  Iterable<String> get keys => _held.keys;

  /// Fetches the catalogue, or confirms the one held is current. Callers at the same time share one request. Never
  /// throws: a failure is kept in [error], and the sets already held stay in use.
  Future<void> load() => _inFlight ??= _fetch().whenComplete(() {
    _inFlight = null;
  });

  /// A set's entries in display order; empty until loaded, or for a key the server does not serve.
  List<LookupEntry> entries(String key) => _held[key] ?? const [];

  /// The label for a value, matched by value or name (see `lookupLabel`). An enum value is matched by its name.
  String label(String key, Object? value, {String? fallback}) => lookupLabel(entries(key), value, fallback: fallback);

  /// A set as dropdown options valued by each entry's value.
  List<LookupOption> options(String key) => lookupOptions(entries(key));

  /// An enum set as dropdown options valued by member name, the form an API that reads enums by name expects.
  List<LookupOption> enumOptions(String key) => lookupOptions(entries(key), by: LookupOptionValue.name);

  Future<void> _fetch() async {
    try {
      final catalogue = await _transport(LookupRequest(url: url, eTag: _eTag));
      if (catalogue != null) {
        _held = Map.unmodifiable({for (final set in catalogue.sets) set.key: set.entries});
        _eTag = catalogue.eTag;
      }

      _loaded = true;
      _error = null;
    } on Object catch (error) {
      _error = error;
    }

    notifyListeners();
  }
}
