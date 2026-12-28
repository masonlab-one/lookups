import 'dart:async';

import 'package:masonlab_lookups/masonlab_lookups.dart';

/// A transport that records requests and answers each with the next queued reply, or waits for [complete].
final class FakeTransport {
  final List<LookupRequest> requests = [];
  final List<Completer<LookupCatalogue?>> _pending = [];

  /// Replies given in advance, used in order; an [Exception] in the list is thrown.
  final List<Object?> replies = [];

  /// Answers held back until [complete] when true.
  bool hold = false;

  Future<LookupCatalogue?> call(LookupRequest request) async {
    requests.add(request);
    if (hold) {
      final completer = Completer<LookupCatalogue?>();
      _pending.add(completer);
      return completer.future;
    }

    final reply = replies.removeAt(0);
    if (reply is Exception) {
      throw reply;
    }

    return reply as LookupCatalogue?;
  }

  void complete(int index, LookupCatalogue? catalogue) => _pending[index].complete(catalogue);
}

LookupCatalogue catalogue(String eTag, Map<String, List<String>> sets) => LookupCatalogue(
  eTag: eTag,
  sets: [
    for (final MapEntry(:key, :value) in sets.entries)
      LookupSet(
        key: key,
        entries: [
          for (final (index, label) in value.indexed)
            LookupEntry(value: '$index', name: label.toLowerCase(), label: label),
        ],
      ),
  ],
);
