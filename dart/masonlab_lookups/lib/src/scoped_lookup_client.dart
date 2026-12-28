import 'dart:async';

import 'package:masonlab_lookups/src/lookup_entry.dart';
import 'package:masonlab_lookups/src/lookup_label.dart';
import 'package:masonlab_lookups/src/lookup_listeners.dart';
import 'package:masonlab_lookups/src/lookup_option.dart';
import 'package:masonlab_lookups/src/lookup_option_value.dart';
import 'package:masonlab_lookups/src/lookup_options.dart';
import 'package:masonlab_lookups/src/lookup_request.dart';
import 'package:masonlab_lookups/src/lookup_transport.dart';

/// Holds the current scope's own lookup sets (an organization's teams, ledgers), fetched by key on first use. When the
/// scope changes ([reset]), everything held is dropped, and an answer for a scope the session has left is ignored, so
/// one organization's sets never show in another's form.
///
/// ```dart
/// final teams = ScopedLookupClient('https://api.example.com/api/organization-lookups',
///     scope: session.organizationId, transport: httpLookupTransport());
/// await teams.load(['team']);
/// session.onSwitch(teams.reset);
/// ```
final class ScopedLookupClient with LookupListeners {
  /// A client for the scoped endpoint at [url], such as `https://api.example.com/api/organization-lookups`, for
  /// [scope] (null outside one), sending requests through [transport]. Keys are appended as `/team,ledger`.
  ScopedLookupClient(this.url, {required String? scope, required LookupTransport transport})
    : _scope = scope,
      _transport = transport;

  /// The scoped endpoint.
  final String url;

  final LookupTransport _transport;
  final Map<String, Future<void>> _inFlight = {};
  Map<String, List<LookupEntry>> _held = const {};
  String? _scope;
  Object? _error;

  /// The scope the sets held belong to; null outside one.
  String? get scope => _scope;

  /// The last load's failure, or null. The sets already held stay in use.
  Object? get error => _error;

  /// Fetches the named sets not held yet, in one request; callers asking for the same sets share it. Never throws: a
  /// failure is kept in [error]. Outside a scope it asks for nothing.
  Future<void> load(Iterable<String> keys) {
    final scope = _scope;
    // Sorted, so callers asking for the same sets in another order share one request.
    final missing = keys.toSet().where((key) => !_held.containsKey(key)).toList()..sort();
    if (scope == null || missing.isEmpty) {
      return Future.value();
    }

    final id = '$scope|${missing.join(',')}';
    // A block, not an arrow: whenComplete waits for a returned future, and remove returns this very request.
    return _inFlight[id] ??= _fetch(scope, missing).whenComplete(() {
      unawaited(_inFlight.remove(id));
    });
  }

  /// A set's entries in display order; empty until loaded.
  List<LookupEntry> entries(String key) => _held[key] ?? const [];

  /// The label for a value, matched by value or name (see `lookupLabel`).
  String label(String key, Object? value, {String? fallback}) => lookupLabel(entries(key), value, fallback: fallback);

  /// A set as dropdown options valued by each entry's value.
  List<LookupOption> options(String key) => lookupOptions(entries(key));

  /// A scoped enum set as dropdown options valued by member name, the form an API that reads enums by name expects.
  List<LookupOption> enumOptions(String key) => lookupOptions(entries(key), by: LookupOptionValue.name);

  /// Drops held sets so the next [load] fetches them again, after the app itself changed their rows.
  void forget(Iterable<String> keys) {
    final dropped = keys.toSet();
    _held = Map.unmodifiable({
      for (final MapEntry(:key, :value) in _held.entries)
        if (!dropped.contains(key)) key: value,
    });
    notifyListeners();
  }

  /// Forgets every held set, now for [scope]. Call it when the user switches scope.
  void reset(String? scope) {
    _scope = scope;
    _held = const {};
    _error = null;
    notifyListeners();
  }

  Future<void> _fetch(String scope, List<String> keys) async {
    try {
      final base = url.replaceFirst(RegExp(r'/+$'), '');
      final catalogue = await _transport(LookupRequest(url: '$base/${keys.map(Uri.encodeComponent).join(',')}'));
      if (_scope != scope || catalogue == null) {
        return;
      }

      _held = Map.unmodifiable({..._held, for (final set in catalogue.sets) set.key: set.entries});
      _error = null;
    } on Object catch (error) {
      if (_scope != scope) {
        return;
      }

      _error = error;
    }

    notifyListeners();
  }
}
